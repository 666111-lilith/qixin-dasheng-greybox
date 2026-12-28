using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using GreyboxWorkbench;

namespace WhiteTiger
{
    // The spreadsheet supplies first placement only. Never regenerate over
    // a working scene; use Workbench for later manual geometry changes.
    public static class MountainBasketBuilder
    {
        public const string ScenePath="Assets/L02/L02_20_MountainBasket.unity";
        const string Source="Assets/L02/L02_30_PineSlope.unity";
        const string Palette="Assets/L02/Materials/Basket";
        static string Root=>Path.GetFullPath(Path.Combine(Application.dataPath,"../../.."));
        public static string Output=>Path.Combine(Root,"_本机","L02-20检查");
        static void Tag(GameObject go,string id,string note,GreyboxKind kind)
        {
            var s=new SerializedObject(go.AddComponent<GreyboxElement>());
            s.FindProperty("elementId").stringValue="L02-20-"+id;
            s.FindProperty("phase").intValue=(int)GreyboxPhase.Shared;
            s.FindProperty("kind").intValue=(int)kind;
            s.FindProperty("designNote").stringValue=note;
            s.ApplyModifiedPropertiesWithoutUndo();
        }

        // Add just the teaching room exit to an existing blockout. Never rebuild
        // the hand placed level, or overwrite a door the designer already moved.
        [MenuItem("Tools/L02/Add teaching room exit to saved scene %#&F10")]
        static void AddRoomDoor()
        {
            var scene=SceneManager.GetActiveScene();
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling ||
                scene.path!=ScenePath || scene.isDirty || SceneManager.sceneCount!=1)
                throw new InvalidOperationException("Open just the saved Mountain Basket scene in Edit mode.");
            Validate();
            var run=UnityEngine.Object.FindObjectOfType<MountainBasket>();
            if(run.ids.Contains("RM-EXIT")) return;
            var parts=run.ids.Zip(run.objects,(id,t)=>(id,t)).ToDictionary(x=>x.id,x=>x.t);
            AddExit(run,parts,hex=>AssetDatabase.LoadAssetAtPath<Material>(
                Palette+"/MB_"+hex.TrimStart('#')+".mat") ?? throw new Exception("Missing colour "+hex));
            foreach(Transform t in parts["ROOMART"])
                if(t.name=="出山指引") t.gameObject.SetActive(false);
            EditorSceneManager.MarkSceneDirty(scene);
            Validate();
            if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Cannot save room exit");
            EditorSceneManager.OpenScene(ScenePath);
            Validate();
            Debug.Log("L02-20 teaching room exit saved and reloaded.");
        }

        static void AddExit(MountainBasket run,Dictionary<string,Transform> parts,Func<string,Material> mat)
        {
            var floor=parts["RM"];
            var door=new GameObject("RM-EXIT  教学房出山门（仅三维）").transform;
            door.SetParent(run.room,false);
            door.position=floor.TransformPoint(.5f,.5f,-.5f)+2*Vector3.forward;
            Tag(door.gameObject,"RM-EXIT","教学房侧墙门底中心 · 三维走近按 F 出山",GreyboxKind.Goal);
            parts.Add("RM-EXIT",door);
            BasketScenery.BuildExit(parts,mat);
            run.ids=parts.Keys.ToArray();
            run.objects=parts.Values.ToArray();
        }

