using UnityEngine;
using Step=WhiteTiger.EncounterGuide.Step;
using Miss=WhiteTiger.EncounterGuide.Miss;

namespace WhiteTiger
{
    // D27/D40. Three beats on the way out, one handoff to the exploration route.
    // The cast uses the existing scene anchors. No traversal ticks run on the cuts.
    [DefaultExecutionOrder(200)]
    public sealed class ThreeEncounters : MonoBehaviour
    {
        public TailRoute route;
        public string[] ids;
        public Transform[] objects;
        public enum Phase { Search, Escape, Accusation, Spell, Return, Exploration }
        public Phase State {get;private set;}
        public int Index {get;private set;}
        public int Seen {get;private set;}
        public int Fallen {get;private set;}
        public bool Ready {get;private set;}
        public float Progress {get;private set;}
        public bool Identified => (Seen & (1<<Index))!=0;
        public bool Eye => State==Phase.Search && lens.enabled;
        public Camera View => route.Pine.view;
        public Transform Mask => masks[Index];
        public Transform Part(string id) => objects[System.Array.IndexOf(ids,id)];
        MountainBasket Road => route.entry;
        Transform Hero => route.Motor.transform;
        Transform Staff => route.Pine.staff;
        Transform Body => Staff.parent;
        Transform Bowl => Road.Parts["BOWL"];
        Transform Bone => bones[Index];
        Transform Tang => route.T("79");
        Transform Pig => route.T("80");
        Transform Arm => route.T("ARM");
        Transform[] masks,bones;
        Vector3[] feet;
        Vector3 bodyOrigin,tangEnd,pigEnd;
        Quaternion staffRest,armRest;
        MountainSight lens;
        float age,vertical,swing,stride;
        bool hud=true;
        public EncounterGuide Guide {get;} = new EncounterGuide();
        Font font;
        GUIStyle type;
        static readonly string[] chapter={"壹    少女送饭","贰    老妇寻女","叁    老翁寻亲"};
        static readonly string[] lines={"少女    长老，走了这么远，吃些斋饭吧。","老妇    我女儿来送饭，怎么还没回来？","老翁    你们可见过我那老妻和女儿？"};
        static readonly string[] refusal={"唐僧    她好心送饭，怎能下此重手！","唐僧    又是一条人命！你还说是妖怪？","唐僧    悟空，住手！"};
        const float Impact=.135f,Attack=.29f;
        float Left => Index==1 ? 49.72f : feet[Index].x-5.15f;
        bool InReach => feet[Index].x-Hero.position.x<=1.86f;
        bool CloseEnough => InReach && Hero.position.y<=0;

        Step Needed
        {
            get
            {
                if(swing>0) return Step.Recover;
                if(!Identified) return !Eye ? Step.Open : Progress>0 ? Step.Hold : Step.Aim;
                if(!InReach) return Step.Approach;
                return CloseEnough ? Step.Strike : Step.Land;
            }
        }

        void Start()
        {
            route.opening=this;
            lens=View.GetComponent<MountainSight>();
            masks=new[]{Road.Parts["GIRL"],route.T("54"),route.T("78")};
            bones=new[]{Part("BONE1"),Part("BONE2"),Part("BONE3")};
            feet=System.Array.ConvertAll(masks,t=>t.position);
            bodyOrigin=Body.localPosition;
            staffRest=Staff.localRotation;
            tangEnd=Tang.position;
            pigEnd=Pig.position;
            armRest=Arm.localRotation;
            font=Font.CreateDynamicFontFromOSFont(new[]{"Microsoft YaHei","SimHei","Arial"},22);
            Ready=true;
            Begin();
        }

        public void Begin()
        {
            Road.enabled=false;
            route.StartAtMountain();
            Seen=Fallen=Index=0;
            hud=true;
            Body.gameObject.SetActive(true);
            Pig.localRotation=Quaternion.identity;
            for(int i=0;i<3;i++)
            {
                masks[i].SetPositionAndRotation(feet[i],Quaternion.identity);
                bones[i].gameObject.SetActive(false);
            }
            Part("GHOST").gameObject.SetActive(false);
            Part("BAND").gameObject.SetActive(false);
            Part("GIFT").position=feet[0];
            Part("GIFT").gameObject.SetActive(true);
            Bowl.gameObject.SetActive(false);
            Search();
        }

        void Party()
        {
            // The creek is impassable on this pass. Keep everyone on the bank.
            var x=feet[Index].x;
            bool first=Index==0,last=Index==2;
            Tang.position=last ? tangEnd : new Vector3(x+(first?-5.78f:1.48f),0,.14f);
            Pig.position=last ? pigEnd : new Vector3(x+(first?-6.92f:2.64f),0,.38f);
            Part("SHA").position=new Vector3(x+(first?-8.2f:last?-5.93f:3.98f),0,.75f);
            Part("HORSE").position=new Vector3(x+(first?-9.98f:last?-7.72f:5.75f),0,1.2f);
            Arm.localRotation=armRest;
        }

