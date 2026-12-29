using UnityEngine;

namespace WhiteTiger
{
    public sealed partial class TailRoute
    {
        // Preserve the pilot's sight line under one-way lifts. Only the visual
        // material changes. A platform underfoot is always drawn solid.
        sealed class CloudView
        {
            readonly Transform root;
            readonly Renderer[] faces;
            readonly Material[] solid,veil;
            readonly Vector3 size;
            bool faded;

            public CloudView(Transform t,Shader shader)
            {
                root=t;
                faces=t.GetComponentsInChildren<Renderer>(true);
                size=t.GetComponent<BoxCollider>().size;
                solid=new Material[faces.Length];
                veil=new Material[faces.Length];
                for(int i=0;i<faces.Length;i++)
                {
                    solid[i]=faces[i].sharedMaterial;
                    veil[i]=new Material(shader){color=solid[i].color};
                }
            }
            public void Show(Vector3 eye,Vector3 feet,bool test)
            {
                bool next=false;
                if(test && root.gameObject.activeInHierarchy && feet.y<root.position.y-.04f)
                {
                    var b=new Bounds(root.position-Vector3.up*size.y*.5f,size);
                    for(int n=0;n<3;n++)
                    {
                        var to=feet+Vector3.up*(.24f+n*.5f)-eye;
                        if(b.IntersectRay(new Ray(eye,to.normalized),out float d) && d<to.magnitude)
                        {next=true;break;}
                    }
                }
                if(next==faded) return;
                for(int i=0;i<faces.Length;i++) faces[i].sharedMaterial=next?veil[i]:solid[i];
                faded=next;
            }
            public void Release()
            {
                foreach(var m in veil) Object.Destroy(m);
            }
        }

        CloudView[] decks;
        void OnDestroy()
        {
            if(decks!=null) foreach(var deck in decks) deck.Release();
        }

        Transform curtainBack;
        Font font;
        GUIStyle label;
        void Visible(string id,bool value)
        {
            var go=T(id).gameObject;
            if(go.activeSelf!=value) go.SetActive(value);
        }

        void Forms(float k)
        {
            Visible("BACK",InRoom);
            Visible("FRONT",!InRoom);
            Visible("68L",k<.15f);
            Visible("68B",k<.70f);
            if(!curtainBack) curtainBack=T("BACK").Find("幕背");
            if(curtainBack) curtainBack.gameObject.SetActive(k>.77f);
            // The lens ring is the progress cue. Only show the physical slot
            // after a completed scan, on the same frame it becomes usable in 3D.
            Visible("57",Found);
            Visible("58L",Found && k<.18f);
            Visible("58R",Found);
            Visible("59",Found);
            float scale=Mathf.Lerp(Pine.flatRatio,1,k);
            foreach(var id in unfold) T(id).localScale=new Vector3(1,1,scale);
        }

