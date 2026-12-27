# 与 Codex 同步 Unity 白模

## 推荐轮换方式

1. 你在 Unity 编辑场景，保存 Scene。
2. 在 `Tools > Greybox Workbench` 点击导出。Unity 写入 `Assets/Greybox/level_layout.json`。
3. 让 Codex 读取这个 JSON，并明确要改的对象 ID。Codex 可调整位置、旋转、尺寸、类型阶段说明和镜头方案参数，也可以新增带新 ID 的白模对象。
4. 检查 diff 后，在 Unity 点击“应用 JSON 到当前场景”。变更可用 Unity Undo 撤销。
5. 试玩和继续手动调整后，再保存并导出下一轮。

双方通过同一份 JSON 传递空间数据，编辑场景仍使用 Unity 原生操作。

## 防覆盖规则

- JSON 的 `baseFingerprint` 是导出瞬间场景对象的指纹。Codex 修改布局内容时必须保留它。
- 导入前，工具会把场景当前对象重新计算指纹。若和 JSON 基线不同，则拒绝导入，保护导出后新增的 Unity 手动修改。
- 出现拒绝时，先把包含 Codex 修改的 JSON 另存到关卡讨论素材目录；再从最新场景导出，双方对照合并后应用。
- 导出会覆盖 `Assets/Greybox/level_layout.json`。若其中有尚未应用的 Codex 方案，先复制留档，再导出。
- `items` 以 `id` 对应对象，缺少的 ID 会新建，存在的 ID 会更新。导入不会自动删除场景对象。
- 只有在 `deleteIds` 明确列出的 ID 才会删除。删除不会作用于其他 Unity 对象。
- 已存在对象不能通过 JSON 直接改 `kind`。若几何类型要变化，用新 ID 新建，再把旧 ID 放进 `deleteIds`。
- JSON 修改需保留 `schemaVersion`、`sourceScene` 和 `baseFingerprint`。

## 布局数据例子

```json
{
  "schemaVersion": 1,
  "sourceScene": "Assets/Scenes/L01.unity",
  "baseFingerprint": "导出时生成的SHA256值，保留原值",
  "items": [
    {
      "id": "A02-P03",
      "name": "A02 平台 03",
      "kind": 2,
      "phase": 1,
      "position": [12, 3, 8],
      "rotation": [0, 0, 0],
      "scale": [6, 0.4, 8],
      "note": "核心平台跳跃段",
      "viewMode": 0,
      "fieldOfView": 60,
      "orthographicSize": 5,
      "cameraDistance": 8,
      "cameraYaw": 35,
      "cameraPitch": 24,
      "transitionSeconds": 0.5
    }
  ],
  "deleteIds": []
}
```

`kind` 枚举编号依次为 Floor=0、Wall=1、Platform=2、Block=3、PlayerStart=4、Goal=5、PuzzleArea=6、Checkpoint=7、CameraArea=8。

`phase` 枚举编号依次为 Intro2D=0、Core3D=1、Outro2D=2、Shared=3。

`viewMode` 枚举编号为 Perspective3D=0、Orthographic2D=1。
