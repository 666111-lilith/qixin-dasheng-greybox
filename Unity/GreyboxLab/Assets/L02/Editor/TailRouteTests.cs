using System;
using UnityEngine;

namespace WhiteTiger
{
    // Run after Start, on the live player and camera. The only point changes
    // outside Tick are the same Begin and Retry actions available to a player.
    public static class TailRouteTests
    {
        public static void Run(TailRoute r, Action<string> snap, Action<string> log, Action capture=null)
        {
            var run=new Walk(r,snap,log);
            run.Play(false);
            run.Play(true,capture);
        }

        public static void RunFromEncounters(TailRoute r,Action<string> snap,Action<string> log,bool clouds)
        {
            new Walk(r,snap,log).Play(clouds,fromEncounters:true);
        }

        public static void RunWithoutItems(TailRoute r,Action<string> snap,Action<string> log)
        {
            new Walk(r,snap,log).Play(false,fromEncounters:true,collect:false);
        }

        sealed class Walk
        {
            const float Dt=1f/60;
            readonly TailRoute route;
            readonly Action<string> snap,log;
            SlopeMotor Motor => route.Motor;
            Vector3 Feet => Motor.transform.position;
            string stage;
            int ticks;
            Action sample;
            bool clouds,collectItems;

            public Walk(TailRoute r,Action<string> capture,Action<string> report)
            {
                route=r;
                snap=capture;
                log=report;
            }

            void Check(bool ok,string what)
            {
                if(ok) return;
                throw new InvalidOperationException(
                    $"L02 [{(clouds?"clouds":"ground")}/{stage}] {what}, frame={ticks} feet={Feet:F3} "+
                    $"support={Motor.Support} depth={Motor.InDepth} turn={Motor.Turning} "+
                    $"lift={route.T("56").position.y:F3} bridge={route.BridgeOpen} key={route.Key} "+
                    $"room={route.InRoom} grip={route.Gripping} solid={route.Solid} "+
                    $"reward={route.Reward} trust={route.Trust} landed={route.Landed}");
            }

            void Frames(int n,float x=0,float y=0,bool use=false,bool turn=false,
                        bool jump=false,bool hold=false,bool eye=false,Vector2? pointer=null)
            {
                for(int i=0;i<n;i++)
                {
                    route.Tick(Dt,new Vector2(x,y),use && i==0,turn && i==0,
                        jump && i==0,hold,eye:eye && i==0,pointer:pointer);
                    if(ticks++%3==0) sample?.Invoke();
                }
            }

            void WaitFor(Func<bool> ready,int limit,string what,bool hold=false)
            {
                while(!ready() && limit-->0) Frames(1,hold:hold);
                Check(ready(),what);
            }

            void Depth(bool value)
            {
                if(Motor.InDepth!=value) Frames(1,turn:true);
                WaitFor(()=>!Motor.Turning,45,"E did not finish");
                Check(Motor.InDepth==value,"E did not change dimension");
            }

            void Go(float target,bool z=false)
            {
                Check(!z || Motor.InDepth,"Z motion requested outside 3D");
                // Allow a cutscene to consume part of the walk, e.g. the trust event.
                for(int i=0;i<540;i++)
                {
                    float diff=target-(z?Feet.z:Feet.x);
                    if(Mathf.Abs(diff)<=.055f) return;
                    float key=Mathf.Sign(diff);
                    if(z) Frames(1,x:-key);
                    else if(Motor.InDepth) Frames(1,y:key);
                    else Frames(1,x:key);
                }
                Check(false,$"cannot reach {(z?"Z":"X")}={target}");
            }

            void Shot(string name)
            {
                Physics.SyncTransforms();
                snap(name);
            }

