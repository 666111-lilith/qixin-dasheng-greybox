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
    public static class EncounterBuilder
    {
        public const string ScenePath="Assets/L02/L02_10_ThreeEncounters.unity";
        const string Palette="Assets/L02/Materials/Encounters";
        const string Pending="WhiteTiger.ThreeEncounters.pending";
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
        static string Output=>Path.Combine(Root,"_本机","L02三遇","回放");
        static string Report=>Path.Combine(Output,"test.txt");

        static EncounterBuilder()
        {
            EditorApplication.playModeStateChanged+=state=>{
                if(state==PlayModeStateChange.EnteredPlayMode && SessionState.GetBool(Pending,false))
                    EditorApplication.update+=RunChecks;
            };
        }

        [MenuItem("Tools/L02/Record three encounters walkthrough")]
        public static void Record() => Build(true);

        [MenuItem("Tools/L02/Build and check three encounters")]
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
                    if(current.path!=TailBuilder.ScenePath)
                        current=EditorSceneManager.OpenScene(TailBuilder.ScenePath);
                    var source=Object.FindObjectOfType<TailRoute>();
                    if(!source || !source.entry) throw new Exception("Missing source route");
                    if(!EditorSceneManager.SaveScene(current,ScenePath,true)) throw new IOException(ScenePath);
                    current=EditorSceneManager.OpenScene(ScenePath);
                    var root=new GameObject("L02  三遇与回场");
                    var run=root.AddComponent<ThreeEncounters>();
                    run.route=Object.FindObjectOfType<TailRoute>();
                    run.route.startAtCreek=false;
                    EditorUtility.SetDirty(run.route);
                    if(!AssetDatabase.IsValidFolder(Palette)) AssetDatabase.CreateFolder("Assets/L02/Materials","Encounters");
                    var mats=new Dictionary<string,Material>();
                    Material Mat(string hex)
                    {
                        if(mats.TryGetValue(hex,out var material)) return material;
                        var path=Palette+"/E_"+hex+".mat";
                        material=AssetDatabase.LoadAssetAtPath<Material>(path);
                        if(!material)
                        {
                            if(!ColorUtility.TryParseHtmlString("#"+hex,out Color color)) throw new Exception(hex);
                            material=new Material(Shader.Find("Unlit/Color")){color=color};
                            AssetDatabase.CreateAsset(material,path);
                        }
                        return mats[hex]=material;
                    }
                    var all=EncounterArt.Build(root.transform,Mat);
                    run.ids=all.Keys.ToArray();
                    run.objects=run.ids.Select(id=>all[id]).ToArray();
                    var entry=run.route.entry;
                    Transform Anchor(string key)=>entry.objects[Array.IndexOf(entry.ids,key)];
                    Transform Actor(string key)=>run.route.objects[Array.IndexOf(run.route.ids,key)];
                    var girl=Anchor("GIRL").position;
                    all["BONE1"].position=girl+Vector3.back*.12f;
                    all["BONE2"].position=Actor("54").position+Vector3.back*.12f;
                    all["BONE3"].position=Actor("78").position+Vector3.back*.12f;
                    all["BAND"].position=Actor("78").position+new Vector3(-1.4f,1.2f,-1.5f);
                    all["GHOST"].position=Actor("78").position+Vector3.left*1.4f;
                    foreach(var key in new[]{"BONE1","BONE2","BONE3","BAND","GHOST"})
                        all[key].gameObject.SetActive(false);
                    all["GIFT"].position=girl;
                    all["SHA"].position=girl+new Vector3(-8.2f,0,.75f);
                    all["HORSE"].position=girl+new Vector3(-9.98f,0,1.2f);
                    Anchor("BOWL").gameObject.SetActive(false);
                    entry.Motor.transform.position=new Vector3(girl.x-4.22f,0,-2.4f);
                    entry.pine.view.transform.SetPositionAndRotation(new Vector3(girl.x-4.43f,1.85f,-28),Quaternion.identity);
                    entry.pine.view.orthographic=true;
                    entry.pine.view.orthographicSize=4.06f;
                    EditorSceneManager.MarkSceneDirty(current);
                    Check(run);
                    if(!EditorSceneManager.SaveScene(current)) throw new IOException("Failed to save new route");
                    AssetDatabase.SaveAssets();
                }
                EditorSceneManager.OpenScene(ScenePath);
                var sceneRoute=Object.FindObjectOfType<ThreeEncounters>();
                Check(sceneRoute);
                if(SceneView.lastActiveSceneView)
                    SceneView.lastActiveSceneView.LookAt(new Vector3(-20.93f,1.85f,0),Quaternion.identity,8.4f,true,true);
                Log("Saved scene loaded. "+sceneRoute.ids.Length+" nodes. Input simulation at 60 Hz.");
                SessionState.SetBool(Pending+".video",record);
                SessionState.SetBool(Pending,true);
                EditorApplication.isPlaying=true;
            }
            catch(Exception ex)
            {
                Log("FAIL "+ex);
                Debug.LogException(ex);
                if(Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        static void Check(ThreeEncounters run)
        {
            if(!run || !run.route || run.route.startAtCreek || run.ids.Length!=run.objects.Length ||
               run.objects.Any(t=>!t) || run.ids.Distinct().Count()!=run.ids.Length)
                throw new InvalidOperationException("Incomplete opening or incorrect start");
            foreach(var key in new[]{"BONE1","BONE2","BONE3","SHA","HORSE","BAND","GHOST","GIFT"})
                if(!run.Part(key) || run.Part(key).GetComponentInChildren<Collider>(true))
                    throw new Exception("Missing or colliding paper puppet "+key);
        }

        static void Log(string text)=>File.AppendAllText(Report,text+"\n");
        static void RunChecks()
        {
            var r=Object.FindObjectOfType<ThreeEncounters>();
            if(r && !r.Ready && Time.frameCount<12) return;
            EditorApplication.update-=RunChecks;
            SessionState.EraseBool(Pending);
            try
            {
                if(!Application.isPlaying || !r) throw new Exception("Missing live route");
                var camera=r.View;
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
                        var captions=Path.Combine(folder,"captions.tsv");
                        var overlay=Path.Combine(folder,"overlay.tsv");
                        int frame=0;
                        video=()=>{
                            // Camera.Render omits IMGUI. Save its actual layout alongside the frames.
                            File.AppendAllText(captions,$"{frame}\t{r.Title}\t{r.Line}\t{r.Hint}\t{r.Fade:F3}\n");
                            using(var file=File.AppendText(overlay))
                                r.DrawOverlay(rt.width,rt.height,(box,color,text,size)=>
                                    file.WriteLine($"{frame}\t{Mathf.RoundToInt(box.x)}\t{Mathf.RoundToInt(box.y)}\t"+
                                        $"{Mathf.RoundToInt(box.width)}\t{Mathf.RoundToInt(box.height)}\t"+
                                        $"{ColorUtility.ToHtmlStringRGBA(color)}\t{size}\t{text}"));
                            ReadView();
                            File.WriteAllBytes(Path.Combine(folder,(frame++).ToString("D4")+".jpg"),tex.EncodeToJPG(94));
                        };
                    }
                    EncounterTests.Run(r,Capture,Log,video);
                    Log("PASS. Three encounters to lair.");
                }
                finally
                {
                    camera.targetTexture=old;
                    RenderTexture.active=active;
                    RenderTexture.ReleaseTemporary(rt);
                    Object.DestroyImmediate(tex);
                }
                if(Application.isBatchMode) EditorApplication.Exit(0);
            }
            catch(Exception ex)
            {
                Log("FAIL "+ex);
                Debug.LogException(ex);
                if(Application.isBatchMode) EditorApplication.Exit(1);
            }
            finally {EditorApplication.isPlaying=false;}
        }
    }
}
