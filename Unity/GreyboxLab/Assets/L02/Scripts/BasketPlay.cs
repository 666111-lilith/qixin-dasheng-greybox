using System.Collections.Generic;
using UnityEngine;

namespace WhiteTiger
{
    // L02-20. Positions are world coordinates. The three floors are independent
    // encounter spaces, even where their silhouettes overlap in the camera.
    public sealed class BasketPlay
    {
        public int Layer { get; private set; }
        public bool Depth { get; private set; }
        public float Blend { get; private set; }
        public bool Turning => turnLeft > 0;
        public bool Done { get; private set; }
        public bool Reward { get; private set; }
        public int HP { get; private set; }
        public int Remaining { get; private set; }
        public bool Grounded => support != null;
        public int Support => support == null ? 0 : support.number;
        public float Clock => clock;
        public float Swing => Mathf.Sin(Mathf.PI * attack / .26f);
        public float Facing { get; private set; }
        // Use the same live platforms, footprint and layer as the landing check.
        public bool ShadowPoint(out Vector3 point)
        {
            point=hero.position;
            if(!Depth || Done) return false;
            var floor=FindLanding(new Vector3(point.x,FloorLimit,point.z),point.y,true,Radius);
            if(floor==null) return false;
            point.y=floor.Box.max.y+.014f;
            return true;
        }

        public Transform GuideTarget
        {
            get
            {
                if(!Depth || Turning || Done || Remaining>0) return null;
                if(Layer<3) return door[Layer-1];
                return Support==11 && !Reward && item.gameObject.activeInHierarchy ? item : null;
            }
        }

        public string Hint
        {
            get
            {
                if (Layer == 0 || Done) return "";
                if (Turning) return DimensionFeedback.Turning(Depth);
                if (noticeTime > 0) return notice;
                if (Remaining > 0)
                    return Depth ? "E 切回二维，清除本层薄片敌人" : "J 挥棒击破饭团    ·    青蛙落地时攻击";
                if (Layer == 3 && Support == 11 && !Reward)
                {
                    if (!Depth) return "11 号台    ·    E 切到 3D 找道具，或按 D 去出口";
                    // On the narrow P11, line up across the platform before moving in depth.
                    var delta = item.position - hero.position;
                    string key = Mathf.Abs(delta.x) > PickupRadius * .5f
                        ? ForwardKey(delta.x) : SideKey(delta.z);
                    return $"按 {key} 靠近道具    ·    拾取八戒的帮助";
                }
                if (Layer == 3 && Depth) return "出口只在二维通行    ·    E 切回二维";

                var gate = door[Layer-1].position - hero.position;
                string target = Layer == 3 ? "12 号台的二维出口" : Layer+" 号门";
                if (Depth && Mathf.Abs(gate.z) >= GateSide)
                    return $"按 {SideKey(gate.z)} 横移，对准{target}";
                if (Mathf.Abs(gate.x) < GateForward && Mathf.Abs(gate.y) >= GateHeight)
                    return gate.y < 0 ? $"落到{target}前的平台" : $"跳上{target}前的平台";
                string direction = Depth ? ForwardKey(gate.x) : gate.x > 0 ? "D 向右" : "A 向左";
                return $"本层已清    ·    按 {direction} 前往{target}";
            }
        }

        // Match the movement mapping in Step: W/S adjust X, A/D adjust Z.
        static string ForwardKey(float dx) => dx > 0 ? "W" : "S";
        static string SideKey(float dz) => dz > 0 ? "A" : "D";
        const float PickupRadius = .70f, GateForward = .75f, GateHeight = .60f, GateSide = .36f;
        const float Radius = .31f, Height = 1.50f, Skin = .0001f;
        readonly Transform hero, item;
        readonly Transform[] spawn = new Transform[3], door = new Transform[3];
        readonly Transform[] seal = new Transform[3];
        readonly List<Surface> surfaces = new List<Surface>();
        readonly List<Foe> foes = new List<Foe>();
        readonly List<Stone> stones = new List<Stone>();
        readonly float centreZ;
        Surface support;
        float clock, turnLeft, vertical, grace, jumpBuffer, attack, immunity, noticeTime;
        string notice;

