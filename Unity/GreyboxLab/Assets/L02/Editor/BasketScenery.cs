using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiteTiger
{
    // Editor-only dressing. Author collision, positions and IDs on the supplied
    // roots. All children built here are renderer-only Unity primitives.
    public static class BasketScenery
    {
        const string Ink = "#245E59", Paper = "#F4F9EA", Gold = "#FFCA55";
        const string Sky = "#CFDCDD", Road = "#8199A6", Grid = "#ACBFC4";
        const string Teal = "#35877D", Plum = "#715189", Amber = "#B05C28";
        const string Blue = "#305B80", Mint = "#57C5A9", Slate = "#536974";

        public static void Build(Dictionary<string, Transform> parts, Func<string, Material> mat)
        {
            new Builder(parts, mat).Draw();
        }

        public static void BuildExit(Dictionary<string, Transform> parts, Func<string, Material> mat)
        {
            new Builder(parts, mat).Exit();
        }

        sealed class Builder
        {
            readonly Dictionary<string, Transform> p;
            readonly Func<string, Material> mat;

            public Builder(Dictionary<string, Transform> parts, Func<string, Material> material)
            {
                p = parts;
                mat = material;
            }

            Transform Group(Transform parent, string name)
            {
                var t = new GameObject(name).transform;
                t.SetParent(parent, false);
                return t;
            }

            // Restore unit axes under the scaled cubes while retaining inheritance
            // of future designer changes, especially spindle angle and lifts.
            Transform Detail(Transform parent)
            {
                var t = Group(parent, "外观");
                var s = parent.localScale;
                t.localScale = new Vector3(1 / s.x, 1 / s.y, 1 / s.z);
                return t;
            }

            Transform Shape(Transform root, string name, string color,
                float x, float y, float z, float w, float h, float d,
                PrimitiveType primitive = PrimitiveType.Cube)
            {
                var go = GameObject.CreatePrimitive(primitive);
                go.name = name;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                var t = go.transform;
                t.SetParent(root, false);
                t.localPosition = new Vector3(x, y, z);
                t.localScale = new Vector3(w, primitive == PrimitiveType.Cylinder ? h / 2 : h, d);
                var r = go.GetComponent<Renderer>();
                r.sharedMaterial = mat(color);
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                return t;
            }

            void Beam(Transform root, string label, string color, Vector3 a, Vector3 b, float width)
            {
                Vector3 c = (a+b)*.5f;
                var t = Shape(root, label, color, c.x,c.y,c.z, width,width, (b-a).magnitude);
                t.localRotation = Quaternion.FromToRotation(Vector3.forward, b-a);
            }

            void Paint(Transform t, string color)
            {
                var r = t.GetComponent<Renderer>();
                if (!r) return;
                r.enabled = color != null;
                if (color != null) r.sharedMaterial = mat(color);
            }

            public void Draw()
            {
                Stage();
                Person(p["GIRL"],false);
                Person(p["NPC"],true);
                Bowl(p["BOWL"]);
                for (int i=1; i<=12; i++) Platform("P"+i.ToString("00"),false);
                for (int i=1; i<=3; i++)
                {
                    Platform("M"+i,true);
                    Door(p["DOOR"+i],i);
                    BasketWall(p["RIM"+i],i);
                }
                for (int i=1; i<=5; i++) Paint(p["W"+i],Slate);
                for (int i=1; i<=7; i++) Enemy(p["E2-"+i],i==4 || i==7,false);
                Enemy(p["E3-1"],false,true);
                Enemy(p["E3-2"],true,true);
                for (int i=1; i<=8; i++)
                    Shape(p["ROCK"+i],"滚石",Slate,0,0,0,.5f,.5f,.5f,PrimitiveType.Sphere);
                var item=p["ITEM"];
                Shape(item,"八戒的帮助",Amber,0,.25f,0,.36f,.36f,.36f).localRotation=Quaternion.Euler(0,0,45);
                Shape(item,"金印",Gold,0,.25f,0,.28f,.28f,.42f).localRotation=Quaternion.Euler(0,0,45);
                Shape(item,"金印侧面",Gold,0,.25f,0,.43f,.26f,.26f).localRotation=Quaternion.Euler(45,0,0);
            }

            void Stage()
            {
                // Continue the G01 grid at the western seam, world X = -6.
                var road=p["ROAD"];
                Paint(road,null);
                var t=Detail(road);
                Shape(t,"路基",Road,0,-.065f,0,27,3.27f,8.6856f);
                Shape(t,"路面",Sky,0,1.635f,0,27,.13f,8.6856f);
                for (int i=-9;i<9;i++) Shape(t,"横格",Grid,i*1.5f,1.704f,0,.014f,.002f,8.5456f);
                for (int i=-2;i<=2;i++) Shape(t,"纵格",Grid,0,1.704f,i*1.5f,27,.002f,.014f);
                foreach (int sign in new[]{-1,1})
                    Shape(t,"路沿",Paper,0,1.705f,sign*4.30f,27,.008f,.08f);
                Paint(p["CUR-L"],"#DCE7E5");
                Paint(p["CUR-R"],"#DCE7E5");
                // Leave both passageways open under the lintel when B pivots.
                Shape(Detail(p["CUR-L"]),"幕上缘","#DCE7E5",6.375f,3f,0,4.5f,9,.05f);
                Mountain(p["MT-A"],false);
                Mountain(p["MT-B"],true);
                Mountain(p["MT-C"],false);
                Paint(p["RM"],"#A195B6");
                var room=p["ROOMART"];
                Shape(room,"后墙","#E6E0ED",-22.5f,2.25f,11.1428f,12,4.5f,.1f);
                Shape(room,"远侧墙","#C7BBD5",-16.45f,2.25f,7.7178f,.1f,4.5f,6.75f);
                Shape(room,"后墙顶",Plum,-22.5f,4.45f,11.06f,12,.1f,.1f);
                for (int i=-4;i<=4;i++)
                    Shape(room,"房内横格","#C7BBD5",-22.5f+1.5f*i,.006f,7.7178f,.02f,.01f,6.75f);
                for (int i=0;i<=4;i++)
                    Shape(room,"房内纵格","#C7BBD5",-22.5f,.006f,4.5f+1.5f*i,12,.01f,.02f);
                foreach (int sign in new[]{-1,1})
                {
                    float x=-22.5f+1.5f*sign;
                    Shape(room,"穿缝落点",Paper,x,.016f,9,.86f,.016f,.86f,PrimitiveType.Cylinder);
                    Shape(room,"左右引导柱",Plum,x,1.6f,11.025f,.09f,3.2f,.09f);
                    Shape(room,"引导柱顶",Gold,x,3.3f,11.025f,.25f,.25f,.12f)
                        .localRotation=Quaternion.Euler(0,0,45);
                }
            }

            // The room is seen along +X after E. The two leaves slide along Z.
            // All distances are relative to the editable sill centre.
            public void Exit()
            {
                var door=p["RM-EXIT"];
                var range=door.gameObject.AddComponent<BoxCollider>();
                range.isTrigger=true;
                range.center=new Vector3(-.575f,1,0);
                range.size=new Vector3(1.15f,2,1.60f);
                Shape(door,"门内透光","#F8EBD0",-.025f,1.19f,0,.04f,2.38f,1.86f);
                Shape(door,"门槛",Gold,-.21f,.025f,0,.42f,.05f,1.85f);
                Shape(door,"门楣",Ink,-.16f,2.43f,0,.32f,.22f,2.23f);
                Shape(door,"金边",Gold,-.17f,2.57f,0,.34f,.06f,2.38f);
                Shape(door,"檐顶",Teal,-.17f,2.66f,0,.38f,.12f,2.52f);
                Shape(door,"菱形门牌",Gold,-.35f,2.46f,0,.08f,.32f,.32f)
                    .localRotation=Quaternion.Euler(45,0,0);
                foreach(int s in new[]{-1,1})
                {
                    Shape(door,"门柱",Ink,-.175f,1.17f,s*.98f,.32f,2.34f,.16f);
                    Shape(door,"柱脚",Teal,-.19f,.13f,s*.98f,.36f,.26f,.23f);
                    Shape(door,"边线",Gold,-.342f,1.28f,s*.98f,.018f,2.02f,.038f);
                    var leaf=Group(door,s>0 ? "Left" : "Right");
                    Shape(leaf,"门扇","#9F4029",-.077f,1.18f,s*.46f,.05f,2.32f,.87f);
                    Shape(leaf,"透窗","#F8EBD0",-.107f,1.71f,s*.46f,.025f,.9f,.63f);
                    Shape(leaf,"窗棂",Amber,-.13f,1.71f,s*.46f,.025f,.9f,.055f);
                    Shape(leaf,"横档",Amber,-.13f,1.71f,s*.46f,.025f,.055f,.63f);
                    Shape(leaf,"门钉",Gold,-.15f,.97f,s*.18f,.08f,.14f,.14f)
                        .localRotation=Quaternion.Euler(45,0,0);
                }
                door.gameObject.SetActive(false);
            }

            void Mountain(Transform m, bool pivot)
            {
                // Stacked silhouette pieces share the same 0.10 U thick sheet.
                Paint(m,null);
                var a=Detail(m);
                float w=m.localScale.x, h=m.localScale.y;
                string face=pivot ? "#E9B36B" : "#85ABA8", line=pivot ? Amber : Ink;
                Shape(a,"山脚",face,0,-h*.29f,0,w,h*.42f,.094f);
                void Peak(float loc,float top,float span)
                {
                    float size=span*w*.70710678f;
                    float center=top*h-h/2-span*w/2;
                    Shape(a,"山脊",face,loc*w,center,0,size,size,.09f)
                        .localRotation=Quaternion.Euler(0,0,45);
                    if (center>0)
                        Shape(a,"山身",face,loc*w,center/2-h*.044f,0,span*w,center+h*.09f,.088f);
                }
                Peak(-.275f,.73f,.45f);
                Peak(.03f,1,.59f);
                Peak(.302f,.68f,.392f);
                Shape(a,"底边",line,0,.06f-h/2,0,w,.12f,.1f);
                if (!pivot) return;
                Shape(a,"轴线",Amber,0,-.09f*h,0,.065f,h*.81f,.099f);
                foreach (int side in new[]{-1,1})
                {
                    float x=side*(w/2-.53f);
                    Shape(a,"推山标记",Amber,x,.98f-h/2,0,.44f,.44f,.098f)
                        .localRotation=Quaternion.Euler(0,0,45);
                    Shape(a,"握点",Paper,x,.98f-h/2,0,.18f,.18f,.1f)
                        .localRotation=Quaternion.Euler(0,0,45);
                }
            }

            void Person(Transform t,bool teacher)
            {
                float depth=teacher ? .56f : .085f;
                string robe=teacher ? Plum : "#9F4029";
                Shape(t,"衣摆",robe,0,.35f,0,teacher?.72f:.62f,.70f,depth);
                Shape(t,"上衣",robe,0,.88f,0,.48f,.46f,depth*.92f);
                Shape(t,"腰带",Gold,0,.7f,0,.58f,.07f,depth*1.1f);
                Shape(t,"头",Paper,0,1.29f,0,.48f,.48f,depth,PrimitiveType.Sphere);
                Shape(t,"发髻",Ink,0,1.50f,0,.5f,.20f,depth);
                if (teacher)
                    Shape(t,"对话标记",Gold,0,1.72f,0,.13f,.13f,.13f).localRotation=Quaternion.Euler(0,0,45);
            }

            void Bowl(Transform t)
            {
                for (int i=0;i<5;i++)
                {
                    float w=.86f+i*.064f;
                    Shape(t,"竹篾",i%2==0 ? Amber : "#E9B36B",0,.065f+i*.13f,0,w,.13f,w,PrimitiveType.Cylinder);
                }
                // A hollow lip, with the handle parallel to X so its arch is
                // legible from the front while the three-quarter view sees in.
                for (int i=0;i<20;i++)
                {
                    float a=i*Mathf.PI/10;
                    Shape(t,"篮沿",Gold,.525f*Mathf.Sin(a),.70f,.525f*Mathf.Cos(a),.19f,.10f,.15f)
                        .localRotation=Quaternion.Euler(0,i*18,0);
                }
                Vector3 Arc(int i) => new Vector3(.51f*Mathf.Cos(i*Mathf.PI/12),
                    .73f+.435f*Mathf.Sin(i*Mathf.PI/12),0);
                for (int i=0;i<12;i++) Beam(t,"提手",Amber,Arc(i),Arc(i+1),.07f);
                Shape(t,"篮底",Ink,0,.648f,0,.92f,.04f,.92f,PrimitiveType.Cylinder);
                var rice=Group(t,"Rice");
                Shape(rice,"白饭",Paper,0,.748f,0,.87f,.26f,.87f,PrimitiveType.Sphere);
                var revealed=Group(t,"Revealed");
                Shape(revealed,"石块",Slate,-.18f,.78f,-.18f,.35f,.37f,.34f,PrimitiveType.Sphere);
                Shape(revealed,"石块",Road,.15f,.78f,.21f,.33f,.28f,.36f,PrimitiveType.Sphere);
                var frog=Group(revealed,"现形的蛤蟆");
                frog.localPosition=new Vector3(.18f,.72f,-.14f);
                frog.localScale=Vector3.one*.5f;
                Enemy(frog,true,true);
                revealed.gameObject.SetActive(false);
            }

            void Platform(string id,bool moving)
            {
                Transform t=p[id];
                Paint(t,null);
                Paint(p[id+"-VIS"],moving ? Amber : Blue);
                var a=Detail(t);
                var s=t.localScale;
                string edge=moving ? Gold : Teal;
                // Top plane outline only. Do not fill gaps or add a floor.
                foreach (int sign in new[]{-1,1})
                {
                    Shape(a,"落脚范围 X",edge,0,s.y*.5f,sign*(s.z-.04f)*.5f,s.x,.016f,.04f);
                    Shape(a,"落脚范围 Z",edge,sign*(s.x-.04f)*.5f,s.y*.5f,0,.04f,.016f,s.z);
                }
                for (int i=1;i<s.x;i++)
                    Shape(a,"承托刻线",moving?"#E9B36B":"#85ABA8",i-s.x/2,s.y*.5f,0,.018f,.009f,s.z-.09f);
            }

            void Enemy(Transform t,bool frog,bool solid)
            {
                float w=solid ? .80f : frog ? .90f : .85f;
                float d=solid ? .78f : .085f;
                string body=frog ? Teal : "#EA952E";
                Shape(t,"身体",body,0,w*.41f,0,w,w*.82f,d,PrimitiveType.Sphere);
                if (!frog) Shape(t,"饭团尖",body,0,w*.73f,0,w*.56f,w*.54f,d*.75f,PrimitiveType.Sphere);
                foreach (int sign in new[]{-1,1})
                {
                    float x=w*.215f*sign, y=w*(frog ? .875f : .57f);
                    Shape(t,"眼白",Paper,x,y,-.28f*d,.2f,.2f,d*.43f,PrimitiveType.Sphere);
                    Shape(t,"眼睛",Ink,x,y,-.52f*d,.09f,.11f,d*.12f,PrimitiveType.Sphere);
                }
                Shape(t,"嘴",Ink,0,w*.32f,-.49f*d,.25f,.065f,.12f*d);
                if (solid) Shape(t,"立体守敌标记",Gold,0,w*.5f,0,w*.86f,.08f,.81f,PrimitiveType.Cylinder);
            }

            void Door(Transform t,int index)
            {
                string color=index==3 ? Plum : Ink;
                foreach (int side in new[]{-1,1})
                    Shape(t,"门框",color,side*.39f,.85f,0,.12f,1.7f,.09f);
                Shape(t,"门楣",color,0,1.63f,0,.9f,.14f,.09f);
                var seal=Group(t,"Seal");
                Shape(seal,"封条",Amber,0,.85f,0,.9f,.14f,.10f);
                Shape(seal,"封印",Gold,0,.85f,0,.28f,.28f,.1f).localRotation=Quaternion.Euler(0,0,45);
            }

            void BasketWall(Transform t,int layer)
            {
                float w=layer==1 ? 21f : layer==2 ? 19f : 17f;
                float low=layer==1 ? 10f : layer==2 ? 4.4f : -1.52f;
                float high=layer==1 ? 15.4f : layer==2 ? 10f : 4.4f;
                string bg=layer==1 ? "#F8EBD0" : layer==2 ? "#DDEEE8" : "#E2EBF2";
                const float back=4.3428f;
                Shape(t,"衬底",bg,0,(low+high)/2,back+.09f,w,high-low,.08f);
                // The horizontal airwall follows the same narrowing curve as
                // BasketPlay. Draw the footprint only below the walkable faces.
                Vector3 Curve(float f) => new Vector3(w*(1-2*f)*300f/840,
                    low,-3.983f-1.4392f*f*(1-f));
                for (int i=0;i<12;i++) Beam(t,"篮沿弧线",Amber,Curve(i/12f),Curve((i+1)/12f),.055f);
                foreach (int sign in new[]{-1,1})
                {
                    Beam(t,"篮沿侧线",Amber,Curve(sign>0 ? 0 : 1),new Vector3(sign*w*.5f,low,back),.055f);
                    Shape(t,"边框",Amber,sign*(w*.5f-.05f),(low+high)/2,back,.10f,high-low,.08f);
                }
                Shape(t,"上沿",Amber,0,high,back,w,.10f,.08f);
                Shape(t,"下沿",Amber,0,low,back,w,.10f,.08f);
                for (int i=-6; i<=6; i++)
                    if (Mathf.Abs(1.5f*i)<w/2) Shape(t,"竹篾线","#C1D5D8",i*1.5f,(high+low)/2,back+.025f,.035f,high-low,.015f);
                for (int i=1;i<4;i++)
                    Shape(t,"编织线","#C1D5D8",0,low+(high-low)*i*.25f,back+.01f,w,.028f,.015f);
            }
        }
    }
}
