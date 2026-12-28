using UnityEngine;
using UnityEngine.Rendering;

namespace WhiteTiger
{
    // Camera-local paper cutouts are only the near edges of the two mountains.
    // They carry no physics and share the blockout's unlit cube/material.
    internal sealed class MountainPassageView
    {
        public const float SceneChange=.62f;
        readonly Camera camera;
        readonly Transform foreground, gold, jade, opening;
        readonly Mesh cube;
        readonly Material paper;

        public MountainPassageView(Camera view,Transform panel,Transform outside)
        {
            camera=view;
            cube=panel.GetComponent<MeshFilter>().sharedMesh;
            // The collider's own renderer is disabled and still has the default
            // lit material. Use the visible face's unlit material instead.
            foreach(var surface in panel.GetComponentsInChildren<MeshRenderer>())
                if(surface.enabled) { paper=surface.sharedMaterial; break; }
            // A flat patch of room colour glimpsed through the opening. The
            // teacher and room geometry stay out of view until full occlusion.
            opening=Sheet(outside,"缝后透光",0,0,0,panel.lossyScale.x,8,"#E6E0ED");
            opening.position=panel.position+new Vector3(0,-1,panel.lossyScale.x*.5f+1);

            foreground=Group(view.transform,"穿幕近景");
            gold=Group(foreground,"中峰近沿");
            jade=Group(foreground,"侧峰近沿");
            Sheet(jade,"青山",-.55f,0,1.5f,1.10f,1.4f,"#467E79");
            Sheet(jade,"青山阴面",-.58f,0,1.45f,1.04f,1.4f,"#265A56");
            Sheet(jade,"山棱",-.03f,0,1.4f,.012f,1.4f,"#85ABA8");
            Sheet(gold,"金山",.59f,0,1.3f,1.18f,1.4f,"#B05C28");
            Sheet(gold,"山沿",.59f,0,1.25f,1.14f,1.4f,"#E9B36B");
            Sheet(gold,"背光面",.59f,0,1.2f,1.12f,1.4f,"#884521");
            Sheet(gold,"中轴",.59f,0,1.15f,.022f,1.4f,"#65341F");
            // The two diamond grips are the same marks seen on the open panel.
            foreach(float x in new[]{.19f,.99f})
            {
                Diamond(x,1.1f,.245f,"#68341E");
                Diamond(x,1.05f,.188f,"#D38945");
                Diamond(x,1f,.145f,"#884521");
                Diamond(x,.95f,.065f,"#FFCA55");
            }
            Hide();
        }

        static Transform Group(Transform parent,string name)
        {
            var t=new GameObject(name).transform;
            t.SetParent(parent,false);
            return t;
        }

        Transform Sheet(Transform parent,string name,float x,float y,float z,float width,float height,string hex)
        {
            var t=Group(parent,name);
            t.localPosition=new Vector3(x,y,z);
            t.localScale=new Vector3(width,height,.01f);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh=cube;
            var r=t.gameObject.AddComponent<MeshRenderer>();
            r.sharedMaterial=paper;
            r.shadowCastingMode=ShadowCastingMode.Off;
            ColorUtility.TryParseHtmlString(hex,out Color color);
            var properties=new MaterialPropertyBlock();
            properties.SetColor("_Color",color);
            r.SetPropertyBlock(properties);
            return t;
        }

        void Diamond(float x,float z,float size,string color)
        {
            Sheet(gold,"握点",x,-.08f,z,size,size,color).localRotation=Quaternion.Euler(0,0,45);
        }

        public void ShowOpening(bool open)
        {
            if(opening.gameObject.activeSelf!=open) opening.gameObject.SetActive(open);
        }

        public void Hide()
        {
            if(foreground.gameObject.activeSelf) foreground.gameObject.SetActive(false);
        }

        static float Ease(float a,float b,float t)=>Mathf.SmoothStep(0,1,Mathf.InverseLerp(a,b,t));

        public void Frame(float t,bool left,Vector3 startFocus,Vector3 feet,Vector3 room,float roadSize,float roomSize)
        {
            // The first and last poses match the normal road / classroom shots.
            // Only a slight pitch before the wipe, never an orbit or depth mode.
            var close=feet+Vector3.up*.94f;
            Vector3 focus;
            float pitch=0,size;
            float closeSize=Mathf.Max(1.31f,1.68f/camera.aspect);
            if(t<SceneChange)
            {
                focus=Vector3.Lerp(startFocus,close,Ease(0,.36f,t));
                size=Mathf.Lerp(roadSize,closeSize,Ease(.06f,.54f,t));
                // A right-side entry must not pan on to the girl before the wipe.
                focus.x=Mathf.Min(focus.x,startFocus.x+(roadSize-size)*camera.aspect+1.8f);
                pitch=8*Ease(.13f,.41f,t);
            }
            else
            {
                float pull=Ease(SceneChange,1,t);
                focus=Vector3.Lerp(close,new Vector3(room.x,2.15f,room.z),pull);
                size=Mathf.Lerp(closeSize,roomSize,pull);
            }
            var look=Quaternion.Euler(pitch,0,0);
            camera.transform.SetPositionAndRotation(focus-look*Vector3.forward*28,look);
            camera.orthographicSize=size;

            // A mirrored wipe for the opposite entrance. Both sets are fully
            // hidden around SceneChange, including at low frame rates.
            if(t<=.32f || t>=.83f) { Hide(); return; }
            foreground.gameObject.SetActive(true);
            foreground.localScale=new Vector3((left?1:-1)*size*2*camera.aspect,size*2,1);
            float edge=.5f-.32f*Ease(.32f,.51f,t)-.77f*Ease(.51f,.616f,t)
                        -1.10f*Ease(.624f,.83f,t);
            gold.localPosition=new Vector3(edge,0,0);
            jade.localPosition=new Vector3(-.5f+.25f*Ease(.32f,.54f,t)*(1-Ease(.58f,.65f,t)),0,0);
        }
    }
}