        sealed class Surface
        {
            public Transform obj, sheet;
            public int layer, number;
            public bool wall;
            public Vector3 home, sheetHome, travel;
            public float speed;
            // No dependency on Physics.autoSyncTransforms for a moving platform.
            public Bounds Box => new Bounds(obj.position, obj.lossyScale);
        }

        sealed class Foe
        {
            public Transform obj;
            public Vector3 home;
            public int layer;
            public bool depth, frog, dead, airborne;
            public float patrol;
        }

        sealed class Stone
        {
            public Transform obj;
            public bool depth, armed, hit;
            public float speed, fall, range;
            public Surface support;
        }

        public BasketPlay(Dictionary<string, Transform> parts, Transform hero)
        {
            this.hero = hero;
            item = parts["ITEM"];
            for (int i = 1; i <= 3; i++)
            {
                spawn[i-1] = parts["SP"+i];
                door[i-1] = parts["DOOR"+i];
                seal[i-1] = door[i-1].Find("Seal");
            }
            centreZ = spawn[0].position.z - 1.9f;
            void Add(string id, int layer, bool wall = false, Vector3 travel = default, float speed = 0)
            {
                Transform obj = parts[id], sheet = wall ? null : parts[id+"-VIS"];
                int idNumber = wall ? -1 : (id[0] == 'M' ? 12 : 0) + int.Parse(id.Substring(1));
                surfaces.Add(new Surface { obj = obj, layer = layer, wall = wall, number = idNumber, home = obj.position,
                    sheet = sheet, sheetHome = sheet ? sheet.position : Vector3.zero, travel = travel, speed = speed });
            }
            for (int i = 1; i <= 12; i++) Add("P"+i.ToString("00"), i <= 3 ? 1 : i <= 7 ? 2 : 3);
            for (int i = 1; i <= 5; i++) Add("W"+i, i <= 2 ? 1 : i == 3 ? 2 : 3, true);
            Add("M1", 2, false, Vector3.down * 3.34f, 1.10f);
            Add("M2", 2, false, Vector3.right * 2.75f, 1.375f);
            Add("M3", 3, false, Vector3.right * 3.075f, 1.025f);
            float[] patrol = { 2.325f, 1.70f, 2.20f, 0, 2.5f, 3.575f, 0, .60f, 0 };
            for (int i = 0; i < patrol.Length; i++)
            {
                Transform obj = parts[i < 7 ? "E2-"+(i+1) : "E3-"+(i-6)];
                foes.Add(new Foe { obj = obj, home = obj.position, layer = i < 3 ? 1 : i < 5 ? 2 : 3,
                    depth = i >= 7, frog = patrol[i] == 0, patrol = patrol[i] });
            }
            for (int i = 1; i <= 8; i++) stones.Add(new Stone { obj = parts["ROCK"+i] });
        }

        // A new run can start while the basket is offscreen. Leave the hero on the road.
        public void ResetProgress()
        {
            Reward = Done = false;
            Layer = Remaining = 0;
            HP = 3;
            support = null;
            Depth = false;
            Blend = turnLeft = attack = clock = noticeTime = 0;
        }

        public void Enter()
        {
            ResetProgress();
            Begin(1);
        }

        public void RetryLayer()
        {
            if (Layer == 0 || Done) return;
            HP = 3;
            Begin(Layer);
            Tell(Reward ? "本层重试    ·    已获道具保留" : "本层重试    ·    回到本层入口");
        }

