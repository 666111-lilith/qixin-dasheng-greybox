using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using GreyboxWorkbench;
using UnityEditor;
using UnityEngine;

namespace WhiteTiger
{
    // Placement is read once. All renderer children are scene-owned primitives.
    // Gameplay reads the editable CSV pivots, never the bounds of flattened art.
    public static class TailGeometry
    {
        public static Dictionary<string, Transform> Build(Transform root, string csvPath, Func<string, Material> mat)
            => new Layout(mat).Draw(root, csvPath);

        // The front of the stage is hidden while the camera is behind the set.
        // Give the cropped projection a physical surface, with a cutout at the real door.
        public static void CurtainBack(Transform room, Material paper)
        {
            if(room.Find("幕背")) return;
            var back=new GameObject("幕背").transform;
            back.SetParent(room,false);
            void Sheet(float a,float b,float y,float top)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name="投影面";
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.transform.SetParent(back,false);
                go.transform.position=new Vector3((a+b)*.5f,(y+top)*.5f,4.3078f);
                go.transform.localScale=new Vector3(b-a,top-y,.04f);
                go.GetComponent<Renderer>().sharedMaterial=paper;
            }
            Sheet(61,63.575f,1.5f,7);
            Sheet(65.225f,73,1.5f,7);
            Sheet(63.575f,65.225f,3.60f,7);
            back.gameObject.SetActive(false);
        }

        sealed class Layout
        {
            const string Ink="245E59", Mint="57C5A9", Paper="F4F9EA", Gold="FFCA55";
            const string Road="8199A6", Sky="CFDCDD", Grid="ACBFC4", Slate="536974";
            const string Teal="35877D", Plum="715189", Pale="E6E0ED", Lilac="C7BBD5";
            const string Amber="B05C28", Red="9F4029", Sand="E9B36B", Blue="305B80";
            const string Peak="85ABA8", Fog="B1CBCD", Mist="DCE7E5", Ice="F5FFF7";
            readonly Func<string,Material> material;
            readonly Dictionary<string,Transform> p = new Dictionary<string,Transform>();
            readonly Dictionary<string,Vector3> size = new Dictionary<string,Vector3>();

            public Layout(Func<string,Material> mat) { material=mat; }

            static Transform Group(Transform parent, string name)
            {
                var t=new GameObject(name).transform;
                t.SetParent(parent,false);
                return t;
            }

            Transform Special(Transform parent,string id,string name,Vector3 pos)
            {
                var t=Group(parent,id+"  "+name);
                t.position=pos;
                p.Add(id,t);
                return t;
            }

