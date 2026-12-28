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
        Quaternion idleStaff;
        float attack, scan;
        bool sight, revealed, hud = true;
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
            fullScales = new Vector3[unfoldingVisuals.Length];
            for (int i = 0; i < fullScales.Length; i++)
                fullScales[i] = unfoldingVisuals[i].localScale;
            font = Font.CreateDynamicFontFromOSFont(new []{"Microsoft YaHei","SimHei","Arial"}, 22);
            Restart();
        }

        public void Restart()
        {
            player.ResetRoute();
            Collected = sight = revealed = Complete = VisitedSummit = false;
            scan = attack = 0;
            stone.gameObject.SetActive(true);
            staff.localRotation = idleStaff;
            Frame();
        }

        void Update()
        {
            if (player.tail && player.tail.Active) { player.tail.Drive(); return; }
#if UNITY_EDITOR
            if (Input.GetKeyDown(KeyCode.Alpha1)) previewSize = 0;
            if (Input.GetKeyDown(KeyCode.Alpha2)) previewSize = 4.5f;
            if (Input.GetKeyDown(KeyCode.Alpha3)) previewSize = 6f;
#endif
            if (Input.GetKeyDown(KeyCode.R)) { Restart(); return; }
            if (Input.GetKeyDown(KeyCode.H)) hud = !hud;
            if (Input.GetKeyDown(KeyCode.V) && !player.Turning && attack <= 0) sight = !sight;
            var axis = new Vector2((Input.GetKey(KeyCode.D)?1:0)-(Input.GetKey(KeyCode.A)?1:0),
                                   (Input.GetKey(KeyCode.W)?1:0)-(Input.GetKey(KeyCode.S)?1:0));
            Tick(Mathf.Min(.05f,Time.deltaTime), axis, Input.GetKeyDown(KeyCode.E),
                Input.GetKeyDown(KeyCode.Space), Input.GetKey(KeyCode.Space), Input.GetKeyDown(KeyCode.J));
        }

        public void Tick(float dt, Vector2 move, bool turn, bool jump, bool hold, bool strike)
        {
            if (strike && attack <= 0 && !player.Turning)
            {
                sight = false;
                attack = .26f;
                var d = stone.position - player.transform.position;
                if (!Collected && Mathf.Abs(d.x) < 1.65f && Mathf.Abs(d.y - .65f) < 1.1f &&
                    (!player.InDepth || Mathf.Abs(d.z) < 1.25f))
                {
                    stone.gameObject.SetActive(false);
                    Collected = true;
                }
            }
            player.Tick(dt, move * (sight ? .2f : 1), turn && !sight && attack <= 0, jump, hold);
            if (jump && !player.Grounded) sight = false;
            attack = Mathf.Max(0, attack - dt);
            staff.localRotation = idleStaff * Quaternion.Euler(0,0,-105 * Mathf.Sin(Mathf.PI * attack / .26f));
            if (player.Support == 3) VisitedSummit = true;
            if (player.Grounded && player.transform.position.x >= finish.position.x) Complete = true;
            Frame();
            if (sight && !Collected && !revealed)
            {
                var target = view.WorldToScreenPoint(stone.position);
                scan = target.z > 0 && Vector2.Distance(Input.mousePosition,target) < Screen.height * .105f ? scan + dt : 0;
                revealed = scan >= .45f;
            }
            else scan = 0;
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
            if (Complete) return VisitedSummit ? "已到溪口入口  /  本段完成    ·    R 重新试走" :
                "已到溪口入口  /  绕过了 3 号台    ·    R 重新试走";
            if (sight) return revealed ? "山顶小石头可以击碎    ·    J 挥棒" : "火眼金睛    ·    鼠标停在山顶小石头上    ·    V 退出";
            if (x < player.walls[1].bounds.max.x)
                return player.InDepth ? "A / D 对准空隙    ·    按 W 往山脚走" : "藤蔓挡路    ·    E 切换维度";
            if (player.Support == 0) return "站稳后松开 W / S    ·    按 A + 空格向左跳上 1 号台";
            var high = player.steps[1].bounds;
            if (player.Support == -1 && x > high.max.x)
            {
                if (VisitedSummit) return player.InDepth ? "沿地面按 W 前往溪口" : "向右前往溪口";
                if (!player.InDepth) return "E 切回 3D，借矮台重新登山";
                return player.transform.position.z > high.min.z - player.radius + .001f
                    ? "按 D 向右对准矮台    ·    再按 S + 空格跳回 0 号台"
                    : "靠近矮台    ·    S + 空格跳回 0 号台";
            }
            if (player.InDepth && player.Support == -1 && player.transform.position.z > high.min.z - player.radius + .001f)
                return "靠近台阶后按 D 对准右侧矮台    ·    W + 空格跳上 0 号台";
            if (x < high.min.x - player.radius - .01f || player.Support == -1)
                return player.InDepth ? "对准右侧矮台    ·    W + 空格跳上 0 号台" : "E 切到 3D，找山脚的矮台";
            if (x < player.steps[3].bounds.min.x - player.radius - .01f)
                return player.InDepth ? "E 回到正面，观察山阶" : "按住 D 向右    ·    长按空格逐级跳上山顶";
            if (player.Support == 3) return Collected ? "已取得一根毫毛    ·    E 切回 3D 下山" : "靠近石头按 J 挥棒    ·    或按 E 切回 3D 下山";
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
            Label(new Rect(22,20,285,41), "   L02  /  松林坡     ·     " + (player.InDepth?"幕上 3D":"幕上 2D"),19,TextAnchor.MiddleLeft);
#if UNITY_EDITOR
            if (!player.InDepth && !player.Turning)
                Label(new Rect(w/2-175,20,350,41),
                      $"1 原值   2 近   3 远     ·    半高 {view.orthographicSize:F2} U",16,TextAnchor.MiddleCenter);
#endif
            Label(new Rect(w-337,20,315,41), (Collected?"毫毛  1/1":"毫毛  0/1")+"     V 探测    H 提示    R 重来",16,TextAnchor.MiddleCenter);
            Label(new Rect(w/2-300,h-71,600,45),Hint(),19,TextAnchor.MiddleCenter);
            if (sight)
            {
                var m = Input.mousePosition;
                Label(new Rect(m.x/s+14,h-m.y/s-32,90,28), revealed ? "可击碎" : "探测 "+Mathf.RoundToInt(scan/.45f*100)+"%",15,TextAnchor.MiddleCenter);
            }
            GUI.matrix = saved;
        }
    }
}
