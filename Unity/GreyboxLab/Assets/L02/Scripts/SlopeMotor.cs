using UnityEngine;

namespace WhiteTiger
{
    // The transform marks the soles. Shared, axis-aligned scene boxes are the
    // source for both the projected XY test and the actual XYZ test.
    public sealed class SlopeMotor : MonoBehaviour
    {
        public BoxCollider ground;
        public BoxCollider[] walls, steps;
        public Transform start, shadow;
        public float speed = 5.8f, gravity = 26, jumpSpeed = 9.9f;
        public float radius = .31f, height = 1.5f;
        public float grace = .10f, buffer = .12f, turnDuration = .4f;
        public bool InDepth { get; private set; }
        public bool Turning => turnTime > 0;
        public float AngleBlend { get; private set; }
        public int Support { get; private set; } // -2 air, -1 ground, 0..3 steps
        public bool Grounded => Support != -2;
        public bool WillJump(bool pressed) => (pressed || queuedJump > 0) && (Grounded || lateJump > 0);
        public bool InsideProjection(int i) => escaping[i];

        float turnTime, vertical, lateJump, queuedJump;
        bool[] escaping;
        const float Skin = .0001f;

        // Optional extension registered only by the creek-to-lair working scene.
        [System.NonSerialized] public TailRoute tail;
        public void Place(Vector3 feet, bool depth, int support = -1)
        {
            transform.position = feet;
            InDepth = depth;
            AngleBlend = depth ? 1 : 0;
            turnTime = vertical = lateJump = queuedJump = 0;
            Support = support;
            steps[0].gameObject.SetActive(depth);
            for (int i = 0; i < walls.Length; i++)
                escaping[i] = !depth && Footprint(feet, walls[i].bounds);
            PlaceShadow();
        }

        public void ResetRoute()
        {
            transform.position = start.position;
            InDepth = false;
            AngleBlend = turnTime = vertical = lateJump = queuedJump = 0;
            Support = -1;
            escaping = new bool[walls.Length];
            steps[0].gameObject.SetActive(false);
            PlaceShadow();
        }

        bool Overlaps(float value, float min, float max)
            => value > min - radius + Skin && value < max + radius - Skin;

        bool Footprint(Vector3 p, Bounds b)
            => Overlaps(p.x, b.min.x, b.max.x) && (!InDepth || Overlaps(p.z, b.min.z, b.max.z));

        void Turn()
        {
            InDepth = !InDepth;
            turnTime = turnDuration;
            steps[0].gameObject.SetActive(InDepth);
            var p = transform.position;
            // P0 can reappear during a fall after leaving it in 2D. Resolve
            // only a real intersection with this newly enabled solid.
            if (InDepth)
            {
                Bounds zero = steps[0].bounds;
                if (Footprint(p, zero) && p.y < zero.max.y && p.y + height > zero.min.y)
                {
                    p.y = zero.max.y;
                    transform.position = p;
                    vertical = 0;
                    Support = 0;
                }
            }
            for (int i = 0; i < walls.Length; i++)
                escaping[i] = !InDepth && Footprint(p, walls[i].bounds);
            if (Support >= 0 && Support < steps.Length && ((!InDepth && Support == 0) || !Footprint(p, steps[Support].bounds)))
            {
                Support = -2;
                lateJump = grace;
            }
        }

        // Clamp at the face being crossed. An existing overlap on a dimension
        // change never pushes the character to a different depth.
        void Block(ref Vector3 p, Bounds b, int axis, float from)
        {
            if (p.y >= b.max.y - Skin || p.y + height <= b.min.y || !Footprint(p,b)) return;
            float lo = b.min[axis] - radius, hi = b.max[axis] + radius;
            if (from <= lo + Skin) p[axis] = lo;
            if (from >= hi - Skin) p[axis] = hi;
        }