            void FromMountain(bool fromEncounters)
            {
                stage="mountain";
                var e=route.entry;
                if(fromEncounters)
                {
                    Check(e.isActiveAndEnabled && e.State==MountainBasket.Area.Road && !e.pine.enabled &&
                          !e.Learned && !e.Tried && !Motor.InDepth && Motor.Grounded &&
                          !route.Key && !route.Trust && !route.Reward && !route.BridgeOpen &&
                          Mathf.Abs(Feet.x-e.Parts["IN-R"].position.x)<1.05f,"handoff before the right grip");
                }
                else e.Restart();
                Physics.SyncTransforms();
                void Road(int n,float x=0,float y=0,bool use=false,bool turn=false,bool push=false)
                {
                    for(int i=0;i<n;i++) e.Tick(Dt,new Vector2(x,y),use && i==0,turn && i==0,useHeld:push);
                }
                if(!fromEncounters) Road(23,1);
                Road(78,y:1,use:true,push:true);
                if(fromEncounters) Check(e.FullyOpen && !e.Crossing,"hold W+F to push before walking in");
                Road(146,y:1);
                Check(e.State==MountainBasket.Area.Room,"room entrance");
                if(fromEncounters)
                    Check(!e.Learned && Vector3.Distance(Feet,e.Parts["LAND-R"].position)<.02f,"right gap");
                Road(1,use:true);
                if(!collectItems)
                {
                    e.Retry();
                    Check(e.State==MountainBasket.Area.Room && e.Learned && !Motor.InDepth &&
                          Vector3.Distance(Feet,e.Parts["LAND-R"].position)<.02f,"room retry forgot lesson");
                }
                Road(28,turn:true);Road(28,x:1);Road(fromEncounters?39:70,y:1);
                Check(e.AtRoomDoor,"teaching room door");
                Road(65,use:true);
                if(!collectItems)
                {
                    e.Retry();
                    Check(e.State==MountainBasket.Area.Road && e.Learned && e.Tried && !Motor.InDepth &&
                          Vector3.Distance(Feet,e.Parts["E-OUT"].position)<.02f,"road retry forgot lesson");
                    log("PASS R in teaching room and after exit preserves lesson");
                }
                Road(46,x:1);
                if(fromEncounters) Shot("71-basket");
                Road(27,turn:true);Road(15,x:1);Road(31,use:true);
                Check(e.State==MountainBasket.Area.Basket,"basket entrance");
                BasketRouteTests.Run(e.Inside,Motor.transform,e.Parts,collectItems,
                    checkGuidance:fromEncounters && collectItems && !clouds,scene:fromEncounters?e:null,snap:Shot);
                Road(90);
                for(int i=0;i<130 && !e.pine.enabled;i++) Road(1,1);
                Check(e.pine.enabled && e.Inside.Reward==collectItems,"basket handoff");
                stage="pine";
                void Pine(int n,Vector2 move=default,bool jump=false,bool turn=false,bool hit=false)
                {
                    for(int i=0;i<n;i++) e.pine.Tick(Dt,move,turn && i==0,jump && i==0,jump,hit && i==0);
                }
                void Climb()
                {
                    Pine(155,Vector2.right);
                    Check(Mathf.Abs(Feet.x+Motor.radius-Motor.walls[0].bounds.min.x)<.02f,"did not reach vine");
                    Pine(36,turn:true);
                    Pine(Mathf.RoundToInt(Mathf.Abs(Feet.z)/(Dt*Motor.speed)),Feet.z<0?Vector2.left:Vector2.right);
                    Pine(86,Vector2.up);Pine(36,turn:true);Pine(50,Vector2.right);Pine(36,turn:true);
                    float dz=Motor.steps[0].bounds.center.z-Feet.z;
                    Pine(Mathf.RoundToInt(Mathf.Abs(dz)/(Dt*Motor.speed)),dz<0?Vector2.right:Vector2.left);
                    Pine(36,Vector2.up,true);Pine(36,Vector2.left,true);Pine(36,turn:true);
                    Pine(36,Vector2.right,true);Pine(36,Vector2.right,true);
                    Check(Motor.Support==3,"P3");
                }
                Climb();
                bool checkRetry=fromEncounters && collectItems && !clouds;
                if(checkRetry)
                {
                    var pine=e.pine;
                    Vector2 marker=pine.view.WorldToViewportPoint(pine.stone.position);
                    void Scan(int frames,Vector2 pos,bool toggle=false)
                    {
                        for(int i=0;i<frames;i++) pine.Tick(Dt,Vector2.zero,false,false,false,false,toggle && i==0,pos);
                    }
                    Scan(36,marker,true);
                    Check(pine.SightActive && pine.ScanProgress>0 && !pine.StoneFound,"stone premature");
                    Shot("qa-stone");
                    Scan(2,new Vector2(.98f,.04f));
                    Check(pine.ScanProgress==0,"stone interruption");
                    Scan(70,marker);
                    Check(!pine.StoneFound,"stone dwell too short");
                    Scan(4,marker);
                    Check(pine.StoneFound,"stone not discovered");
                    Scan(1,marker,true);
                    Check(pine.StoneFound && !pine.SightActive,"stone discovery lost on V");
                    Shot("qa-stone-found");
                }
                Pine(20,hit:collectItems);
                if(checkRetry)
                {
                    Check(e.pine.Collected && !route.Active,"not at summit");
                    e.Retry();
                    Check(e.pine.enabled && e.Learned && e.Inside.Reward && e.pine.StoneFound &&
                          e.pine.Collected && !e.pine.stone.gameObject.activeSelf && !Motor.InDepth,"summit retry");
                    Shot("qa-pine-retry");
                    Climb();
                    log("PASS summit V dwell, interruption, persistence and R retaining lesson, hair and basket reward");
                }
                Pine(80,turn:true);
                Check(e.pine.Collected==collectItems && Motor.Grounded,"P3 descent");
                for(int i=0;i<100 && !route.Active;i++) Pine(1,Vector2.up);
                Check(route.Active,"no tail handoff");
                Depth(false);
                Go(33);
                Check(e.Inside.Reward==collectItems && e.pine.Collected==collectItems && Motor.Grounded,"inventory at creek");
                log($"PASS continuous mountain, door, basket, vine, P0-P3, X32 seam. basket={e.Inside.Reward} hair={e.pine.Collected}");
            }

