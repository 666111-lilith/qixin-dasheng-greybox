using UnityEngine;

namespace WhiteTiger
{
    public sealed class PineSlope : MonoBehaviour
    {
        public SlopeMotor player;
        public Camera view;
        public Transform staff, stone, finish;
        [Tooltip("D65：随镜头展开的外观节点。只缩放外观，平台碰撞保留实际纵深。")]
        public Transform[] unfoldingVisuals;
        [Range(.01f,.15f)] public float flatRatio = .04f;
        public float sideYaw = 90, sidePitch = 27, frontSize = 5.1f, sideDistance = 10;
        public bool VisitedSummit { get; private set; }
        public bool Collected { get; private set; }
        public bool Complete { get; private set; }
        public bool SightActive { get; private set; }
        public float ScanProgress { get; private set; }
        public bool StoneFound => ScanProgress>=1;
        Quaternion idleStaff;
        float attack;
        bool hud = true;
        MountainSight lens;
        Renderer[] stonePieces;
        Vector3[] fullScales;
        Vector3 heroOrigin;
        Font font;
        GUIStyle text;
#if UNITY_EDITOR
        // Local comparison only. Never write the test value to the scene's frontSize.
        float previewSize;
#endif

        void Awake()
        {
            idleStaff = staff.localRotation;
            heroOrigin = staff.parent.localPosition;
            stonePieces = stone.GetComponentsInChildren<Renderer>(true);
            fullScales = new Vector3[unfoldingVisuals.Length];
            for (int i = 0; i < fullScales.Length; i++)
                fullScales[i] = unfoldingVisuals[i].localScale;
            font = Font.CreateDynamicFontFromOSFont(new []{"Microsoft YaHei","SimHei","Arial"}, 22);
            Restart();
        }

        public void Restart()
        {
            Collected = false;
            ScanProgress = 0;
            Retry();
        }

        public void Retry()
        {
            CloseSight();
            player.ResetRoute();
            Complete = VisitedSummit = false;
            attack = 0;
            stone.gameObject.SetActive(!Collected);
            staff.localRotation = idleStaff;
            Frame();
        }

        public void CloseSight()
        {
            // Don't close another area's scan on the same camera.
            if (SightActive && lens) lens.Close();
            SightActive = false;
            if (!StoneFound) ScanProgress = 0;
        }

        void OnDisable() => CloseSight();

        void Update()
        {
            if (player.tail && player.tail.Active) { CloseSight(); player.tail.Drive(); return; }
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Alpha1)) previewSize = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) previewSize = 4.5f;
            if (Input.GetKeyDown(KeyCode.Alpha3)) previewSize = 6f;