        void Frame()
        {
            if(opening) opening.UpdateFreeze();
            Pine.Frame();
            var p=Feet;
            float k=Motor.AngleBlend;
            Forms(k);
            var view=Pine.view;
            Vector3 front,side;
            float height=Mathf.Max(Pine.frontSize,9.07f/view.aspect);
            float pitch=Pine.sidePitch;
            float dist=Pine.sideDistance;
            if(InRoom)
            {
                height=Mathf.Max(4.6f,6.75f/view.aspect);
                front=new Vector3(67,3.96f,8.34f);
                side=new Vector3(Mathf.Clamp(p.x+.6f,66.5f,67.7f),2.85f,8.25f);
                pitch=40;dist=15;
            }
            else
            {
                Vector3 trail=p+new Vector3(3.6f,2.05f,0);
                if(p.x<44)
                {
                    float revealX=Mathf.SmoothStep(0,2,pan);
                    float center=41.07f+revealX;
                    front=new Vector3(Mathf.Max(center,p.x+3.6f),2.50f,0);
                    front=Vector3.Lerp(trail,front,Mathf.SmoothStep(0,1,Mathf.InverseLerp(26,32,p.x)));
                    front.x=Mathf.Min(front.x,p.x+height*view.aspect-1.0f);
                }
                else
                {
                    float fogFrame=Mathf.SmoothStep(0,1,Mathf.InverseLerp(52,63,p.x))
                        *Mathf.SmoothStep(1,0,Mathf.InverseLerp(73,82,p.x));
                    float cliffFrame=Mathf.SmoothStep(0,1,Mathf.InverseLerp(86,91,p.x))
                        *Mathf.SmoothStep(1,0,Mathf.InverseLerp(98,103,p.x));
                    float y=Mathf.Lerp(2.50f,3.1f,fogFrame);
                    float x=Mathf.Lerp(trail.x,Mathf.Max(69.8f,p.x+1.2f),fogFrame);
                    x=Mathf.Lerp(x,96.4f,cliffFrame);
                    float arena=Mathf.SmoothStep(0,1,Mathf.InverseLerp(102,106.4f,p.x));
                    x=Mathf.Lerp(x,112.4f,arena);
                    front=new Vector3(x,Mathf.Max(y,p.y-1.96f),0);
                }
                side=p+new Vector3(2.35f,1,-p.z*.25f);
                if(p.x>29 && p.x<42)
                {
                    float lift=Mathf.SmoothStep(0,1,Mathf.InverseLerp(29,34,p.x))
                        *Mathf.SmoothStep(1,0,Mathf.InverseLerp(38,42,p.x));
                    side=Vector3.Lerp(side,new Vector3(37.15f,2.75f,0),lift);
                    pitch=Mathf.Lerp(pitch,32,lift);
                    dist+=lift*2;
                }
                if(p.x>59 && p.x<81)
                {
                    float high=Mathf.SmoothStep(0,1,Mathf.InverseLerp(59,63,p.x))
                        *Mathf.SmoothStep(1,0,Mathf.InverseLerp(77,81,p.x));
                    pitch=Mathf.Lerp(pitch,38,high);
                    dist+=high*2;
                }
            }
            if(p.x<29 && !InRoom && k==1) return;
            // Ease toward an oblique overview during the turn of the bridge.
            float preview=unlocked?Mathf.Sin(angle*Mathf.PI):0;
            // Oblique backstage only: the B sheets otherwise disappear edge-on.
            float yaw=(InRoom?120f:Pine.sideYaw)*k;
            side=Vector3.Lerp(side,new Vector3(41.2f,1.65f,0),preview);
            yaw-=preview*44*k;
            var target=Vector3.Lerp(front,side,k);
            float tilt=pitch*k;
            if(opening && meeting)
            {
                // Keep the frozen tableau and both actors in shot until the lift is legible.
                // The normal cliff preview resumes as control returns to the player.
                float focus=Mathf.SmoothStep(0,1,eventTime/.33f)*Mathf.SmoothStep(1,0,(eventTime-1.08f)/.37f);
                target=Vector3.Lerp(target,T("79").position+new Vector3(-1.4f,1.85f,0),focus);
                height=Mathf.Lerp(height,Mathf.Max(3.9f,6.65f/view.aspect),focus);
                yaw=Mathf.Lerp(yaw,24*k,focus);
                tilt=Mathf.Lerp(tilt,13*k,focus);
            }
            var rot=Quaternion.Euler(tilt,yaw,0);
            float length=Mathf.Lerp(28,dist+preview*5,k);
            view.orthographic=k==0;
            view.orthographicSize=height;
            view.fieldOfView=2*Mathf.Rad2Deg*Mathf.Atan(Mathf.Lerp(height,4.65f+preview*1.65f,k)/length);
            view.transform.SetPositionAndRotation(target-rot*Vector3.forward*length,rot);
            if(decks==null)
            {
                var shader=Resources.Load<Shader>("L02CloudCutaway");
                decks=System.Array.ConvertAll(new[]{"56","62","63C2","63C3","63C4"},id=>new CloudView(T(id),shader));
            }
            foreach(var deck in decks) deck.Show(view.transform.position,p,!InRoom && k>.15f);
            // Keep the actor drawn in front of the set without changing the retained Z.
            var art=Pine.staff.parent;
            if(k<.35f)
            {
                float behind=InRoom ? 4.0f:-4.22f;
                art.localPosition+=Vector3.forward*Mathf.Min(0,behind-p.z)*Mathf.SmoothStep(1,0,k/.35f);
            }
        }