            void Creek()
            {
                stage="scan";
                Frames(3);
                Check(!route.Key && !route.Trust && !route.Reward && !route.Solid &&
                    !route.BridgeOpen && !route.Landed && !Motor.InDepth,"fresh start");
                if(!clouds) Shot("01-creek");
                Vector2 pointer=route.Pine.view.WorldToViewportPoint(route.T("59").position+Vector3.up*.25f);
                Check(pointer.x>0 && pointer.x<1 && pointer.y>0 && pointer.y<1,"switch outside camera");
                if(!collectItems)
                {
                    var lens=route.Pine.view.GetComponent<MountainSight>();
                    Frames(1,eye:true,use:true,turn:true,pointer:pointer);
                    Check(lens.enabled && !Motor.Turning,"ineffective F or E interrupted scan");
                    route.Tick(Dt,Vector2.zero,strike:true);
                    Check(!lens.enabled,"attack did not close scan");
                    Frames(1,eye:true);
                    Check(lens.enabled,"V ignored after attack");
                    Frames(18,jump:true,hold:true);
                    Check(!lens.enabled && !Motor.Grounded,"takeoff did not close scan");
                    Frames(1,eye:true,jump:true,turn:true);
                    Check(lens.enabled && !Motor.Turning,"invalid aerial jump or E closed scan");
                    Frames(1,eye:true,turn:true);
                    Check(!lens.enabled && !Motor.Turning,"V exit and E accepted together");
                    WaitFor(()=>Motor.Grounded,80,"scan jump did not land");
                    log("PASS creek V interrupts on attack and takeoff, ignores idle F and aerial jump, blocks simultaneous E");
                }
                Frames(25,eye:true,pointer:pointer);
                if(!clouds)
                {
                    Check(!route.Found && !route.T("57").gameObject.activeSelf &&
                          !route.T("59").gameObject.activeSelf,"premature slot");
                    Frames(8,pointer:new Vector2(.94f,.08f));
                    Frames(55,pointer:pointer);
                    Check(!route.Found && !route.T("57").gameObject.activeSelf,"broken dwell counted");
                    Shot("02-scan");
                }
                Frames(65,pointer:pointer);
                Check(route.Found && route.T("57").gameObject.activeSelf && route.T("59").gameObject.activeSelf,
                      "V did not reveal the socket");
                if(!clouds) Shot("qa-creek-found");
                Frames(2,eye:true,pointer:pointer);
                Check(route.Found,"discovery lost on V exit");
                stage="lift";
                Depth(true);
                Go(36);
                Go(-1.5f,true);
                WaitFor(()=>route.T("56").position.y<1.04f,480,"lift never descended");
                Frames(1,jump:true,hold:true);
                WaitFor(()=>Motor.Support==56,66,"did not land on the moving lift",true);
                WaitFor(()=>Feet.y>=2.095f,480,"lift did not carry player to top");
                if(!clouds) Shot("03-lift");
                stage="socket";
                Frames(30,x:-1,jump:true,hold:true);
                Frames(3,hold:true);
                Check(Motor.Support==57 && Mathf.Abs(Feet.y-3.82f)<.05f,"missed 3D socket");
                Go(36.4f);
                Go(1.65f,true);
                if(!clouds) Shot("04-socket");
                if(!collectItems) Frames(1,eye:true);
                Frames(1,use:true);
                if(!collectItems) Check(!route.Pine.view.GetComponent<MountainSight>().enabled,"switch did not close scan");
                Frames(33);
                if(!clouds) Shot("04b-turn");
                WaitFor(()=>route.BridgeOpen,180,"F did not turn bridge");
                Check(!route.Key,"key granted before reaching right bank");
                stage="crossing";
                Go(0,true);
                WaitFor(()=>Motor.Grounded && Mathf.Abs(Feet.y)<.05f,100,"cannot return to left bank");
                Depth(clouds);
                Go(45.75f);
                Check(Motor.Grounded && Mathf.Abs(Feet.y-1.5f)<.08f && !route.Key,"arch crown or key timing");
                Shot(clouds?"05b-bridge-depth":"05-bridge");
                Go(50.4f);
                Check(route.Key && Motor.Grounded,"no key at right bank");
                Depth(false);
                if(route.opening) Shot("72-bank");
                Go(61);
                log($"PASS creek, {(clouds?"3D":"2D")} bridge, automatic key on bank");
            }

