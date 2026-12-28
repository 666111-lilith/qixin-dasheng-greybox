using System.Collections.Generic;
using UnityEngine;

namespace WhiteTiger
{
    // One scene, one hero and one player camera. Preserve the existing slope
    // controller and its authored supports; the basket owns its own coordinates.
    [DefaultExecutionOrder(-100)]
    public sealed class MountainBasket : MonoBehaviour
    {
        public enum Area { Road, Room, Basket, Return }
        public PineSlope pine;
        public string[] ids;
        public Transform[] objects;
        public Transform outside, room, interior;
        public BoxCollider joinedRoad;
        public Dictionary<string,Transform> Parts {get; private set;}
        public BasketPlay Inside {get; private set;}
        public Area State {get; private set;}
        public bool Learned {get; private set;}
        public bool Tried {get; private set;}
        public bool SightActive => sight && sight.enabled;
        public bool MountainFound => sight && sight.Found;
        public float ScanProgress => sight ? sight.Progress : 0;
        public float ScanRadius => MountainSight.Radius;
        public bool FullyOpen => Mathf.Abs(panelAngle)>=OpenAngle;
        public float CrossingProgress {get; private set;}
        public bool Crossing => CrossingProgress>0;
        public Transform RoomDoor {get; private set;}
        bool DoorVisible => State==Area.Room && Learned && Motor.InDepth && !Motor.Turning;
        public bool AtRoomDoor
        {
            get
            {
                if(!DoorVisible || leaving>0 || !Motor.Grounded || !doorRange.enabled || !RoomDoor.gameObject.activeInHierarchy) return false;
                var feet=RoomDoor.InverseTransformPoint(Hero.position);
                return new Bounds(doorRange.center,doorRange.size).Contains(feet+Vector3.up*(Motor.height*.5f));
            }
        }
        public SlopeMotor Motor => pine.player;
        Transform Hero => Motor.transform;
        Transform Art => pine.staff.parent;
        Transform T(string key) => Parts[key];
        Vector3 P(string key) => T(key).position;
        Quaternion staffIdle, pivotIdle, artIdleRotation;
        Vector3 artIdle;
        const float OpenAngle=76f, PushSeconds=1.25f, Reach=1.05f;
        const float WalkSeconds=2.4f, ExitSeconds=.8f;
        float panelAngle, talk, revealed, entering, leaving;
        Vector3 exitStart;
        BoxCollider doorRange;
        Transform leftLeaf,rightLeaf;
        MountainPassageView passageView;
        MountainRoadView roadView;
        MountainSight sight;
        Color sky,curtain;
        float attack;
        bool holdingPanel;
        Vector3 approach, passageEntry;
        float clearZ;
        BoxCollider spindle;
        Bounds leftWing, rightWing;
        bool hud=true;
        Font font;
        GUIStyle label;
        int rim;

        string side;
        Vector3 npcScale,bowlScale;

