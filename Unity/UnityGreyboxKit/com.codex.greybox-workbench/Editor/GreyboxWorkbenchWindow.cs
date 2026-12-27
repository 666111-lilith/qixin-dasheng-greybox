using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace GreyboxWorkbench.Editor
{
    public sealed class GreyboxWorkbenchWindow : EditorWindow
    {
        private GreyboxPhase phase = GreyboxPhase.Core3D;
        private Vector2 scroll;
        private const string LayoutPath = "Assets/Greybox/level_layout.json";
        private static readonly Dictionary<GreyboxKind, Vector3> DefaultSizes = new Dictionary<GreyboxKind, Vector3>
        {
            { GreyboxKind.Floor, new Vector3(8f, 0.4f, 8f) },
            { GreyboxKind.Wall, new Vector3(4f, 3f, 0.4f) },
            { GreyboxKind.Platform, new Vector3(3f, 0.4f, 3f) },
            { GreyboxKind.Block, new Vector3(1f, 1f, 1f) },
            { GreyboxKind.PlayerStart, new Vector3(0.6f, 0.9f, 0.6f) },
            { GreyboxKind.Goal, new Vector3(1.5f, 2f, 1.5f) },
            { GreyboxKind.PuzzleArea, new Vector3(3f, 2f, 3f) },
            { GreyboxKind.Checkpoint, new Vector3(1.5f, 2f, 1.5f) },
            { GreyboxKind.CameraArea, new Vector3(8f, 4f, 8f) }
        };

        [MenuItem("Tools/Greybox Workbench")]
        private static void Open()
        {
            GetWindow<GreyboxWorkbenchWindow>("Greybox Workbench");
        }

        private void OnGUI()
        {
            scroll = EditorGUILayout.BeginScrollView(scroll);
            EditorGUILayout.LabelField("关卡白模工作台", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("创建带稳定编号的空间对象和镜头方案标记。使用 Scene 视图手柄调整位置、朝向和尺寸。", MessageType.Info);

            phase = (GreyboxPhase)EditorGUILayout.EnumPopup("创建到流程阶段", phase);
            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("空间白模", EditorStyles.boldLabel);
            DrawCreateButton("地面", GreyboxKind.Floor);
            DrawCreateButton("墙体", GreyboxKind.Wall);
            DrawCreateButton("平台", GreyboxKind.Platform);
            DrawCreateButton("方块", GreyboxKind.Block);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("流程与玩法标记", EditorStyles.boldLabel);
            DrawCreateButton("玩家起点（仅标记）", GreyboxKind.PlayerStart);
            DrawCreateButton("目标区域（仅标记）", GreyboxKind.Goal);
            DrawCreateButton("机关区域（仅标记）", GreyboxKind.PuzzleArea);
            DrawCreateButton("检查点（仅标记）", GreyboxKind.Checkpoint);

            EditorGUILayout.Space(6f);
            EditorGUILayout.LabelField("视角方案标记", EditorStyles.boldLabel);
            DrawCreateButton("镜头区域（参数在 Inspector）", GreyboxKind.CameraArea);

            EditorGUILayout.Space(8f);
            if (GUILayout.Button("检查并修复重复编号"))
                RepairDuplicateIds();

            EditorGUILayout.Space(8f);
            EditorGUILayout.LabelField("与 Codex 交换场景改动", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox("先导出 JSON。Codex 可直接修改同一文件中的物体编号、位置、尺寸和镜头参数，再点“应用 JSON”。若你在导出后又改了场景，导入会拦截，避免覆盖新改动。", MessageType.None);
            if (GUILayout.Button("导出场景到 Assets/Greybox/level_layout.json"))
                ExportLayout();
            if (GUILayout.Button("应用 JSON 到当前场景"))
                ImportLayout();

            EditorGUILayout.HelpBox("标记目前用于设计记录与场景识别，不会自动控制玩家、机关或摄像机。", MessageType.Warning);
            EditorGUILayout.EndScrollView();
        }

        private void DrawCreateButton(string label, GreyboxKind kind)
        {
            if (GUILayout.Button(label))
                CreateElement(kind);
        }

        private void CreateElement(GreyboxKind kind)
        {
            GameObject go;
            if (kind == GreyboxKind.PlayerStart)
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            else if (kind == GreyboxKind.PuzzleArea || kind == GreyboxKind.Checkpoint || kind == GreyboxKind.CameraArea)
                go = new GameObject();
            else
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);

            go.name = kind.ToString();
            go.transform.position = NextPosition(kind);
            go.transform.localScale = DefaultSizes[kind];

            if (kind == GreyboxKind.PlayerStart)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null) DestroyImmediate(collider);
            }

            if (kind == GreyboxKind.PuzzleArea || kind == GreyboxKind.Checkpoint || kind == GreyboxKind.CameraArea)
            {
                BoxCollider volume = go.AddComponent<BoxCollider>();
                volume.isTrigger = true;
            }

            GreyboxElement element = go.AddComponent<GreyboxElement>();
            SerializedObject serialized = new SerializedObject(element);
            serialized.FindProperty("kind").enumValueIndex = (int)kind;
            serialized.FindProperty("phase").enumValueIndex = (int)phase;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            ApplyColor(go, GreyboxColors.For(kind));

            Undo.RegisterCreatedObjectUndo(go, "Create Greybox Element");
            Selection.activeGameObject = go;
            EditorSceneManager.MarkSceneDirty(go.scene);
            SceneView.lastActiveSceneView?.FrameSelected();
        }

        private static Vector3 NextPosition(GreyboxKind kind)
        {
            int count = 0;
            GreyboxElement[] elements = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GreyboxElement>(true)).ToArray();
            for (int i = 0; i < elements.Length; i++)
                if (elements[i].Kind == kind) count++;

            if (kind == GreyboxKind.Floor) return new Vector3(count * 9f, -0.2f, 0f);
            return new Vector3(count * 2f, kind == GreyboxKind.PlayerStart ? 0.9f : 0f, 0f);
        }

        private static void ApplyColor(GameObject go, Color color)
        {
            Renderer renderer = go.GetComponent<Renderer>();
            if (renderer == null) return;

            MaterialPropertyBlock block = new MaterialPropertyBlock();
            renderer.GetPropertyBlock(block);
            block.SetColor("_Color", color);
            block.SetColor("_BaseColor", color);
            renderer.SetPropertyBlock(block);
        }

        private static void RepairDuplicateIds()
        {
            GreyboxElement[] elements = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GreyboxElement>(true)).ToArray();
            HashSet<string> seen = new HashSet<string>();
            int repaired = 0;

            foreach (GreyboxElement element in elements)
            {
                SerializedObject serialized = new SerializedObject(element);
                SerializedProperty id = serialized.FindProperty("elementId");
                if (string.IsNullOrEmpty(id.stringValue) || !seen.Add(id.stringValue))
                {
                    id.stringValue = System.Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
                    serialized.ApplyModifiedProperties();
                    seen.Add(id.stringValue);
                    repaired++;
                    EditorUtility.SetDirty(element);
                }
            }

            if (elements.Length > 0)
                EditorSceneManager.MarkSceneDirty(elements[0].gameObject.scene);
            EditorUtility.DisplayDialog("Greybox Workbench", "重复或空编号已修复：" + repaired, "确定");
        }

        private static void ExportLayout()
        {
            GreyboxElement[] elements = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GreyboxElement>(true)).ToArray();
            GreyboxLayoutSnapshot snapshot = new GreyboxLayoutSnapshot
            {
                sourceScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path,
                items = elements.Select(e => e.ToLayoutItem()).OrderBy(item => item.id).ToList()
            };
            snapshot.baseFingerprint = Fingerprint(snapshot.items);

            string directory = Path.GetDirectoryName(LayoutPath);
            if (!Directory.Exists(directory)) Directory.CreateDirectory(directory);
            File.WriteAllText(LayoutPath, JsonUtility.ToJson(snapshot, true), new UTF8Encoding(false));
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("Greybox Workbench", "已导出 " + elements.Length + " 个白模对象。", "确定");
        }

        private static void ImportLayout()
        {
            if (!File.Exists(LayoutPath))
            {
                EditorUtility.DisplayDialog("Greybox Workbench", "找不到布局文件，请先导出场景。", "确定");
                return;
            }

            GreyboxLayoutSnapshot snapshot = JsonUtility.FromJson<GreyboxLayoutSnapshot>(File.ReadAllText(LayoutPath, Encoding.UTF8));
            if (snapshot == null || snapshot.schemaVersion != 1 || snapshot.items == null)
            {
                EditorUtility.DisplayDialog("Greybox Workbench", "布局文件格式无效或版本不兼容。", "确定");
                return;
            }

            string activeScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;
            if (!string.IsNullOrEmpty(snapshot.sourceScene) && snapshot.sourceScene != activeScene)
            {
                EditorUtility.DisplayDialog("Greybox Workbench", "布局来自另一场景：" + snapshot.sourceScene, "确定");
                return;
            }

            GreyboxElement[] existing = UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g => g.GetComponentsInChildren<GreyboxElement>(true)).ToArray();
            List<GreyboxLayoutItem> currentItems = existing.Select(e => e.ToLayoutItem()).OrderBy(item => item.id).ToList();
            if (string.IsNullOrEmpty(snapshot.baseFingerprint) || snapshot.baseFingerprint != Fingerprint(currentItems))
            {
                EditorUtility.DisplayDialog("检测到场景已变化", "导出 JSON 后，当前场景又有了修改。为保护这些修改，本次没有应用。请先重新导出最新场景，再继续同步。", "确定");
                return;
            }

            Dictionary<string, GreyboxElement> byId = new Dictionary<string, GreyboxElement>();
            foreach (GreyboxElement element in existing)
            {
                if (!string.IsNullOrEmpty(element.ElementId) && !byId.ContainsKey(element.ElementId))
                    byId.Add(element.ElementId, element);
            }

            HashSet<string> importedIds = new HashSet<string>();
            int created = 0;
            int updated = 0;
            foreach (GreyboxLayoutItem item in snapshot.items)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.id) || !importedIds.Add(item.id))
                {
                    EditorUtility.DisplayDialog("Greybox Workbench", "JSON 中有空编号或重复编号，未应用任何改动。", "确定");
                    return;
                }
                if (!System.Enum.IsDefined(typeof(GreyboxKind), item.kind) || !System.Enum.IsDefined(typeof(GreyboxPhase), item.phase))
                {
                    EditorUtility.DisplayDialog("Greybox Workbench", "对象 " + item.id + " 的类型或阶段无效。", "确定");
                    return;
                }
                GreyboxElement current;
                if (byId.TryGetValue(item.id, out current) && (int)current.Kind != item.kind)
                {
                    EditorUtility.DisplayDialog("对象类型变更", "对象 " + item.id + " 的类型与当前场景不同。为避免保留错误的网格或碰撞体，请用新 ID 新建对象，并将旧 ID 写入 deleteIds。", "确定");
                    return;
                }
            }

            HashSet<string> uniqueDeletes = new HashSet<string>();
            foreach (string deleteId in snapshot.deleteIds ?? new List<string>())
            {
                if (string.IsNullOrWhiteSpace(deleteId) || !uniqueDeletes.Add(deleteId) || importedIds.Contains(deleteId))
                {
                    EditorUtility.DisplayDialog("Greybox Workbench", "deleteIds 不能有空值、重复项，也不能与 items 中的 ID 重合。", "确定");
                    return;
                }
            }

            Undo.IncrementCurrentGroup();
            int undoGroup = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName("Apply Greybox Layout JSON");
            foreach (GreyboxLayoutItem item in snapshot.items)
            {
                GreyboxElement element;
                if (byId.TryGetValue(item.id, out element))
                {
                    Undo.RecordObject(element.gameObject, "Update Greybox Element");
                    Undo.RecordObject(element.transform, "Move Greybox Element");
                    Undo.RecordObject(element, "Update Greybox Marker");
                    updated++;
                }
                else
                {
                    element = CreateFromLayoutItem(item);
                    Undo.RegisterCreatedObjectUndo(element.gameObject, "Create Greybox Element");
                    created++;
                }
                ApplyLayoutItem(element, item);
            }

            foreach (string deleteId in snapshot.deleteIds ?? new List<string>())
            {
                GreyboxElement element;
                if (byId.TryGetValue(deleteId, out element)) Undo.DestroyObjectImmediate(element.gameObject);
            }

            Undo.CollapseUndoOperations(undoGroup);
            
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorUtility.DisplayDialog("Greybox Workbench", "已新增 " + created + " 个，更新 " + updated + " 个对象。删除只作用于 JSON 的 deleteIds。", "确定");
        }

        private static GreyboxElement CreateFromLayoutItem(GreyboxLayoutItem item)
        {
            GreyboxKind kind = (GreyboxKind)item.kind;
            GameObject go;
            if (kind == GreyboxKind.PlayerStart)
                go = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            else if (kind == GreyboxKind.PuzzleArea || kind == GreyboxKind.Checkpoint || kind == GreyboxKind.CameraArea)
                go = new GameObject();
            else
                go = GameObject.CreatePrimitive(PrimitiveType.Cube);

            if (kind == GreyboxKind.PlayerStart)
            {
                Collider collider = go.GetComponent<Collider>();
                if (collider != null) DestroyImmediate(collider);
            }
            if (kind == GreyboxKind.PuzzleArea || kind == GreyboxKind.Checkpoint || kind == GreyboxKind.CameraArea)
            {
                BoxCollider volume = go.AddComponent<BoxCollider>();
                volume.isTrigger = true;
            }
            return go.AddComponent<GreyboxElement>();
        }

        private static void ApplyLayoutItem(GreyboxElement element, GreyboxLayoutItem item)
        {
            GameObject go = element.gameObject;
            go.name = item.name;
            go.transform.position = ToVector(item.position);
            go.transform.eulerAngles = ToVector(item.rotation);
            go.transform.localScale = ToVector(item.scale);

            SerializedObject serialized = new SerializedObject(element);
            serialized.FindProperty("elementId").stringValue = item.id;
            serialized.FindProperty("kind").enumValueIndex = item.kind;
            serialized.FindProperty("phase").enumValueIndex = item.phase;
            serialized.FindProperty("designNote").stringValue = item.note ?? string.Empty;
            serialized.FindProperty("viewMode").enumValueIndex = Mathf.Clamp(item.viewMode, 0, System.Enum.GetValues(typeof(GreyboxViewMode)).Length - 1);
            serialized.FindProperty("fieldOfView").floatValue = item.fieldOfView;
            serialized.FindProperty("orthographicSize").floatValue = item.orthographicSize;
            serialized.FindProperty("cameraDistance").floatValue = item.cameraDistance;
            serialized.FindProperty("cameraYaw").floatValue = item.cameraYaw;
            serialized.FindProperty("cameraPitch").floatValue = item.cameraPitch;
            serialized.FindProperty("transitionSeconds").floatValue = item.transitionSeconds;
            serialized.ApplyModifiedProperties();
            ApplyColor(go, GreyboxColors.For((GreyboxKind)item.kind));
            EditorUtility.SetDirty(go);
        }

        private static Vector3 ToVector(float[] values)
        {
            if (values == null || values.Length != 3) return Vector3.zero;
            return new Vector3(values[0], values[1], values[2]);
        }

        private static string Fingerprint(List<GreyboxLayoutItem> items)
        {
            string json = JsonUtility.ToJson(new GreyboxLayoutSnapshot { items = items.OrderBy(item => item.id).ToList() });
            using (SHA256 sha = SHA256.Create())
            {
                byte[] hash = sha.ComputeHash(Encoding.UTF8.GetBytes(json));
                StringBuilder result = new StringBuilder(hash.Length * 2);
                foreach (byte value in hash) result.Append(value.ToString("x2"));
                return result.ToString();
            }
        }

        [DrawGizmo(GizmoType.NonSelected | GizmoType.Pickable)]
        private static void DrawElementGizmo(GreyboxElement element, GizmoType gizmoType)
        {
            Color color = GreyboxColors.For(element.Kind);
            Gizmos.color = color;
            if (element.Kind == GreyboxKind.PuzzleArea || element.Kind == GreyboxKind.Checkpoint || element.Kind == GreyboxKind.CameraArea)
            {
                Gizmos.matrix = element.transform.localToWorldMatrix;
                Gizmos.DrawWireCube(Vector3.zero, Vector3.one);
                Gizmos.matrix = Matrix4x4.identity;
            }

            Handles.color = color;
            Handles.Label(element.transform.position, element.ElementId + "  " + element.Kind + "  " + element.Phase);
        }
    }
}

