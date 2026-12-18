using System.Collections;
using System.IO;
using UnityEngine;

public partial class Frontline
{
    readonly string[] reloadClips=new string[FirearmCount],boltClips=new string[FirearmCount];
    int recordedCues;

    // The offline mixer writes only ready-to-play cues. No source catalog or
    // file-system dependency in the player. BinaryReader reads little endian PCM.
    IEnumerator RecordedAudio(){
        var asset=Resources.Load<TextAsset>("Tide/Arsenal67");
        if(!asset)yield break;
        try{
            using(var input=new BinaryReader(new MemoryStream(asset.bytes))){
                if(input.ReadUInt32()!=0x46373653||input.ReadInt32()!=Rate)
                    throw new InvalidDataException("武器和载具音效格式不匹配");
                int total=input.ReadInt32();
                for(int i=0;i<total;i++){
                    string key=input.ReadString();
                    int count=input.ReadInt32();
                    if(count<=0||count>Rate*6)throw new InvalidDataException(key);
                    var samples=new float[count];
                    for(int j=0;j<count;j++)samples[j]=input.ReadInt16()/32768f;
                    if(fx.TryGetValue(key,out var old))Destroy(old);
                    InstallSound(key,samples);
                    if((i&15)==15)yield return null;
                }
                recordedCues=total;
                for(int k=0;k<FirearmCount;k++){
                    if(fx.ContainsKey("fire"+k))shotSounds[k]="fire"+k;
                    if(fx.ContainsKey("mag"+k))reloadClips[k]="mag"+k;
                    if(fx.ContainsKey("bolt"+k))boltClips[k]="bolt"+k;
                }
                InstallArmAudio();
                if(exam)Debug.Log($"S67_ARSENAL cues={total} bytes={input.BaseStream.Length}");
            }
        }finally{Resources.UnloadAsset(asset);}
    }
}