        void Start()
        {
            Parts=new Dictionary<string,Transform>();
            for(int i=0;i<ids.Length;i++) Parts.Add(ids[i],objects[i]);
            Inside=new BasketPlay(Parts,Hero);
            staffIdle=pine.staff.localRotation;
            spindle=T("MT-B").GetComponent<BoxCollider>();
            pivotIdle=spindle.transform.rotation;
            RoomDoor=T("RM-EXIT");
            doorRange=RoomDoor.GetComponent<BoxCollider>();
            leftLeaf=RoomDoor.Find("Left");
            rightLeaf=RoomDoor.Find("Right");
            artIdle=Art.localPosition;
            artIdleRotation=Art.localRotation;
            npcScale=T("NPC").localScale;
            bowlScale=T("BOWL").localScale;
            passageView=new MountainPassageView(pine.view,spindle.transform,outside);
            roadView=new MountainRoadView(pine,T("E-OUT"),T("BOWL"),T("RETURN"),T("ROAD").GetComponent<BoxCollider>());
            sight=pine.view.gameObject.AddComponent<MountainSight>();
            sight.Initialise(spindle.transform,T("MT-A"));
            sky=pine.view.backgroundColor;
            curtain=T("CUR-L").GetComponent<Renderer>().sharedMaterial.color;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},22);
            Restart();
        }

        void SetArea(Area area)
        {
            State=area;
            roadView.Reset();
            // In the flat view the sky between the wings must not give away
            // the rectangular opening behind the mountain.
            pine.view.backgroundColor=area==Area.Road ? curtain : sky;
            outside.gameObject.SetActive(area==Area.Road || area==Area.Return);
            room.gameObject.SetActive(area==Area.Room);
            interior.gameObject.SetActive(area==Area.Basket);
            Motor.shadow.gameObject.SetActive(false);
            rim=0;
        }

        void At(string target, BoxCollider ground)
        {
            Motor.ground=ground;
            Motor.ResetRoute();
            Hero.position=P(target);
            Art.localPosition=artIdle;
            pine.staff.localRotation=staffIdle;
        }

        public void Restart(bool keepDiscovery=false)
        {
            sight.ResetScan(keepDiscovery);
            attack=0;
            pine.enabled=false;
            SetArea(Area.Road);
            Motor.ground=joinedRoad;
            pine.Restart();
            At("START",joinedRoad);
            Learned=Tried=false;
            talk=revealed=CrossingProgress=entering=leaving=0;
            holdingPanel=false;
            Art.localRotation=artIdleRotation;
            CloseMountain();
            leftWing=T("MT-A").GetComponent<BoxCollider>().bounds;
            leftWing.Encapsulate(T("CUR-L").GetComponent<BoxCollider>().bounds);
            rightWing=T("MT-C").GetComponent<BoxCollider>().bounds;
            rightWing.Encapsulate(T("CUR-R").GetComponent<BoxCollider>().bounds);
            T("BOWL").Find("Rice").gameObject.SetActive(true);
            T("BOWL").Find("Revealed").gameObject.SetActive(false);
            Display();
        }

        // Editor prototype shortcut. The normal route still hands off after the basket.
        public void StartAtCreek()
        {
            Restart();
            SetArea(Area.Return);
            Learned=Tried=true;
            T("BOWL").Find("Rice").gameObject.SetActive(false);
            T("BOWL").Find("Revealed").gameObject.SetActive(true);
            pine.enabled=true;
        }

        void CloseMountain()
        {
            panelAngle=0;
            spindle.transform.rotation=pivotIdle;
            passageView.ShowOpening(false);
        }

        void LeaveRoom(float dt)
        {
            leaving=Mathf.Max(0,leaving-dt);
            if(leaving<=0)
            {
                // Close both the mesh and its collider before revealing the road.
                CloseMountain();
                SetArea(Area.Road);
                At("E-OUT",joinedRoad);
                return;
            }
            float t=1-leaving/ExitSeconds;
            var sill=RoomDoor.position;
            var aligned=new Vector3(exitStart.x,sill.y,sill.z);
            var feet=Vector3.Lerp(exitStart,aligned,Mathf.SmoothStep(0,1,t/.30f));
            Hero.position=Vector3.Lerp(feet,sill+Vector3.right*.60f,Mathf.SmoothStep(0,1,(t-.30f)/.50f));
            Motor.shadow.gameObject.SetActive(false);
        }

        string Gap => Hero.position.x < P("MT-B").x ? "L":"R";
        float GapDistance => Mathf.Abs(Hero.position.x-P("IN-"+Gap).x);
        bool AtPanel => State==Area.Road && !Learned && !Crossing && Motor.Grounded &&
                        !Motor.Turning && GapDistance<Reach;

        // The hero crosses straight along Z. Project the upright rotating box
        // from its current transform, without waiting for the next physics step.
        float GapWidth(string end,out float centerX,out float beyondZ)
        {
            var t=spindle.transform;
            var center=t.TransformPoint(spindle.center);
            var halfX=t.TransformVector(Vector3.right*spindle.size.x*.5f);
            var halfZ=t.TransformVector(Vector3.forward*spindle.size.z*.5f);
            float extentX=Mathf.Abs(halfX.x)+Mathf.Abs(halfZ.x);
            float extentZ=Mathf.Abs(halfX.z)+Mathf.Abs(halfZ.z);
            bool left=end=="L";
            var wing=left ? leftWing : rightWing;
            float min=left ? wing.max.x : center.x+extentX;
            float max=left ? center.x-extentX : wing.min.x;
            centerX=(min+max)*.5f;
            beyondZ=Mathf.Max(wing.max.z,center.z+extentZ)+Motor.radius;
            return Mathf.Max(0,max-min);
        }

        bool TryEnterGap(float dt)
        {
            string end=Gap;
            float width=GapWidth(end,out float centerX,out float beyondZ);
            if(width<2*Motor.radius) return false;

            sight.Close();
            side=end;
            approach=Hero.position;
            passageEntry=P("IN-"+side);
            // Keep the authored line when it fits; center tighter crossings.
            if(Mathf.Abs(passageEntry.x-centerX)+Motor.radius>width*.5f)
                passageEntry.x=centerX;
            clearZ=beyondZ;
            WalkGap(dt);
            return true;
        }

        // One reversible track for the feet, the camera and the two stage sets.
        // Releasing W even while the screen is covered freezes all three.
        void WalkGap(float seconds)
        {
            float t=CrossingProgress=Mathf.Clamp01(CrossingProgress+seconds/WalkSeconds);
            if(t>=1)
            {
                CrossingProgress=0;
                SetArea(Area.Room);
                At("LAND-"+side,T("RM").GetComponent<BoxCollider>());
                return;
            }
            bool behind=t>=MountainPassageView.SceneChange;
            if(room.gameObject.activeSelf!=behind)
            {
                outside.gameObject.SetActive(!behind);
                room.gameObject.SetActive(behind);
            }
            var destination=P("LAND-"+side);
            var feet=Vector3.Lerp(approach,passageEntry,Mathf.SmoothStep(0,1,t/.14f));
            if(t>.14f)
            {
                feet=Vector3.Lerp(passageEntry,destination,Mathf.InverseLerp(.14f,.96f,t));
                // Keep the full capsule in the gap until it clears the far edge.
                feet.x=Mathf.SmoothStep(passageEntry.x,destination.x,Mathf.InverseLerp(clearZ,destination.z,feet.z));
            }
            Hero.position=feet;
        }

        void PushPanel(float dt)
        {
            // W pushes the end nearest the hero into the backdrop.
            float inward=Gap=="L" ? 1 : -1;
            float previous=panelAngle;
            panelAngle=Mathf.MoveTowards(previous,inward*OpenAngle,dt*OpenAngle/PushSeconds);
            var panel=T("MT-B");
            panel.rotation=pivotIdle*Quaternion.Euler(0,panelAngle,0);

            // Follow the projected motion of the grip without crossing the spindle.
            float travel=1.7f*(Mathf.Cos(previous*Mathf.Deg2Rad)-Mathf.Cos(panelAngle*Mathf.Deg2Rad));
            var feet=Hero.position;
            float distance=Mathf.Abs(feet.x-panel.position.x);
            feet.x+=inward*Mathf.Clamp(travel,Mathf.Min(0,distance-2.45f),Mathf.Max(0,distance-.95f));
            roadView.Limit(ref feet,false);
            Hero.position=feet;
            if(!FullyOpen) Art.localRotation=artIdleRotation*Quaternion.Euler(0,0,-9*inward);
        }

        bool AtBasket
        {
            get
            {
                var d=Hero.position-P("F-IN");
                return Motor.Grounded && Motor.InDepth && d.x*d.x+d.z*d.z<=1.25f*1.25f;
            }
        }

        void Update()
        {
            if(Motor.tail && Motor.tail.Active) return;
            if(Input.GetKeyDown(KeyCode.R)) { Restart(true); return; }
            if(pine.enabled)
            {
                if(Hero.position.x>=roadView.Seam) return;
                pine.enabled=false;
            }
            if(Input.GetKeyDown(KeyCode.H)) hud=!hud;
            var move=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                                 (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Tick(Mathf.Min(Time.deltaTime,.05f),move,Input.GetKeyDown(KeyCode.F),Input.GetKeyDown(KeyCode.E),
                Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),Input.GetKeyDown(KeyCode.J),
                Input.GetKey(KeyCode.F),Input.GetKeyDown(KeyCode.V),
                pine.view.ScreenToViewportPoint(Input.mousePosition));
        }

        public void Tick(float dt, Vector2 move, bool use=false, bool turn=false,
            bool jump=false, bool hold=false, bool strike=false, bool useHeld=false,
            bool eye=false,Vector2? pointer=null)
        {
            if(leaving>0)
            {
                LeaveRoom(dt);
                Display();
                return;
            }
            if(State==Area.Basket)
            {
                Inside.Tick(dt,move,turn,jump,hold,strike);
                if(Inside.Done)
                {
                    SetArea(Area.Return);
                    At("RETURN",joinedRoad);
                    T("BOWL").Find("Rice").gameObject.SetActive(false);
                    T("BOWL").Find("Revealed").gameObject.SetActive(true);
                    revealed=1.3f;
                }
                Display();
                return;
            }
            if(entering>0)
            {
                entering=Mathf.Max(0,entering-dt);
                if(entering<=0)
                {
                    SetArea(Area.Basket);
                    Inside.Enter();
                }
                Display();
                return;
            }
            if(Crossing)
            {
                WalkGap(dt*move.y);
                Display();
                return;
            }
            talk=Mathf.Max(0,talk-dt);
            revealed=Mathf.Max(0,revealed-dt);
            if(State==Area.Return && revealed>0) { Display(); return; }
            if(State==Area.Return || (State==Area.Road && Learned)) roadView.Advance(dt);

            // E must be pressed again after closing V, including on the frame
            // that a valid jump, attack or interaction consumes sight mode.
            bool wasScanning=SightActive;
            if(eye && !Motor.Turning && (State==Area.Road || State==Area.Room))
            {
                if(SightActive) sight.Close();
                else sight.enabled=true;
            }
            turn=turn && !wasScanning && !SightActive;
            if(strike && attack<=0 && !Motor.Turning)
            {
                sight.Close();
                attack=.26f;
            }
            attack=Mathf.Max(0,attack-dt);
            if(jump && Motor.Grounded) sight.Close();

            // W+F always has priority, even when the gap is already wide enough.
            // Releasing just F leaves W down, so the same step leads inside.
            if(State==Area.Road && !Learned)
            {
                Art.localRotation=artIdleRotation;
                holdingPanel=useHeld && AtPanel;
                if(holdingPanel)
                {
                    if(!FullyOpen && move.y>0)
                    {
                        if(!MountainFound || SightActive) sight.RevealByPush();
                        PushPanel(dt);
                    }
                    Display();
                    if(SightActive) sight.Sweep(dt,pointer,panelAngle==0);
                    return;
                }
                if(move.y>0 && AtPanel && TryEnterGap(dt))
                {
                    Display();
                    return;
                }
            }
            Motor.Tick(dt,move*(SightActive ? .2f : 1),turn && Learned && attack<=0,jump,hold);
            var p=Hero.position;
            if(Motor.InDepth && (State==Area.Road || State==Area.Return))
            {
                // Keep the visible lip free of the player's capsule. The F radius
                // extends beyond the shell, so either side can still reach it.
                var toPlayer=p-P("BOWL");
                toPlayer.y=0;
                var spacing=Motor.radius+.60f;
                if(p.y<.75f && toPlayer.sqrMagnitude<spacing*spacing)
                {
                    var normal=toPlayer.sqrMagnitude<.0001f ? Vector3.back : toPlayer.normalized;
                    p+=normal*(spacing-toPlayer.magnitude);
                }
                // After the lesson the closed mountain is solid in depth.
                var panel=T("MT-B");
                var inv=Quaternion.Inverse(panel.rotation);
                var local=inv*(p-panel.position);
                var closest=new Vector3(Mathf.Clamp(local.x,-panel.lossyScale.x/2,panel.lossyScale.x/2),local.y,
                    Mathf.Clamp(local.z,-panel.lossyScale.z/2,panel.lossyScale.z/2));
                var delta=local-closest;
                if(delta.sqrMagnitude<Motor.radius*Motor.radius)
                {
                    var normal=delta.sqrMagnitude<.00001f ? Vector3.back : delta.normalized;
                    p+=panel.rotation*(normal*(Motor.radius-delta.magnitude));
                }
                p.z=Mathf.Clamp(p.z,joinedRoad.bounds.min.z+Motor.radius,joinedRoad.bounds.max.z-Motor.radius);
                Hero.position=p;
            }
            if(State==Area.Road)
            {
                roadView.Limit(ref p,Learned);
                Hero.position=p;
                if(Motor.InDepth) Motor.shadow.position=new Vector3(p.x,Motor.shadow.position.y,p.z);
                if(use && Learned && !Motor.Turning && AtBasket)
                {
                    sight.Close();
                    entering=.48f;
                }
            }
            else if(State==Area.Room)
            {
                if(Learned && Motor.InDepth && !Motor.Turning) Tried=true;
                if(use && !Motor.Turning && Motor.Grounded)
                {
                    if(!Learned && Mathf.Abs(p.x-P("NPC").x)<=1.6f)
                    {
                        sight.Close();
                        Learned=true;
                        talk=1.3f;
                    }
                    else if(AtRoomDoor)
                    {
                        sight.Close();
                        exitStart=p;
                        leaving=ExitSeconds;
                    }
                }
            }
            else if(State==Area.Return && p.x>=roadView.Seam)
            {
                pine.enabled=true;
                pine.Frame();
                return;
            }
            Display();
            // The mouse and sensor must use this frame's final camera position.
            if(SightActive) sight.Sweep(dt,pointer,State==Area.Road && !Learned && panelAngle==0);
        }

        public void Display()
        {
            bool basket=State==Area.Basket;
            var pos=Hero.position;
            var k=basket ? Inside.Blend : Motor.AngleBlend;
            var v=pine.view;
            var form=Mathf.Lerp(pine.flatRatio,1,k);
            // The doorway, its light, and the interaction volume disappear together.
            if(RoomDoor.gameObject.activeSelf!=DoorVisible)
                RoomDoor.gameObject.SetActive(DoorVisible);
            float exitPhase=leaving>0 ? 1-leaving/ExitSeconds : 0;
            var slide=Vector3.forward*Mathf.SmoothStep(0,.91f,exitPhase/.5f);
            leftLeaf.localPosition=slide;
            rightLeaf.localPosition=-slide;
            Art.localScale=new Vector3(1,1,form);
            Art.localPosition=artIdle+Vector3.back*(basket ? Mathf.Max(0,pos.z-61.55f+.18f)*(1-k) : 0);
            float swing=basket ? Inside.Swing*Inside.Facing : Mathf.Sin(Mathf.PI*attack/.26f);
            pine.staff.localRotation=staffIdle*Quaternion.Euler(0,0,-105*swing);
            T("BOWL").localScale=Vector3.Scale(bowlScale,new Vector3(1,1,form));
            T("NPC").localScale=Vector3.Scale(npcScale,new Vector3(1,1,form));
            Vector3 focus=pos+new Vector3(3.6f,2.05f,0);
            Vector3 lookAt=pos+new Vector3(2.35f,1,0);
            float pitch=27f,range=10;
            float size=Mathf.Max(5.10f,6.5f/v.aspect);
            if(basket)
            {
                if(rim!=Inside.Layer)
                {
                    rim=Inside.Layer;
                    for(int i=1;i<=3;i++) T("RIM"+i).gameObject.SetActive(i==rim);
                }
                float half=11.5f-rim;
                float edge=Mathf.Max(0,half+.35f-size*v.aspect);
                focus=new Vector3(Mathf.Clamp(pos.x,-edge,edge),rim==1?12.45f:rim==2?7.35f:1.98f,60);
                lookAt=pos+new Vector3(.75f,.35f,(60-pos.z)*.45f);
                pitch=42;range=11;
            }
            else if(State==Area.Room)
            {
                focus=new Vector3(P("RM").x,2.15f,P("RM").z);
                lookAt=pos+new Vector3(.8f,.8f,0);
            }
            else if(State==Area.Road)
            {
                focus=roadView.FixedFocus(Learned);
                size=roadView.Size;
            }
            else if(State==Area.Return)
                roadView.ReturnFrame(pos,out focus,out size);
            var rot=Quaternion.Euler(pitch*k,90*k,0);
            float dist=Mathf.Lerp(28,range,k);
            v.orthographic=k==0;
            v.orthographicSize=size;
            v.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Lerp(size,4.65f,k)/dist);
            v.transform.SetPositionAndRotation(Vector3.Lerp(focus,lookAt,k)-rot*Vector3.forward*dist,rot);
            v.farClipPlane=48;
            if(leaving>0)
            {
                float track=Mathf.SmoothStep(0,1,exitPhase);
                var target=RoomDoor.position+Vector3.up*1.15f;
                var face=Quaternion.Euler(0,90,0);
                var angle=Quaternion.Slerp(rot,face,track);
                var aim=Vector3.Lerp(lookAt,target,track);
                float distance=Mathf.Lerp(dist,1f,track*track);
                v.transform.SetPositionAndRotation(aim-angle*Vector3.forward*distance,angle);
                Art.localPosition+=Vector3.up*(.05f*Mathf.Abs(Mathf.Sin(exitPhase*3*Mathf.PI)));
            }
            if(State==Area.Room)
            {
                // The camera turns from +Z to +X. Keep the farthest floor
                // corner and the wall trim, but clip the road beyond the room,
                // including while moving in for the final doorway shot.
                var floor=Motor.ground.bounds;
                var corner=new Vector3(floor.max.x,floor.min.y,floor.max.z);
                v.farClipPlane=Mathf.Max(2,v.transform.InverseTransformPoint(corner).z+.6f);
            }
            if(entering>0)
            {
                float zoom=Mathf.SmoothStep(0,1,1-entering/.48f);
                var close=Quaternion.Euler(69,90,0);
                v.transform.SetPositionAndRotation(
                    Vector3.Lerp(v.transform.position,P("F-IN")-close*Vector3.forward*1.8f,zoom),
                    Quaternion.Slerp(rot,close,zoom));
            }
            passageView.ShowOpening(State==Area.Road && !Learned && panelAngle!=0);
            if(Crossing)
            {
                passageView.Frame(CrossingProgress,side=="L",focus,pos,P("RM"),size,
                    Mathf.Max(5.10f,6.5f/v.aspect));
                // A small footfall on the paper puppet. Its collider stays on the floor.
                float stride=Mathf.Sin(Mathf.PI*10*CrossingProgress);
                Art.localPosition+=Vector3.up*(.052f*stride*stride);
                Art.localRotation=artIdleRotation*Quaternion.Euler(0,0,3*stride);
            }
            else
            {
                passageView.Hide();
                if(!holdingPanel) Art.localRotation=artIdleRotation;
            }
        }

        string Hint(float gapWidth)
        {
            if(State==Area.Basket) return Inside.Hint;
            if(SightActive)
            {
                if(State==Area.Road && !Learned)
                {
                    if(MountainFound) return AtPanel ? "按住 W + F 推山   ·   自动关眼" : "中峰两端可推动   ·   V 关眼后靠近握点";
                    if(sight.Touching) return $"保持光圈覆盖   ·   探测中  {ScanProgress:P0}";
                }
                return "移动鼠标探查   ·   光圈停留显形   ·   V 关眼";
            }
            if(State==Area.Room)
            {
                if(leaving>0) return "走出教学房";
                if(!Learned) return Mathf.Abs(Hero.position.x-P("NPC").x)>1.6f ? "A / D 靠近紫衣师傅" : "F 交谈   ·   学习切维";
                if(Motor.Turning) return "切换视角";
                if(!Tried) return talk>0 ? "师傅：换个方向看这出戏。   E 展开房间" : "E   亲手展开房间";
                if(!Motor.InDepth) return "E  再次展开房间";
                if(AtRoomDoor) return "F  开门出山";
                return "W / S 前后走，A / D 横移   ·   走到朱红门前";
            }
            if(State==Area.Return) return revealed>0 ? "假饭现形   ·   石头和蛤蟆" : "向右前往松林坡   ·   切到 3D 后按 W 前进";
            if(entering>0) return "进入饭篮";
            if(Crossing) return "按住 W 走入幕后   ·   松开停步   ·   S 退回";
            if(!Learned)
            {
                bool fits=gapWidth>=2*Motor.radius;
                if(!MountainFound && !AtPanel) return "A / D 移动   ·   V 开启火眼金睛，用鼠标检查山景";
                if(!AtPanel) return fits ? "走到山缝前，按住 W 入幕" : "A / D 走到金色山片任一端";
                string end=Gap=="L" ? "左" : "右";
                if(!fits) return $"按住 W + F  推动{end}端   ·   松手即停";
                if(holdingPanel) return $"{end}缝已够宽   ·   松开 F，按住 W 走入";
                return $"按住 W  走入{end}缝"+(FullyOpen ? "" : "   ·   W + F  继续推");
            }
            if(!Motor.InDepth) return "E  切至三维，从侧面看篮口";
            if(AtBasket) return "F  进入饭篮";
            if(Mathf.Abs(Hero.position.x-P("BOWL").x)<1.2f)
                return Hero.position.z>P("BOWL").z ? "D 向右对准篮口，再按 F" : "A 向左对准篮口，再按 F";
            return "W / S 靠近饭篮，D 向右对准篮口";
        }

        void OnGUI()
        {
            if(!hud || pine.enabled || Parts==null) return;
            if(label==null) label=new GUIStyle{font=font,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
            float s=Mathf.Min(Screen.width/1152f,Screen.height/648f);
            var old=GUI.matrix;
            GUI.matrix=Matrix4x4.Scale(Vector3.one*s);
            float w=Screen.width/s,h=Screen.height/s;
            void Bar(float x,float y,float width,string t,int size)
            {
                var r=new Rect(x,y,width,42);
                GUI.color=new Color(.055f,.13f,.17f,.93f);
                GUI.DrawTexture(r,Texture2D.whiteTexture);
                GUI.color=Color.white;
                label.fontSize=size;
                GUI.Label(r,t,label);
            }
            bool b=State==Area.Basket;
            string area=b?"篮内  "+Inside.Layer+" / 3":State==Area.Room?"幕后教学房":State==Area.Return?"出篮":"旋山入幕";
            if(!Crossing)
            {
                Bar(18,18,280,"L02-20    "+area+"    "+((b?Inside.Depth:Motor.InDepth)?"3D":"2D"),19);
                string vision=State==Area.Return ? "E 切维" :
                    SightActive ? (Learned ? "V 关眼后可切维" : "V 关眼") :
                    Learned ? "V 开眼    E 切维" : "V 火眼金睛";
                Bar(w-467,18,449,b ? $"生命 {Inside.HP}     剩敌 {Inside.Remaining}     八戒 {(Inside.Reward?"已获":"未获")}     J 挥棒" :
                    $"空格 跳跃    {vision}    F 交互    H 提示    R 重试",16);
            }
            float width=State==Area.Road && !Learned ? GapWidth(Gap,out _,out _) : 0;
            Bar(w/2-329,h-65,658,Hint(width),20);
            if(AtPanel && width>0)
            {
                float fill=Mathf.Clamp01(width/(2*Motor.radius));
                GUI.color=fill>=1 ? new Color(.38f,.92f,.71f) : new Color(1f,.72f,.34f);
                GUI.DrawTexture(new Rect(w/2-329,h-27,658*fill,4),Texture2D.whiteTexture);
                GUI.color=Color.white;
            }
            GUI.matrix=old;
        }
    }
}