            static void Tag(Transform t,string key,string note,GreyboxKind kind)
            {
                var so=new SerializedObject(t.gameObject.AddComponent<GreyboxElement>());
                so.FindProperty("elementId").stringValue=key;
                so.FindProperty("kind").intValue=(int)kind;
                so.FindProperty("phase").intValue=(int)GreyboxPhase.Shared;
                so.FindProperty("designNote").stringValue=note;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            static GreyboxKind Kind(string id)
            {
                if (id.StartsWith("CP-")) return GreyboxKind.Checkpoint;
                switch(id)
                {
                    case "50": case "52": case "61": case "67": case "76": case "83": case "84":
                        return GreyboxKind.Floor;
                    case "49": case "58L": case "58R": case "68L": case "68R": case "68B":
                        return GreyboxKind.Wall;
                    case "56": case "57": case "60": case "62": case "63C2": case "63C3": case "63C4":
                        return GreyboxKind.Platform;
                    case "53": case "77": case "81": case "82": case "86": case "87":
                        return GreyboxKind.PuzzleArea;
                    case "59": case "65": case "66": case "73": case "85": return GreyboxKind.Goal;
                    case "75": case "88": return GreyboxKind.PlayerStart;
                    default: return GreyboxKind.Block;
                }
            }

            static float Number(string s) => s.Length==0 ? 0 : float.Parse(s,CultureInfo.InvariantCulture);

            public Dictionary<string,Transform> Draw(Transform parent,string file)
            {
                var stage=Special(parent,"FRONT","幕上 · 溪口至老巢",Vector3.zero);
                var room=Special(parent,"BACK","幕后 · 调云房",Vector3.zero);
                var creek=Group(stage,"L02-30  溪口与老妇");
                var fog=Group(stage,"L02-40  雾岭");
                var cliff=Group(stage,"L02-50  老翁与断崖");
                var lair=Group(stage,"L02-60  战前与老巢");
                foreach(string line in File.ReadLines(file))
                {
                    if(string.IsNullOrWhiteSpace(line)) continue;
                    var a=line.Split(new[]{','},13);
                    if(a.Length<13) throw new InvalidDataException("L02 放样表缺列："+line);
                    if(a[0]=="编号" || a[11]=="实测") continue;
                    string id=a[0];
                    int sheet=int.Parse(a[1],CultureInfo.InvariantCulture);
                    var home=sheet==5 ? room : sheet<=3 ? creek : sheet==4 ? fog :
                        sheet==6 && id!="CP-B" && id!="83" ? cliff : lair;
                    var pos=new Vector3(Number(a[4]),Number(a[5]),Number(a[6]));
                    var t=Special(home,id,a[2],pos);
                    var s=new Vector3(Number(a[7]),Number(a[8]),Number(a[9]));
                    size.Add(id,s);
                    string zone=home==creek?"30":home==cliff?"50":home==lair?"60":"40";
                    var kind=Kind(id);
                    Tag(t,"L02-"+zone+"-"+id,a[3]+" · "+a[10]+" · "+a[12],kind);
                    // These volumes are authoring aids only. No collider ever spans a gap.
                    if(kind==GreyboxKind.Floor || kind==GreyboxKind.PuzzleArea ||
                        (kind==GreyboxKind.Platform && id!="60") || id=="58L" || id=="58R")
                    {
                        if(id=="82" || s.x<=0 || s.z<=0) continue;
                        var box=t.gameObject.AddComponent<BoxCollider>();
                        box.isTrigger=true;
                        box.size=new Vector3(s.x,Mathf.Max(.02f,s.y),s.z);
                        box.center=Vector3.up*(a[3]=="顶面中心" ? -.5f*s.y : .5f*s.y);
                    }
                }
                var door=Special(fog,"HINGE","山门左轴",p["66"].position-.5f*size["66"].x*Vector3.right);
                p["66"].SetParent(door,true);
                var rack=Special(room,"RACK","共用云架",p["70"].position);
                foreach(string id in new[]{"70","71a","71b","71c","72a","72b","72c","73"}) p[id].SetParent(rack,true);
                foreach(string id in new[]{"50","52","61","67","76","83","84"}) Floor(id);
                Screen();
                Creek();
                Clouds();
                Backstage();
                CurtainBack(room,material(Paper));
                Cast();
                return p;
            }

            Transform Shape(Transform t,string title,string color,float x,float y,float z,
                float w,float h,float d,PrimitiveType type=PrimitiveType.Cube)
            {
                var go=GameObject.CreatePrimitive(type);
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                go.name=title;
                var q=go.transform;
                q.SetParent(t,false);
                q.localPosition=new Vector3(x,y,z);
                q.localScale=new Vector3(w,type==PrimitiveType.Cylinder?h*.5f:h,d);
                var r=go.GetComponent<Renderer>();
                r.sharedMaterial=material(color);
                r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows=false;
                return q;
            }

            Transform Oval(Transform t,string title,string color,float x,float y,float z,float w,float h,float d)
                => Shape(t,title,color,x,y,z,w,h,d,PrimitiveType.Sphere);

            void Floor(string id)
            {
                var s=size[id];
                var t=p[id];
                bool room=id=="67", boss=id=="84";
                Shape(t,"路基",room?Plum:boss?Slate:Road,0,-(s.y+.13f)/2,0,s.x,s.y-.13f,s.z);
                Shape(t,"行走面",room?"A195B6":boss?Lilac:Sky,0,-.065f,0,s.x,.13f,s.z);
                float l=t.position.x-s.x/2,r=l+s.x;
                for(float x=Mathf.Ceil((l+.01f)/1.5f)*1.5f;x<r;x+=1.5f)
                    Shape(t,"横格",room?Lilac:Grid,x-t.position.x,.004f,0,.014f,.002f,s.z-.14f);
                for(int j=-2;j<=2;j++)
                    Shape(t,"纵格",room?Lilac:Grid,0,.005f,j*1.5f,s.x,.002f,.014f);
                foreach(int sign in new[]{-1,1})
                    Shape(t,"路沿",room?Pale:Paper,0,.005f,sign*(s.z/2-.043f),s.x,.008f,.08f);
                if(id=="50"||id=="52"||id=="76"||id=="83")
                {
                    int sign=id=="50"||id=="76"?1:-1;
                    Shape(t,"岸沿",Gold,sign*(s.x/2-.065f),.006f,0,.13f,.012f,s.z);
                    Shape(t,"断面",Slate,sign*(s.x/2-.08f),-s.y/2,-s.z/2-.008f,.16f,s.y,.016f);
                }
            }


            // The mountain panel is part of the screen. Its opening is genuinely
            // empty from both sides even while the leaf is mid-swing.
            void Screen()
            {
                var wall=p["49"];
                var s=size["49"];
                var door=p["66"];
                float l=wall.position.x-s.x/2,r=l+s.x;
                float a=door.position.x-size["66"].x/2,b=a+size["66"].x;
                float foot=door.position.y,head=foot+size["66"].y;
                void Rect(float x1,float x2,float y1,float y2,string color,float offset)
                {
                    Shape(wall,"幕片",color,(x1+x2)/2-wall.position.x,(y1+y2)/2-wall.position.y,
                        offset,(x2-x1),y2-y1,.012f);
                }
                Rect(l,a,0,s.y,Mist,.006f);
                Rect(b,r,0,s.y,Mist,.006f);
                Rect(a,b,0,foot,Mist,.006f);
                Rect(a,b,head,s.y,Mist,.006f);
                // Fit the rotated squares wholly outside the door cutout.
                void Ridge(float x,float span,float top,string color,float z)
                {
                    var h=top-span*.5f;
                    var width=.70710678f*span;
                    Shape(wall,"远山",color,x-wall.position.x,h-wall.position.y,z,width,width,.01f)
                        .localRotation=Quaternion.Euler(0,0,45);
                    Rect(x-span/2,x+span/2,0,h,color,z);
                }
                void Range(float left,float right,int count,float offset,string color,float z)
                {
                    float w=(right-left)/count;
                    for(int i=0;i<count;i++)
                    {
                        float x=left+(i+.5f)*w;
                        float span=(i==0||i==count-1)?w:w*1.31f;
                        Ridge(x,span,Mathf.Max(span,offset+Mathf.Sin(i*1.91f+left)*.95f),color,z);
                    }
                }
                Range(l,a,8,6.15f,"C5D9D9",-.01f);
                Range(b,r,14,6.15f,"C5D9D9",-.01f);
                Range(l,a,10,3.65f,Fog,-.024f);
                Range(b,r,18,3.65f,Fog,-.024f);
                // The near mountain is split along the cut lines.
                float cx=door.position.x;
                Rect(cx-2.25f,a,0,4.05f,Peak,-.038f);
                Rect(b,cx+2.25f,0,4.05f,Peak,-.038f);
                Rect(a,b,0,foot,Peak,-.038f);
                Rect(a,b,head,4.05f,Peak,-.038f);
                for(int i=0;i<8;i++)
                {
                    float half=2.25f-i*.235f;
                    Rect(cx-half,cx+half,4.05f+i*.27f,4.32f+i*.27f,Peak,-.038f);
                }
                var ravine=p["55"];
                for(int i=0;i<5;i++)
                {
                    float h=new[]{2.65f,4.1f,5f,3.3f,2.38f}[i];
                    Shape(ravine,"峡谷层峦",i%2==0?Peak:"97B7B9",i-2,h/2,-.046f,1,h,.012f);
                }
                // Close the silhouette without a separate jamb or handle.
                var leaf=size["66"];
                Shape(door,"同色山片",Peak,0,leaf.y*.5f,0,leaf.x,leaf.y,.1f);
                var glint=Group(door,"SEAM66");
                p.Add("GLINT",glint);
                foreach(int sign in new[]{-1,1})
                    Shape(glint,"竖缝",Gold,sign*(leaf.x-.037f)/2,leaf.y/2,-.053f,.037f,leaf.y,.006f);
                Shape(glint,"上缝",Gold,0,leaf.y-.02f,-.053f,leaf.x,.04f,.006f);
            }

            void Creek()
            {
                var water=p["51"];
                var s=size["51"];
                Shape(water,"溪水","5CA7C4",0,-s.y/2,0,s.x,s.y,s.z);
                for(int i=0;i<14;i++)
                {
                    float x=Mathf.Sin(i*5.1f)*2.85f;
                    float y=i%3==0?.01f:.006f;
                    Shape(water,"波纹",i%3==0?Paper:"9CDADE",x,y,(i-6.5f)*.61f,
                        .45f+.68f*Mathf.Abs(Mathf.Sin(i)),.008f,.055f);
                }
                foreach(string id in new[]{"57","58L","58R"})
                {
                    var t=p[id];
                    var dims=size[id];
                    bool basePlate=id=="57";
                    float sign=basePlate?-1:1;
                    Shape(t,"槽体",basePlate?Ink:Teal,0,sign*dims.y/2,0,dims.x,dims.y,dims.z);
                    Shape(t,"槽口亮边",Mint,0,basePlate?-.028f:dims.y-.055f,0,
                        dims.x+.006f,basePlate?.056f:.11f,dims.z+.006f);
                    if(!basePlate)
                        Shape(t,"入口侧",Ink,0,dims.y*.5f,-dims.z*.5f-.008f,.106f,dims.y,.016f);
                }
                var lever=p["59"];
                Shape(lever,"底座",Amber,0,.07f,0,.44f,.14f,.4f);
                Shape(lever,"开关柄",Red,0,.26f,0,.096f,.28f,.096f);
                Oval(lever,"开关头",Gold,0,.45f,0,.30f,.30f,.30f);
                var bridge=p["60"];
                var arch=size["60"];
                const int count=32;
                for(int i=0;i<count;i++)
                {
                    float u=i/(float)count,v=(i+1)/(float)count;
                    float x=arch.x*((u+v)*.5f-.5f);
                    float y0=4*arch.y*u*(1-u),y1=4*arch.y*v*(1-v);
                    var chord=new Vector2(arch.x/count,y1-y0);
                    var segment=Group(bridge,"拱面 "+(i+1).ToString("00"));
                    segment.localPosition=new Vector3(x,(y0+y1)*.5f,0);
                    segment.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(chord.y,chord.x)*Mathf.Rad2Deg);
                    Shape(segment,"桥板",i%2==0?Teal:"3C9483",0,-.07f,0,chord.magnitude+.006f,.14f,arch.z);
                    foreach(int side in new[]{-1,1})
                        Shape(segment,"拱边",i%4==0?Gold:Mint,0,-.072f,side*(arch.z*.5f-.038f),
                            chord.magnitude+.007f,.153f,.084f);
                }
                bridge.localRotation=Quaternion.Euler(0,-90,0);
            }

