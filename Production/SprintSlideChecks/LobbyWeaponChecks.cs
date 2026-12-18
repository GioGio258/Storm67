using System.Numerics;
using System.Text.Json;

static partial class Program {
    static void WeaponPortraitChecks(){
        using var input=JsonDocument.Parse(File.ReadAllText("Assets/Resources/Tide/Storm.json"));
        var groups=input.RootElement.GetProperty("models").EnumerateArray()
            .ToDictionary(x=>x.GetProperty("name").GetString()!);
        static Vector3 V(JsonElement pos)=>new(pos[0].GetSingle(),pos[1].GetSingle(),pos[2].GetSingle());
        string[] names={"Drift","Pulse","Delta","Vista","Dash","Mist","Lynx","Brook","Kite","Reed","Flint","Cedar"};
        var neutral=Quaternion.CreateFromYawPitchRoll(-78*MathF.PI/180,7*MathF.PI/180,-5*MathF.PI/180);
        var frame=Quaternion.CreateFromYawPitchRoll(196.5f*MathF.PI/180,0,0)*neutral;
        float minimum=float.PositiveInfinity,biggest=0;
        var tests=0;
        foreach(string name in names){
            var bounds=groups[name].GetProperty("joints").EnumerateArray().Select(joint=>{
                var blocks=joint.GetProperty("blocks").EnumerateArray();
                Vector3 lo=new(float.PositiveInfinity),hi=new(float.NegativeInfinity);
                foreach(var block in blocks){
                    var p=V(block.GetProperty("p"));var s=V(block.GetProperty("s"))*.5f;
                    lo=Vector3.Min(lo,p-s);hi=Vector3.Max(hi,p+s);
                }
                return (lo,hi);
            }).ToArray();
            static IEnumerable<Vector3> Corners(IEnumerable<(Vector3 lo,Vector3 hi)> bounds){
                foreach(var b in bounds)for(int n=0;n<8;n++)
                    yield return new Vector3((n&1)!=0?b.hi.X:b.lo.X,(n&2)!=0?b.hi.Y:b.lo.Y,(n&4)!=0?b.hi.Z:b.lo.Z);
            }
            static float Span(IEnumerable<(Vector3 lo,Vector3 hi)> bounds,Quaternion frame,int dimension){
                var axis=Corners(bounds).Select(v=>Vector3.Transform(v,frame)).Select(v=>dimension==0?v.X:v.Y).ToArray();
                return axis.Max()-axis.Min();
            }
            foreach(float aspect in new[]{4f/3,16f/9,21f/9}){
                float baseWidth=Span(bounds,frame,0);
                foreach(float scope in new[]{0,.095f,.18f}){
                    float top=bounds.Max(x=>x.hi.Y);
                    IEnumerable<(Vector3 lo,Vector3 hi)> complete=bounds.Concat(scope>0?new[]{(new Vector3(-.04f,top,0),new Vector3(.04f,top+scope,.16f))}:Array.Empty<(Vector3,Vector3)>());
                    float width=Span(complete,frame,0),height=Span(complete,frame,1);
                    bool compact=name=="Dash";
                    float scale=WeaponPortrait67.Scale(baseWidth,width,height,aspect,compact);
                    Require(width*scale<=.76f*aspect+.001f&&height*scale<=.541f,
                        "including attachments fits portrait at aspect "+aspect);
                    Require(width*scale>(compact?.425f:scope>.17f?.535f:.61f),"not lost between shoulders: "+name+" width "+(width*scale)+" h="+height+" side="+width+" scope="+scope);
                    var offset=new Vector3(5,-3,3);
                    var moved=complete.Select(b=>(b.lo+offset,b.hi+offset));
                    Require(Math.Abs(width-Span(moved,frame,0))<.00002f,"wrong origin cannot affect fit");
                    float cot=1f/MathF.Tan(47*MathF.PI/360);
                    const float portraitDepth=2.069f;
                    var avatarSpace=new Vector3((WeaponPortrait67.AnchorX(aspect)-.5f)*2*portraitDepth*aspect/cot,
                        (-.169f-.5f)*2*portraitDepth/cot,portraitDepth);
                    var avatarYaw=Quaternion.CreateFromAxisAngle(Vector3.UnitY,196.5f*MathF.PI/180);
                    var anchor=avatarSpace+Vector3.Transform(new Vector3(.091f,1.345f,compact?.492f:.454f),avatarYaw);
                    var modelCenter=(bounds.Select(x=>x.lo).Aggregate(Vector3.Min)+bounds.Select(x=>x.hi).Aggregate(Vector3.Max))*.5f;
                    var everything=Corners(complete).ToArray();
                    var overall=(lo:everything.Aggregate(Vector3.Min),hi:everything.Aggregate(Vector3.Max));
                    foreach(var v in Corners(new[]{overall})){
                        var step=Vector3.Transform(v-modelCenter,frame);
                        scale=WeaponPortrait67.LimitProjection(scale,anchor.X,anchor.Z,step.X,step.Z,-.25f*aspect/cot,.934f*aspect/cot);
                        scale=WeaponPortrait67.LimitProjection(scale,anchor.Y,anchor.Z,step.Y,step.Z,-.45f/cot,.620f/cot);
                    }
                    var screens=Corners(complete).Select(v=>{
                        var p=anchor+Vector3.Transform((v-modelCenter)*scale,frame);
                        return new Vector2(.5f+cot*p.X/(2*p.Z*aspect),.5f+cot*p.Y/(2*p.Z));
                    }).ToArray();
                    Require(screens.All(q=>q.X>.32f&&q.X<.99f&&q.Y>.25f&&q.Y<.83f),
                        "projected model fits inside menu safe area "+name+" "+aspect+" "+screens.Min(v=>v.X)+" "+screens.Max(v=>v.X)+" "+screens.Min(v=>v.Y)+" "+screens.Max(v=>v.Y));
                    if(name=="Lynx"&&aspect>1.77f&&aspect<1.79f&&scope==.095f)
                        Console.WriteLine($"185KSK fitted width {width*scale:F2} vs {width:F2} original, menu-only scale {scale:F2}");
                    minimum=Math.Min(minimum,scale*width);biggest=Math.Max(biggest,scale*width);
                    tests++;
                }
            }
        }
        Require(WeaponPortrait67.GripFraction(true,false)>WeaponPortrait67.GripFraction(false,false),
            "separate support and primary grip positions");
        Console.WriteLine($"PASS lobby weapon composition: {names.Length} real stock models, {tests} angle/optic cases, framed widths {minimum:F2}–{biggest:F2}");
    }
}