            void Clouds()
            {
                stage="C1";
                Go(64.4f);
                Frames(1,jump:true,hold:true);
                WaitFor(()=>Motor.Support==62,65,"cannot jump onto first cloud",true);
                Frames(3);
                Shot("06-gate");
                stage="enter";
                Frames(58,use:true);
                Shot("06b-interior");
                Check(route.InRoom && !route.Solid,"F did not open mountain door");
                Depth(true);
                Go(9.2f,true);
                Go(71.9f);
                Frames(1,use:true);
                Check(route.Gripping,"cannot take handle");
                stage="partial slide";
                Frames(28,x:1);
                Frames(1,use:true);
                Check(!route.Gripping && !route.Solid,"partial slide made solid clouds");
                float saved=route.T("70").position.z;
                Check(saved>5.55f && saved<8.5f,"D did not move rack toward curtain");
                Frames(40);
                Check(Mathf.Abs(route.T("70").position.z-saved)<.001f && !route.Solid,"released rack drifted");
                Shot("07-backstage");
                stage="latch";
                Frames(1,use:true);
                Check(route.Gripping,"cannot grip released rack");
                Frames(110,x:1);
                Check(route.Solid,"clouds not latched");
                Shot("07b-latched");
                if(route.Gripping) Frames(1,use:true);
                Frames(35);
                Check(!route.Gripping && route.Solid,"solid clouds not retained");
                Check(Mathf.Abs(route.T("69").position.z-11.2228f)<.01f &&
                      Mathf.Abs(route.T("62").position.z-3.4f)<.01f,"lamp or C1 moved with rack");
                stage="exit";
                Go(64.4f);
                Go(5.2f,true);
                Frames(58,use:true);
                Check(!route.InRoom && Motor.Support==62 && route.Solid,"door did not return to C1");
                Depth(false);
                Shot("08-stairs");
                for(int i=2;i<=4;i++)
                {
                    stage="C"+i;
                    if(i==3) Depth(true);
                    float center=route.T("63C"+i).position.x;
                    Go(center-3.6f+.65f);
                    Frames(28,x:Motor.InDepth?0:1,y:Motor.InDepth?1:0,jump:true,hold:true);
                    WaitFor(()=>Motor.Support==630+i,30,"missed cloud "+i,true);
                    Go(center);
                    Frames(3);
                }
                Check(route.Reward,"C4 did not award cloud");
                Depth(false);
                Shot("09-summit");
                log("PASS door, F grab/release, partial stop, latch, C1 -> C4 in 2D and 3D");
            }