            void Clouds()
            {
                foreach(string id in new[]{"56","62","63C2","63C3","63C4"})
                {
                    var t=p[id];
                    var s=size[id];
                    bool lift=id=="56";
                    Shape(t,"可站云面",lift?Plum:Teal,0,-s.y*.5f,0,s.x,s.y,s.z);
                    Shape(t,"落脚边",lift?Gold:Ice,0,-.023f,0,s.x+.005f,.05f,s.z+.006f);
                    for(int i=-2;i<=2;i++)
                        Oval(t,"云脚",lift?Lilac:Mint,i*s.x*.18f,-s.y*.78f,0,s.x*.252f,
                            i%2==0?s.y*1.14f:s.y*1.44f,s.z*.85f);
                }
                foreach(string id in new[]{"64C2","64C3","64C4"})
                {
                    var t=p[id];
                    var s=size[id];
                    var soft=Group(t,"SOFT");
                    for(int i=0;i<9;i++)
                    {
                        float x=(i-4)*s.x/9f;
                        Oval(soft,"虚边","D3E1EC",x,s.y*.5f,0,s.x/9f,
                            i%2==0?s.y:s.y*.7f,.078f);
                        Shape(t,"云影断线",Plum,x,s.y*.5f,-.043f,s.x*.07f,s.y*.128f,.014f);
                    }
                }
                var item=p["65"];
                Oval(item,"筋斗云",Gold,0,.165f,0,.90f,.33f,.60f);
                Oval(item,"云心",Gold,-.06f,.3f,0,.5f,.50f,.65f);
                Oval(item,"祥云纹",Paper,-.05f,.266f,-.302f,.20f,.16f,.028f);
            }


