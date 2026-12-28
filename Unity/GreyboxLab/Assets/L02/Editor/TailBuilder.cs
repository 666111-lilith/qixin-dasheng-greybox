using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace WhiteTiger
{
    [InitializeOnLoad]
    public static class TailBuilder
    {
        public const string ScenePath="Assets/L02/L02_40_CreekToLair.unity";
        const string Palette="Assets/L02/Materials/Creek";
        const string Pending="WhiteTiger.TailRoute.pending";
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
        static string Output=>Path.Combine(Root,"_本机","L02后段搭建","回放");
        static string Report=>Path.Combine(Output,"test.txt");

        static TailBuilder()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                    EditorApplication.update+=RunChecks;
            };
        }

        [MenuItem("Tools/L02/Record creek to lair walkthrough")]
        static void Record() => Build(true);

        [MenuItem("Tools/L02/Build and check creek to lair")]
        public static void Build() => Build(false);
        static void Build(bool record)
        {
            Directory.CreateDirectory(Output);
            File.WriteAllText(Report,"L02  |  "+DateTime.Now+"\n");
            try
            {
                var current=SceneManager.GetActiveScene();
                if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                   SceneManager.sceneCount!=1 || current.isDirty)
                    throw new InvalidOperationException("Save edits and open only one scene in edit mode first.");
                if(!File.Exists(ScenePath))
                {
                    var csv=Path.Combine(Root,"设计/关卡设计/L02/溪口至老巢/L02_后段白模放样表.csv");
                    if(!File.Exists(csv)) throw new FileNotFoundException(csv);
                    if(current.path!=MountainBasketBuilder.ScenePath)
                        current=EditorSceneManager.OpenScene(MountainBasketBuilder.ScenePath);
                    MountainBasketBuilder.Validate();
                    CheckSeam(Object.FindObjectOfType<MountainBasket>());
                    if(!EditorSceneManager.SaveScene(current,ScenePath,true)) throw new IOException(ScenePath);
                    current=EditorSceneManager.OpenScene(ScenePath);
                    var entry=Object.FindObjectOfType<MountainBasket>();
                    var root=new GameObject("L02  溪口 · 雾岭 · 老翁与断崖 · 老巢");
                    var run=root.AddComponent<TailRoute>();
                    run.entry=entry;
                    if(!AssetDatabase.IsValidFolder(Palette)) AssetDatabase.CreateFolder("Assets/L02/Materials","Creek");
                    var mats=new Dictionary<string,Material>();
                    Material Mat(string hex)
                    {
                        if(mats.TryGetValue(hex,out var material)) return material;
                        var path=Palette+"/C_"+hex+".mat";
                        material=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(!material)
                        {
                            if(!ColorUtility.TryParseHtmlString("#"+hex,out Color color)) throw new Exception(hex);
                            material=new Material(Shader.Find("Unlit/Color")){color=color};
                            AssetDatabase.CreateAsset(material,path);
                        }
                        return mats[hex]=material;
                    }
                    var all=TailGeometry.Build(root.transform,csv,Mat);
                    run.ids=all.Keys.ToArray();
                    run.objects=run.ids.Select(id=>all[id]).ToArray();
                    // The edit-time view shows the room, the entry and the unlatched silhouettes.
                    for(int i=2;i<=4;i++) all["63C"+i].gameObject.SetActive(false);
                    if(!Object.FindObjectOfType<AudioListener>()) entry.pine.view.gameObject.AddComponent<AudioListener>();
                    Check(run);
                    if(!EditorSceneManager.SaveScene(current)) throw new IOException("Failed to save new route");
                    AssetDatabase.SaveAssets();
                }
                EditorSceneManager.OpenScene(ScenePath);
                var sceneRoute=Object.FindObjectOfType<TailRoute>();
                Check(sceneRoute);
                if(SceneView.lastActiveSceneView)
                    SceneView.lastActiveSceneView.LookAt(new Vector3(44,1.7f,0),Quaternion.Euler(26,-12,0),14,true,true);
                Log("Saved scene loaded. "+sceneRoute.ids.Length+" nodes. Input simulation at 60 Hz.");
                SessionState.SetBool(Pending+".video",record);
                SessionState.SetBool(Pending,true);
                EditorApplication.isPlaying=true;
            }
            catch(Exception ex){Log("FAIL "+ex);Debug.LogException(ex);}
        }

        static void CheckSeam(MountainBasket entry)
        {
            if(!entry || !entry.joinedRoad || !entry.pine) throw new Exception("Missing source level");
            var b=entry.joinedRoad.bounds;
            if(Mathf.Abs(b.max.x-32)>.001f || Mathf.Abs(b.max.y)>.001f || Mathf.Abs(b.size.z-8.6856f)>.001f)
                throw new Exception("Source road moved: "+b);
        }

        static void Check(TailRoute run)
        {
            if(!run || run.ids.Length<55 || run.objects.Any(t=>!t) || run.ids.Length!=run.ids.Distinct().Count())
                throw new InvalidOperationException("Incomplete creek scene or duplicate ID");
            CheckSeam(run.entry);
            var map=run.ids.Zip(run.objects,(key,t)=>(key,t)).ToDictionary(p=>p.key,p=>p.t);
            foreach(var id in new[]{"50","52","61","76","83","84"})
            {
                var b=map[id].GetComponent<BoxCollider>();
                if(!b || Mathf.Abs(b.size.z-8.6856f)>.0001f || Mathf.Abs(map[id].position.y)>.001f)
                    throw new Exception("Invalid stage segment "+id);
            }
            if(map["82"].GetComponent<Collider>() || map["51"].GetComponent<Collider>())
                throw new Exception("Creek or gap unexpectedly has a floor");
        }

        static void Log(string text)=>File.AppendAllText(Report,text+"\n");
        static void RunChecks()
        {
            var r=Object.FindObjectOfType<TailRoute>();
            if(r && !r.Active && Time.frameCount<12) return;
            EditorApplication.update-=RunChecks;
            SessionState.EraseBool(Pending);
            try
            {
                if(!Application.isPlaying || !r) throw new Exception("Missing live route");
                var camera=r.Pine.view;
                var rt=RenderTexture.GetTemporary(1280,720,24);
                var old=camera.targetTexture;
                var active=RenderTexture.active;
                var tex=new Texture2D(1280,720,TextureFormat.RGB24,false);
                try
                {
                    camera.targetTexture=rt;
                    void ReadView()
                    {
                        camera.Render();
                        RenderTexture.active=rt;
                        tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);
                        tex.Apply();
                    }
                    void Capture(string name)
                    {
                        ReadView();
                        File.WriteAllBytes(Path.Combine(Output,name+".png"),tex.EncodeToPNG());
                    }
                    Action video=null;
                    if(SessionState.GetBool(Pending+".video",false))
                    {
                        string folder=Path.Combine(Output,"Frames-"+DateTime.Now.ToString("yyyyMMdd-HHmmss"));
                        Directory.CreateDirectory(folder);
                        int frame=0;
                        video=()=>{
                            ReadView();
                            File.WriteAllBytes(Path.Combine(folder,(frame++).ToString("D4")+".jpg"),tex.EncodeToJPG(94));
                        };
                    }
                    TailRouteTests.Run(r,Capture,Log,video);
                    Log("PASS. Creek to lair.");
                }
                finally
                {
                    camera.targetTexture=old;
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.DestroyImmediate(tex);
                }
            }
            catch(Exception ex){Log("FAIL "+ex);Debug.LogException(ex);}
            finally {EditorApplication.isPlaying=false;}
        }
    }
}
