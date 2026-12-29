using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace WhiteTiger
{
    // L02-D75. Discovery is a visual clue, independent of the push collider.
    [RequireComponent(typeof(Camera))]
    public sealed class MountainSight : MonoBehaviour
    {
        public const float Radius=.14f; // fraction of viewport height
        public const float Dwell=1.20f; // seconds of uninterrupted contact
        public const float Margin=.12f;
        public static bool InView(Vector2 point) =>
            point.x>=0 && point.x<=1 && point.y>=0 && point.y<=1;

        // A completed discovery persists. Avoid an extra tick of dwell caused by
        // accumulated float error at the exact 30/60/120 Hz boundary.
        public static float Advance(float progress,bool covered,float dt)
        {
            if(progress>=1) return 1;
            if(!covered) return 0;
            float next=progress+dt/Dwell;
            return next>=1-1e-5f ? 1 : next;
        }

        public static string Feedback(float progress) =>
            $"保持光圈覆盖    ·    探测中  {Mathf.FloorToInt(progress*100)}%";
        public float Progress {get; private set;}
        public bool Found => Progress>=1;
        public bool Touching {get; private set;}

        Camera view;
        Transform art;
        Material lens,outline;
        Mesh quad;
        Renderer edge,baseLine;
        readonly List<Renderer> faces=new List<Renderer>(), grips=new List<Renderer>();
        MaterialPropertyBlock paint;
        // Same rectangles for the radius test and the signed distance outline.
        // A negative half width marks a ridge (square rotated by 45 degrees).
        readonly Vector4[] pieces=new Vector4[12];
        readonly Vector4[] markers=new Vector4[2];
        int count;
        Color hiddenFace,hiddenLine,shownFace,shownLine;
        float lastPaint=-1;

        // The standalone slope uses only the circular lens, without a mountain panel.
        void Awake()
        {
            lens=new Material(Resources.Load<Shader>("L02SightLens"));
        }

        public void Initialise(Transform panel,Transform wing)
        {
            paint=new MaterialPropertyBlock();
            view=GetComponent<Camera>();
            art=panel.Find("外观");
            int marker=0;
            foreach(Transform t in art)
            {
                var r=t.GetComponent<Renderer>();
                switch(t.name)
                {
                    case "山脚": case "山身": case "山脊":
                        var p=t.localPosition;
                        var s=t.localScale*.5f;
                        // The body's bottom lies just inside the foot. Extend
                        // it further into that solid so the join cannot glow.
                        if(t.name=="山身") { p.y-=.18f; s.y+=.18f; }
                        pieces[count++]=new Vector4(p.x,p.y,t.name=="山脊" ? -s.x : s.x,s.y);
                        faces.Add(r);
                        break;
                    case "底边": baseLine=r; break;
                    case "轴线": r.enabled=false; break;
                    case "推山标记":
                        markers[marker++]=new Vector4(t.localPosition.x,t.localPosition.y,t.localScale.x*.70710678f,0);
                        grips.Add(r);
                        break;
                    case "握点": grips.Add(r); break;
                }
            }
            hiddenFace=wing.Find("外观/山脚").GetComponent<Renderer>().sharedMaterial.color;
            hiddenLine=wing.Find("外观/底边").GetComponent<Renderer>().sharedMaterial.color;
            shownFace=faces[0].sharedMaterial.color;
            shownLine=baseLine.sharedMaterial.color;
            outline=new Material(Resources.Load<Shader>("L02MountainOutline"));
            outline.SetVectorArray("_Shapes",pieces);
            outline.SetVectorArray("_Markers",markers);
            outline.SetInt("_Count",count);
            var border=new GameObject("中峰探测轮廓",typeof(MeshFilter),typeof(MeshRenderer));
            border.transform.SetParent(art,false);
            // Sit just in front of the sheet, behind the player and staff.
            border.transform.localPosition=Vector3.back*.055f;
            float w=panel.localScale.x*.5f+.25f,h=panel.localScale.y*.5f+.25f;
            quad=new Mesh {name="中峰轮廓范围"};
            quad.vertices=new[]{new Vector3(-w,-h),new Vector3(-w,h),new Vector3(w,h),new Vector3(w,-h)};
            quad.triangles=new[]{0,1,2,0,2,3};
            border.GetComponent<MeshFilter>().sharedMesh=quad;
            edge=border.GetComponent<Renderer>();
            edge.shadowCastingMode=ShadowCastingMode.Off;
            edge.sharedMaterial=outline;
            ResetScan(false);
        }

        public void ResetScan(bool keepDiscovery)
        {
            if(!keepDiscovery) Progress=0;
            Close();
        }

        public void Close()
        {
            enabled=false;
            Touching=false;
            if(!Found) Progress=0;
            Paint();
        }

        public void RevealByPush()
        {
            Progress=1;
            Close();
        }

        // Before the lesson the view is orthographic, looking along +Z.
        // Test circle / actual mountain shapes, not the empty corners of MT-B.
        bool Overlaps(Vector2 pointer)
        {
            var world=view.ViewportToWorldPoint(new Vector3(pointer.x,pointer.y,
                view.transform.InverseTransformPoint(art.position).z));
            Vector2 hit=art.InverseTransformPoint(world);
            var scale=art.lossyScale;
            float radius=2*view.orthographicSize*Radius+Margin;
            for(int i=0;i<count;i++)
            {
                var box=pieces[i];
                Vector2 d=hit-new Vector2(box.x,box.y);
                if(box.z<0) d=new Vector2(d.x+d.y,d.x-d.y)*.70710678f;
                float dx=Mathf.Max(0,Mathf.Abs(d.x)-Mathf.Abs(box.z))*scale.x;
                float dy=Mathf.Max(0,Mathf.Abs(d.y)-box.w)*scale.y;
                if(dx*dx+dy*dy<=radius*radius) return true;
            }
            return false;
        }

        public void Sweep(float dt,Vector2? pointer,bool canInspect)
        {
            var pos=pointer??new Vector2(-2,-2);
            Touching=InView(pos) && canInspect && Overlaps(pos);
            if(!Found)
            {
                Progress=Advance(Progress,Touching,dt);
                Paint();
            }
            PointLens(pos,Touching ? Progress : 0);
        }

        public void PointLens(Vector2 pointer, float progress)
        {
            if(!InView(pointer)) pointer=new Vector2(-2,-2);
            lens.SetVector("_Lens",new Vector4(pointer.x,pointer.y,Radius,progress));
        }

        void Paint()
        {
            if(!edge || lastPaint==Progress) return;
            lastPaint=Progress;
            foreach(var r in grips) r.enabled=Found;
            edge.enabled=Progress>0;
            outline.SetFloat("_Reveal",Progress);
            outline.SetFloat("_Found",Found ? 1 : 0);
            float fill=Mathf.SmoothStep(0,1,Progress);
            paint.SetColor("_Color",Color.Lerp(hiddenFace,shownFace,fill));
            foreach(var face in faces) face.SetPropertyBlock(paint);
            paint.SetColor("_Color",Color.Lerp(hiddenLine,shownLine,fill));
            baseLine.SetPropertyBlock(paint);
        }

        void OnRenderImage(RenderTexture source,RenderTexture destination)
        {
            Graphics.Blit(source,destination,lens);
        }

        void OnDestroy()
        {
            Destroy(lens);
            Destroy(outline);
            Destroy(quad);
        }
    }
}