            void Backstage()
            {
                foreach(string id in new[]{"68L","68R","68B"})
                {
                    var t=p[id];
                    var s=size[id];
                    Shape(t,"围壁",id=="68B"?Pale:Lilac,0,s.y*.5f,0,s.x,s.y,s.z);
                    foreach(float h in new[]{.06f,s.y-.06f})
                        Shape(t,"墙缘",Plum,0,h,0,s.x+.008f,.12f,s.z+.008f);
                }
                var lamp=p["69"];
                Shape(lamp,"灯座",Amber,0,.12f,0,.8f,.24f,.8f,PrimitiveType.Cylinder);
                Shape(lamp,"灯柱",Slate,0,1,0,.14f,1.75f,.14f,PrimitiveType.Cylinder);
                foreach(float h in new[]{1.76f,2.44f})
                    Shape(lamp,"灯盖",Amber,0,h,0,.78f,.12f,.78f,PrimitiveType.Cylinder);
                Shape(lamp,"固定光源",Gold,0,2.1f,0,.61f,.56f,.61f,PrimitiveType.Cylinder);
                for(int i=-1;i<=1;i+=2)
                    Shape(lamp,"灯芯",Paper,0,2.1f,i*.307f,.105f,.56f,.024f);
                var rack=p["70"];
                Shape(rack,"滑座",Plum,0,.2f,0,5.6f,.4f,.4f);
                Shape(rack,"拉杆",Slate,3.1f,.28f,0,.7f,.16f,.18f);
                Shape(rack,"握把支撑",Slate,3.2f,.56f,0,.1f,.67f,.14f);
                var pole=p["73"];
                Shape(pole,"握把",Gold,0,0,0,.8f,.18f,.35f);
                foreach(int i in new[]{-1,1})
                {
                    Shape(pole,"把端",Amber,i*.35f,0,0,.1f,.19f,.36f);
                    float x=1.7f+i*2.22f;
                    Shape(p["67"],"导轨",Slate,x,.018f,-1.30f,.12f,.024f,3.5f);
                    Shape(p["67"],"卡扣",Gold,x,.06f,-3.07f,.28f,.12f,.14f);
                    Shape(p["67"],"轨端",Plum,x,.06f,.47f,.28f,.12f,.14f);
                }
                foreach(string letter in new[]{"a","b","c"})
                {
                    Shape(p["71"+letter],"签杆",Slate,0,.85f,0,.1f,1.7f,.1f);
                    var cloud=p["72"+letter];
                    Shape(cloud,"云底",Teal,0,-.19f,0,1.5f,.27f,.10f);
                    Oval(cloud,"云心",Teal,0,0,0,.78f,.65f,.098f);
                    foreach(int i in new[]{-1,1})
                        Oval(cloud,"云翼",Teal,i*.49f,-.055f,0,.52f,.425f,.098f);
                }
                var partial=p["74"];
                var soft=Group(partial,"SOFT");
                Oval(soft,"柔边",Pale,0,0,0,1.2f,.5f,.036f);
                Shape(partial,"幕背局部",Ink,0,-.11f,0,1.11f,.22f,.044f);
                Oval(partial,"半片投影",Ink,-.24f,.01f,0,.57f,.455f,.05f);
                var exit=Special(p["BACK"],"EXIT","山门背面 · 原路返回",p["66"].position);
                var d=size["66"];
                foreach(int i in new[]{-1,1})
                    Shape(exit,"出门光缝",Gold,i*d.x*.5f,d.y*.5f,0,.05f,d.y,.06f);
                Shape(exit,"上沿暖光",Gold,0,d.y,0,d.x,.05f,.06f);
                Shape(exit,"返场踏面",Sand,0,.019f,.38f,d.x,.02f,.76f);
                for(int j=0;j<3;j++)
                    Shape(exit,"门前暖光",Gold,0,.033f,.38f+.42f*j,d.x*.60f-j*.14f,.011f,.085f);
            }

