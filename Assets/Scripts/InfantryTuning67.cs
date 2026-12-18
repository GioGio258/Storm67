using System;

// Gameplay-only adaptation for the matching eight existing Storm67 slots.
// No imported assets or third-party configuration records are used at runtime.
internal static class InfantryTuning67 {
    internal readonly struct Profile {
        internal readonly int clip;
        internal readonly float interval,tactical,empty,optic,hip,walk,sight,bloom,hipBloom,cap,decay,kick,hipKick,drift,head,near;
        internal readonly bool tap;
        internal Profile(int clip,float interval,float tactical,float empty,float optic,float hip,float walk,float sight,
            float bloom,float hipBloom,float cap,float decay,float kick,float hipKick,float drift,float head,float near,bool tap=false){
            this.clip=clip;this.interval=interval;this.tactical=tactical;this.empty=empty;this.optic=optic;
            this.hip=hip;this.walk=walk;this.sight=sight;this.bloom=bloom;this.hipBloom=hipBloom;this.cap=cap;this.decay=decay;
            this.kick=kick;this.hipKick=hipKick;this.drift=drift;this.head=head;this.near=near;this.tap=tap;
        }
    }
    internal const int ScattergunSlot=6,ScattergunPellets=16;
    internal const float ScattergunCone=.8f;
    static readonly Profile[] slots={
        new Profile(30,60f/720,2.38f,2.95f,2,2.432f,3.04f,.05f,.36f,.648f,7,7.2f,.702f,.702f,.188f,1.4f,26.1f),
        new Profile(50,60f/675,5.75f,6.13f,3.6f,4.848f,6.06f,.05f,.409f,.648f,11,7.2f,.705f,.705f,.176f,1.4f,26.1f),
        new Profile(30,60f/900,2.15f,2.63f,1.5f,1.804f,2.255f,.05f,.304f,.547f,6,7.2f,.807f,.807f,.262f,1.4f,26.1f),
        new Profile(10,1.5519f,3.35f,4.35f,10,4.848f,6.06f,.01f,0,.941f,11,6.6f,1.796f,4.988f,.126f,1.75f,80,true),
        new Profile(ReloadMotion67.RevolverCapacity,60f/164,3.4f,3.75f,1.5f,1.352f,1.69f,.05f,0,.648f,6,6.6f,5.942f,5.942f,.835f,1.5f,66.7f,true),
        new Profile(50,60f/900,2.87f,3.17f,1.5f,1.804f,2.255f,.05f,.239f,.43f,6,7.2f,.539f,.539f,-.095f,1.4f,20.7f),
        new Profile(9,.2f,2.75f,3.7f,1,2.432f,3.04f,.05f,.001f,.648f,5,6.6f,1.669f,1.669f,-.235f,1,80,true),
        new Profile(10,.4f,2.97f,4.22f,1.5f,4.848f,6.06f,.05f,0,.648f,9,6.6f,2.987f,2.987f,.367f,1.5f,66.7f,true)
    };
    internal static bool Get(int slot,out Profile p){
        p=(uint)slot<(uint)slots.Length?slots[slot]:default;
        return p.clip>0;
    }
    internal static float Damage(int slot,float distance){
        switch(slot){
            case 0:return distance<21?26.1f:distance<75?20.7f:17.1f;
            case 1:return 26.1f;
            case 2:return distance<9?26.1f:distance<21?21.6f:distance<36?17.7f:distance<75?17.1f:14.6f;
            case 3:
                if(distance<75)return 80;
                if(distance<90)return Mix(80,100,(distance-75)/15);
                if(distance<=120)return 100;
                if(distance<147)return Mix(100,74.8f,(distance-120)/27);
                if(distance<160)return Mix(74.3f,62,(distance-147)/13);
                return 62;
            case 4:return distance<9?66.7f:distance<21?59.9f:distance<75?33.4f:25;
            case 5:return distance<9?20.7f:distance<21?17.7f:distance<36?15.1f:distance<75?14.6f:12.8f;
            case 6:return distance<15.9f?80:distance<21.9f?44.8f:32;
            case 7:return distance<9?66.7f:distance<21?57.2f:52.4f;
            default:return 0;
        }
    }
    internal static float Mix(float a,float b,float t)=>a+(b-a)*t;
    // Convert game UI angles to this renderer's tangent-space cone.
    internal static float Cone(float degrees)=>(float)Math.Tan(degrees*Math.PI/180);
}
