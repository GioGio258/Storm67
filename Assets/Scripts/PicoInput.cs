#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.InputSystem.XR;
#endif
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{

    // Pose data stays in the OpenXR tracking space. Only PicoView maps it to the battlefield.
    struct TrackingFrame {
        public bool head,right,left;
        public Vector3 eyes,hand;
        public Quaternion gaze,point;
        public Vector2 walk,turn;
        public int buttons;
    }
    const int AKey=1,BKey=2,XKey=4,YKey=8,FireKey=16,SightKey=32,GripKey=64,
              ShiftKey=128,RunKey=256,DuckKey=512,MenuKey=1024,TurnLeft=2048,
              TurnRight=4096,TurnUp=8192,TurnDown=16384;
    bool vr,picoWindow=true,picoPaused;
    bool picoFocus=>picoWindow&&!picoPaused;
    const int LeftControls=XKey|YKey|SightKey|ShiftKey|RunKey|MenuKey;
    const int RightControls=AKey|BKey|FireKey|GripKey|DuckKey;
    int vrAvailable,vrBlocked;
    bool vrNeutralWalk,vrNeutralTurn;
    TrackingFrame tracking;
    int vrButtons,vrEdges,vrConsumed;
    float vrHomeHold,vrNextPulse;
    bool VrHeld(int bit)=> (vrButtons&bit)!=0;
    bool VrDown(int bit)=> (vrEdges&bit)!=0;
    bool VrShift=>VrHeld(ShiftKey);
    bool VrMenu=>page!=Page.Play&&page!=Page.Down;
    float PointerScroll=>
#if STORM_PCVR
        pcSim?DesktopScroll:
#endif
        vr?(VrMenu&&!VrHeld(SightKey)?tracking.turn.y*Time.unscaledDeltaTime*7:0):Input.mouseScrollDelta.y;
    float StickSpeed=>Min(.065f,VrMenu?Time.unscaledDeltaTime:Time.deltaTime)*(page==Page.Studio||page==Page.Survey?48:77);
    float PointerDX=>vr?tracking.turn.x*StickSpeed:Input.GetAxisRaw("Mouse X");
    float PointerDY=>vr?tracking.turn.y*StickSpeed:Input.GetAxisRaw("Mouse Y");
    static Vector2 Radial(Vector2 value){
        float m=value.magnitude;
        return m<.12f?Vector2.zero:value*(Clamp01((m-.12f)/.88f)/m);
    }
#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
    // The Ultra and standard PICO 4 interaction profiles use the same logical paths.
    // Cache the controls, including their /aim/pose rather than the angled grip pose.
    sealed class PicoPad {
        public XRController device;
        AxisControl trigger,grip,menu,primary,secondary,stickClick,tracked;
        Vector2Control stick;
        Vector3Control pointer;
        QuaternionControl orientation;
        void Bind(XRController d){
            device=d;
            if(d==null)return;
            trigger=d.TryGetChildControl<AxisControl>("trigger");
            grip=d.TryGetChildControl<AxisControl>("grip");
            primary=d.TryGetChildControl<AxisControl>("primaryButton");
            secondary=d.TryGetChildControl<AxisControl>("secondaryButton");
            menu=d.TryGetChildControl<AxisControl>("menu");
            stickClick=d.TryGetChildControl<AxisControl>("thumbstickClicked");
            stick=d.TryGetChildControl<Vector2Control>("thumbstick");
            tracked=d.TryGetChildControl<AxisControl>("isTracked");
            pointer=d.TryGetChildControl<Vector3Control>("pointerPosition");
            orientation=d.TryGetChildControl<QuaternionControl>("pointerRotation");
            Debug.Log($"S67_PAD {d.layout} stick={stick!=null} aim={orientation!=null} keys={primary!=null&&secondary!=null}");
        }
        static bool On(AxisControl a,float threshold=.53f)=>a!=null&&a.ReadValue()>=threshold;
        public void Read(bool right,ref TrackingFrame state,int previous){
            var d=right?XRController.rightHand:XRController.leftHand;
            if(d!=device)Bind(d);
            if(d==null||!d.added)return;
            if(!On(tracked))return;
            Vector2 value=stick==null?default:Radial(stick.ReadValue());
            if(right){
                state.turn=value;
                state.hand=pointer!=null?pointer.ReadValue():d.devicePosition.ReadValue();
                state.point=orientation!=null?orientation.ReadValue():d.deviceRotation.ReadValue();
                if(Quaternion.Dot(state.point,state.point)<.5f){
                    state.point=d.deviceRotation.ReadValue();
                    state.hand=d.devicePosition.ReadValue();
                }
                state.right=Quaternion.Dot(state.point,state.point)>.5f;
                if(!state.right)return;
            }else{state.walk=value;state.left=true;}
            int t=right?FireKey:SightKey,g=right?GripKey:ShiftKey;
            if(On(primary))state.buttons|=right?AKey:XKey;
            if(On(secondary))state.buttons|=right?BKey:YKey;
            if(On(stickClick))state.buttons|=right?DuckKey:RunKey;
            if(On(menu))state.buttons|=MenuKey;
            if(On(trigger,(previous&t)!=0?.29f:.61f))state.buttons|=t;
            if(On(grip,(previous&g)!=0?.28f:.56f))state.buttons|=g;
        }
    }
    readonly PicoPad leftPad=new PicoPad(),rightPad=new PicoPad();
    XRHMD visor;
    bool ReadHead(ref TrackingFrame f){
        if(visor==null||!visor.added)visor=InputSystem.GetDevice<XRHMD>();
        if(visor==null||visor.isTracked==null||!visor.isTracked.isPressed)return false;
        var q=visor.centerEyeRotation!=null?visor.centerEyeRotation.ReadValue():default;
        var p=visor.centerEyePosition!=null?visor.centerEyePosition.ReadValue():default;
        if(Quaternion.Dot(q,q)<.5f){q=visor.deviceRotation.ReadValue();p=visor.devicePosition.ReadValue();}
        if(Quaternion.Dot(q,q)<.5f)return false;
        f.gaze=q;f.eyes=p;return true;
    }
    void OnApplicationPause(bool pause){
        if(!vr)return;
#if STORM_PCVR
        if(pcLinked)return;
#endif
        picoPaused=pause;
        PicoFocusChange();
    }
#endif
    void Haptic(float power=.22f,float seconds=.034f){
#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
        if(!vr||!picoFocus||Time.unscaledTime<vrNextPulse||rightPad.device==null)return;
        vrNextPulse=Time.unscaledTime+.048f;
        if(rightPad.device is XRControllerWithRumble pad)pad.SendImpulse(power,seconds);
#endif
    }
    void PicoFocusChange(){
        if(picoFocus){vrRecenter=true;return;}
        vrButtons=vrEdges=vrConsumed=vrAvailable=vrBlocked=0;
        vrInside=false;vrHomeHold=0;tracking.walk=tracking.turn=default;
        if(ready&&!transition&&(page==Page.Play||page==Page.Down||page==Page.Deploy))Pause();
    }
    // Controls pressed to wake a sleeping pad or to dismiss the system menu
    // remain neutral until released. The other controller remains usable.
    void ReadConnectedPads(){
        int connected=!picoFocus||!tracking.head?0:
            (tracking.left?LeftControls:0)|(tracking.right?RightControls:0);
        int arriving=connected&~vrAvailable;
        vrAvailable=connected;
        int raw=tracking.buttons&connected;
        vrBlocked=(vrBlocked|arriving)&raw;
        if((arriving&LeftControls)!=0)vrNeutralWalk=true;
        if((arriving&RightControls)!=0)vrNeutralTurn=true;
        if(tracking.walk.sqrMagnitude<.01f)vrNeutralWalk=false;
        if(tracking.turn.sqrMagnitude<.01f)vrNeutralTurn=false;
        if(vrNeutralWalk||(connected&LeftControls)==0)tracking.walk=default;
        if(vrNeutralTurn||(connected&RightControls)==0)tracking.turn=default;
        PicoButtons(raw&~vrBlocked,tracking.turn,Time.unscaledDeltaTime);
    }
    void ReadPico(){
#if STORM_PCVR
        if(pcSim)ReadDesktopPose();
        if(pcLinked)ReadPhysicalPads();
#elif UNITY_ANDROID && !UNITY_EDITOR
        ReadPhysicalPads();
#endif
        ReadConnectedPads();
        UpdateTracking();
    }
#if (UNITY_ANDROID && !UNITY_EDITOR) || STORM_PCVR
    void ReadPhysicalPads(){
        tracking.buttons=0;tracking.walk=tracking.turn=default;tracking.left=tracking.right=false;
        tracking.head=picoFocus&&ReadHead(ref tracking);
        if(tracking.head){
            leftPad.Read(false,ref tracking,vrButtons);
            rightPad.Read(true,ref tracking,vrButtons);
        }
    }
#endif
    void PicoButtons(int raw,Vector2 stick,float dt){
        float tx=(vrButtons&(TurnLeft|TurnRight))!=0?.36f:.71f;
        float ty=(vrButtons&(TurnUp|TurnDown))!=0?.36f:.71f;
        if(stick.x>tx)raw|=TurnRight;else if(stick.x< -tx)raw|=TurnLeft;
        if(stick.y>ty)raw|=TurnUp;else if(stick.y< -ty)raw|=TurnDown;
        vrEdges=raw&~vrButtons;vrButtons=raw;
        // Releasing the modifier before the trigger must never fire a live shot.
        vrConsumed&=raw;
        if(VrShift)vrConsumed|=raw&(FireKey|SightKey|GripKey|RunKey|DuckKey|AKey|BKey|XKey|YKey);
        if((raw&(RunKey|DuckKey))==(RunKey|DuckKey)){
            vrHomeHold+=dt;vrConsumed|=RunKey|DuckKey;
            if(vrHomeHold>.62f){vrRecenter=true;vrHomeHold=-100;Haptic(.35f,.07f);}
        }else vrHomeHold=0;
    }
    bool VrClick(int button,bool down){
        int bit=button==0?FireKey:button==1?SightKey:0;
        if((vrConsumed&bit)!=0||!tracking.head||!picoFocus)return false;
        if(button==0&&(!tracking.right||VrMenu&&!vrInside))return false;
        return down?VrDown(bit):VrHeld(bit);
    }

    bool VrKey(KeyCode key,bool down){
        if(!picoFocus||!tracking.head)return false;
        int mask=down?vrEdges:vrButtons;
        bool Hit(int bit)=>(mask&bit)!=0;
        if(key==KeyCode.Escape)return page!=Page.Lobby&&
            (Hit(MenuKey)||VrMenu&&Hit(BKey)||VrShift&&!walking&&Hit(TurnLeft));
        if(VrMenu){
            switch(key){
                case KeyCode.Return:return page!=Page.Survey&&page!=Page.Studio&&Hit(AKey);
                case KeyCode.H:return Hit(YKey);
                case KeyCode.L:return Hit(XKey);
                case KeyCode.Tab:return Hit(GripKey);
                case KeyCode.F:return page==Page.Studio&&Hit(AKey);
                case KeyCode.Space:return page==Page.Deploy?Hit(XKey):Hit(AKey);
                case KeyCode.R:return Hit(XKey);
                case KeyCode.D:return tracking.walk.x>.21f;
                case KeyCode.A:return tracking.walk.x<-.21f;
                case KeyCode.W:return tracking.walk.y>.21f;
                case KeyCode.S:return tracking.walk.y<-.21f;
                case KeyCode.E:return Hit(GripKey);
                case KeyCode.Q:return Hit(ShiftKey);
                case KeyCode.LeftShift:return Hit(RunKey);
                case KeyCode.LeftArrow:return page!=Page.Studio&&Hit(TurnLeft);
                case KeyCode.RightArrow:return page!=Page.Studio&&Hit(TurnRight);
            }
            return false;
        }
        if(page==Page.Down)return key==KeyCode.Space&&Hit(AKey);
        if(VrShift){
            if(walking){
                if(key==KeyCode.RightArrow)return Hit(TurnRight);
                if(key==KeyCode.LeftArrow)return Hit(TurnLeft);
                if(key==KeyCode.UpArrow)return Hit(TurnUp);
                if(key==KeyCode.DownArrow)return Hit(TurnDown);
                if(key==KeyCode.Z||key==KeyCode.X)return false;
            }
            switch(key){
                case KeyCode.Alpha1:return Hit(AKey);
                case KeyCode.Alpha2:return Hit(BKey);
                case KeyCode.Alpha3:return Hit(XKey);
                case KeyCode.Alpha4:return Hit(YKey);
                case KeyCode.Q:return Hit(FireKey);
                case KeyCode.M:return Hit(SightKey);
                case KeyCode.V:return Hit(GripKey);
                case KeyCode.I:return Hit(DuckKey);
                case KeyCode.Tab:return Hit(RunKey);
                case KeyCode.Z:return Hit(TurnDown);
                case KeyCode.X:return Hit(TurnUp);
            }
            return false;
        }
        mask&=~vrConsumed;
        switch(key){
            case KeyCode.Space:return Hit(AKey);
            case KeyCode.E:return Hit(BKey);
            case KeyCode.R:return Hit(XKey);
            case KeyCode.G:return Hit(YKey);
            case KeyCode.F:return Hit(GripKey);
            case KeyCode.C:return Hit(DuckKey);
            case KeyCode.LeftShift:return Hit(RunKey);
        }
        return false;
    }
}
