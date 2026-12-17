// Local synthetic responses for TestInstaller.ps1. No device or network I/O.
using System;
using System.IO;
using System.Text.RegularExpressions;

class InstallerResponses {
    static int Say(string value){Console.WriteLine(value);return 0;}
    static int Main(string[] args){
        string scenario=Environment.GetEnvironmentVariable("S67_CASE");
        if(String.IsNullOrEmpty(scenario))return 8;
        string cmd=String.Join(" ",args);
        const string trace="received.txt";
        bool again=File.ReadAllText(trace).Contains("devices -l");
        File.AppendAllText(trace,cmd+Environment.NewLine);
        if(cmd=="devices -l"){
            Console.WriteLine("List of devices attached");
            switch(scenario){
                case "empty": return 0;
                case "unauthorized": return Say("TEST67\tunauthorized");
                case "asleep": return Say("TEST67\toffline");
                case "wireless": return Say("192.0.2.1:5555\tdevice");
                case "multiple": Console.WriteLine("SECOND\tdevice");break;
                case "replaced": if(again)return Say("CHANGED\tdevice");break;
            }
            return Say("TEST67\tdevice");
        }
        if(!cmd.StartsWith("-s "))return 7;
        if(cmd.EndsWith("ro.product.model"))return Say(scenario=="phone"?"Other":"PICO 4 Ultra");
        if(cmd.EndsWith("ro.product.cpu.abilist"))return Say(scenario=="abi"?"x86":"arm64-v8a,armeabi-v7a");
        if(cmd.Contains("ro.product."))return Say(scenario=="phone"?"Other":"PICO");
        if(cmd.EndsWith("ro.build.version.sdk"))return Say(scenario=="api"?"28":"34");
        if(cmd.Contains("install -r ")){
            string f=args[args.Length-1];
            if(!Regex.IsMatch(f,@"^Storm67-[0-9a-f]{32}\.apk$")||File.ReadAllText(f)!="fixture-67")return 6;
            if(scenario=="mismatch"){Say("Failure [INSTALL_FAILED_UPDATE_INCOMPATIBLE]");return 1;}
            if(scenario=="space")return Say("Failure [INSTALL_FAILED_INSUFFICIENT_STORAGE]");
            return Say("Success");
        }
        if(cmd.Contains("shell pm path "))return Say("package:/fake/base.apk");
        if(cmd.Contains("shell am start "))return Say("Status: ok");
        if(cmd.Contains("shell pidof "))return Say("345");
        if(cmd.Contains("logcat -d --pid=345 -s Unity:I"))
            return Say(scenario=="mapfail"?"S67_MAP_OPEN Test":"S67_PICO_OPENXR active=True\nS67_PICO_TRACKED head+left+right\nS67_READY TEST");
        return 5;
    }
}