        void Begin(int floor)
        {
            Layer = floor;
            clock = noticeTime = immunity = 0;
            foreach (var s in surfaces)
            {
                s.obj.gameObject.SetActive(s.layer == Layer);
                s.obj.position = s.home;
                if (s.sheet)
                {
                    s.sheet.gameObject.SetActive(s.layer == Layer);
                    s.sheet.position = s.sheetHome;
                }
            }
            for (int i = 0; i < 3; i++) door[i].gameObject.SetActive(i+1 == Layer);
            Remaining = 0;
            foreach (var f in foes)
            {
                f.dead = false;
                f.obj.position = f.home;
                if (f.layer == Layer && !f.depth) Remaining++;
            }
            if (seal[Layer-1]) seal[Layer-1].gameObject.SetActive(Remaining > 0);
            Respawn();
        }

        void Respawn()
        {
            Depth = false;
            Blend = turnLeft = vertical = attack = jumpBuffer = 0;
            grace = .1f;
            Facing = Layer == 2 ? -1 : 1;
            hero.position = spawn[Layer-1].position;
            support = FindLanding(hero.position, hero.position.y, false, Radius);
            foreach (var stone in stones) stone.obj.gameObject.SetActive(false);
            ShowForms();
        }

        void ShowForms()
        {
            foreach (var f in foes)
                f.obj.gameObject.SetActive(f.layer == Layer && !f.dead && (!f.depth || Depth));
            item.gameObject.SetActive(Layer == 3 && Depth && !Reward);
        }

        void Tell(string message)
        {
            notice = message;
            noticeTime = 1.25f;
        }

        // D73: project the HTML trapezoid and quadratic lip into XZ. The
        // player's radius is inset from each edge. No walkable basket floor.
        void Confine(ref Vector3 p, float radius, bool depth)
        {
            float width = 23 - Layer * 2;
            float half = width * .5f;
            if (depth)
            {
                const float back = 4.3428f, shoulder = -3.983f;
                float z = Mathf.Clamp(p.z - centreZ, -back + radius, back - radius);
                float arcX = width * 300 / 840;
                float t = Mathf.Clamp01(Mathf.Abs(p.x) / arcX);
                float near = -back + (back + shoulder) * t * t;
                z = Mathf.Max(z, near + radius);
                p.z = z + centreZ;
                half = Mathf.Lerp(arcX, half, Mathf.InverseLerp(shoulder, back, z - radius));
            }
            p.x = Mathf.Clamp(p.x, -half + radius, half - radius);
        }

        static bool Inside(Vector3 p, Bounds box, bool depth, float radius)
            => p.x > box.min.x - radius + Skin && p.x < box.max.x + radius - Skin &&
            (!depth || (p.z > box.min.z - radius + Skin && p.z < box.max.z + radius - Skin));

        // The top faces catch downward crossings only. M3 can pass above
        // the hero in the low trench without becoming a solid ceiling.
        Surface FindLanding(Vector3 feet, float oldY, bool depth, float radius)
        {
            Surface result = null;
            float highest = float.NegativeInfinity;
            foreach (var s in surfaces)
            {
                if (s.layer != Layer) continue;
                var b = s.Box;
                float y = b.max.y;
                if (y <= highest || y > oldY + Skin || y < feet.y - Skin || !Inside(feet,b,depth,radius)) continue;
                result = s;
                highest = y;
            }
            return result;
        }

        bool Slide(ref Vector3 p, int axis, float amount, bool depth, float radius, float height, bool rolling)
        {
            if (amount == 0) return false;
            float before = p[axis];
            p[axis] += amount;
            Confine(ref p, radius, depth);
            foreach (var s in surfaces)
            {
                if (s.layer != Layer || (!s.wall && !rolling)) continue;
                var b = s.Box;
                if (p.y >= b.max.y - Skin || p.y + height <= b.min.y || !Inside(p,b,depth,radius)) continue;
                // D10: a projected overlap on turning may be walked out of.
                if (before <= b.min[axis] - radius + Skin) p[axis] = b.min[axis] - radius;
                if (before >= b.max[axis] + radius - Skin) p[axis] = b.max[axis] + radius;
            }
            return Mathf.Abs(p[axis] - before - amount) > Skin;
        }