#endif
            if (Input.GetKeyDown(KeyCode.R)) { Retry(); return; }
            if (Input.GetKeyDown(KeyCode.H)) hud = !hud;
            var axis = new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                                   (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Tick(Mathf.Min(.05f,Time.deltaTime), axis, Input.GetKeyDown(KeyCode.E),
                Input.GetKeyDown(KeyCode.Space), Input.GetKey(KeyCode.Space), Input.GetKeyDown(KeyCode.J),
                Input.GetKeyDown(KeyCode.V), view.ScreenToViewportPoint(Input.mousePosition));
        }

        public void Tick(float dt, Vector2 move, bool turn, bool jump, bool hold, bool strike)
            => Tick(dt,move,turn,jump,hold,strike,false);

        public void Tick(float dt, Vector2 move, bool turn, bool jump, bool hold, bool strike,
                         bool eye, Vector2? pointer=null)
        {
            bool wasScanning = SightActive;
            if (eye && !player.Turning)
            {
                if (SightActive) CloseSight();
                else
                {
                    // MountainBasket attaches the shared component in Start, after our Awake.
                    if (!lens) lens = view.GetComponent<MountainSight>();
                    if (!lens) lens = view.gameObject.AddComponent<MountainSight>();
                    SightActive = lens.enabled = true;
                }
            }
            turn = turn && !wasScanning && !SightActive;
            if (player.WillJump(jump)) CloseSight();
            if (strike && attack <= 0 && !player.Turning)
            {
                CloseSight();
                attack = .26f;
                var d = stone.position - player.transform.position;
                if (!Collected && Mathf.Abs(d.x) < 1.65f && Mathf.Abs(d.y - .65f) < 1.1f &&
                    (!player.InDepth || Mathf.Abs(d.z) < 1.25f))
                {
                    stone.gameObject.SetActive(false);
                    Collected = true;
                }
            }
            player.Tick(dt, move * (SightActive ? .2f : 1), turn && attack <= 0, jump, hold);
            if (player.tail && player.tail.Active) CloseSight();
            attack = Mathf.Max(0, attack - dt);
            staff.localRotation = idleStaff * Quaternion.Euler(0,0,-105 * Mathf.Sin(Mathf.PI * attack / .26f));
            if (player.Support == 3) VisitedSummit = true;
            if (player.Grounded && player.transform.position.x >= finish.position.x) Complete = true;
            Frame();
            if (SightActive) Inspect(dt,pointer??new Vector2(-2,-2));
        }

        // Use the visible stone in either projection, never its attack range.
        bool StoneRect(out Rect rect)
        {
            rect = default;
            if (Collected || !stone.gameObject.activeInHierarchy || stonePieces.Length==0) return false;
            var bounds = stonePieces[0].bounds;
            for (int i=1;i<stonePieces.Length;i++) bounds.Encapsulate(stonePieces[i].bounds);
            bounds.Expand(MountainSight.Margin*2);
            var lo = bounds.min;
            var hi = bounds.max;
            for (int i=0;i<8;i++)
            {
                var corner = new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z);
                var p = view.WorldToViewportPoint(corner);
                if (p.z<view.nearClipPlane || p.z>view.farClipPlane) return false;
                if (i==0) rect = new Rect(p,Vector2.zero);
                else rect = Rect.MinMaxRect(Mathf.Min(rect.xMin,p.x),Mathf.Min(rect.yMin,p.y),
                                            Mathf.Max(rect.xMax,p.x),Mathf.Max(rect.yMax,p.y));
            }
            return rect.Overlaps(new Rect(0,0,1,1));
        }

        void Inspect(float dt,Vector2 pointer)
        {
            bool touching = false;
            if (MountainSight.InView(pointer) && StoneRect(out var box))
            {
                float dx = (pointer.x-Mathf.Clamp(pointer.x,box.xMin,box.xMax))*view.aspect;
                float dy = pointer.y-Mathf.Clamp(pointer.y,box.yMin,box.yMax);
                touching = dx*dx+dy*dy <= MountainSight.Radius*MountainSight.Radius;
            }
            ScanProgress = MountainSight.Advance(ScanProgress,touching,dt);
            lens.PointLens(pointer,touching ? ScanProgress : 0);
        }

        public void Frame()
        {
            Vector3 p = player.transform.position;
            float k = player.AngleBlend;
            // Look down behind the high step so the player remains visible
            // against its far wall. Keep left/right and forward unchanged.
            var high = player.steps[1].bounds;
            float behindSteps = p.x - high.max.x;
            float recovery = Mathf.SmoothStep(0,1,Mathf.InverseLerp(-2f,.3f,behindSteps))
                * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.3f,5f,behindSteps))
                * Mathf.SmoothStep(1,0,Mathf.InverseLerp(.1f,high.max.y,p.y));
            var look = Quaternion.Euler(Mathf.Lerp(sidePitch,86f,recovery) * k, sideYaw * k, 0);
            var sideFocus = Vector3.Lerp(new Vector3(2.35f,1,0),new Vector3(-.6f,1,-p.z*.65f),recovery);
            var focus = p + Vector3.Lerp(new Vector3(3.6f,2.05f,0),sideFocus,k);
            float size = frontSize;
#if UNITY_EDITOR
            if (previewSize > 0) size = previewSize;