            // NPCs stay thin in both dimensions. The actual support surfaces
            // and all story gates remain independent of these silhouettes.
            void Cast()
            {
                foreach(string id in new[]{"54","78","79","80"})
                {
                    var t=p[id];
                    var s=size[id];
                    bool monk=id=="79", man=id=="78", pig=id=="80";
                    float w=pig?.95f:monk?.58f:.74f;
                    string robe=monk?Red:pig?Slate:man?Teal:Plum;
                    Shape(t,"衣摆",robe,0,.33f,0,w,.66f,.083f);
                    Shape(t,"衣身",robe,0,.84f,0,w*.78f,.51f,.08f);
                    Shape(t,"腰带",monk?Gold:Ink,0,.68f,0,w*.93f,.084f,.094f);
                    Oval(t,"面",pig?"F1B394":"F9DEB5",0,1.27f,0,pig?.65f:.46f,.48f,.075f);
                    if(monk)
                    {
                        Shape(t,"袈裟",Gold,.06f,.94f,-.044f,.068f,.43f,.008f)
                            .localRotation=Quaternion.Euler(0,0,-30);
                        Shape(t,"冠座",Red,0,1.55f,0,.48f,.16f,.083f);
                        for(int i=-1;i<=1;i++)
                            Shape(t,"冠叶",Gold,i*.15f,1.682f,0,.12f,i==0?.436f:.275f,.079f);
                        var arm=Group(t,"ARM");
                        p.Add("ARM",arm);
                        arm.localPosition=new Vector3(-.205f,1.02f,-.045f);
                        Shape(arm,"衣袖",Red,-.055f,-.185f,0,.157f,.385f,.01f);
                        Oval(arm,"手",Sand,-.055f,-.403f,0,.13f,.13f,.011f);
                    }
                    else if(pig)
                    {
                        foreach(int i in new[]{-1,1})
                        {
                            Oval(t,"大耳",Sand,i*.365f,1.245f,0,.365f,.32f,.09f);
                            Oval(t,"鼻孔",Amber,i*.065f,1.24f,-.047f,.04f,.05f,.006f);
                        }
                        Oval(t,"鼻",Sand,0,1.24f,-.040f,.29f,.158f,.009f);
                        Shape(t,"僧帽",Ink,0,1.55f,0,.65f,.2f,.085f);
                        Oval(t,"肚腹",Sand,0,.772f,-.041f,.63f,.46f,.016f);
                    }
                    else
                    {
                        float stick=(s.x-.07f)*.5f;
                        Shape(t,"拐杖",Amber,-stick,.55f,0,.07f,1.1f,.087f);
                        Shape(t,"杖头",Amber,-stick+.11f,1.075f,0,.28f,.07f,.088f);
                        Shape(t,"发",man?Paper:Slate,0,1.47f,0,.51f,.17f,.083f);
                        Oval(t,"发髻",man?Slate:Ink,.09f,s.y-.121f,0,.23f,.242f,.086f);
                        if(man) Oval(t,"白须",Paper,-.046f,1.041f,-.042f,.31f,.35f,.014f);
                        Shape(t,"袖",robe,-.356f,.988f,0,.27f,.185f,.082f);
                    }
                }

                var boss=p["85"];
                Shape(boss,"下袍",Plum,0,.42f,0,1.33f,.84f,.81f);
                Shape(boss,"身",Slate,0,1.18f,0,.84f,.83f,.64f);
                Shape(boss,"胸饰",Gold,0,1.26f,-.334f,.245f,.245f,.046f)
                    .localRotation=Quaternion.Euler(0,0,45);
                Oval(boss,"首领尺度占位",Paper,0,1.978f,0,1.195f,1.17f,1.2f);
                foreach(int i in new[]{-1,1})
                {
                    Oval(boss,"眼窝",Plum,.207f*i,2.0f,-.524f,.215f,.195f,.111f);
                    Shape(boss,"飘袖",Plum,.66f*i,1.031f,0,.48f,.88f,.53f);
                    Shape(boss,"骨饰",Paper,.66f*i,1.41f,0,.484f,.143f,.54f);
                    Shape(boss,"发饰",Red,.385f*i,2.51f,0,.22f,.38f,.17f);
                }
                Shape(boss,"冠心",Gold,0,2.59f,0,.293f,.293f,.28f)
                    .localRotation=Quaternion.Euler(0,0,45);
            }
        }
    }
}

