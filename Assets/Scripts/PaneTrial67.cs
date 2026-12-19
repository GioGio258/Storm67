using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Clay;

public partial class Frontline
{
    // A real G input with both full fuse intervals. The short sweep tests
    // below can catch a wrong velocity; this also catches early arming,
    // bounce or disappearance later in the normal frame loop.
    IEnumerator ThrowTrial67(){
        float prior=Time.captureDeltaTime;Time.captureDeltaTime=1f/60;
        var b=wakeCamp67[0];
        int total=0;
        editTrack=new float[7*Rate*2];
        for(int role=0;role<2;role++){
            int kind=role==0?Frag:Smoke;
            float z=role==0?b.bays[0]+2.92f:b.bays[b.bays.Count-1]-2.92f;
            var target=b.World(5.25f,1.46f,z);
            yield return Dress(role,b.World(7.23f,.038f,z),target);
            third=autoView=false;
            SelectKit(player,0);SetGloves();equipTime=Time.time-2;Face(target);
            Physics.SyncTransforms();
            bool ready=Physics.Raycast(player.Eye,LookDirection,out var window,2.64f,Scenery,QueryTriggerInteraction.Ignore)&&
                scenery.TryGetValue(window.collider,out var prop)&&prop.id=="CampWindow";
            Check(ready,"aim at a fresh window "+kind);
            var pane=window.collider;
            float thrown=0,end=0,arrival=-1;
            int blasts=orbHits,openFrame=-1,after=0;
            for(int f=0;f<(role==0?226:194);f++,total++){
                filmCursor=total/2;
                if(f==25){
                    Check(ready&&pane&&pane.enabled,"intact at release "+kind);
                    Orb(player,LookDirection);
                    player.invulnerable=Time.time+5;
                    thrown=Time.time;
                    int ix=bolts.FindIndex(v=>v.kind==kind&&v.from==player);
                    Check(ix>=0,"live throw "+kind);
                    if(ix<0)yield break;
                    end=bolts[ix].end;
                    Check(Abs(end-thrown-(kind==Frag?2.36f:1.16f))<.001f,"default fuse "+kind);
                }
                yield return Snap("TossFilm"+total.ToString("0000"),false,1280,720);
                if(f<25)continue;
                if(f==31)Check(!hand.gameObject.activeSelf&&bladeArms67&&bladeArms67.gameObject.activeSelf,
                    "released grenade has no duplicate in hand "+kind);
                if(openFrame<0&&!pane){
                    openFrame=f;
                    Check(orbHits==blasts&&bolts.Exists(v=>v.from==player&&v.kind==kind&&v.bounces==0&&v.end==end),
                        "pane opened in flight "+kind);
                }
                bool live=kind==Frag?orbHits>blasts:devices.Exists(g=>g.kind==Smoke&&g.by==player);
                if(live&&arrival<0)arrival=Time.time;
                if(!live&&openFrame>=0&&bolts.Exists(v=>v.from==player&&v.kind==kind&&v.end==end))after++;
            }
            filmCursor=-1;
            Check(openFrame>25&&openFrame<39&&after>49,"thrown item flies on "+kind);
            Check(arrival>=end-.002f&&arrival<end+.034f,"fuse resolves on schedule "+kind);
            Check(orbHits==blasts+(role==0?1:0),"only the frag explodes "+kind);
            Debug.Log($"S67_THROW kind={kind} impact={openFrame-25} framesAfter={after} fuse={arrival-thrown:F3} expected={end-thrown:F2}");
        }
        SaveTakeAudio(System.IO.Path.Combine(CapturePath,"TossFilm.wav"),false);
        Time.captureDeltaTime=prior;
        Debug.Log($"S67_TOSS_FILM frames={total}");
    }