#endif
            size = Mathf.Max(size, 6.5f / view.aspect);
            float distance = Mathf.Lerp(28, Mathf.Lerp(sideDistance,42,recovery), k);
            view.orthographic = k == 0;
            view.orthographicSize = size;
            view.fieldOfView = 2 * Mathf.Rad2Deg * Mathf.Atan(Mathf.Lerp(size,4.65f,k)/distance);
            view.transform.SetPositionAndRotation(focus - look * Vector3.forward * distance, look);
            UpdateForms(k, p);
        }

        void UpdateForms(float blend, Vector3 feet)
        {
            // Always derive thickness from the authored scale, even after a restart.
            for (int i = 0; i < fullScales.Length; i++)
            {
                var scale = fullScales[i];
                scale.z *= Mathf.Lerp(flatRatio, 1, blend);
                unfoldingVisuals[i].localScale = scale;
            }

            // D10: while walking out of a 2D overlap, draw the hero in front
            // of the paper vines without moving the motor or hiding the vines.
            float offset = 0;
            if (blend < .3f)
                foreach (var wall in player.walls)
                {
                    var b = wall.bounds;
                    if (feet.x + player.radius > b.min.x && feet.x - player.radius < b.max.x)
                        offset = Mathf.Min(offset, b.min.z - feet.z - .06f);
                }
            staff.parent.localPosition = heroOrigin + Vector3.forward *
                (offset * Mathf.SmoothStep(1, 0, blend / .3f));
        }

        string Hint()
        {
            var x = player.transform.position.x;
            if (player.Turning) return DimensionFeedback.Turning(player.InDepth);
            if (SightActive)
            {
                if (Collected) return "已取得一根毫毛    ·    V 关眼后可切维";
                if (StoneFound) return "山顶小石头可以击碎    ·    靠近按 J 挥棒    ·    V 关眼";
                if (ScanProgress>0) return MountainSight.Feedback(ScanProgress);
                return "火眼金睛    ·    移动鼠标探查    ·    V 关眼";
            }
            if (Complete) return "已到溪口入口    ·    R 重试松林坡";
            if (x < player.walls[1].bounds.max.x)
                return player.InDepth ? "A / D 对准空隙    ·    按 W 往山脚走" : "藤蔓挡路    ·    E 切换维度";
            if (player.Support == 0) return "站稳后松开 W / S    ·    按 A + 空格向左跳上 1 号台";
            var high = player.steps[1].bounds;
            if (player.Support == -1 && x > high.max.x)
            {
                string onward = player.InDepth ? "W 沿地面去溪口" : "D 向右去溪口";
                return Collected ? onward : onward+"    ·    也可返回山顶取毫毛";
            }
            if (player.InDepth && player.Support == -1 && player.transform.position.z > high.min.z - player.radius + .001f)
                return "靠近台阶后按 D 对准右侧矮台    ·    W + 空格跳上 0 号台";
            if (x < high.min.x - player.radius - .01f || player.Support == -1)
                return player.InDepth ? "对准右侧矮台    ·    W + 空格跳上 0 号台" : "E 切到 3D，找山脚的矮台";
            if (x < player.steps[3].bounds.min.x - player.radius - .01f)
                return player.InDepth ? "E 回到正面，观察山阶" : "按住 D 向右    ·    长按空格逐级跳上山顶";
            if (player.Support == 3)
            {
                string descent = player.InDepth ? "W 向前下山" : "E 切到 3D 下山";
                return (Collected ? "已取得一根毫毛" : "靠近石头按 J 挥棒")+"    ·    "+descent;
            }
            return player.InDepth ? "沿地面按 W 前往溪口" : "向右前往溪口";
        }

        void Label(Rect rect,string value,int size,TextAnchor align)
        {
            GUI.color = new Color(.055f,.13f,.17f,.91f);
            GUI.DrawTexture(rect,Texture2D.whiteTexture);
            GUI.color = Color.white;
            text.fontSize = size;
            text.alignment = align;
            GUI.Label(rect,value,text);
        }

        void OnGUI()
        {
            if (!hud || (player.tail && player.tail.Active)) return;
            if (text == null) text = new GUIStyle {font = font, normal = {textColor = Color.white}};
            float s = Mathf.Min(Screen.width / 1080f,Screen.height / 600f);
            var saved = GUI.matrix;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s,s,1));
            float w = Screen.width/s, h = Screen.height/s;
            Label(new Rect(22,20,285,41), "   L02  /  松林坡     ·     " + DimensionFeedback.Status(player.InDepth,player.Turning),19,TextAnchor.MiddleLeft);
#if UNITY_EDITOR
            if (!player.tail && !player.InDepth && !player.Turning && !SightActive)
                Label(new Rect(w/2-175,20,350,41),
                      $"1 原值   2 近   3 远     ·    半高 {view.orthographicSize:F2} U",16,TextAnchor.MiddleCenter);
#endif
            Label(new Rect(w-337,20,315,41), (Collected?"毫毛  1/1":"毫毛  0/1")+"     V 探测    H 提示    R 重试",16,TextAnchor.MiddleCenter);
            Label(new Rect(w/2-300,h-71,600,45),Hint(),19,TextAnchor.MiddleCenter);
            if (ScanProgress>0 && StoneRect(out var box))
            {
                // Discovery stays attached to the stone when the eye closes or the camera turns.
                float x=box.xMin*w, y=(1-box.yMax)*h, dx=box.width*w, dy=box.height*h;
                var previous = GUI.color;
                GUI.color = new Color(1,.76f,.2f,ScanProgress);
                GUI.DrawTexture(new Rect(x,y,dx,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x,y+dy-3,dx,3),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x,y,3,dy),Texture2D.whiteTexture);
                GUI.DrawTexture(new Rect(x+dx-3,y,3,dy),Texture2D.whiteTexture);
                GUI.color = previous;
            }
            GUI.matrix = saved;
        }
    }
}
