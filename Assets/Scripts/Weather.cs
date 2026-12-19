using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    readonly string[] weatherNames={"晴朗","阵雨","海雾","雷雨"};
    int weather;
    bool manualWeather;
    static readonly string[] weatherPresets={"地图默认","固定晚霞","固定暴雨","蓝夜"};
    int StudioWeather(StudioRules rules)=>arena==0?rules.wakeWeather:rules.stripWeather;
    float rain,seaMist,flash,thunderTime,weatherStep,wetness;
    float overcast=>Clamp01(.829f*rain+.58f*seaMist);
    float lightsOn=>Max(night,Clamp01(.094f+overcast*.87f));
    readonly Vector4[] pools=new Vector4[8];
    ParticleSystem drizzle;
    AudioSource rainSound;
    void WeatherSetup(){
        drizzle=Dust("海湾雨滴",false);drizzle.Stop();
        var m=drizzle.main;m.maxParticles=6800;m.startSize=new ParticleSystem.MinMaxCurve(.014f,.056f);
        m.startSpeed=0;m.gravityModifier=.077f;m.startRotation3D=false;m.startLifetime=1.293f;
        m.startColor=C(0xBCEBFF,.437f);
        var spin=drizzle.rotationOverLifetime;spin.enabled=false;
        var shrink=drizzle.sizeOverLifetime;shrink.enabled=false;
        var shape=drizzle.shape;shape.enabled=true;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=V(34,.1f,34);
        var move=drizzle.velocityOverLifetime;move.enabled=true;move.space=ParticleSystemSimulationSpace.World;
        move.x=new ParticleSystem.MinMaxCurve(-1.9f,-1.7f);move.y=new ParticleSystem.MinMaxCurve(-26,-22);move.z=new ParticleSystem.MinMaxCurve(.8f,1.4f);
        var contact=drizzle.collision;contact.type=ParticleSystemCollisionType.World;contact.mode=ParticleSystemCollisionMode.Collision3D;
        contact.quality=ParticleSystemCollisionQuality.Medium;contact.bounce=.196f;contact.dampen=.65f;contact.lifetimeLoss=.916f;
        contact.radiusScale=.76f;contact.collidesWith=Terrain|Walls;contact.maxCollisionShapes=48;contact.enableDynamicColliders=false;contact.enabled=true;
        var rainMesh=new Batch();rainMesh.B(0,0,0,.7f,3.55f,.793f,0xCEEEFF);
        var r=drizzle.GetComponent<ParticleSystemRenderer>();r.mesh=rainMesh.Bake();r.sharedMaterial=Mat("Rain");
        // Particle collisions use a small shape cache, which the many
        // separate fittings can saturate. Test rain against the actual three
        // permanent roofs as well. Keep rain visible through the openings.
        if(wakeCamp67.Count!=0){
            var rooms=new Vector4[6];
            for(int i=0;i<wakeCamp67.Count;i++){
                var b=wakeCamp67[i];
                float angle=b.yaw*Deg2Rad;
                rooms[2*i]=new Vector4(b.x,b.z,Cos(angle),Sin(angle));
                rooms[2*i+1]=new Vector4(b.hx+.34f,b.hz+.34f,b.Deck-.18f,b.Deck+2*WakeCampBlock67.Storey);
            }
            var bounds=new MaterialPropertyBlock();
            bounds.SetVectorArray("_CampRoof67",rooms);bounds.SetFloat("_CampRain67",1);
            r.SetPropertyBlock(bounds);
        }
        var em=drizzle.emission;em.enabled=true;em.rateOverTime=0;drizzle.Play();
        var sound=fx["rain"];
        rainSound=gameObject.AddComponent<AudioSource>();rainSound.clip=sound;rainSound.loop=true;rainSound.volume=0;rainSound.Play();
        ApplyClimate();
    }
    void WeatherChange(int id,bool instant=false){
        manualWeather=true;weather=id;thunderTime=Time.time+4.758f;
        WeatherFrame(instant);
    }
    void ApplyClimate(){
        manualWeather=false;
        thunderTime=Time.time+4.758f;
        WeatherFrame(true);SetTime();
    }
    WeatherCycle67.State WeatherTarget(){
        if(manualWeather)return new WeatherCycle67.State(clockHour,weather==1?.69f:weather==3?1:0,
            weather==2?1:weather==3?.62f:0,weather==3);
        int preset=exam&&climate!=0?climate:page==Page.Studio&&working!=null?StudioWeather(working):
            Applied?StudioWeather(profile.rules):0;
        return WeatherCycle67.Sample(arena,preset,playing&&!walking?elapsed:0);
    }
    void WeatherFrame(bool instant=false){
        float dt=Time.deltaTime;
        var target=WeatherTarget();
        float rate=instant?1:dt*(manualWeather?.49f:.25f);
        if(!manualWeather)weather=target.rain>.80f?3:target.rain>.07f?1:0;
        clockHour=instant?target.hour:MoveTowards(clockHour,target.hour,dt*.38f);
        rain=MoveTowards(rain,target.rain,rate);
        seaMist=MoveTowards(seaMist,target.fog,rate);
        wetness=MoveTowards(wetness,Clamp01(rain*1.62f),instant?1:dt*(rain>0?.36f:.117f));
        flash=MoveTowards(flash,0,dt*2.65f);
        if(target.thunder&&rain>.81f&&Time.time>=thunderTime){
            flash=.796f;thunderTime=Time.time+Random.Range(6.7f,14.5f);Sound("storm",.537f*PresentationTuning67.WeatherAccent(arena==0,page,playing));
        }
        Shader.SetGlobalFloat("AM_Rain",rain);
        Shader.SetGlobalFloat("AM_Mist",seaMist);
        lens.surfaceWater=wetness;
        Shader.SetGlobalFloat("AM_Wet",wetness);
        Shader.SetGlobalFloat("AM_Flash",flash);
        Shader.SetGlobalFloat("AM_Local",detail==0?0:lightsOn);
        var e=cam.transform.position;
        var dir=cam.transform.forward;
        if(rain>0)drizzle.transform.position=e+Flat(dir)*7.06f+Up(14.773f)+(Seat==null?default:Vector3.ClampMagnitude(Seat.v*.46f,11.38f));
        var emission=drizzle.emission;
        emission.rateOverTime=rain*(detail==0?1680:4870);
        rainSound.volume=PresentationTuning67.RainVolume(rain,inside,arena==0,page,playing);
        if(Time.time>=weatherStep||instant){
            weatherStep=Time.time+.087f;
            LightPools(e,dir);
            if(rain>.2f&&!Land(Focus)&&Focus.y<7){
                var p=Flat(Focus)+Up(WaterY)+XZ(Random.Range(-3.7f,3.7f),Random.Range(-3.7f,3.7f));
                if(Wet(p))Ripple(p,1.034f);
            }
        }
        if(Seat!=null&&Seat.Land){
            var q=Y(Seat.yaw)*Vector3.forward;var p=Seat.pos+q*(Seat.length*.5f)+Up(.783f);
            Shader.SetGlobalVector("AM_Head",new Vector4(p.x,p.y,p.z,1));
            Shader.SetGlobalVector("AM_Forward",q);
        }else Shader.SetGlobalVector("AM_Head",Vector4.zero);
    }
    void LightPools(Vector3 eye,Vector3 direction){
        for(int i=0;i<pools.Length;i++)pools[i]=new Vector4(0,0,0,1e7f);
        var look=eye+Flat(direction)*12;
        foreach(var p in lanterns){
            float d=(p-look).sqrMagnitude;
            if(d>56*56||d>=pools[pools.Length-1].w)continue;
            int k=pools.Length-1;
            while(k>0&&pools[k-1].w>d){pools[k]=pools[k-1];k--;}
            pools[k]=new Vector4(p.x,p.y,p.z,d);
        }
        Shader.SetGlobalVectorArray("AM_Pools",pools);
    }
}
