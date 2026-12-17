using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    static string EngineID(Rig r)=>r.Wing?"turbine":r.Rotor?"rotor":r.Heavy?"tracks":r.Boat?"marine":"engine";
    void MotorLibrary(){
        motion=Loop(fx["rolling"]);hum=Loop(fx["shore"]);
        foreach(var r in fleet){
            var a=r.sound=r.go.AddComponent<AudioSource>();a.clip=fx[EngineID(r)];a.loop=true;
            a.volume=0;a.spatialBlend=.967f;a.dopplerLevel=.098f;a.playOnAwake=false;
            a.minDistance=r.Air?13.5f:6.7f;a.maxDistance=124;a.rolloffMode=AudioRolloffMode.Logarithmic;
            a.priority=151;
            if(fx.TryGetValue(EngineID(r)+"Drive",out var clip)){
                var motor=r.driveSound=r.go.AddComponent<AudioSource>();
                motor.clip=clip;motor.loop=true;motor.playOnAwake=false;motor.volume=0;
                motor.dopplerLevel=a.dopplerLevel;motor.minDistance=a.minDistance;motor.maxDistance=a.maxDistance;
            }
        }
    }
    void MotorMix(float dt){
        foreach(var r in fleet){
            var src=r.sound;
            if(r.blocked||!r.go.activeInHierarchy)continue;
            bool onboard=r==Seat;
            float d=onboard?0:(r.pos-cam.transform.position).magnitude;
            bool nearby=r.driver!=null&&(d<(r.Air?121:84));
            if(!nearby&&src.volume==0){
                if(src.isPlaying)src.Stop();
                if(r.driveSound&&r.driveSound.isPlaying)r.driveSound.Stop();
                continue;
            }
            if(!src.isPlaying&&!AudioListener.pause){src.Play();src.time=r.phase*.21f;}
            float speed=Clamp01(r.Speed/throttle[r.type]),pedal=Abs(r.gas);
            float revs=Lerp(.63f,r.Boat?1.82f:r.Heavy?1.45f:1.75f,speed)+.218f*pedal;
            if(r.Wing)revs=.71f+.43f*speed+pedal*.08f;
            else if(r.Rotor)revs=.71f+.233f*r.fanSpeed/1220f+.048f*speed+Sin(r.phase+Time.time*3)*.008f;
            else if(r.Land&&!r.Heavy)revs+=.23f*Repeat(speed*3,1);
            r.motor=Lerp(r.motor,revs,1-Exp(-dt*7));
            src.pitch=Max(.517f,r.motor);
            src.spatialBlend=onboard?.039f:.958f;src.priority=onboard?12:151;
            float amplitude=(r.Air?.424f:.221f+.086f*speed+.066f*pedal)*(onboard?(cockpit?.82f:1):.84f*Clamp01(1.59f-d/74));
            src.volume=MoveTowards(src.volume,nearby?amplitude:0,2.1f*dt);
            var motor=r.driveSound;
            if(motor){
                if(nearby&&!motor.isPlaying&&!AudioListener.pause)motor.Play();
                motor.spatialBlend=src.spatialBlend;motor.priority=src.priority;
                motor.pitch=Lerp(.86f,1.28f,speed);
                motor.volume=src.volume*Clamp01(.72f*speed+.42f*pedal+(r.Rotor?.44f:0));
            }
        }
        float travel=Seat!=null?Clamp01(Seat.Speed/28):0;
        motion.volume=MoveTowards(motion.volume,Seat==null?0:travel*(Seat.Boat?.384f:.193f),dt);
        motion.pitch=.718f+.639f*travel;
        float coast=arena==0?Clamp01(1.15f-(cam.transform.position.y-WaterY)/9):0;
        hum.volume=MoveTowards(hum.volume,.236f*coast,dt);
    }

}