    // Check both faces before anything is broken. An older wall may have
    // survived in the same bay as a new pane. Check for imported facades,
    // not for furnishings or intentional cover on the far side.
    void WindowReveals67(List<Prop> panes){
        int rays=0,blocked=0;
        foreach(var pane in panes){
            var box=pane.box;
            bool along=box.size.x>box.size.z;
            var normal=box.transform.TransformDirection(along?Vector3.forward:Vector3.right);
            var u=box.transform.TransformDirection(along?Vector3.right:Vector3.forward);
            var p=box.transform.TransformPoint(box.center);
            for(int s=-1;s<=1;s+=2)for(int x=-2;x<=2;x++)for(int y=-2;y<=2;y++){
                var d=normal*s;
                var from=p+d*.038f+u*(x*Max(box.size.x,box.size.z)*.2f)+Up(y*box.size.y*.194f);
                rays++;
                foreach(var hit in Physics.RaycastAll(from,d,1.75f,Scenery,QueryTriggerInteraction.Ignore)){
                    if(!field.TryGetValue(PlanTile(hit.point-hit.normal*.009f),out var tile)||tile.collider!=hit.collider)continue;
                    if(++blocked<=5)Debug.Log($"S67_WINDOW_BLOCK old facade behind {p:F3} at {hit.point:F3}");
                    break;
                }
            }
        }
        Check(blocked==0,"clear imported cladding "+blocked+"/"+rays);
        Debug.Log($"S67_REVEALS {SectorKey} rays={rays} blocked={blocked}");
    }

    // Cover every fitted pane with one contact per run. Vary incidence,
    // side of approach, distance and simulation step. Select a reachable
    // line before issuing F or G so a desk is never mistaken for a miss.
    IEnumerator EveryWindow67(List<Prop> panes){
        bool melee=Command("-cut"),smoke=Command("-smoke");
        if(melee)WindowReveals67(panes);
        float[] angles={0,26,-29,42,-34},ranges={.409f,.59f,.89f,1.15f,1.33f,1.51f};
        int[] rates={21,32,60,120};
        int opened=0,slanted=0,near=0,front=0;
        player.low=0;third=autoView=false;
        yield return null;
        for(int i=0;i<panes.Count;i++){
            var col=panes[i].box;
            if(!col||!col.enabled){Check(false,"collateral damage to window "+i);continue;}
            var n=col.transform.TransformDirection(col.size.x<col.size.z?Vector3.right:Vector3.forward);
            var p=col.transform.TransformPoint(col.center);
            float r=melee?.323f:TouchRadius;
            bool found=false;
            for(int attempt=0;attempt<10;attempt++){
                int side=((i/2+attempt)&1)==1?-1:1;
                float angle=attempt<2?angles[i%angles.Length]:attempt<4?(i%2==0?15:-14):0;
                float range=attempt<4?ranges[i%ranges.Length]:attempt<6?.72f:attempt<8?.5f:.41f;
                var d=Y(angle)*n*side;
                var start=p-d*range;
                if(Physics.CheckSphere(start,r-.003f,Scenery,QueryTriggerInteraction.Ignore))continue;
                if(!Physics.SphereCast(start,r,d,out var got,range+.03f,Scenery,QueryTriggerInteraction.Ignore)||got.collider!=col)continue;
                Teleport(player,start-Up(1.653f));Face(p);Physics.SyncTransforms();
                if(angle!=0)slanted++;
                if(range<=.6f)near++;
                if(side>0)front++;
                found=true;break;
            }
            if(!found){Check(false,"no clear trajectory to "+p);continue;}
            swipeAt=throwEnd=knifeEnd=strikeAt67=examineEnd=0;
            player.orbAt=player.fireAt=0;
            quickSlot=-1;knifeSince=-1;
            int before=broken;
            if(melee){
                SelectKit(player,0);
                KnifeKey(player,true,true);KnifeKey(player,false,false);
                Check(strikeAt67>Time.time&&col.enabled,"delay quick strike "+i);
                // Advance only the strike clock so the probe stays at the same
                // point. The film and standard trial test full-speed timing.
                strikeAt67=Time.time;
                BladeContact67(player);
                Check(strikeAt67==0&&!col.enabled&&broken==before+1,"single quick cut "+p);
                BladeContact67(player);
                Check(broken==before+1,"no double trigger "+i);
            }else{
                int ix=bolts.Count,blasts=orbHits;
                player.role=smoke?1:0;player.tosses=1;
                Orb(player,LookDirection);
                Check(bolts.Count==ix+1,"G release "+i);
                if(bolts.Count<=ix)continue;
                float fuse=bolts[ix].end,dt=1f/rates[i%rates.Length];
                for(float t=0;t<.12f&&col.enabled;t+=dt)ProjectileFrame(dt);
                Check(!col.enabled&&broken==before+1,"one impact opens one pane "+p);
                Check(bolts.Count==ix+1&&bolts[ix].end==fuse&&orbHits==blasts,"still armed "+i);
                if(bolts.Count>ix){Destroy(bolts[ix].orb.gameObject);bolts.RemoveAt(ix);}
            }
            if(!col.enabled)opened++;
            if(i%10==9)yield return null;
        }
        Check(panes.Count>0&&opened==panes.Count&&front>0&&front<opened&&near>0&&slanted>0,"every panel individually");
        Debug.Log($"S67_MATRIX {SectorKey} cut={melee} smoke={smoke} total={panes.Count} opened={opened} slanted={slanted} close={near} front={front} back={panes.Count-front}");
    }

