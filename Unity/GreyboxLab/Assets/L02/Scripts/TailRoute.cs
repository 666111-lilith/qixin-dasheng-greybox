using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiteTiger
{
    // Optional scene extension. MountainBasket and PineSlope keep their own routes,
    // inputs, camera and pickups up to the last four units before E01.
    [DefaultExecutionOrder(100)]
    public sealed partial class TailRoute : MonoBehaviour
    {
        public MountainBasket entry;
        public string[] ids;
        public Transform[] objects;
        public bool startAtCreek = true;
        [NonSerialized] public ThreeEncounters opening;
        public bool Meeting => meeting;
        public PineSlope Pine => entry.pine;
        public SlopeMotor Motor => Pine.player;
        Vector3 Feet => Motor.transform.position;
        readonly Dictionary<string,Transform> map = new Dictionary<string,Transform>();
        public Transform T(string id) => map[id];
        public bool Active => isActiveAndEnabled && fog!=null && Pine.enabled && Feet.x>=26f;
        public bool Found {get; private set;}
        public bool BridgeOpen => angle>=1;
        public bool Key {get; private set;}
        public bool InRoom => fog.Inside;
        public bool Solid => fog.Solid;
        public bool Gripping => fog.Gripping;
        public bool Reward => fog.Reward;
        public bool Trust {get; private set;}
        public bool Landed {get; private set;}
        public bool CardLit => Trust && !Landed && !Motor.Turning && Motor.Grounded &&
                               Feet.x>=90.9f && Feet.x<=CliffEdge;

        const float CliffEdge=92.4f, FarBank=100.4f, FullCharge=.85f, FallLimit=-1.65f;
        bool Charged => charge>=FullCharge-1e-5f;

        TailFog fog;
        MountainSight lens;
        float elapsed, angle, reveal, pan, charge, flight, eventTime, swing, toast;
        bool scanning, unlocked, crossed, charging, flying, meeting, showHud=true;
        Vector3 takeOff, approach;
        Quaternion armRest, staffRest;
        float liftLow;
        string message;
        int checkpoint;
        readonly int[] supports={56,57,62,632,633,634};
        readonly Dictionary<int,BoxCollider> slabs=new Dictionary<int,BoxCollider>();
        static readonly string[] unfold={"56","57","58L","58R","59","62","63C2","63C3","63C4","65","68L","68R","68B","85"};

        void Start()
        {
            for(int i=0;i<ids.Length;i++) map.Add(ids[i],objects[i]);
            foreach(int id in supports)
                slabs[id]=T(id>=632 ? "63C"+(id-630) : id.ToString()).GetComponent<BoxCollider>();
            liftLow=T("56").position.y;
            armRest=T("ARM").localRotation;
            staffRest=Pine.staff.localRotation;
            lens=Pine.view.GetComponent<MountainSight>();
            fog=new TailFog(T,Motor);
            Motor.tail=this;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},22);
            ResetProgress();
            if(startAtCreek) Begin();
        }

        void Update()
        {
            if(Input.GetKeyDown(KeyCode.F1))
            {
                if(opening) opening.Begin();
                else StartAtMountain();
            }
            // F2 belongs only to the standalone creek test scene.
            if(!opening && Input.GetKeyDown(KeyCode.F2)) Begin();
        }

        public void StartAtMountain()
        {
            ResetProgress();
            entry.Restart();
        }

        void ResetProgress()
        {
            Key=Found=Trust=Landed=crossed=unlocked=false;
            checkpoint=0;
            elapsed=reveal=angle=pan=0;
            fog.Reset(false);
            ClearAction();
            ApplyBridge();
            AdvanceLift(0);
            Forms(0);
        }

        void ClearAction()
        {
            charging=flying=meeting=scanning=false;
            eventTime=flight=charge=toast=swing=0;
            T("ARM").localRotation=armRest;
            Pine.staff.localRotation=staffRest;
            Pine.staff.parent.localRotation=Quaternion.identity;
            lens.Close();
        }

        public void Begin()
        {
            entry.StartAtCreek();
            ResetProgress();
            Motor.Place(T("CP-S").position,false);
            Frame();
        }

        public void Retry()
        {
            ClearAction();
            fog.Reset(true);
            reveal=Found ? 1:0;
            // Do not invalidate a crossing already completed at the right bank.
            unlocked=Key;
            angle=pan=Key ? 1:0;
            crossed=Key;
            ApplyBridge();
            Motor.Place(T(checkpoint==3?"CP-B":checkpoint==2?"CP-O":checkpoint==1?"CP-F":"CP-S").position,false);
            Notify(checkpoint==3?"回到老巢战前":"回到区域起点");
            Frame();
        }

        public void Drive()
        {
            if(Input.GetKeyDown(KeyCode.H)) showHud=!showHud;
            if(Input.GetKeyDown(KeyCode.R)){ Retry(); return; }
            var move=new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Tick(Mathf.Min(.05f,Time.deltaTime),move,Input.GetKeyDown(KeyCode.F),
                Input.GetKeyDown(KeyCode.E),Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),
                Input.GetKeyDown(KeyCode.V),Pine.view.ScreenToViewportPoint(Input.mousePosition),Input.GetKeyDown(KeyCode.J));
        }

        // Horizontal movement and support are separate. Never extend the single G01 plane
        // across either void. Read actual platform spans independently of their flat art.
        public float Constrain(Vector3 p,int axis,float next)
        {
            float r=Motor.radius;
            if(InRoom)
            {
                var floor=T("67").position;
                return axis==0 ? Mathf.Clamp(next,floor.x-6+r,floor.x+6-r)
                    : Mathf.Clamp(next,floor.z-4+r,floor.z+4-r);
            }
            if(axis==2)
            {
                // A held landing input must not carry a new player over the back lip.
                if(Motor.Support==57 && next>p.z) next=Mathf.Min(next,T("57").position.z+.9f-r);
                if(Found && p.y+Motor.height>3.82f && p.y<6.32f &&
                   (Mathf.Abs(p.x-T("58L").position.x)<.25f+r || Mathf.Abs(p.x-T("58R").position.x)<.25f+r))
                {
                    if(p.z<=.4f-r) next=Mathf.Min(next,.4f-r);
                    if(p.z>=2.2f+r) next=Mathf.Max(next,2.2f+r);
                }
                return Mathf.Clamp(next,-4.3428f+r,4.3428f-r);
            }
            float edge=BridgeOpen?120.4f:42;
            next=Mathf.Min(next,edge-r);
            if(Motor.InDepth && Found && p.y+Motor.height>3.82f && p.y<6.32f && p.z>.4f-r && p.z<2.2f+r)
            {
                // Side walls leave a 2.2 U throat, open toward the lift.
                if(p.x>34.9f && p.x<37.1f) next=Mathf.Clamp(next,34.9f+r,37.1f-r);
                else if(p.x<=34.4f-r) next=Mathf.Min(next,34.4f-r);
                else if(p.x>=37.6f+r) next=Mathf.Max(next,37.6f+r);
            }
            return next;
        }

        public int Surface(Vector3 p,out float top)
        {
            if(InRoom){top=T("67").position.y;return -1;}
            bool creek=p.x>42 && p.x<49.5f;
            bool cliff=p.x>CliffEdge && p.x<FarBank;
            top=creek || cliff ? -30 : 0;
            int result=-1;
            if(creek && BridgeOpen && (!Motor.InDepth || Mathf.Abs(p.z-T("60").position.z)<=.90f))
            {
                float t=(p.x-42)/7.5f;
                float arch=6*t*(1-t);
                if(Motor.Support==60 || (Motor.Grounded && p.y>=arch-.26f) || p.y>=arch-.001f)
                { top=arch; result=60; }
            }
            foreach(int id in supports)
            {
                if((id==57 && (!Found || !Motor.InDepth)) || (id>=632 && !Solid)) continue;
                var slab=slabs[id];
                var q=slab.transform.position;
                if(q.y<=top || q.y>p.y+.001f) continue;
                if(Mathf.Abs(p.x-q.x)>=slab.size.x*.5f+Motor.radius-.001f) continue;
                if(Motor.InDepth && Mathf.Abs(p.z-q.z)>=slab.size.z*.5f+Motor.radius-.001f) continue;
                top=q.y;
                result=id;
            }
            return result;
        }


        void AdvanceLift(float dt)
        {
            elapsed+=dt;
            float phase=elapsed%5.2f;
            float progress=phase<.8f?0:phase<2.6f?(phase-.8f)/1.8f:phase<3.4f?1:1-(phase-3.4f)/1.8f;
            var lift=T("56");
            var p=lift.position;
            float y=Mathf.SmoothStep(liftLow,liftLow+1.45f,progress);
            if(Motor.Support==56) Motor.transform.position+=Vector3.up*(y-p.y);
            lift.position=new Vector3(p.x,y,p.z);
        }

        void ApplyBridge()
        {
            T("60").localRotation=Quaternion.Euler(0,Mathf.SmoothStep(-90,0,angle),0);
            T("59").localRotation=Quaternion.Euler(0,0,angle*-60);
        }

        void Inspect(float dt, Vector2 cursor)
        {
            Vector3 point=Pine.view.WorldToViewportPoint(T("59").position+Vector3.up*.25f);
            var delta=cursor-new Vector2(point.x,point.y);
            delta.x*=Pine.view.aspect;
            bool hit=point.z>0 && MountainSight.InView(point) && MountainSight.InView(cursor) &&
                     delta.sqrMagnitude<=MountainSight.Radius*MountainSight.Radius;
            if(!Found)
            {
                reveal=MountainSight.Advance(reveal,hit,dt);
                if(reveal>=1){Found=true;Notify("已发现槽内开关，关闭火眼金睛后仍可见");}
            }
            lens.PointLens(cursor,hit?reveal:0);
        }

        bool CanPull
        {
            get{
                Vector3 d=Feet-T("59").position;
                return Motor.Support==57 && !Motor.Turning && d.x*d.x+d.z*d.z<.85f*.85f;
            }
        }
        void Meet(float dt)
        {
            eventTime+=dt;
            float t=Mathf.Clamp01(eventTime/1.45f);
            var target=T("79").position+new Vector3(-.68f,0,-.16f);
            Motor.transform.position=Vector3.Lerp(approach,target,Mathf.SmoothStep(0,1,t*2));
            float rise=Mathf.Sin(t*Mathf.PI);
            T("ARM").localRotation=armRest*Quaternion.Euler(0,0,-64*rise);
            Pine.staff.parent.localRotation=Quaternion.Euler(0,0,-38*rise);
            if(t<1) return;
            Motor.Place(target,Motor.InDepth);
            T("ARM").localRotation=armRest;
            Pine.staff.parent.localRotation=Quaternion.identity;
            meeting=false;
            Trust=true;
            Notify("唐僧停咒，扶起悟空    ·    获得「唐僧的信任」");
        }

        void Leap(float dt)
        {
            // Do not hand a failed jump back to the free air controller. Its
            // horizontal movement could carry a falling player under the far lip.
            flight+=dt;
            float range=Charged?10:Mathf.Lerp(4.4f,7.8f,charge/FullCharge);
            bool canLand=Charged && takeOff.x+range>=FarBank+Motor.radius;
            float t=canLand?Mathf.Min(1,flight):flight;
            var p=takeOff+new Vector3(range*Mathf.Min(1,t),13*t*(1-t),0);
            Motor.transform.position=p;
            Motor.shadow.gameObject.SetActive(false);
            if(!canLand || t<1) return;
            flying=false;
            charge=0;
            Landed=true;
            checkpoint=3;
            Motor.Land(p);
            Notify("抵达老巢    ·    已记录战前重试点");
        }

        void Notify(string value){ message=value;toast=2.4f; }

        public void Tick(float dt,Vector2 move,bool use=false,bool turn=false,bool jump=false,
            bool hold=false,bool eye=false,Vector2? pointer=null,bool strike=false)
        {
            toast=Mathf.Max(0,toast-dt);
            float step=dt*(Motor.Turning || turn ? .2f : 1);
            AdvanceLift(step);
            if(unlocked && !BridgeOpen)
            {
                angle=Mathf.Min(1,angle+step/1.15f);
                ApplyBridge();
            }
            if(BridgeOpen) pan=Mathf.Min(1,pan+dt/.85f);
            if(flying)
            {
                Leap(Motor.LeapStep(dt,turn));
                if(Feet.y<FallLimit) Retry();
                else Frame();
                return;
            }
            if(meeting){Meet(dt);Frame();return;}
            if(charging || (CardLit && jump))
            {
                charging=true;
                if(hold) charge=Mathf.Min(FullCharge,charge+dt);
                else
                {
                    takeOff=Feet;
                    charging=false;
                    flying=true;
                    flight=0;
                    Motor.Place(takeOff,Motor.InDepth,-2);
                }
                Frame();
                return;
            }

            bool blocked=scanning;
            if(eye && !Motor.Turning && !InRoom && Feet.x>=26.5f && Feet.x<42)
            {
                scanning=!scanning;
                if(scanning) lens.enabled=true;
            }
            blocked|=scanning;
            bool attack=strike && !Motor.Turning && !Gripping && !fog.Busy && swing<=0;
            bool pull=use && CanPull && !unlocked;
            if(scanning && (pull || Motor.WillJump(jump) || attack || Feet.x>=42 || Feet.x<26.5f)) scanning=false;
            if(!scanning && lens.enabled){lens.Close();if(!Found) reveal=0;}
            if(attack) swing=.26f;
            swing=Mathf.Max(0,swing-dt);
            Pine.staff.localRotation=staffRest*Quaternion.Euler(0,0,-105*Mathf.Sin(Mathf.PI*swing/.26f));
            turn=turn && !blocked && swing<=0;
            if(pull) unlocked=true;
            if(!fog.Tick(dt,move,use,turn,jump,hold))
                Motor.Tick(dt,move*(scanning ? .2f : 1),turn,jump,hold);

            if(!InRoom)
            {
                var p=Feet;
                if(p.y < FallLimit){Retry();return;}
                if(Motor.Support==60) crossed=true;
                if(crossed && !Key && p.x>=49.5f && Motor.Grounded)
                {
                    Key=true;
                    Notify("踏上右岸    ·    获得白骨钥匙");
                }
                if(Key && Motor.Grounded)
                {
                    if(p.x>=60) checkpoint=Mathf.Max(checkpoint,1);
                    if(p.x>=80.4f) checkpoint=Mathf.Max(checkpoint,2);
                    if(p.x>=83.4f && !Trust && !Motor.Turning)
                    {
                        meeting=true;
                        approach=p;
                        eventTime=0;
                    }
                }
            }
            Frame();
            if(scanning){Inspect(dt,pointer??new Vector2(-2,-2));Forms(Motor.AngleBlend);}
        }
    }
}