        void Platforms(ref Vector3 p)
        {
            foreach (var s in surfaces)
            {
                if (s.layer != Layer || s.speed == 0) continue;
                Vector3 offset = s.travel.normalized * Mathf.PingPong(clock * s.speed, s.travel.magnitude);
                var delta = s.home + offset - s.obj.position;
                s.obj.position = s.home + offset;
                s.sheet.position = s.sheetHome + offset;
                if (support == s)
                {
                    // M3's right travel overlaps the retaining wall of the trench.
                    // Carry the rider as far as the wall rather than into it.
                    p.y += delta.y;
                    Slide(ref p,0,delta.x,Depth,Radius,Height,false);
                }
                foreach (var stone in stones)
                    if (stone.obj.gameObject.activeSelf && stone.support == s) stone.obj.position += delta;
            }
        }

        void Damage()
        {
            if (immunity > 0) return;
            immunity = 1;
            HP--;
            Tell("受到伤害    ·    生命 −1");
        }

        void Break(Foe f, float dir)
        {
            f.dead = true;
            f.obj.gameObject.SetActive(false);
            if (!f.depth)
            {
                Remaining--;
                if (Remaining == 0 && seal[Layer-1]) seal[Layer-1].gameObject.SetActive(false);
            }
            if (f.frog) return;
            foreach (var r in stones)
            {
                if (r.obj.gameObject.activeSelf) continue;
                r.obj.position = f.obj.position + Vector3.up * .25f;
                r.obj.gameObject.SetActive(true);
                r.speed = 5.875f * dir;
                r.fall = 0;
                r.range = 10.25f;
                r.support = null;
                r.armed = r.hit = false;
                r.depth = f.depth;
                return;
            }
        }

        void Combat(Vector3 p, float dt)
        {
            foreach (var f in foes)
            {
                if (f.dead || f.layer != Layer) continue;
                float phase = Mathf.Repeat(clock, 1.70f);
                f.airborne = f.frog && phase < .80f;
                float t = phase / .80f;
                var offset = f.frog ? Vector3.up * (f.airborne ? 4.16f*t*(1-t) : 0) :
                    Vector3.right * Mathf.PingPong(clock * 1.15f, f.patrol);
                f.obj.position = f.home + offset;
                if (Depth != f.depth) continue;
                var d = f.obj.position - p;
                if (Depth && Mathf.Abs(d.z) > .74f) continue;
                if (attack > 0 && d.x * Facing >= -.42f && d.x * Facing < 2.1f &&
                    d.y > -.58f && d.y < 1.02f && (!f.airborne || !Grounded))
                {
                    Break(f,Facing);
                    continue;
                }
                if (Mathf.Abs(d.x) < .71f && d.y > -.82f && d.y < Height) Damage();
            }
            foreach (var r in stones)
            {
                if (!r.obj.gameObject.activeSelf) continue;
                var feet = r.obj.position - Vector3.up * .25f;
                if (Slide(ref feet,0,r.speed*dt,r.depth,.25f,.50f,true)) r.speed *= -1;
                float oldY = feet.y;
                r.fall += 26 * dt;
                feet.y -= r.fall * dt;
                r.support = FindLanding(feet, oldY, r.depth, .25f);
                if (r.support != null) { feet.y = r.support.Box.max.y; r.fall = 0; }
                r.obj.position = feet + Vector3.up * .25f;
                r.range -= Mathf.Abs(r.speed)*dt;
                foreach (var f in foes)
                {
                    if (f.layer != Layer || f.dead || f.depth != r.depth) continue;
                    var d = f.obj.position - feet;
                    if (Mathf.Abs(d.x)<.65f && d.y>-.83f && d.y<.50f && (!r.depth || Mathf.Abs(d.z)<.65f))
                        Break(f,Mathf.Sign(r.speed));
                }
                var diff = feet-p;
                if (Mathf.Abs(diff.x)>.56f || diff.y<-.5f || diff.y>Height || (r.depth && Mathf.Abs(diff.z)>.56f))
                    r.armed = true;
                else if (r.armed && !r.hit && Depth == r.depth && immunity <= 0) { Damage(); r.hit = true; }
                if (r.range <= 0 || feet.y < FloorLimit) r.obj.gameObject.SetActive(false);
            }
        }

