using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace WhiteTiger
{
    [InitializeOnLoad]
    public static class MountainBasketCheck
    {
        const string Pending="L02-20.MountainBasket.replay";
        const string Export=Pending+".frames";
        static string PathTo(string file)=>Path.Combine(MountainBasketBuilder.Output,file);
        static MountainBasketCheck()
        {
            EditorApplication.playModeStateChanged += state=>{
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                    EditorApplication.update+=WhenReady;
            };
        }
        public static void Queue()
        {
            SessionState.SetBool(Pending,true);
            EditorApplication.isPlaying=true;
        }
        [MenuItem("Tools/L02/Check and export mountain passage frames %#&F9")]
        static void RunWithFrames()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            MountainBasketBuilder.Run();
            SessionState.SetBool(Export,true);
        }
        static void WhenReady()
        {
            var r=UnityEngine.Object.FindObjectOfType<MountainBasket>();
            if(Application.isPlaying && r && r.Parts==null && Time.frameCount<10) return;
            EditorApplication.update-=WhenReady;
            SessionState.EraseBool(Pending);
            bool export=SessionState.GetBool(Export,false);
            SessionState.EraseBool(Export);
            if(!Application.isPlaying || !r) return;
            try
            {
                MountainBasketBuilder.Validate();
                Test(r);
                if(export) CaptureWalks(r);
                if(export) MountainCameraReplay.Capture(r);
                File.AppendAllText(PathTo("status.txt"),"\nPASS. Both gates, room tutorial, basket entry, both routes, reveal, seam.");
                Debug.Log("L02-20 Play Mode checks passed.");
            }
            catch(Exception e)
            {
                File.AppendAllText(PathTo("status.txt"),"\nFAIL "+e);
                Debug.LogException(e);
            }
            finally {EditorApplication.isPlaying=false;}
        }

        internal static void Snap(MountainBasket r,string name)
        {
            var c=r.pine.view;
            var old=c.targetTexture;
            var active=RenderTexture.active;
            var rt=RenderTexture.GetTemporary(1280,720,24);
            var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
            try
            {
                c.targetTexture=rt;
                c.Render();
                RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1280,720),0,0);
                tex.Apply();
                File.WriteAllBytes(PathTo(name+".png"),tex.EncodeToPNG());
            }
            finally
            {
                c.targetTexture=old;
                RenderTexture.active=active;
                RenderTexture.ReleaseTemporary(rt);
                UnityEngine.Object.DestroyImmediate(tex);
            }
        }

        // Sample the game camera at 30 fps, advancing the live controls at 60 Hz.
        // Keep frame export opt-in so ordinary checks stay fast.
        static void CaptureWalks(MountainBasket r)
        {
            CaptureSight(r);
            foreach(bool right in new[]{false,true})
            {
                string folder=right ? "right-narrow" : "left-full";
                Directory.CreateDirectory(PathTo(folder));
                r.Restart();
                Physics.SyncTransforms();
                int frame=0;
                void Record(int ticks,float x=0,float y=0,bool grip=false,bool use=false,bool turn=false)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        r.Tick(1f/60,new Vector2(x,y),use:(grip || use) && i==0,turn:turn && i==0,
                            useHeld:grip || (use && i==0));
                        if(frame%2==0) Snap(r,$"{folder}/{frame/2:D4}");
                        frame++;
                    }
                }
                Record(15);
                Record(right?54:23,x:1);
                Record(right?45:78,y:1,grip:true);
                Record(146,y:1);
                if(r.State!=MountainBasket.Area.Room || r.Learned)
                    throw new Exception("Continuous W didn't end in the flat room");
                Record(42);
                File.AppendAllText(PathTo("status.txt"),$"\n{folder} → {(frame+1)/2} frames at 30 fps.");

                if(right) continue;
                folder="room-exit";
                Directory.CreateDirectory(PathTo(folder));
                frame=0;
                Record(36);
                Record(60,use:true);
                Record(66,turn:true);
                Record(28,x:1);
                Record(70,y:1);
                Record(36);
                if(!r.AtRoomDoor) throw new Exception("Recorded walk missed the 3D doorway");
                Record(108,use:true);
                if(r.State!=MountainBasket.Area.Road || r.Motor.InDepth || !r.Learned)
                    throw new Exception("Recorded exit didn't return to the flat road");
                File.AppendAllText(PathTo("status.txt"),$"\n{folder} → {frame/2} frames at 30 fps.");
            }
        }

        static void CaptureSight(MountainBasket r)
        {
            const string folder="mountain-sight";
            Directory.CreateDirectory(PathTo(folder));
            r.Restart();
            Physics.SyncTransforms();
            Vector2 far=new Vector2(.22f,.66f);
            Vector2 target=r.pine.view.WorldToViewportPoint(r.Parts["MT-B"].position);
            Vector2 cursor=far;
            int frame=0;
            void Record(int ticks,bool eye=false,Vector2? to=null,float walk=0,bool push=false)
            {
                var from=cursor;
                for(int i=0;i<ticks;i++)
                {
                    if(to.HasValue)
                        cursor=Vector2.Lerp(from,to.Value,Mathf.SmoothStep(0,1,(i+1f)/ticks));
                    r.Tick(1f/60,new Vector2(walk,push?1:0),use:push && i==0,useHeld:push,
                        eye:eye && i==0,pointer:cursor);
                    if(frame%2==0) Snap(r,$"{folder}/{frame/2:D4}");
                    frame++;
                }
            }
            Record(48);
            Record(48,eye:true);
            if(r.MountainFound) throw new Exception("Distant scan revealed mountain in capture");
            Record(30,to:target);
            Record(Mathf.CeilToInt(MountainSight.Dwell*60)+40);
            Record(44,to:far);
            Record(24,eye:true);
            if(r.SightActive || !r.MountainFound) throw new Exception("Scan did not persist in capture");
            Record(24,walk:1);
            Record(78,push:true);
            Record(30);
            if(!r.FullyOpen) throw new Exception("Left push after scanning failed");

            // Contrast the same mechanic on a fresh road with no V input.
            r.Restart();
            Physics.SyncTransforms();
            Record(24);
            Record(54,walk:1);
            if(r.MountainFound || r.SightActive) throw new Exception("Direct route must start unrevealed");
            Record(78,push:true);
            Record(30);
            if(!r.FullyOpen) throw new Exception("Right push without scanning failed");
            File.AppendAllText(PathTo("status.txt"),$"\n{folder} → {frame/2} frames at 30 fps.");
        }

        static void Test(MountainBasket r)
        {
            var hero=r.Motor.transform;
            void Frames(int n,float x=0,float y=0,bool use=false,bool e=false,bool jump=false,bool hold=false,
                bool pushing=false,bool eye=false,Vector2? pointer=null)
            {
                for(int i=0;i<n;i++)
                    r.Tick(1f/60,new Vector2(x,y),use && i==0,e && i==0,jump && i==0,hold,
                        useHeld:pushing || (use && i==0),eye:eye && i==0,pointer:pointer);
            }
            void Check(bool condition,string message)
            {
                if(!condition) throw new Exception(message+"  "+r.State+" "+hero.position);
            }

            var panel=r.Parts["MT-B"];
            var spindle=panel.GetComponent<BoxCollider>();
            var view=r.pine.view;
            var eyeTransform=view.transform;
            float ScreenX(Vector3 point)=>view.WorldToViewportPoint(point).x;
            void CheckFlatFrame(Vector3 eye,float size,string message)
            {
                Check(view.orthographic && (eyeTransform.position-eye).sqrMagnitude<.000001f &&
                    Vector3.Angle(eyeTransform.forward,Vector3.forward)<.01f &&
                    Mathf.Abs(view.orthographicSize-size)<.001f,message);
            }
            void CheckHeroOnScreen()
            {
                var margin=Vector3.right*r.Motor.radius;
                Check(ScreenX(hero.position-margin)>=0 && ScreenX(hero.position+margin)<=1,
                    "whole capsule must stay between the left and right edges");
            }
            void TestMountainFrame()
            {
                r.Restart();
                var eye=eyeTransform.position;
                float size=view.orthographicSize;
                Check(ScreenX(r.Parts["IN-L"].position)>0 && ScreenX(r.Parts["IN-R"].position)<1 &&
                    view.WorldToViewportPoint(panel.TransformPoint(Vector3.up*.5f)).y<=1,"both grips and peak in frame");
                Check(ScreenX(r.Parts["GIRL"].position)>1 && ScreenX(r.Parts["BOWL"].position)>1,
                    "girl and basket must start off screen");
                foreach(int side in new[]{-1,1})
                {
                    Frames(180,x:side);
                    CheckHeroOnScreen();
                    var limit=hero.position;
                    Check((limit.x-r.Parts["START"].position.x)*side>0,"walk to fixed-frame limit");
                    Frames(22,x:side,jump:true,hold:true);
                    Check(!r.Motor.Grounded && Mathf.Abs(hero.position.x-limit.x)<.001f,"jump at screen limit");
                    CheckFlatFrame(eye,size,"no road pan or tilt on jump");
                    Frames(40,x:side);
                    Check(Vector3.Distance(hero.position,limit)<.001f && !r.Crossing && !r.Learned,"no early exit");
                    Frames(4,eye:true,pointer:new Vector2(.22f,.66f));
                    CheckFlatFrame(eye,size,"no camera motion when scanning at an edge");
                    Frames(1,eye:true);
                    Snap(r,side<0 ? "76-mountain-left" : "76-mountain-right");
                    Frames(5,x:-side);
                    Check((limit.x-hero.position.x)*side>.1f,"can reverse at the screen edge");
                }
                Frames(10,x:1);
                Frames(48,y:1,use:true,pushing:true);
                Check(r.MountainFound && !r.Crossing,"right edge still lets player push");
                Frames(8);
                CheckFlatFrame(eye,size,"pushing from the edge does not scroll");
                File.AppendAllText(PathTo("status.txt"),"\nPASS D76 fixed approach / turn back / jump / sight / push from right edge");
            }
            TestMountainFrame();
            void TestSight()
            {
                r.Restart();
                Physics.SyncTransforms();
                var camera=r.pine.view;
                int dwellTicks=Mathf.CeilToInt(MountainSight.Dwell*60);
                Vector2 target=camera.WorldToViewportPoint(panel.position);
                Vector2 far=new Vector2(.22f,.66f);
                var idle=panel.rotation;
                Check(!r.SightActive && !r.MountainFound && r.ScanProgress==0,"fresh road hides the mechanism");
                Snap(r,"00a-hidden");
                Frames(dwellTicks+12,eye:true,pointer:far);
                Check(r.SightActive && !r.MountainFound && r.ScanProgress==0,"V alone is not a global reveal");
                Snap(r,"00b-scan");
                Frames(30,pointer:target);
                Check(r.ScanProgress>0 && r.ScanProgress<1 && !r.MountainFound,"quick pass only previews");
                Snap(r,"00c-dwell");
                Frames(2,pointer:far);
                Check(r.ScanProgress==0 && !r.MountainFound,"moving away cancels an incomplete scan");

                // The pointer centre is outside the projected foot of the mountain.
                // Convert a fraction of screen height into horizontal viewport units.
                Vector2 foot=camera.WorldToViewportPoint(panel.TransformPoint(new Vector3(-.5f,-.32f,0)));
                Frames(dwellTicks+2,pointer:foot-Vector2.right*(1.4f*r.ScanRadius/camera.aspect));
                Check(!r.MountainFound && r.ScanProgress==0,"nearby fixed peak is outside the scan radius");
                Vector2 edge=foot-Vector2.right*(.9f*r.ScanRadius/camera.aspect);
                Frames(dwellTicks/2,pointer:edge);
                Check(r.ScanProgress>0 && !r.MountainFound,"circle edge reaches past pointer");
                Snap(r,"00f-edge");
                Frames(dwellTicks-dwellTicks/2-1,pointer:edge);
                Check(!r.MountainFound,"dwell must not complete a frame early or accumulate across passes");
                Frames(1,pointer:edge);
                Check(r.SightActive && r.MountainFound && r.ScanProgress>=.999f,"dwell discovers without clicking");
                File.AppendAllText(PathTo("status.txt"),$"\nPASS radius {r.ScanRadius:P0} / interrupted 0.5 s / hidden at {dwellTicks-1} ticks / found at {dwellTicks} ticks (60 Hz)");
                Frames(12,pointer:target);
                Snap(r,"00d-found");
                Frames(12,pointer:far);
                Check(r.MountainFound && r.SightActive,"moving off preserves discovery");
                Frames(2,eye:true,pointer:far);
                Check(r.MountainFound && !r.SightActive && panel.rotation==idle,"scan reveals without rotating");
                Snap(r,"00e-retain");

                r.Restart();
                Frames(1,eye:true,pointer:far);
                Frames(1,use:true,pointer:far);
                Check(r.SightActive && !r.MountainFound,"F without a target keeps scanning");
                Frames(1,jump:true,hold:true,pointer:far);
                Check(!r.SightActive && !r.Motor.Grounded,"jump closes V and takes off immediately");
                r.Restart();
                var idleStaff=r.pine.staff.localRotation;
                Frames(1,eye:true,pointer:far);
                r.Tick(1f/60,Vector2.zero,strike:true);
                Check(!r.SightActive && Quaternion.Angle(idleStaff,r.pine.staff.localRotation)>1,"J closes V and swings immediately");
                Frames(dwellTicks,eye:true,pointer:target);
                Check(r.SightActive && r.MountainFound,"discover while V stays active until retry");
                r.Restart(true);
                Check(r.MountainFound && !r.SightActive,"retry preserves discovery, not active V");
                float start=hero.position.x;
                Frames(12,x:1,eye:true,pointer:far);
                float slow=hero.position.x-start;
                Frames(12,x:-1,eye:true);
                float normal=start+slow-hero.position.x;
                Check(slow>0 && slow<normal*.8f,"slower movement in sight mode");
                Frames(8,y:1,use:true,pushing:true);
                Check(panel.rotation==idle,"scan does not increase push distance");
                r.Restart(true);
                Frames(23,x:1);
                Frames(1,use:true);
                Check(panel.rotation==idle && !r.Crossing,"F alone does not push a discovered end");
                Frames(1);
                Frames(1,eye:true,pointer:far);
                Check(r.SightActive,"can scan from grip");
                Frames(1,y:1,use:true,pushing:true);
                Check(!r.SightActive && r.MountainFound && Quaternion.Angle(idle,panel.rotation)>.1f,
                    "W+F exits V and pushes on the same tick");
                File.AppendAllText(PathTo("status.txt"),"\nPASS sight range / edge / interrupted dwell / reveal / retry / slow walk / V to push");
            }
            // Test the first moving frame as well as a stationary cue. A player
            // holding D through the doorway must not outrun the right edge.
            void TestRoadAspects()
            {
                try
                {
                    foreach(float aspect in new[]{4f/3,16f/9,21f/9})
                    {
                        view.aspect=aspect;
                        r.Restart();
                        CheckHeroOnScreen();
                        Check(ScreenX(r.Parts["GIRL"].position)>1 &&
                            ScreenX(r.Parts["IN-L"].position)>0 && ScreenX(r.Parts["IN-R"].position)<1,
                            "both grips visible, next area hidden");
                        Frames(23,x:1);
                        Frames(46,y:1,use:true,pushing:true);
                        Frames(146,y:1);
                        Frames(1,use:true);
                        Frames(28,e:true);
                        Frames(28,x:1);
                        Frames(70,y:1);
                        Check(r.AtRoomDoor,"reach door across aspect ratios");
                        Frames(1,use:true);
                        for(int i=0;i<150;i++)
                        {
                            Frames(1,x:1);
                            if(r.State==MountainBasket.Area.Road) CheckHeroOnScreen();
                        }
                        Check(r.State==MountainBasket.Area.Road && r.Learned,"moving exit across aspect ratios");
                        float limit=hero.position.x;
                        Frames(28,e:true);
                        Frames(55,x:1);
                        Frames(46,y:1);
                        Check(Mathf.Abs(hero.position.x-limit)<.005f,"same edge at negative Z");
                        Frames(28,e:true);
                        CheckHeroOnScreen();
                        Frames(240,x:-1);
                        CheckHeroOnScreen();
                    }
                }
                finally { view.ResetAspect(); }
                File.AppendAllText(PathTo("status.txt"),"\nPASS D76 4:3, 16:9, 21:9 / immediate walk out / both edges");
            }
            TestRoadAspects();
            TestSight();
            var obstacles=new[]{spindle,r.Parts["MT-A"].GetComponent<BoxCollider>(),r.Parts["MT-C"].GetComponent<BoxCollider>(),
                r.Parts["CUR-L"].GetComponent<BoxCollider>(),r.Parts["CUR-R"].GetComponent<BoxCollider>()};
            r.Restart();
            Frames(23,x:1);
            Frames(46,y:1,use:true,pushing:true);
            Vector3 origin=hero.position;
            Frames(90,y:1);
            Check(r.Crossing && r.room.gameObject.activeSelf && !r.outside.gameObject.activeSelf,"covered scene change");
            Frames(92,y:-1);
            Check(!r.Crossing && !r.room.gameObject.activeSelf && r.outside.gameObject.activeSelf &&
                Vector3.Distance(hero.position,origin)<.001f,"back out to the same grip");
            Frames(90,y:1);
            r.Restart();
            Check(!r.Crossing && !r.room.gameObject.activeSelf && r.outside.gameObject.activeSelf &&
                !r.FullyOpen && hero.position==r.Parts["START"].position,"restart under cover");
            File.AppendAllText(PathTo("status.txt"),"\nPASS back out to road / restart under cover");
            void Cross(bool right,bool narrow)
            {
                var angle=panel.rotation;
                var camera=r.pine.view;
                string suffix=right ? "-right" : "";
                var outsideEye=eyeTransform.position;
                float outsideSize=view.orthographicSize;
                // Test both directions right at the handoff, including an
                // immediate retreat to the same fixed shot.
                Frames(1,y:1);
                Check(r.Crossing && Vector3.Distance(outsideEye,eyeTransform.position)<.15f &&
                    Mathf.Abs(view.orthographicSize-outsideSize)<.1f,"first crossing frame jumps");
                Frames(1,y:-1);
                Check(!r.Crossing,"one-step back to road");
                CheckFlatFrame(outsideEye,outsideSize,"retreat to fixed mountain shot");
                bool passedCurtain=false, returned=false;
                float progress=0;
                int approachFrame=-1;
                Vector3 approachFeet=default, approachEye=default;
                Quaternion approachRotation=default;
                float approachSize=0;
                void Pause()
                {
                    var feet=hero.position;
                    var eye=camera.transform.position;
                    var rotation=camera.transform.rotation;
                    float size=camera.orthographicSize;
                    Frames(30);
                    Check(r.Crossing && r.CrossingProgress==progress && hero.position==feet,"release W stops walking");
                    Check(camera.transform.position==eye && camera.transform.rotation==rotation &&
                        Mathf.Approximately(camera.orthographicSize,size),"release W holds camera");
                }
                for(int frame=0;frame<240;frame++)
                {
                    float previous=progress;
                    var approachEnd=eyeTransform.position;
                    float endSize=view.orthographicSize;
                    Frames(1,y:1);
                    if(r.State==MountainBasket.Area.Room)
                    {
                        Check(Vector3.Distance(eyeTransform.position,approachEnd)<.15f &&
                            Mathf.Abs(view.orthographicSize-endSize)<.1f,"landing camera jumps");
                        break;
                    }
                    progress=r.CrossingProgress;
                    Check(r.Crossing && progress>previous && progress<=1,"hold W advances passage");
                    Check(!r.Learned && !r.Motor.InDepth && camera.orthographic &&
                        Vector3.Angle(camera.transform.forward,Vector3.forward)<=12.01f,"stay in 2D during approach");
                    if(hero.position.z>3 && hero.position.z<6) passedCurtain=true;
                    var center=hero.position+Vector3.up*(r.Motor.height*.5f);
                    // The wipe can hide the road hierarchy. Test the oriented
                    // boxes directly, even after their colliders are disabled.
                    foreach(var box in obstacles)
                    {
                        var local=box.transform.InverseTransformPoint(center);
                        var closest=new Bounds(box.center,box.size).ClosestPoint(local);
                        Check(Vector3.Distance(center,box.transform.TransformPoint(closest))>=r.Motor.radius-.0001f,
                              "capsule intersects "+box.name);
                    }
                    bool Reached(float mark)=>previous<mark && progress>=mark;
                    if(!narrow && Reached(.24f)) Snap(r,"02d-align"+suffix);
                    if(Reached(.43f))
                    {
                        Snap(r,(narrow ? "02c-narrow" : "02b-gap")+suffix);
                        Pause();
                    }
                    if(!narrow && Reached(.54f)) Snap(r,"02e-edge"+suffix);
                    if(Reached(.55f))
                    {
                        approachFrame=frame;
                        approachFeet=hero.position;
                        approachEye=camera.transform.position;
                        approachRotation=camera.transform.rotation;
                        approachSize=camera.orthographicSize;
                    }
                    if(!returned && !narrow && Reached(.62f)) Snap(r,"02f-wipe"+suffix);
                    if(!returned && Reached(.80f))
                    {
                        if(!narrow) Snap(r,"02g-reveal"+suffix);
                        Pause();
                        Check(approachFrame>=0,"approach sample");
                        Frames(frame-approachFrame,y:-1);
                        progress=r.CrossingProgress;
                        Check(r.Crossing && progress<.57f && r.outside.gameObject.activeSelf &&
                            Vector3.Distance(hero.position,approachFeet)<.01f,"S restores approach before wipe");
                        Check(Vector3.Distance(camera.transform.position,approachEye)<.01f &&
                            Quaternion.Angle(camera.transform.rotation,approachRotation)<.1f &&
                            Mathf.Abs(camera.orthographicSize-approachSize)<.01f,"S restores camera before wipe");
                        returned=true;
                    }
                }
                Check(returned && passedCurtain && progress>=.95f && !r.Crossing && r.State==MountainBasket.Area.Room &&
                    Vector3.Distance(hero.position,r.Parts[right?"LAND-R":"LAND-L"].position)<.02f,"land");
                Check(camera.orthographic && Vector3.Angle(camera.transform.forward,Vector3.forward)<.01f &&
                    !r.Learned && !r.Motor.InDepth,"restore front view before teaching");
                Check(panel.rotation==angle,"crossing must not rotate the panel");
                File.AppendAllText(PathTo("status.txt"),$"\nPASS {(right?"R":"L")} {(narrow?"narrow":"full")} W walk / pause / S reverse / camera / 2D landing");
            }
            void ExitRoom(bool right,bool narrow,Quaternion idle)
            {
                bool InRoom()=>r.State==MountainBasket.Area.Room;
                bool Visible()=>r.RoomDoor.gameObject.activeInHierarchy;
                Check(InRoom() && !Visible() && !r.AtRoomDoor && !r.GuideTarget,"no door on arrival");
                Frames(1,e:true);
                Check(!r.Motor.InDepth && !Visible(),"premature teaching");
                Frames(1,use:true);
                Check(r.Learned && !r.Tried && !r.Motor.InDepth && !Visible(),"talk leaves room flat");
                if(!right && !narrow) Snap(r,"03-npc");
                void CheckSightLocksTurn(bool depth)
                {
                    Frames(1,eye:true,pointer:new Vector2(.5f,.5f));
                    Frames(28,e:true,pointer:new Vector2(.5f,.5f));
                    Check(r.SightActive && !r.Motor.Turning && r.Motor.InDepth==depth,"V blocks E");
                    Frames(28,eye:true);
                    Check(!r.SightActive && !r.Motor.Turning && r.Motor.InDepth==depth,"no queued E after V closes");
                }
                if(!right && !narrow) CheckSightLocksTurn(false);
                Frames(28,e:true);
                Check(r.Tried && r.Motor.InDepth && Visible() && !r.AtRoomDoor && r.GuideTarget==r.RoomDoor,
                      "first E reveals distant door and guide");
                if(!right && !narrow)
                {
                    CheckSightLocksTurn(true);
                    File.AppendAllText(PathTo("status.txt"),"\nPASS V blocks E in 2D and 3D without queuing");
                }
                var aim=r.pine.view.WorldToViewportPoint(r.RoomDoor.position+Vector3.up);
                Check(aim.z>0 && aim.z<r.pine.view.farClipPlane && aim.x>0 && aim.x<1 && aim.y>0 && aim.y<1,
                    "door must be in view at first E");
                if(!right && !narrow) Snap(r,"04-room");
                Frames(65,use:true);
                Check(InRoom() && !r.AtRoomDoor,"F at the teacher cannot exit");

                if(narrow)
                {
                    // Trace all four room limits using actual controls. The far
                    // wall itself must not serve as one giant exit trigger.
                    var room=r.Motor.ground.bounds;
                    float radius=r.Motor.radius;
                    Frames(135,y:-1);
                    Check(Mathf.Abs(hero.position.x-room.min.x-radius)<.005f,"room -X");
                    Frames(80,x:-1);
                    Check(Mathf.Abs(hero.position.z-room.max.z+radius)<.005f,"room +Z");
                    Frames(80,x:1);
                    Check(Mathf.Abs(hero.position.z-room.min.z-radius)<.005f,"room -Z");
                    Frames(135,y:1);
                    Check(Mathf.Abs(hero.position.x-room.max.x+radius)<.005f && !r.AtRoomDoor,"room +X");
                    Frames(65,use:true);
                    Check(InRoom(),"F beside the doorway");
                    Frames(18,x:-1);
                }
                else
                {
                    Frames(28,x:1);
                    Frames(right?39:70,y:1);
                    if(!right) Snap(r,"04b-door");
                }
                Check(InRoom() && Visible() && r.AtRoomDoor,"must approach before F");
                Frames(28,e:true);
                Check(!r.Motor.InDepth && !Visible() && !r.AtRoomDoor && !r.GuideTarget,"2D hides and disables door");
                if(!right && !narrow) Snap(r,"04c-flat");
                Frames(65,use:true);
                Check(InRoom() && !Visible(),"F in 2D after learning cannot exit");
                Frames(1,e:true);
                Check(r.Motor.Turning && !r.AtRoomDoor,"no interaction while switching");
                Frames(65,use:true);
                Check(InRoom() && r.Motor.InDepth && Visible() && r.AtRoomDoor,"F during turn cannot exit");
                Frames(3,jump:true,hold:true);
                Check(!r.Motor.Grounded && !r.AtRoomDoor,"door requires grounded player");
                Frames(65,use:true);
                Check(InRoom() && r.AtRoomDoor,"F in air cannot queue an exit");
                // The mountain must already be closed on the very first road
                // frame, even if a later camera pullback is still in progress.
                float firstRoadX=float.NaN;
                for(int frame=0;frame<65;frame++)
                {
                    Frames(1,use:frame==0);
                    if(r.outside.gameObject.activeSelf)
                    {
                        Check(panel.rotation==idle,"visible road with open spindle");
                        if(float.IsNaN(firstRoadX)) firstRoadX=eyeTransform.position.x;
                    }
                    else
                    {
                        var camera=r.pine.view;
                        float seamDepth=camera.WorldToViewportPoint(new Vector3(-6,0,0)).z;
                        Check(seamDepth>camera.farClipPlane,"pine road visible beside door");
                        if(!right && !narrow && frame==20) Snap(r,"04e-opening");
                    }
                }
                Check(r.State==MountainBasket.Area.Road && !r.Motor.InDepth && r.Learned && !Visible() &&
                    !r.AtRoomDoor && Vector3.Distance(hero.position,r.Parts["E-OUT"].position)<.01f,"2D road after exit");
                Check(!r.FullyOpen && panel.rotation==idle,"spindle must close on exit");
                if(narrow && right)
                {
                    var exit=hero.position;
                    Frames(90);
                    var preview=eyeTransform.position;
                    float size=view.orthographicSize;
                    var bowl=r.Parts["BOWL"].position;
                    Check(preview.x>firstRoadX+.1f && ScreenX(r.Parts["GIRL"].position)>0 &&
                        ScreenX(bowl+Vector3.right*.6f)<=1,"preview girl and basket before moving");
                    CheckHeroOnScreen();
                    Frames(45);
                    CheckFlatFrame(preview,size,"stays still after showing the basket");
                    Check(exit==hero.position,"preview must not move the hero");
                    Snap(r,"76-basket-cue");
                }
                if(!narrow)
                {
                    if(!right) Snap(r,"04d-closed");
                    Frames(16,x:-1);
                    Frames(85,y:1,use:true,pushing:true);
                    Frames(20,y:1);
                    Check(r.State==MountainBasket.Area.Road && !r.Crossing && panel.rotation==idle,
                        "cannot reopen or walk through after lesson");
                }
                File.AppendAllText(PathTo("status.txt"),$"\nPASS {(right?"R":"L")} {(narrow?"narrow":"full")} 3D door / F range / 2D lock / turn / jump / closed spindle");
            }
            void TestBasketFrame()
            {
                var from=hero.position;
                Frames(115,x:1);
                var stop=hero.position;
                var eye=eyeTransform.position;
                float size=view.orthographicSize;
                CheckHeroOnScreen();
                Check(stop.x>from.x && stop.x<-6 && !r.pine.enabled,"2D stops before the pine route");
                Frames(22,x:1,jump:true,hold:true);
                Check(!r.Motor.Grounded && Mathf.Abs(hero.position.x-stop.x)<.001f,"jump cannot skip the basket");
                CheckFlatFrame(eye,size,"stay fixed beside the basket while jumping");
                Frames(42,x:1);
                Check(Vector3.Distance(stop,hero.position)<.001f,"2D blocked at the edge");
                Snap(r,"76-basket-edge");

                Frames(28,e:true);
                Check(r.Motor.InDepth,"E at basket limit");
                Frames(25,x:-1);
                Frames(90,y:1);
                Check(Mathf.Abs(hero.position.x-stop.x)<.001f && hero.position.z>stop.z+1 && !r.pine.enabled,
                    "moving in depth cannot bypass the same limit");
                Frames(25,x:1);
                Frames(28,e:true);
                Check(!r.Motor.InDepth && Vector3.Distance(stop,hero.position)<.01f,"return to 2D at the edge");
                int ticks=Mathf.RoundToInt((stop.x-from.x)*60/r.Motor.speed);
                Frames(ticks,x:-1);
                Check(Mathf.Abs(hero.position.x-from.x)<.05f,"return from boundary to the basket");
                CheckFlatFrame(eye,size,"basket shot holds on the walk back to its rim");
                File.AppendAllText(PathTo("status.txt"),"\nPASS D76 preview and follow to basket / 2D edge jump / 3D detour / return");
            }
            void TestPinePreview(bool bonus)
            {
                var landing=hero.position;
                var fullBasket=eyeTransform.position;
                Frames(60);
                Check(Mathf.Abs(eyeTransform.position.x-fullBasket.x)<.001f,"show the full reveal before panning");
                Frames(120);
                var preview=eyeTransform.position;
                float size=view.orthographicSize;
                var vine=r.Motor.walls[0].bounds;
                Check(preview.x>fullBasket.x+.1f && ScreenX(vine.min)<1 && ScreenX(vine.max)>0,
                    "cue reveals first vine");
                CheckHeroOnScreen();
                Frames(45);
                CheckFlatFrame(preview,size,"preview of vines stops before advancing");
                Check(landing==hero.position && !r.pine.enabled,"reveal and cue never transport the hero");
                try
                {
                    foreach(float aspect in new[]{4f/3,21f/9})
                    {
                        view.aspect=aspect;
                        r.Display();
                        CheckHeroOnScreen();
                        Check(ScreenX(vine.min)<1,"first vine visible at different aspect ratios");
                    }
                }
                finally { view.ResetAspect(); r.Display(); }
                if(bonus) Snap(r,"76-pine-cue");
                Frames(36,x:1);
                Check(hero.position.x>landing.x && eyeTransform.position.x>preview.x+.1f,
                    "walk towards pine to resume tracking");
                if(bonus) Snap(r,"76-pine-follow");
                File.AppendAllText(PathTo("status.txt"),$"\nPASS D76 full basket / vine preview / wait / follow (item={bonus})");
            }
            foreach(bool bonus in new[]{false,true})
            {
                r.Restart();
                Check(!r.Learned && !r.Tried && !r.AtRoomDoor && !r.RoomDoor.gameObject.activeInHierarchy,
                    "restart clears lesson and door");
                Physics.SyncTransforms();
                Frames(1,e:true);
                Check(!r.Motor.InDepth && !r.Learned,"E before NPC");
                if(!bonus) Snap(r,"01-road");
                var fixedEye=eyeTransform.position;
                float fixedSize=view.orthographicSize;
                Frames(bonus?54:23,1);
                CheckFlatFrame(fixedEye,fixedSize,"fixed shot during approach");
                var idle=panel.rotation;
                float inward=bonus ? -1 : 1;
                float Angle()=>inward*Mathf.DeltaAngle(idle.eulerAngles.y,panel.eulerAngles.y);
                var start=hero.position;
                Frames(1,use:true,pushing:true);
                Frames(48);
                Check(!r.FullyOpen && Mathf.Abs(Angle())<.01f,"tap F does not auto-open");
                Frames(16,inward,use:true,pushing:true);
                Frames(16,y:-1,pushing:true);
                Frames(16,y:1);
                Check(Mathf.Abs(Angle())<.01f && hero.position==start,"wrong direction at rest");
                Check(!r.MountainFound && !r.SightActive,"approach without V does not require discovery");
                Frames(36,y:1,use:true,pushing:true);
                float partial=Angle();
                Check(!r.FullyOpen && partial>30 && partial<42 && (hero.position.x-start.x)*inward>0,"partial push");
                CheckFlatFrame(fixedEye,fixedSize,"no tracking during partial push");
                if(!bonus) Snap(r,"01b-pushing");
                var paused=hero.position;
                Frames(55,pushing:true);
                Check(!r.FullyOpen && Mathf.Abs(Angle()-partial)<.01f && hero.position==paused,"release direction");
                Frames(1,y:1);
                Frames(52);
                Check(!r.FullyOpen && Mathf.Abs(Angle()-partial)<.01f && hero.position==paused,"release F");
                Frames(9,y:1,use:true,pushing:true);
                Check(Angle()>partial && Angle()<76,"resume W+F");
                Frames(1);
                Frames(90,y:1,use:true,pushing:true);
                Check(r.FullyOpen && Mathf.Abs(Angle()-76)<.01f && hero.position.z==start.z &&
                    !r.Crossing,"hold at stop without entering");
                Frames(1);
                Check(!r.Crossing,"release does not enter");
                Frames(12,use:true,pushing:true);
                Frames(1);
                Check(!r.Crossing && r.State==MountainBasket.Area.Road && hero.position.z==start.z,
                    "F alone cannot start a passage");
                File.AppendAllText(PathTo("status.txt"),$"\nPASS push {(bonus?"R":"L")} tap / direction / pause at {partial:F1} / resume W+F / latch at {Angle():F1}");
                if(!bonus) Snap(r,"02-pivot");
                CheckFlatFrame(fixedEye,fixedSize,"no tracking after complete push");
                Cross(bonus,false);
                ExitRoom(bonus,false,idle);

                // Measure physical bounds independently of the gameplay projection.
                r.Restart();
                Frames(bonus?54:23,1);
                var wing=r.Parts[bonus?"MT-C":"MT-A"].GetComponent<BoxCollider>();
                float Width()
                {
                    Physics.SyncTransforms();
                    return bonus ? wing.bounds.min.x-spindle.bounds.max.x : spindle.bounds.min.x-wing.bounds.max.x;
                }
                Frames(44,y:1,use:true,pushing:true);
                float before=Width();
                Check(before<2*r.Motor.radius,"expected a gap just too narrow");
                Frames(12,y:1);
                Check(!r.Crossing && hero.position.z==start.z && r.State==MountainBasket.Area.Road,
                    "deny W at too narrow gap");
                Frames(1);
                Frames(1,y:1,use:true,pushing:true);
                float after=Width();
                Check(after>=2*r.Motor.radius && !r.FullyOpen,"first usable gap before stop");
                Check(!r.Crossing && hero.position.z==start.z,"W+F does not auto-enter");
                // No idle tick: release only F, keeping W held into the first step.
                Cross(bonus,true);
                File.AppendAllText(PathTo("status.txt"),$"\nPASS {(bonus?"R":"L")} gap {before:F4} blocked / {after:F4} accepted at {Angle():F2} degrees / capsule clear");
                ExitRoom(bonus,true,idle);
                var beforeApproach=eyeTransform.position;
                Frames(46,1);
                Check(eyeTransform.position.x>beforeApproach.x+.1f,"follow the walk towards the basket");
                Frames(1,use:true);
                Check(r.State==MountainBasket.Area.Road,"2D entry forbidden");
                if(bonus) TestBasketFrame();
                Frames(27,e:true);
                Frames(15,1);
                Check(r.State==MountainBasket.Area.Road,"no automatic entry");
                var d=hero.position-r.Parts["BOWL"].position;
                Check(d.magnitude>=.909f && d.magnitude<=1.25f,"basket rim and F range");
                if(!bonus) Snap(r,"05-bowl");
                Frames(31,use:true);
                Check(r.State==MountainBasket.Area.Basket && r.Inside.Layer==1,"enter");
                if(!bonus) Snap(r,"06-layer1");
                // Exercise depth movement at the entry, then start the timed
                // routes from the same authored spawn and lift phase.
                if(bonus)
                {
                    Frames(27,e:true);
                    Check(r.Inside.Depth && r.Inside.Remaining==3,"upper layer E");
                    Frames(28,-1,0,false,false,true,true);
                    Check(Mathf.Abs(hero.position.z-64.0328f)<.005f && r.Inside.Layer==1,"air wall +Z");
                    Frames(120);
                    Check(r.Inside.Grounded && !r.Inside.Depth && r.Inside.Layer==1,"fall / layer respawn");
                    r.Inside.Enter();
                }
                int last=1;
                BasketRouteTests.Run(r.Inside,hero,r.Parts,bonus,()=>{
                    if(!bonus) return;
                    if(last<r.Inside.Layer)
                    {
                        last=r.Inside.Layer;
                        r.Display();
                        Snap(r,"0"+(5+last)+"-layer"+last);
                    }
                    if(last==3 && r.Inside.Depth && !r.Inside.Turning && hero.position.x>3.65f && hero.position.x<4.7f)
                    {
                        last=4;
                        r.Display();
                        Snap(r,"09-guard");
                    }
                });
                Check(r.Inside.Done && r.Inside.Reward==bonus,"reward and gate");
                Frames(1);
                Check(r.State==MountainBasket.Area.Return && r.Parts["BOWL"].Find("Revealed").gameObject.activeSelf,"reveal");
                if(bonus) Snap(r,"10-reveal");
                TestPinePreview(bonus);
                for(int i=0;i<100 && !r.pine.enabled;i++) Frames(1,1);
                Check(r.pine.enabled && hero.position.x>=-6,"handoff");
                for(int i=0;i<85;i++) r.pine.Tick(1f/60,Vector2.right,false,false,false,false);
                Check(hero.position.x>0 && r.Motor.Grounded,"cross seam");
                if(bonus) Snap(r,"11-pine");
                File.AppendAllText(PathTo("status.txt"),"\nPASS "+(bonus?"R / 3D item":"L / 2D")+" → "+hero.position);
            }
            // Restart mid-exit. A leftover timer must not put the player back
            // at the post-lesson marker with the ability still unlocked.
            r.Restart();
            Frames(23,x:1);
            Frames(46,y:1,use:true,pushing:true);
            Frames(146,y:1);
            Frames(1,use:true);
            Frames(28,e:true);
            Frames(28,x:1);
            Frames(70,y:1);
            Check(r.AtRoomDoor,"restart test reaches door");
            Frames(10,use:true);
            r.Restart();
            Frames(75);
            Check(r.State==MountainBasket.Area.Road && !r.Learned && !r.Tried && !r.AtRoomDoor &&
                !r.RoomDoor.gameObject.activeInHierarchy && !r.Motor.InDepth &&
                hero.position==r.Parts["START"].position,"restart during exit");
            File.AppendAllText(PathTo("status.txt"),"\nPASS restart during room exit");
        }
    }
}