        void Move(ref Vector3 p, int axis, float amount)
        {
            if (amount == 0) return;
            float from = p[axis];
            if (tail && tail.Active)
            {
                p[axis] = tail.Constrain(p,axis,from + amount);
                return;
            }
            var floor = ground.bounds;
            p[axis] = Mathf.Clamp(from + amount, floor.min[axis] + radius, floor.max[axis] - radius);
            for (int i = 0; i < walls.Length; i++)
                if (!escaping[i]) Block(ref p, walls[i].bounds, axis, from);
            for (int i = InDepth ? 0 : 1; i < steps.Length; i++)
                Block(ref p, steps[i].bounds, axis, from);
            for (int i = 0; i < walls.Length; i++)
                if (escaping[i] && !Footprint(p, walls[i].bounds)) escaping[i] = false;
        }

        int Below(Vector3 p, out float top)
        {
            if (tail && tail.Active) return tail.Surface(p,out top);
            int result = -1;
            top = ground.bounds.max.y;
            for (int i = InDepth ? 0 : 1; i < steps.Length; i++)
            {
                var b = steps[i].bounds;
                if (b.max.y > top && b.max.y <= p.y + Skin && Footprint(p,b))
                {
                    top = b.max.y;
                    result = i;
                }
            }
            return result;
        }

        void PlaceShadow()
        {
            var p = transform.position;
            Below(p, out float y);
            shadow.position = new Vector3(p.x, y + .014f, p.z);
            shadow.gameObject.SetActive(InDepth && y > -5f);
        }

        float AdvanceTurn(float dt)
        {
            turnTime = Mathf.Max(0, turnTime - dt);
            AngleBlend = Mathf.SmoothStep(0, 1, InDepth ? 1 - turnTime / turnDuration : turnTime / turnDuration);
            return dt * .2f;
        }

        // The scripted jump owns both axes. Keep the usual turn slow motion
        // without subtracting horizontal distance from the committed landing.
        internal float LeapStep(float dt,bool turn)
        {
            if (turn && !Turning) Turn();
            return Turning ? AdvanceTurn(dt) : dt;
        }

        internal void Land(Vector3 feet)
        {
            transform.position = feet;
            Support = -1;
            vertical = queuedJump = lateJump = 0;
            PlaceShadow();
        }

        public void Tick(float dt, Vector2 input, bool turn, bool jump, bool holding)
        {
            if (turn && !Turning) Turn();
            // A change of dimension can invalidate a projected landing instantly.
            if (tail && tail.Active && Grounded)
            {
                int support = Below(transform.position, out float heightHere);
                if (support != Support || heightHere < transform.position.y - .001f)
                {
                    Support = -2;
                    lateJump = grace;
                }
            }
            if (jump) queuedJump = buffer;
            var p = transform.position;
            if (Turning)
            {
                dt = AdvanceTurn(dt);
            }
            else
            {
                if (!InDepth) input.y = 0;
                var delta = Vector2.ClampMagnitude(input,1) * (speed * dt);
                Move(ref p, 0, InDepth ? delta.y : delta.x);
                if (InDepth) Move(ref p, 2, -delta.x);
            }
            if (Grounded) lateJump = grace;
            if (queuedJump > 0 && lateJump > 0)
            {
                vertical = jumpSpeed;
                lateJump = queuedJump = 0;
                Support = -2;
            }
            queuedJump -= dt;
            lateJump -= dt;
            int next = Below(p, out float y);
            if (Grounded && (Support==60 || next==60) && y > -5f) p.y=y;
            float accel = gravity * (vertical > 0 && !holding ? 2.7f : 1);
            p.y += vertical * dt - .5f * accel * dt * dt;
            vertical -= accel * dt;
            Support = -2;
            if (vertical <= 0 && p.y <= y + Skin)
            {
                p.y = y;
                vertical = 0;
                Support = next;
            }
            transform.position = p;
            PlaceShadow();
        }
    }
}