        string AreaName => InRoom?"幕后调云房":Feet.x<32?"松林坡出口":Feet.x<49.5f?"溪口":
            Feet.x<60?"老妇与峡谷":Feet.x<80.4f?"雾岭":Feet.x<FarBank?"老翁与断崖":"白骨精老巢";
        string Hint()
        {
            if(Motor.Turning) return DimensionFeedback.Turning(Motor.InDepth);
            if(flying) return Charged?"纵身越崖":"蓄力不足，等进度条变绿再松开";
            if(charging) return Charged?"已蓄满    ·    松开空格跃向对岸":"保持按住空格蓄力";
            if(meeting) return "唐僧停下紧箍咒，伸手扶起悟空";
            if(CardLit) return "信任卡已亮    ·    长按空格蓄力，变绿后松开";
            if(scanning)
            {
                if(Found) return CanPull && !unlocked ? "F 启动拱桥，自动关眼" :
                    Motor.InDepth ? "槽口已显形    ·    V 关眼后可沿纵深跳入" : "槽口已显形    ·    V 关眼，再按 E 切到 3D";
                return reveal>0 ? MountainSight.Feedback(reveal) :
                    "将光圈移到升降云台上方，停留片刻    ·    V 退出";
            }
            if(toast>0) return message;
            if(InRoom || fog.Busy) return fog.Hint;
            if(Feet.x<32) return "沿主路前往溪口";
            if(!unlocked)
            {
                if(!Found) return "V 火眼金睛    ·    移动鼠标，探测升降云台上方";
                if(CanPull) return "F 启动拱桥";
                if(Motor.Support==57)
                {
                    var d=T("59").position-Feet;
                    string key=Mathf.Abs(d.x)>Mathf.Abs(d.z) ? (d.x>0?"W":"S") : (d.z>0?"A":"D");
                    return $"按 {key} 靠近槽内的红色开关，再按 F";
                }
                if(!Motor.InDepth) return "站在左岸按 E，切到 3D 对准云台";
                if(Motor.Support==56) return "云台升到最高时，按 A 并长按空格跳向槽口";
                return "W / S 对准云台位置，A / D 调整纵深，跳上低处的云台";
            }
            if(!BridgeOpen) return "拱桥正在转动";
            if(!Key) return Motor.Support==57?"按 D 退回左岸，再沿拱桥过溪":
                Motor.InDepth?"对准桥面中线，按 W 前进，或 E 回到正面":"沿拱桥走到右岸";
            if(Feet.x<60) return "经过老妇，穿过峡谷前往雾岭";
            if(Feet.x<80.4f)
            {
                if(Motor.InDepth && Solid && !Reward && Motor.Support>=62)
                    return "W 向前跳往云顶    ·    A / D 调整落点";
                return fog.Hint!="" ? fog.Hint:"沿地面前往老翁处，云顶奖励可选";
            }
            if(Landed) return "老巢战前重试点已启用    ·    首领仅为尺度占位";
            return Trust?"走至崖边，等待信任卡亮起":"两条路都通往师父身旁";
        }


        void OnGUI()
        {
            if(!Active || !showHud || !font) return;
            if(label==null) label=new GUIStyle{font=font,alignment=TextAnchor.MiddleCenter,normal={textColor=Color.white}};
            var saved=GUI.matrix;
            var old=GUI.color;
            float s=Mathf.Min(Screen.width/1152f,Screen.height/648f);
            GUI.matrix=Matrix4x4.Scale(new Vector3(s,s,1));
            float w=Screen.width/s,h=Screen.height/s;
            void Bar(float x,float y,float width,string t,int z=18)
            {
                var rect=new Rect(x,y,width,39);
                GUI.color=new Color(.045f,.13f,.17f,.92f);
                GUI.DrawTexture(rect,Texture2D.whiteTexture);
                GUI.color=Color.white;
                label.fontSize=z;
                GUI.Label(rect,t,label);
            }
            Bar(18,18,274,"L02    /    "+AreaName+"    ·    "+DimensionFeedback.Status(Motor.InDepth,Motor.Turning),16);
            bool controlsLocked=Motor.Turning || scanning || charging || meeting || Gripping || fog.Busy || swing>0;
            string controls=controlsLocked ? "" : flying ? "E 空中切维    " : "E 切维    F 交互    ";
            Bar(w-430,18,412,controls+"R 重试    H 提示    "+(opening?"F1 三遇":"F1 开头    F2 溪口"),15);
            string inventory=(entry.Inside.Reward?"八戒  ":"")+(Pine.Collected?"毫毛  ":"")+(Key?"白骨钥匙  ":"")+(Reward?"筋斗云  ":"")+(Trust?"信任":"");
            if(inventory!="") Bar(18,64,274,inventory,16);
            if(Trust && !Landed && !flying)
            {
                // The same predicate lights the card and accepts the jump.
                GUI.color=CardLit ? new Color(1,.79f,.28f) : new Color(.26f,.41f,.43f);
                GUI.DrawTexture(new Rect(18,112,164,66),Texture2D.whiteTexture);
                GUI.color=CardLit ? new Color(.39f,.19f,.07f) : new Color(.05f,.13f,.17f);
                GUI.DrawTexture(new Rect(21,115,158,60),Texture2D.whiteTexture);
                GUI.color=CardLit ? new Color(1,.91f,.62f) : new Color(.77f,.84f,.86f);
                label.fontSize=19;
                GUI.Label(new Rect(21,115,158,33),"唐僧的信任",label);
                label.fontSize=15;
                string action=Motor.Turning?"正在转镜":!CardLit?"走到崖边":Charged?"已蓄满":"长按空格";
                GUI.Label(new Rect(21,146,158,26),action,label);
            }
            Bar(w/2-337,h-62,674,Hint(),19);
            if(charging || (scanning && !Found))
            {
                GUI.color=charging && Charged ? new Color(.53f,1,.7f) : new Color(1,.78f,.31f);
                GUI.DrawTexture(new Rect(w/2-337,h-26,674*(charging?charge/FullCharge:reveal),4),Texture2D.whiteTexture);
            }
            GUI.matrix=saved;
            GUI.color=old;
        }
    }
}
