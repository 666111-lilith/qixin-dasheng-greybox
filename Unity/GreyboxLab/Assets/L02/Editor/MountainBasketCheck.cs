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

        static void Snap(MountainBasket r,string name)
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
            foreach(bool right in new[]{false,true})
            {
                string folder=right ? "right-narrow" : "left-full";
                Directory.CreateDirectory(PathTo(folder));
                r.Restart();
                Physics.SyncTransforms();
                int frame=0;
                void Record(int ticks,float x=0,float y=0,bool grip=false)
                {
                    for(int i=0;i<ticks;i++)
                    {
                        r.Tick(1f/60,new Vector2(x,y),use:grip && i==0,useHeld:grip);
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
            }
        }

        static void Test(MountainBasket r)
        {
            var hero=r.Motor.transform;
            void Frames(int n,float x=0,float y=0,bool use=false,bool e=false,bool jump=false,bool hold=false,bool pushing=false)
            {
                for(int i=0;i<n;i++)
                    r.Tick(1f/60,new Vector2(x,y),use && i==0,e && i==0,jump && i==0,hold,
                        useHeld:pushing || (use && i==0));
            }
            void Check(bool condition,string message)
            {
                if(!condition) throw new Exception(message+"  "+r.State+" "+hero.position);
            }

            var panel=r.Parts["MT-B"];
            var spindle=panel.GetComponent<BoxCollider>();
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
                    Frames(1,y:1);
                    if(r.State==MountainBasket.Area.Room) break;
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
            foreach(bool bonus in new[]{false,true})
            {
                r.Restart();
                Physics.SyncTransforms();
                Frames(1,e:true);
                Check(!r.Motor.InDepth && !r.Learned,"E before NPC");
                if(!bonus) Snap(r,"01-road");
                Frames(bonus?54:23,1);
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
                Frames(36,y:1,use:true,pushing:true);
                float partial=Angle();
                Check(!r.FullyOpen && partial>30 && partial<42 && (hero.position.x-start.x)*inward>0,"partial push");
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
                Cross(bonus,false);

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
                Frames(1,e:true);
                Check(!r.Motor.InDepth,"premature teaching");
                Frames(1,use:true);
                Check(r.Learned && !r.Tried && !r.Motor.InDepth,"talk");
                if(!bonus) Snap(r,"03-npc");
                Frames(28,e:true);
                Check(r.Tried && r.Motor.InDepth,"first E");
                if(!bonus) Snap(r,"04-room");
                Frames(1,use:true);
                Check(r.State==MountainBasket.Area.Road && !r.Motor.InDepth,"return to road");
                Frames(46,1);
                Frames(1,use:true);
                Check(r.State==MountainBasket.Area.Road,"2D entry forbidden");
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
                Frames(84);
                for(int i=0;i<100 && !r.pine.enabled;i++) Frames(1,1);
                Check(r.pine.enabled && hero.position.x>=-6,"handoff");
                for(int i=0;i<85;i++) r.pine.Tick(1f/60,Vector2.right,false,false,false,false);
                Check(hero.position.x>0 && r.Motor.Grounded,"cross seam");
                if(bonus) Snap(r,"11-pine");
                File.AppendAllText(PathTo("status.txt"),"\nPASS "+(bonus?"R / 3D item":"L / 2D")+" → "+hero.position);
            }
        }
    }
}