        [MenuItem("Tools/L02/Create or check Mountain Basket %#&F8")]
        public static void Run()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling)
                throw new InvalidOperationException("Leave Play mode and wait for script import first.");
            Directory.CreateDirectory(Output);
            try
            {
                var scene=SceneManager.GetActiveScene();
                if(scene.isDirty || SceneManager.sceneCount!=1)
                    throw new InvalidOperationException("Keep just one clean scene open; user changes must be saved separately.");
                var csv=Path.Combine(Root,"设计/关卡设计/L02/旋山与饭篮/L02-20_白模放样表.csv");

                if(File.Exists(ScenePath))
                {
                    if(scene.path!=ScenePath) EditorSceneManager.OpenScene(ScenePath);
                }
                else
                {
                    if(!File.Exists(csv)) throw new FileNotFoundException(csv);
                    if(scene.path!=Source) scene=EditorSceneManager.OpenScene(Source);
                    var pine=UnityEngine.Object.FindObjectOfType<PineSlope>();
                    if(!pine || !pine.player || !pine.view) throw new Exception("Pine slope is missing");
                    if(!EditorSceneManager.SaveScene(scene,ScenePath,true)) throw new IOException(ScenePath);
                    scene=EditorSceneManager.OpenScene(ScenePath);
                    Build(File.ReadAllLines(csv));
                    Validate();
                    if(!EditorSceneManager.SaveScene(scene)) throw new IOException("Could not save working scene");
                    AssetDatabase.SaveAssets();
                    EditorSceneManager.OpenScene(ScenePath);
                }
                Validate();
                if(SceneView.lastActiveSceneView)
                    SceneView.lastActiveSceneView.LookAt(new Vector3(-19,1,2),Quaternion.Euler(32,-12,0),13f,true,true);
                File.WriteAllText(Path.Combine(Output,"status.txt"),"SCENE SAVED AND RELOADED. Entering play mode.");
                MountainBasketCheck.Queue();
            }
            catch(Exception e)
            {
                File.WriteAllText(Path.Combine(Output,"status.txt"),e.ToString());
                throw;
            }
        }

        static void Build(string[] lines)
        {
            var pine=UnityEngine.Object.FindObjectOfType<PineSlope>();
            pine.enabled=false;
            var run=new GameObject("L02-20  旋山与饭篮").AddComponent<MountainBasket>();
            run.pine=pine;
            run.outside=new GameObject("20A  幕上主路 · 旋山与篮口").transform;
            run.room=new GameObject("20B  幕后教学房").transform;
            run.interior=new GameObject("20C  饭篮内部 · 局部 Z +60").transform;
            run.interior.position=new Vector3(0,0,60);
            var parts=new Dictionary<string,Transform>();
            if(!AssetDatabase.IsValidFolder(Palette)) AssetDatabase.CreateFolder("Assets/L02/Materials","Basket");
            var colors=new Dictionary<string,Material>();
            Material ColorMat(string hex)
            {
                if(colors.TryGetValue(hex,out var result)) return result;
                string path=Palette+"/MB_"+hex.TrimStart('#')+".mat";
                var existing=AssetDatabase.LoadAssetAtPath<Material>(path);
                if(existing) return colors[hex]=existing;
                if(!ColorUtility.TryParseHtmlString(hex,out Color color)) throw new Exception(hex);
                var mat=new Material(Shader.Find("Unlit/Color")){color=color};
                AssetDatabase.CreateAsset(mat,path);
                return colors[hex]=mat;
            }

            foreach(var row in lines.Skip(1))
            {
                if(string.IsNullOrWhiteSpace(row)) continue;
                var a=row.Split(',');
                var id=a[0];
                if(a[2]=="现场" || id.StartsWith("EDGE")) continue;
                bool inner=a[3]=="篮内局部";
                bool teaching=id=="RM" || id=="NPC" || id.StartsWith("LAND-");
                var root=inner ? run.interior : teaching ? run.room : run.outside;
                bool box=a[4]=="中心";
                var go=box ? GameObject.CreatePrimitive(PrimitiveType.Cube) : new GameObject();
                go.name=id+"  "+a[1];
                go.transform.SetParent(root,false);
                float N(int i)=>float.Parse(a[i],CultureInfo.InvariantCulture);
                go.transform.localPosition=new Vector3(N(5),N(6),N(7));
                var kind=GreyboxKind.Block;
                if(box)
                {
                    go.transform.localScale=new Vector3(N(8),N(9),N(10));
                    if(id.EndsWith("-VIS")) UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                    if(id=="ROAD" || id=="RM") kind=GreyboxKind.Floor;
                    else if(id.StartsWith("CUR") || id.StartsWith("MT") || id.StartsWith("W")) kind=GreyboxKind.Wall;
                    else kind=GreyboxKind.Platform;
                }
                else if(id=="START" || id.StartsWith("SP")) kind=GreyboxKind.PlayerStart;
                else if(id.StartsWith("DOOR")) kind=GreyboxKind.Goal;
                else kind=GreyboxKind.Checkpoint;
                Tag(go,id,a[1]+" · "+a[4]+" · "+a[11],kind);
                parts.Add(id,go.transform);
            }
            void Extra(string id,Transform root)
            {
                var t=new GameObject(id).transform;
                t.SetParent(root,false);
                parts.Add(id,t);
            }
            Extra("ROOMART",run.room);
            for(int i=1;i<=3;i++) Extra("RIM"+i,run.interior);
            for(int i=1;i<=8;i++) Extra("ROCK"+i,run.interior);
            BasketScenery.Build(parts,ColorMat);
            for(int i=1;i<=8;i++) parts["ROCK"+i].gameObject.SetActive(false);
            AddExit(run,parts,ColorMat);

            // Additional walking bounds in the copy only. The ground solids
            // still meet at -6. Never enlarge or rescale the original G01.
            run.joinedRoad=run.gameObject.AddComponent<BoxCollider>();
            run.joinedRoad.isTrigger=true;
            ApplyBounds(run);
            pine.player.transform.position=parts["START"].position;
            pine.view.orthographic=true;
            pine.view.orthographicSize=5.1f;
            pine.view.farClipPlane=48;
            pine.view.transform.SetPositionAndRotation(parts["START"].position+new Vector3(3.6f,2.05f,-28),Quaternion.identity);
            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        }

        static void ApplyBounds(MountainBasket run)
        {
            Physics.SyncTransforms();
            var road=run.objects[Array.IndexOf(run.ids,"ROAD")];
            var b=run.pine.player.ground.bounds;
            b.Encapsulate(new Bounds(road.position,road.lossyScale));
            run.joinedRoad.center=b.center;
            run.joinedRoad.size=b.size;
            Physics.SyncTransforms();
        }

        public static void Validate()
        {
            var scene=SceneManager.GetActiveScene();
            var run=UnityEngine.Object.FindObjectOfType<MountainBasket>();
            if(!run || scene.path!=ScenePath || run.objects.Any(t=>!t) || run.objects.Length<80)
                throw new Exception("Missing bindings or wrong scene");
            var all=scene.GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<GreyboxElement>(true)).ToArray();
            if(all.Select(e=>e.ElementId).Distinct().Count()!=all.Length ||
               all.Any(e=>string.IsNullOrWhiteSpace(e.ElementId))) throw new Exception("Check Greybox IDs");
            if(Mathf.Abs(run.joinedRoad.bounds.min.x+33)>.001f || Mathf.Abs(run.joinedRoad.bounds.max.x-32)>.001f)
                throw new Exception("Walking limits must be -33 to 32, got "+run.joinedRoad.bounds+" ground "+run.pine.player.ground.bounds);
            Debug.Log($"L02-20 verified {all.Length} unique IDs, {run.objects.Length} references");
        }
    }
}
