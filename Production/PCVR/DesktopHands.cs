#if STORM_PCVR
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline {
    // Keyboard and mouse drive two virtual poses. All interaction after this
    // conversion (ray tests, triggers, sights and vehicle controls) is shared.
    struct PcHands {
        public Vector2 move,turn,mouse,screen;
        public int keys;
        public float scroll;
        public bool independent,dual,home,hints;
    }
    PcHands rehearsal;
    bool pcDual,pcHints=true,pcWasMenu=true;
    float pcYaw,pcPitch,pcFreeYaw,pcFreePitch,pcCancelMotion;
    Camera otherEye;
    void StartDesktopControls(){
        tracking.gaze=tracking.point=Quaternion.identity;
        tracking.eyes=default;tracking.hand=V(.20f,-.23f,.52f);
        tracking.head=tracking.left=tracking.right=true;
        otherEye=Node("右眼   /   电脑模拟").AddComponent<Camera>();
        otherEye.enabled=false;otherEye.stereoTargetEye=StereoTargetEyeMask.None;
        visorCam.stereoTargetEye=StereoTargetEyeMask.None;
        visorCam.fieldOfView=57;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    PcHands ReadKeyboard(){
        bool Press(KeyCode key)=>Input.GetKey(key);
        float Axis(KeyCode hi,KeyCode lo)=>(Press(hi)?1:0)-(Press(lo)?1:0);
        int bits=0;
        if(Input.GetMouseButton(0))bits|=FireKey;
        if(Input.GetMouseButton(1))bits|=SightKey;
        if(Press(KeyCode.Return)||Press(KeyCode.KeypadEnter)||Press(KeyCode.Space))bits|=AKey;
        if(Press(KeyCode.E)||Press(KeyCode.Backspace))bits|=BKey;
        if(Press(KeyCode.R))bits|=XKey;
        if(Press(KeyCode.G)||Press(KeyCode.Y))bits|=YKey;
        if(Press(KeyCode.F))bits|=GripKey;
        if(Press(KeyCode.LeftControl))bits|=ShiftKey;
        if(Press(KeyCode.C))bits|=DuckKey;
        if(Press(KeyCode.LeftShift))bits|=RunKey;
        if(Press(KeyCode.Escape))bits|=MenuKey;
        if(VrMenu){
            if(page==Page.Lobby&&Press(KeyCode.Tab))bits|=GripKey;
            if(page==Page.Deploy&&Press(KeyCode.Space))bits=(bits&~AKey)|XKey;
            if(Press(KeyCode.L))bits|=XKey;
        }else if(page==Page.Play){
            if(Press(KeyCode.Alpha1))bits|=ShiftKey|AKey;
            if(Press(KeyCode.Alpha2))bits|=ShiftKey|BKey;
            if(Press(KeyCode.Alpha3))bits|=ShiftKey|XKey;
            if(Press(KeyCode.Alpha4))bits|=ShiftKey|YKey;
            if(Press(KeyCode.V))bits|=ShiftKey|GripKey;
            if(Press(KeyCode.Q))bits|=ShiftKey|FireKey;
            if(Press(KeyCode.I))bits|=ShiftKey|DuckKey;
            if(Press(KeyCode.M))bits|=ShiftKey|SightKey;
            if(Press(KeyCode.Tab))bits|=ShiftKey|RunKey;
            if(Press(KeyCode.X))bits|=ShiftKey|TurnUp;
            if(Press(KeyCode.Z))bits|=ShiftKey|TurnDown;
        }
        return new PcHands{
            keys=bits,screen=Input.mousePosition,scroll=Input.mouseScrollDelta.y,
            mouse=new Vector2(Input.GetAxisRaw("Mouse X"),Input.GetAxisRaw("Mouse Y")),
            move=Vector2.ClampMagnitude(new Vector2(Axis(KeyCode.D,KeyCode.A),Axis(KeyCode.W,KeyCode.S)),1),
            turn=new Vector2(Axis(KeyCode.RightArrow,KeyCode.LeftArrow),Axis(KeyCode.UpArrow,KeyCode.DownArrow)),
            independent=Press(KeyCode.LeftAlt),dual=Input.GetKeyDown(KeyCode.F8),
            home=Input.GetKeyDown(KeyCode.Home),hints=Input.GetKeyDown(KeyCode.H)
        };
    }
    float DesktopScroll;
    void ReadDesktopPose(){
        var input=exam?rehearsal:ReadKeyboard();
        if(!picoFocus)input=default;
        if(input.dual)pcDual=!pcDual;
        if(input.hints)pcHints=!pcHints;
        if(input.home){
            vrRecenter=true;pcFreePitch=pcFreeYaw=pcPitch=pcYaw=0;
            tracking.gaze=tracking.point=Quaternion.identity;
        }
        tracking.buttons=input.keys;
        tracking.turn=input.turn;tracking.walk=input.move;
        // X and Z emulate a vertical right-stick gesture while holding the left grip.
        if((input.keys&ShiftKey)!=0&&(input.keys&(TurnUp|TurnDown))!=0)
            tracking.turn=new Vector2(0,(input.keys&TurnUp)!=0?1:-1);
        tracking.head=tracking.left=tracking.right=true;
        DesktopScroll=input.scroll;
        if(VrMenu){
            tracking.gaze=vrPanel;
            tracking.eyes=vrHome;
            tracking.hand=vrHome+vrPanel*V(.2f,-.21f,.46f);
            Vector2 xy=input.screen;
            var ray=visorCam.ScreenPointToRay(new Vector3(xy.x,xy.y));
            Vector3 normal=vrPanel*Vector3.forward;
            var screen=new Plane(normal,normal*PanelDistance);
            if(screen.Raycast(ray,out float at))
                tracking.point=Quaternion.LookRotation(ray.GetPoint(at)+vrHome-tracking.hand);
            if((page==Page.Studio||page==Page.Survey)&&(input.keys&SightKey)!=0)
                tracking.turn=Vector2.ClampMagnitude(input.mouse/Max(.01f,StickSpeed),1);
            pcWasMenu=true;return;
        }
        if(pcWasMenu){
            pcWasMenu=false;pcYaw=LevelAngle(tracking.gaze);pcPitch=0;
            pcFreePitch=pcFreeYaw=0;pcCancelMotion=Time.unscaledTime+.09f;
        }
        if(page==Page.Down){tracking.gaze=vrPanel;return;}
        Vector2 mouse=Time.unscaledTime<pcCancelMotion?default:input.mouse;
        bool cabin=Seat!=null;
        if(input.independent){
            pcFreeYaw=Clamp(pcFreeYaw+mouse.x*1.85f,-84,84);
            pcFreePitch=Clamp(pcFreePitch-mouse.y*1.85f,-55,55);
        }else{
            pcFreeYaw=MoveTowards(pcFreeYaw,0,Time.unscaledDeltaTime*214);
            pcFreePitch=MoveTowards(pcFreePitch,0,Time.unscaledDeltaTime*214);
            if(cabin&&(input.keys&(TurnUp|TurnDown))==0){
                tracking.turn=Vector2.ClampMagnitude(input.turn+mouse/Max(.01f,StickSpeed),1);
            }else{
                float response=2.116f*sensitivity/(aiming?Pow(LensPower(player.Spell),.816f):1);
                pcYaw+=mouse.x*response;
                pcPitch=Clamp(pcPitch-mouse.y*response,-77,77);
            }
        }
        var point=Quaternion.Euler(pcPitch,pcYaw,0);
        if(VrNative){
            tracking.gaze=Quaternion.Euler(Clamp(pcPitch+pcFreePitch,-83,83),pcYaw+pcFreeYaw,0);
        }else tracking.gaze=vrPanel;
        tracking.point=point;
        tracking.hand=tracking.eyes+point*V(.182f,-.214f,.58f);
    }
    void DesktopEyes(){
        if(!otherEye)return;
        bool split=pcDual&&!vrPanelActive;
        otherEye.enabled=split;
        visorCam.rect=split?new Rect(0,0,.5f,1):new Rect(0,0,1,1);
        visorCam.ResetAspect();
        float aspect=Max(.25f,(float)Screen.width/Screen.height);
        visorCam.fieldOfView=split?87:vrPanelActive?Max(57,2*Rad2Deg*Atan(.936f/aspect)):66;
        if(!split)return;
        var mid=visorCam.transform.position;
        var offset=visorCam.transform.right*.032f;
        otherEye.CopyFrom(visorCam);
        otherEye.rect=new Rect(.5f,0,.5f,1);
        otherEye.ResetAspect();otherEye.depth=visorCam.depth+1;
        otherEye.transform.SetPositionAndRotation(mid+offset,visorCam.transform.rotation);
        visorCam.transform.position=mid-offset;
    }
    void DesktopHints(){
        if(!pcHints||hideHud||page==Page.Down||page==Page.Studio||page==Page.Survey||page==Page.Guide)return;
        if(page==Page.Play&&VrShift)return;
        string hint=page==Page.Lobby?"鼠标点选     Enter  参战     Y  指南     Tab  换图     F10  返回串流入口":
          page==Page.Play?"WASD 移动    左右键 射击 / 瞄准    Alt 转头    E 交互    F8 "+(pcDual?"单屏":"双眼"):
          page==Page.Deploy?"鼠标选择位置与装备     Enter  部署     空格  空降     Esc  暂停":
          page==Page.Pause?"Esc  继续     F10  退出本局并返回串流入口":"鼠标点选     Enter  确认     Esc  返回";
        float v=page==Page.Play?H-26:H-19;
        float half=page==Page.Play?334:394;
        Box(px-half,v-15,2*half,30,ink,.92f);
        Bold(hint+"       H  隐藏",px,v,15,teal,1);
    }
}
#endif