        void Search()
        {
            State=Phase.Search;
            age=swing=vertical=stride=0;
            Progress=Identified ? 1 : 0;
            lens.Close();
            Party();
            route.Motor.Place(new Vector3(feet[Index].x-(Index==1?3.28f:4.22f),0,-2.4f),false);
            route.Motor.shadow.gameObject.SetActive(false);
            Body.localPosition=bodyOrigin;
            Body.localRotation=Quaternion.identity;
            Staff.localRotation=staffRest;
            Bone.position=feet[Index]+Vector3.back*.12f;
            Bone.gameObject.SetActive(Identified);
            Guide.Reset();
            Guide.Observe(Needed,Index,Eye,0);
            Frame();
        }

        void Frame()
        {
            float x=feet[Index].x+(Index==0?-4.43f:Index==1?1.37f:-2.14f);
            View.transform.SetPositionAndRotation(new Vector3(x,1.85f,-28),Quaternion.identity);
            View.orthographic=true;
            View.orthographicSize=Mathf.Max(3.54f,(Index==1?6.63f:7.21f)/View.aspect);
        }

        void Update()
        {
            if(State==Phase.Exploration) return;
            if(Input.GetKeyDown(KeyCode.H))
            {
                hud=!hud;
                if(hud && State==Phase.Search) Guide.Observe(Needed,Index,Eye,0,Miss.Retry);
            }
            if(Input.GetKeyDown(KeyCode.R) && State==Phase.Search){ Retry();return; }
            Tick(Mathf.Min(.05f,Time.deltaTime),(Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                Input.GetKeyDown(KeyCode.V),View.ScreenToViewportPoint(Input.mousePosition),Input.GetKeyDown(KeyCode.J),
                Input.GetKeyDown(KeyCode.Space),Input.GetKey(KeyCode.Space),
                Input.GetKeyDown(KeyCode.E) || Input.GetKeyDown(KeyCode.F));
        }

        public void UpdateFreeze()
        {
            if(State!=Phase.Exploration) return;
            var ghost=Part("GHOST").gameObject;
            // Hold the kneeling impression until the returning player reaches it.
            bool waiting=!route.Trust && (!route.Meeting || Hero.position.x<ghost.transform.position.x-.15f);
            if(ghost.activeSelf!=waiting) ghost.SetActive(waiting);
            if(waiting && !route.Meeting) Arm.localRotation=armRest*Quaternion.Euler(0,0,-93);
        }

        public void Retry()
        {
            if(State!=Phase.Search) return;
            Search();
            Guide.Observe(Needed,Index,Eye,0,Miss.Retry);
        }

        void CloseEye()
        {
            lens.Close();
            if(!Identified) Progress=0;
        }

        void Scan(float dt,Vector2 mouse)
        {
            if(!Identified)
            {
                Vector2 p=View.WorldToViewportPoint(feet[Index]+Vector3.up*.86f);
                var delta=mouse-p;
                // Screen circle against the torso and head, in fractions of screen height.
                float span=2*View.orthographicSize;
                var edge=new Vector2(Mathf.Max(0,Mathf.Abs(delta.x)*View.aspect-.24f/span),
                                     Mathf.Max(0,Mathf.Abs(delta.y)-.65f/span));
                bool inside=MountainSight.InView(mouse) &&
                            edge.sqrMagnitude<=MountainSight.Radius*MountainSight.Radius;
                Progress=MountainSight.Advance(Progress,inside,dt);
                if(Progress>=1)
                {
                    Seen|=1<<Index;
                    Bone.gameObject.SetActive(true);
                }
            }
            lens.PointLens(mouse,Progress);
        }

        public void Tick(float dt,float move=0,bool eye=false,Vector2? pointer=null,bool hit=false,
                         bool jump=false,bool hold=false,bool other=false)
        {
            if(State==Phase.Exploration) return;
            age+=dt;
            if(State==Phase.Return)
            {
                // The V prompt is already on screen. Transfer this press exactly
                // once, even when the player acts during the return caption.
                if(eye || age>=1.50f)
                {
                    Guide.Reset();
                    State=Phase.Exploration;
                    Road.enabled=true;
                    if(eye) Road.Tick(dt,Vector2.zero,eye:true,pointer:pointer);
                }
                return;
            }
            Frame();
            if(State!=Phase.Search){Perform(dt);return;}
            Miss mistake=other ? Miss.WrongKey : Miss.None;
            bool covering=Eye && Progress>0 && !Identified;
            if(eye && swing<=0)
            {
                if(Eye)
                {
                    if(!Identified) mistake=Miss.Closed;
                    CloseEye();
                }
                else lens.enabled=true;
            }
            if(Eye)
            {
                Scan(dt,pointer??new Vector2(-1,-1));
                if(covering && Progress==0) mistake=Miss.Lost;
            }
            var pos=Hero.position;
            if(jump && pos.y<=0)
            {
                if(Eye && !Identified) mistake=Miss.Jumped;
                CloseEye();
                vertical=route.Motor.jumpSpeed;
            }
            float speed=route.Motor.speed*(Eye?.2f:1);
            pos.x=Mathf.Clamp(pos.x+move*dt*speed,Left,feet[Index].x-1.05f);
            vertical-=route.Motor.gravity*dt*(vertical>0 && !hold ? 2.7f:1);
            pos.y=Mathf.Max(0,pos.y+vertical*dt);
            if(pos.y==0) vertical=0;
            stride+=dt*speed*2.25f;
            Body.localPosition=bodyOrigin+Vector3.up*(pos.y==0 ? .05f*Mathf.Abs(move*Mathf.Sin(stride)) : 0);
            Hero.position=pos;
            if(hit && swing<=0)
            {
                CloseEye();
                if(Identified && CloseEnough)
                {
                    State=Phase.Escape;
                    Guide.Reset();
                    age=swing=0;
                    Body.localPosition=bodyOrigin;
                    return;
                }
                mistake=!Identified ? Miss.Early : !InReach ? Miss.Far : Miss.Air;
                swing=Attack;
            }
            swing=Mathf.Max(0,swing-dt);
            Guide.Observe(Needed,Index,Eye,dt,mistake);
            Staff.localRotation=staffRest*Quaternion.Euler(0,0,-105*Mathf.Sin(Mathf.PI*swing/Attack));
        }

        void Perform(float dt)
        {
            var pos=Hero.position;
            pos.y=Mathf.Max(0,pos.y-dt*6);
            Hero.position=pos;
            Staff.localRotation=staffRest*Quaternion.Euler(0,0,-105*Mathf.Sin(Mathf.PI*Mathf.Clamp01(age/Attack)));
            if(age<Impact) return;
            Fallen|=1<<Index;
            float t=age-Impact;
            float fall=Mathf.SmoothStep(0,1,t/.49f);
            Mask.SetPositionAndRotation(feet[Index]+new Vector3(-.55f,.4f,0)*fall,Quaternion.Euler(0,0,-90*fall));
            if(Index==0)
            {
                Part("GIFT").gameObject.SetActive(false);
                Bowl.gameObject.SetActive(true);
            }
            float leap=Mathf.Clamp01(t/.92f);
            Bone.position=feet[Index]+new Vector3(2.6f*leap,leap*(6.85f-2.2f*leap),-.16f);
            if(leap>=1) Bone.gameObject.SetActive(false);
            if(Index<2)
            {
                Arm.localRotation=armRest*Quaternion.Euler(0,0,73*Mathf.Sin(Mathf.PI*Mathf.Clamp01(t/1.7f)));
                if(age>=1.95f){Index++;Search();}
                return;
            }
            if(age<1.25f) return;
            State=Phase.Accusation;
            float speak=Mathf.Clamp01((age-1.25f)/1.6f);
            Pig.position=pigEnd+Vector3.left*(.6f*Mathf.SmoothStep(0,1,speak*3));
            Pig.localRotation=Quaternion.Euler(0,0,10*Mathf.Sin(Mathf.PI*speak));
            if(age<2.85f) return;
            State=Phase.Spell;
            float chant=age-2.85f;
            Arm.localRotation=armRest*Quaternion.Euler(0,0,-93*Mathf.SmoothStep(0,1,chant/.3f));
            var band=Part("BAND");
            band.gameObject.SetActive(true);
            bool kneel=chant>=.48f;
            Body.gameObject.SetActive(!kneel);
            var shadow=Part("GHOST");
            shadow.position=pos;
            shadow.gameObject.SetActive(kneel);
            band.position=pos+new Vector3(0,kneel?1.08f:1.20f,-.11f);
            band.localScale=Vector3.one*(chant<1 ? .96f+.19f*Mathf.Sin(chant*24) : 1);
            if(age<4.4f) return;
            band.gameObject.SetActive(false);
            Body.gameObject.SetActive(true);
            // D76: return directly to the fixed mountain frame. No basket preview.
            State=Phase.Return;
            Guide.Observe(Step.Mountain,Index,false,0);
            age=0;
            Road.Restart();
            route.Motor.Place(Road.Parts["IN-R"].position,false);
            Road.Display();
        }


        public string Line
        {
            get
            {
                if(State==Phase.Return) return "时光凝住了。悟空已回到少女送饭的山前。";
                if(State==Phase.Spell) return age<3.87f?"唐僧默念紧箍咒，悟空抱头跪下。":"一切定格。";
                if(State==Phase.Accusation) return "八戒    师父，那骷髅准是猴哥变出来唬您的！";
                if(State==Phase.Escape) return age<.75f?"悟空    哪里走！":refusal[Index];
                return Identified?"悟空看见了白骨，唐僧眼里却仍是凡人。":lines[Index];
            }
        }

        public string Hint => Guide.Key.Length==0 ? Guide.Heading : Guide.Key+"  "+Guide.Heading;

        public string Title => State==Phase.Return ? "回场    旋山入幕":"去程    /    "+chapter[Index];
        public float Fade
        {
            get
            {
                if(State==Phase.Search || State==Phase.Return) return Mathf.Clamp01(1-age/.24f);
                return Mathf.InverseLerp(Index<2?1.7f:4.12f,Index<2?1.95f:4.4f,age);
            }
        }

        // Share the layout with the player-camera recorder. A null string is a filled rectangle.
        public void DrawOverlay(float w,float h,System.Action<Rect,Color,string,int> draw)
        {
            if(!Ready || State==Phase.Exploration) return;
            var gold=new Color(1,.84f,.5f);
            var ink=new Color(.045f,.105f,.15f,.94f);
            var mint=new Color(.54f,.93f,.83f);
            var soft=new Color(.84f,.9f,.92f);
            void Fill(Rect box,Color c)=>draw(box,c,null,0);
            void Bar(Rect box,string text,int size,Color color)
            {
                Fill(box,ink);
                draw(box,color,text,size);
            }
            if(hud)
            {
                Bar(new Rect(24,22,254,44),Title,21,gold);
                if(State==Phase.Search) Bar(new Rect(w-354,22,330,44),"空格  跳跃     R  本遇重试     H  隐藏提示",16,soft);
                if(Guide.Visible)
                {
                    bool hold=Guide.Current==Step.Hold;
                    bool key=Guide.Key.Length!=0;
                    float width=Guide.Full || key ? 472 : 344;
                    float x=(w-width)*.5f,y=78;
                    float height=Guide.Full ? 110 : 62;
                    Fill(new Rect(x,y,width,height),ink);
                    if(key)
                    {
                        var cap=new Rect(x+22,y+12,66,38);
                        Fill(cap,gold);
                        draw(cap,ink,Guide.Key,24);
                    }
                    float inset=key?88:0;
                    string action=hold ? Guide.Heading+"    "+Mathf.FloorToInt(Progress*100)+"%" : Guide.Heading;
                    draw(new Rect(x+inset,y+6,width-inset,50),hold?mint:Color.white,action,24);
                    if(Guide.Full)
                    {
                        draw(new Rect(x,y+54,width,33),soft,Guide.Detail,18);
                        for(int i=1;i<=4;i++)
                        {
                            var dash=new Rect(x+20+110*(i-1),y+96,102,4);
                            Fill(dash,i<Guide.Number?mint:i==Guide.Number?gold:new Color(.21f,.31f,.35f));
                        }
                    }
                    if(hold) Fill(new Rect(x,y+height-4,width*Progress,4),mint);
                }
            }
            Bar(new Rect(w*.5f-322,h-77,644,44),Line,22,Color.white);
            if(Fade>0) Fill(new Rect(0,0,w,h),new Color(.035f,.075f,.13f,Fade));
        }

        void DrawPart(Rect area,Color tint,string text,int size)
        {
            if(text==null)
            {
                GUI.color=tint;
                GUI.DrawTexture(area,Texture2D.whiteTexture);
                return;
            }
            GUI.color=Color.white;
            type.fontSize=size;
            type.normal.textColor=tint;
            GUI.Label(area,text,type);
        }

        void OnGUI()
        {
            if(!Ready || State==Phase.Exploration || Event.current.type!=EventType.Repaint) return;
            if(type==null) type=new GUIStyle(GUI.skin.label){font=font,alignment=TextAnchor.MiddleCenter};
            float k=Mathf.Min(Screen.width/1280f,Screen.height/720f);
            if(k<=0) return;
            var old=GUI.matrix;
            var previous=GUI.color;
            GUI.matrix=Matrix4x4.Scale(new Vector3(k,k,1));
            DrawOverlay(Screen.width/k,Screen.height/k,DrawPart);
            GUI.matrix=old;
            GUI.color=previous;
        }
    }
}
