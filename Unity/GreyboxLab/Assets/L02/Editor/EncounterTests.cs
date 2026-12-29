using System;
using UnityEngine;
using Step=WhiteTiger.EncounterGuide.Step;

namespace WhiteTiger
{
    public static class EncounterTests
    {
        public static void Run(ThreeEncounters r,Action<string> snap,Action<string> log,Action video)
        {
            foreach(var hz in new[]{30,60,120})
            {
                float progress=0,dt=1f/hz;
                int ticks=Mathf.RoundToInt(MountainSight.Dwell*hz);
                for(int i=0;i<ticks-1;i++) progress=MountainSight.Advance(progress,true,dt);
                if(progress>=1 || MountainSight.Advance(progress,false,dt)!=0 ||
                   MountainSight.Advance(progress,true,dt)!=1)
                    throw new InvalidOperationException($"Scan boundary at {hz} Hz");
            }
            log("PASS sight threshold and interruption at 30/60/120 Hz");
            Play(r,snap,log,null,false);
            Play(r,snap,log,video,true);
            Play(r,_=>{},log,null,false,true);
        }

        static void Play(ThreeEncounters r,Action<string> snap,Action<string> log,Action video,bool clouds,bool withoutItems=false)
        {
            log(withoutItems?"Route C / ground, no optional items":clouds?"Route B / cloud steps":"Route A / ground");
            int tick=0;
            bool recording=false;
            var guide=r.Guide;
            var e=r.route.entry;
            var tail=r.route;
            var hero=tail.Motor.transform;
            const float dt=1f/60;
            void Check(bool ok,string reason)
            {
                if(!ok) throw new InvalidOperationException($"Three encounters: {reason} tick={tick} state={r.State} " +
                    $"scene={r.Index} seen={r.Seen} fallen={r.Fallen} hero={hero.position:F2} dwell={r.Progress:F3}");
            }
            void Shot(string name){ Physics.SyncTransforms(); snap(name); }
            void Locked()
            {
                Check(!e.enabled && !e.pine.enabled && !e.Learned && !e.MountainFound && !e.Tried &&
                      !tail.Motor.InDepth && !tail.Motor.Turning && !tail.Active && !tail.Key && !tail.Trust &&
                      !tail.Meeting && !tail.BridgeOpen && !tail.Reward && !tail.Landed && !tail.Found,"future route ran early");
            }
            void Run(int n,float move=0,bool eye=false,bool aim=false,bool hit=false,bool jump=false,bool other=false,Vector2? cursor=null)
            {
                while(n-->0)
                {
                    Vector2 pointer=aim ? (Vector2)r.View.WorldToViewportPoint(r.Mask.position+Vector3.up*.87f) : new Vector2(.1f,.87f);
                    r.Tick(dt,move,eye,cursor??pointer,hit,jump,jump,other);
                    eye=hit=jump=false;
                    if(r.State!=ThreeEncounters.Phase.Exploration) Locked();
                    if(tick++%3==0 && recording && r.State!=ThreeEncounters.Phase.Exploration) video?.Invoke();
                }
            }
            Check(r.Ready && !tail.startAtCreek && r.State==ThreeEncounters.Phase.Search && r.Index==0,"wrong starting scene");
            Locked();
            var poses=new Transform[3];
            var basket=e.Parts["BOWL"];
            Check(!basket.gameObject.activeSelf && r.Part("GIFT").gameObject.activeSelf,"basket shown twice");
            Run(18);
            Shot("01-gift");
            Check(guide.Full && guide.Key=="V","missing first lesson");
            Run(14,eye:true);
            Check(guide.Current==Step.Aim && guide.Key=="鼠标","cursor instruction");
            Run(32,aim:true);
            Check(guide.Current==Step.Hold && guide.Visible,"no contact feedback");
            Check(r.Progress>0 && !r.Identified,"short dwell");
            Run(2);
            Check(r.Progress==0 && !r.Identified,"lost overlap");
            Check(guide.Current==Step.Aim && guide.Detail.Contains("重新"),"lost coverage not explained");
            Run(42,jump:true);
            Check(guide.Key=="V" && guide.Detail.Contains("跳跃"),"jump recovery");
            Check(!r.Eye,"jump did not close eye");
            Run(1,1,hit:true);
            Check(guide.Current==Step.Recover && guide.Key=="","prompt during swing lock");
            Run(49,1);
            Check(guide.Key=="V" && guide.Detail.Contains("识破"),"early strike recovery");
            Run(19,1,hit:true);
            Check(r.Seen==0 && r.Fallen==0 && r.Index==0 && hero.position.x<r.Mask.position.x,"attack before discovery");
            Run(74,eye:true,aim:true);
            Check(guide.Current==Step.Strike && guide.Key=="J","forced walk when already close");
            Run(1,jump:true);
            Check(guide.Current==Step.Land && !r.Eye,"prompted while airborne");
            Run(1,hit:true);
            Run(60);
            Check(guide.Current==Step.Strike && r.Fallen==0,"air hit incorrectly advanced");
            r.Retry();
            Check(guide.Key=="D" && r.Identified,"retry forgot scan");
            Run(19,hit:true);
            Check(guide.Key=="D" && guide.Detail.Contains("打不到"),"range miss");
            r.Begin();
            log("PASS context guides: recover from jump, missed dwell and strike, skip unnecessary walk");
            log("PASS interruption, jump, premature strike, forward boundary and F1");
            tick=0;
            recording=true;
            for(int i=0;i<3;i++)
            {
                int prior=(1<<i)-1,now=(1<<(i+1))-1;
                Check(r.Index==i && !r.Identified && r.Seen==prior && r.Fallen==prior && !r.Eye,"shared discovery");
                var bone=r.Part("BONE"+(i+1));
                Check(!bone.gameObject.activeSelf,"premature skeleton");
                poses[i]=r.Mask;
                Check(i==0 ? guide.Full : i==1 ? guide.Visible && !guide.Full : !guide.Visible,"guidance did not fade");
                if(i>0 && !clouds)
                {
                    Run(i==1?190:250);
                    Check(guide.Full && guide.Key=="V","idle fallback");
                    Run(1,eye:true);
                    Check(!guide.Full && guide.Current==Step.Aim,"hint should fade on progress");
                    Run(1,other:true);
                    Check(guide.Full && guide.Key=="鼠标","wrong key recovery");
                    Run(1,eye:true);
                }
                Run(i==0?119:87);
                Shot($"1{i}-arrival");
                Vector2 focus=r.View.WorldToViewportPoint(r.Mask.position+Vector3.up*.87f);
                Vector2 from=focus+new Vector2(i==1?.31f:-.31f,.23f);
                Run(i==0?72:24,eye:true,cursor:from);
                for(int j=0;j<30;j++) Run(1,cursor:Vector2.Lerp(from,focus,j/29f));
                Run(31,aim:true);
                Check(guide.Current==Step.Hold && guide.Visible,"hold feedback");
                Shot($"2{i}-lens");
                Run(42,aim:true);
                Check(r.Seen==now && r.Fallen==prior && r.Identified && bone.gameObject.activeSelf,"independent scan");
                if(!clouds && i!=1)
                {
                    r.Retry();
                    Check(r.Seen==now && r.Fallen==prior && r.Index==i,"retry lost progress");
                }
                else if(i!=1)
                {
                    Run(i==0?97:25,aim:true);
                    Run(i==0?53:20,eye:true);
                }
                if(clouds && i==2) Check(!guide.Visible,"last encounter over-taught");
                Check(r.Eye==(i==1) && bone.gameObject.activeSelf,"reveal did not persist");
                Shot($"3{i}-bones");
                Run(i==1?95:33,1,aim:true);
                Check(guide.Current==Step.Strike,"range lesson");
                if(i==0) Check(guide.Key=="J","first strike key");
                if(!clouds && i==2)
                {
                    Run(250);
                    Check(guide.Key=="J" && guide.Full,"late strike fallback");
                }
                Run(i==0?75:26,aim:true);
                Run(22,hit:true);
                Check(!guide.Visible && guide.Current==Step.None,"guide leaked into cutscene");
                Check(!r.Eye && r.Fallen==now && r.State==ThreeEncounters.Phase.Escape,"strike failed");
                Shot($"4{i}-escape");
                Run(45,hit:true);
                Check(!bone.gameObject.activeSelf && r.Fallen==now && r.Index==i,"escape or duplicate strike");
                Check(basket.gameObject.activeSelf && !r.Part("GIFT").gameObject.activeSelf,"basket missing");
                Shot($"5{i}-empty");
                if(i==2)
                {
                    Run(48);
                    Check(r.State==ThreeEncounters.Phase.Accusation,"accusation order");
                    Shot("60-pig");
                    Run(71);
                    Check(r.State==ThreeEncounters.Phase.Spell && r.Part("BAND").gameObject.activeSelf,"spell order");
                    Shot("61-band");
                    Run(45);
                    Check(r.Part("GHOST").gameObject.activeSelf && !tail.Trust,"freeze");
                    Shot("62-frozen");
                }
                for(int limit=0;limit<80 && r.Index==i && r.State!=ThreeEncounters.Phase.Return;limit++)
                    Run(1,1,hit:true);
                log($"PASS encounter {i+1} seen={r.Seen} fallen={r.Fallen} at {poses[i].position:F2}");
            }
            Check(r.State==ThreeEncounters.Phase.Return,"no direct return");
            Run(withoutItems?30:47);
            Check(guide.Current==Step.Mountain && guide.Key=="V","missing skill transfer");
            Shot("70-return");
            if(withoutItems)
            {
                Run(1,eye:true);
                Check(r.State==ThreeEncounters.Phase.Exploration && e.SightActive,"first V ignored during handoff");
                e.Tick(dt,Vector2.zero,eye:true);
                Check(!e.SightActive,"second V did not close the lens");
                log("PASS first visible V prompt opens the lens during the return and V closes it.");
            }
            else Run(45);
            Check(r.State==ThreeEncounters.Phase.Exploration && e.enabled && !e.Learned && !tail.Key &&
                !tail.Trust && !e.MountainFound && r.Seen==7 && r.Fallen==7,"handoff state");
            Check(r.View.WorldToViewportPoint(basket.position).x>1 && r.View.WorldToViewportPoint(poses[0].position).x>1,"basket visible too early");
            foreach(var t in poses) Check(t.up.x>.98f,"mask stood up again");
            log("PASS D40/D76 direct handoff to right grip, unlearned, closed bridge, no card, basket offscreen.");
            Check(!guide.Visible,"tutorial after handoff");
            log("PASS full lesson -> objective -> independent attempt, adaptive help and mountain handoff");
            if(withoutItems) TailRouteTests.RunWithoutItems(tail,snap,log);
            else TailRouteTests.RunFromEncounters(tail,snap,log,clouds);
            Check(tail.Trust && tail.Landed && tail.Key && !r.Part("GHOST").gameObject.activeSelf,"late trust or release");
            foreach(var t in poses) Check(t.up.x>.98f,"disguise replayed after handoff");
            r.Begin();
            Check(r.Index==0 && r.Seen==0 && r.Fallen==0 && !basket.gameObject.activeSelf &&
                  !e.Inside.Reward && !e.pine.Collected && !e.pine.StoneFound,"restart after lair");
            Locked();
            foreach(var t in poses) Check(t.up.y>.98f,"restart should restore the disguises");
            log("PASS continuous route, no skipped beats, F1 from lair");
        }
    }
}