    // Exercise the normal controller, melee attack and live timed projectiles.
    // -s67-architecture -paneactions [-strip]
    IEnumerator PaneTrial67(){
        QuietTest();
        if(Command("-throwfilm")&&arena==0){yield return ThrowTrial67();yield break;}
        var panes=new List<Prop>();
        foreach(var prop in scenery.Values)if(prop.id=="CampWindow")panes.Add(prop);
        if(Command("-allpanes")){yield return EveryWindow67(panes);yield break;}
        int initial=panes.Count;
        int count=0;
        foreach(var prop in panes){
            var box=prop.box;
            bool x=box.size.x<box.size.z;
            Vector3 axis=x?Vector3.right:Vector3.forward;
            var origin=box.transform.TransformPoint(box.center);
            var dir=box.transform.TransformDirection(axis);
            if(origin.y-Soil(origin.x,origin.z)>3.3f)continue;
            if(!Physics.Raycast(origin-dir*1.17f,dir,out var check,1.47f,Scenery,QueryTriggerInteraction.Ignore)||check.collider!=box)continue;
            // Select a clear flight path for the timed tests. The next case
            // inserts a solid obstacle and requires contact with that obstacle.
            if(Physics.SphereCast(origin-dir*1.14f,.19f,(dir+Up(.16f)).normalized,out _,.88f,Scenery,QueryTriggerInteraction.Ignore))continue;
            if(Physics.SphereCast(origin+dir*.26f+Up(.21f),.195f,(dir+Up(.13f)).normalized,out _,1.68f,Scenery,QueryTriggerInteraction.Ignore))continue;
            var feet=origin-dir*(count==2?.31f:1.14f)-Up(1.63f);
            if(count==0||count==3){
                // Start from a real standing surface. Placing the controller
                // at pane-centre height can put it inside a shelf or a desk.
                if(!SafeSpot(feet,out var floor,.35f,false)||Abs(floor.y-feet.y)>1)continue;
                feet=floor;
                var aim=origin-(floor+Up(1.653f));
                if(!Physics.SphereCast(floor+Up(1.653f),.323f,aim.normalized,out var first,1.92f,Scenery,
                    QueryTriggerInteraction.Ignore)||first.collider!=box)continue;
            }
            Teleport(player,feet);Face(origin);Physics.SyncTransforms();
            if(count==3){
                var wall=Node("Solid cover",origin-dir*.48f,null,Detail);
                wall.transform.rotation=Quaternion.LookRotation(dir);
                var stop=wall.AddComponent<BoxCollider>();stop.size=V(1.46f,2.44f,.25f);
                Physics.SyncTransforms();
                SelectKit(player,0);swipeAt=throwEnd=0;
                KnifeKey(player,true,false);
                yield return new WaitForSeconds(.18f);
                Check(box&&box.enabled&&strikeAt67==0&&SweepToss67(origin-dir,dir*2.5f,player.team,out var near)&&
                      near.collider==stop&&box.enabled,"solid cover stops a quick cut and throw before the glass");
                // A close obstacle behind the opening must still stop the
                // projectile during that same simulation step.
                wall.transform.position=origin+dir*.83f;Physics.SyncTransforms();
                Check(SweepToss67(origin-dir,dir*2.5f,player.team,out var landed)&&landed.collider==stop&&
                      !box.enabled&&stop.enabled,"glass plus real backstop in a single step");
                stop.enabled=false;Destroy(wall);count++;break;
            }
            if(count==0){
                Debug.Log($"S67_SWING feet={feet:F2} target={origin:F2} eye={player.Eye:F2} dir={dir:F2}");
                SelectKit(player,4);swipeAt=0;
                Swipe(player);
                Check(box.enabled&&strikeAt67>Time.time,"swing starts with glass intact");
                yield return new WaitForSeconds(.167f);
                Check(!box&&!scenery.ContainsKey(box)&&strikeAt67==0,"swipe breaks one pane");
                Debug.Log($"S67_CUT_END feet={player.Pos:F2} eye={player.Eye:F2} target={origin:F2} spell={player.Spell} pending={strikeAt67}");
            }else{
                int kind=count==1?Frag:Smoke;
                player.role=count==1?0:1;player.orbAt=0;player.tosses=1;
                int index=bolts.Count;
                Orb(player,LookDirection);
                Check(bolts.Count==index+1&&bolts[index].kind==kind,"G action launches "+kind);
                if(bolts.Count<=index)yield break;
                float fuse=bolts[index].end;
                var launch=bolts[index];
                int blasts=orbHits;
                for(int n=0;n<3;n++)ProjectileFrame(.024f);
                bool flew=bolts.Count==index+1;
                if(flew){
                    var ball=bolts[index];
                    var expected=launch.pos+launch.v*.072f-Up(.5f*FreeFall*.072f*.072f);
                    flew=ball.bounces==0&&Vector3.Dot(ball.pos-origin,dir)>.38f&&ball.end==fuse&&!ball.rest&&
                         (ball.pos-expected).sqrMagnitude<.00001f&&(ball.v-launch.v+Up(FreeFall*.072f)).sqrMagnitude<.00001f;
                    Debug.Log($"S67_WINDOW kind={kind} pass={Vector3.Dot(ball.pos-origin,dir):F2} bounce={ball.bounces} fuse={fuse-Time.time:F2}");
                    Destroy(ball.orb.gameObject);bolts.RemoveAt(index);
                }
                Check(!box.enabled&&flew&&blasts==orbHits,"timed throw through pane preserves fuse and velocity "+kind);
            }
            Check(!Physics.Raycast(origin-dir*.31f,dir,.65f,Scenery,QueryTriggerInteraction.Ignore),"open collision "+count);
            count++;
        }
        if(arena==0||initial>0)Check(count==4,"four free glazed openings");
        int shells=0;
        foreach(var h in blocks){
            if(!h.gameFrame||h.permanent)continue;
            var b=h.pieces.Find(q=>q.matter==Matter.Glass&&q.solid&&q.role==BuildingGeometry67.Role.Fixture);
            if(b==null)continue;
            Vector3 d=b.s.x<b.s.z?Vector3.right:Vector3.forward;
            var p=h.origin+b.p;
            if(!Physics.Raycast(p-d*.31f,d,out var hit,.44f,Scenery,QueryTriggerInteraction.Ignore)||hit.collider.gameObject!=h.go)continue;
            int before=h.pieces.Count;
            Check(SweepToss67(p-d*.31f,d*.67f,player.team,out _)==false&&!h.pieces.Contains(b)&&
                  h.pieces.Count==before-1,"modular glass opens without structural damage "+h.label);
            if(++shells==3)break;
        }
        int native=0;
        foreach(var t in field.Values){
            if(!t.collider||t.hardnessScale==0||t.runs==null)continue;
            var raw=t.runs;
            for(int i=0;i<raw.Length;i+=6){
                if((raw[i+5]>>4)!=2)continue;
                int id=VoxelSupport67.Index(raw[i],raw[i+1],raw[i+2]);
                var p=t.origin+CubeCenter(id);
                if(!CanCutCell(2,p)||p.y<Soil(p.x,p.z)+.72f)continue;
                foreach(var d in new[]{Vector3.forward,Vector3.left,Vector3.back,Vector3.right}){
                    if(!Physics.Raycast(p-d*.67f,d,out var hit,.63f,Scenery,QueryTriggerInteraction.Ignore)||
                       hit.collider!=t.collider||Distance(p,hit.point)>.14f)continue;
                    bool opened=ShatterPane67(hit);
                    if(!opened)continue;
                    Check(t.removed[id]&&!Physics.Raycast(p-d*.67f,d,.65f,Scenery,QueryTriggerInteraction.Ignore),
                        "voxel window opens at point of impact "+p);
                    native++;break;
                }
                if(native>0)break;
            }
            if(native>0)break;
        }
        Check(native>0||shells>0,"live facade glazing exercised");
        Debug.Log($"S67_GLASS {SectorKey} installed={initial} impacts={count} modular={shells} imported={native}");
        yield return null;
    }
}