            void Cliff()
            {
                stage="trust";
                Go(81.4f);
                Check(route.Key && route.Reward==clouds && !route.Trust,"reward or premature trust");
                if(route.opening)
                {
                    var still=route.opening.Part("GHOST").gameObject;
                    Check(still.activeSelf && !route.Meeting,"spell not frozen on approach");
                    Shot("73-waiting");
                    for(int i=0;i<60 && !route.Meeting;i++) Frames(1,x:1);
                    Check(route.Meeting && !route.Trust,"meeting skipped");
                    Frames(44);
                    Check(route.Meeting && !route.Trust && !still.activeSelf,"meeting or release timing");
                    Shot("74-help");
                }
                Go(91.4f);
                if(route.opening) Shot("75-trust");
                WaitFor(()=>route.Trust,180,"trust not granted");
                Check(route.Reward==clouds && route.Key && Motor.Grounded && route.CardLit,"invalid cliff approach");
                if(!clouds) Shot("10-cliff");
                if(!clouds)
                {
                    Frames(10,jump:true,hold:true);
                    Frames(120);
                    Check(!route.Landed && Feet.x<83 && route.Trust && route.Key,"short charge recovery");
                    Go(91.4f);
                    log("PASS early release falls, items retained on retry");
                }
                if(!collectItems)
                {
                    // Start almost at the lip and release one tick before full charge.
                    // A free movement tick under the far lip used to snap the player up.
                    foreach(int fps in new[]{30,60,120})
                    foreach(bool depth in new[]{false,true})
                    {
                        stage=$"early release {fps}Hz {(depth?"3D":"2D")}";
                        Go(92.34f);
                        Depth(depth);
                        Check(route.CardLit,"trust card off at cliff");
                        float step=1f/fps;
                        int frames=Mathf.CeilToInt(.85f*fps)-1;
                        for(int i=0;i<frames;i++)
                            route.Tick(step,Vector2.zero,jump:i==0,hold:true);
                        for(int i=0;i<fps*2 && Feet.x>83;i++)
                        {
                            route.Tick(step,depth?Vector2.up:Vector2.right);
                            Check(!route.Landed && Feet.x<100.4f,"early release reached far bank");
                        }
                        Check(Feet.x<83 && !route.CardLit && route.Trust && route.Key && Motor.Grounded &&
                              !Motor.InDepth,"short jump did not return to cliff checkpoint");
                        Go(91.4f);
                    }
                    log("PASS 30/60/120 Hz short charges with D (2D) and W (3D) fall and retry on the near bank");
                }
                int hz=!collectItems?30:clouds && route.opening?120:60;
                stage=$"long jump {hz}Hz";
                void Air(int n,bool hold=false,bool turn=false)
                {
                    for(int i=0;i<n;i++)
                    {
                        route.Tick(1f/hz,Vector2.zero,jump:hold && i==0,hold:hold,turn:turn && i==0);
                        if(ticks++%3==0) sample?.Invoke();
                    }
                }
                float z=Feet.z;
                Air(route.opening ? Mathf.CeilToInt(.85f*hz) : hz*5/4,hold:true);
                Check(Feet.x<92.41f && Feet.y<.05f && !route.Landed,"moved before release");
                Air(hz/2+1);
                Check(Feet.x>94 && Feet.x<99 && Feet.y>2.5f && !route.Landed,"not over gap");
                if(!clouds)
                {
                    Shot("11-leap");
                    Air(hz*26/60,turn:true);
                    Check(Motor.InDepth && !Motor.Turning && !route.Landed,"mid-leap E");
                    log("PASS mid-leap dimension change");
                }
                for(int i=0;i<hz*2 && !route.Landed;i++) Air(1);
                Check(route.Landed && Motor.Grounded && !route.CardLit,"did not reach far bank");
                Check(Feet.x>=100.71f && Feet.x<104.4f && Mathf.Abs(Feet.z-z)<.05f,"unsafe landing");
                Go(106.4f);
                if(clouds) Shot("12-lair");
                Frames(15);
                stage="retry";
                route.Retry();
                Frames(3);
                if(clouds) Check(route.Pine.Collected && route.entry.Inside.Reward,"lost earlier rewards");
                if(!collectItems) Check(!route.Pine.Collected && !route.entry.Inside.Reward && !route.Reward,
                                        "unexpected optional pickup on no-item route");
                Check(Mathf.Abs(Feet.x-101.9f)<.1f && route.Trust && route.Key &&
                      route.Reward==clouds,"checkpoint or inventory lost");
                log($"PASS {(clouds?"cloud":"ground")} route, trust, {hz} Hz charged jump and checkpoint, items={collectItems}");
            }

            public void Play(bool withClouds,Action capture=null,bool fromEncounters=false,bool collect=true)
            {
                clouds=withClouds;
                collectItems=collect;
                ticks=0;
                if(!fromEncounters) route.Begin();
                Physics.SyncTransforms();
                if(clouds || fromEncounters) FromMountain(fromEncounters);
                sample=capture;
                if(!clouds)
                {
                    stage="closed bridge";
                    Frames(168,x:1);
                    Check(Feet.x<=41.7f && !route.Key && Motor.Grounded,"crossed closed creek");
                    Depth(true);
                    Frames(42,x:-1,y:1);
                    Check(Feet.x<=41.7f && !route.Key,"depth bypass");
                    route.Retry();
                    log("PASS closed creek blocks horizontal and depth bypass");
                }
                Creek();
                if(clouds) Clouds();
                Cliff();
            }
        }
    }
}