        float FloorLimit => Layer == 1 ? 9.3f : Layer == 2 ? 3.7f : -1.52f;

        public void Tick(float dt, Vector2 move, bool turn, bool jump, bool hold, bool strike)
        {
            if (Layer == 0 || Done || dt <= 0) return;
            int count = Mathf.CeilToInt(dt * 90);
            float step = dt / count;
            int oldLayer = Layer;
            for (int i = 0; i < count && Layer == oldLayer && !Done; i++)
                Step(step, move, turn && i == 0, jump && i == 0, hold, strike && i == 0);
        }

        void Step(float dt, Vector2 move, bool turn, bool jump, bool hold, bool strike)
        {
            if (strike && !Turning && attack <= 0) attack = .26f;
            if (turn && !Turning && attack <= 0)
            {
                Depth = !Depth;
                turnLeft = .40f;
                noticeTime = 0;
                ShowForms();
                if (Grounded && !Inside(hero.position,support.Box,Depth,Radius)) support = null;
            }
            if (Turning)
            {
                turnLeft = Mathf.Max(0, turnLeft - dt);
                Blend = Mathf.SmoothStep(0,1,Depth ? 1-turnLeft/.40f : turnLeft/.40f);
                dt *= .20f;
                move = Vector2.zero;
            }
            clock += dt;
            immunity -= dt;
            noticeTime -= dt;
            var p = hero.position;
            Platforms(ref p);
            if (!Depth) move.y = 0;
            Vector2 input = Vector2.ClampMagnitude(move,1);
            float dx = Depth ? input.y : input.x;
            if (Mathf.Abs(dx)>.01f) Facing = Mathf.Sign(dx);
            Slide(ref p,0,dx*5.80f*dt,Depth,Radius,Height,false);
            if (Depth) Slide(ref p,2,-input.x*5.80f*dt,true,Radius,Height,false);
            Confine(ref p,Radius,Depth);
            if (Grounded) grace = .10f;
            if (jump) jumpBuffer = .12f;
            if (grace > 0 && jumpBuffer > 0)
            {
                vertical = 9.90f;
                grace = jumpBuffer = 0;
                support = null;
            }
            grace -= dt;
            jumpBuffer -= dt;
            float oldY = p.y;
            float g = vertical > 0 && !hold ? 70.2f : 26;
            p.y += vertical*dt - .5f*g*dt*dt;
            vertical -= g*dt;
            support = vertical <= 0 ? FindLanding(p,oldY,Depth,Radius) : null;
            if (Grounded) { p.y = support.Box.max.y; vertical = 0; }
            hero.position = p;
            if (p.y < FloorLimit)
            {
                RetryLayer();
                return;
            }
            Combat(p,dt);
            attack = Mathf.Max(0,attack-dt);
            if (HP <= 0)
            {
                RetryLayer();
                return;
            }
            if (Layer == 3 && Depth && !Reward && (item.position-p).sqrMagnitude < PickupRadius*PickupRadius)
            {
                Reward = true;
                item.gameObject.SetActive(false);
                Tell("获得「八戒的帮助」    ·    E 切回二维");
            }
            var gate = door[Layer-1].position - p;
            if (Remaining == 0 && !Turning && Mathf.Abs(gate.x) < GateForward &&
                Mathf.Abs(gate.y) < GateHeight && (!Depth || Mathf.Abs(gate.z) < GateSide))
            {
                if (Layer < 3) Begin(Layer+1);
                else if (!Depth) Done = true;
            }
        }
    }
}
