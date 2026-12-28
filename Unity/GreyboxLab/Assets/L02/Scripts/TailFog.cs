using System;
using UnityEngine;

namespace WhiteTiger
{
    // C1 and the lamp are fixed. The three silhouettes on the rack, the
    // clipped shadow in the room and the three stage platforms are distinct.
    internal sealed class TailFog
    {
        readonly SlopeMotor motor;
        readonly Transform first, hinge, seam, arrival, rack, handle, lamp, basePlate;
        readonly Transform shadow, softShadow, prize;
        readonly Transform[] real = new Transform[3], mist = new Transform[3], soft = new Transform[3];
        readonly Vector3[] mistOrigin = new Vector3[3], mistScale = new Vector3[3];
        readonly Vector3 rackOrigin, prizeOrigin, shadowScale, doorOrigin;
        readonly Quaternion closed;
        const float Travel = 3f, PushSpeed = 2.2f, HalfPass = .32f;
        float clock, crossing, feedback;
        bool entering, heldF;
        Vector3 from, to;

        public bool Inside { get; private set; }
        public bool Busy => crossing > 0;
        public bool Gripping { get; private set; }
        public bool Reward { get; private set; }
        public float Progress { get; private set; }
        public bool Solid => Progress >= 1f;

        public TailFog(Func<string, Transform> get, SlopeMotor motor)
        {
            this.motor = motor;
            first = get("62");
            for (int i=0; i<3; ++i)
            {
                real[i] = get("63C" + (i+2));
                mist[i] = get("64C" + (i+2));
                soft[i] = mist[i].Find("SOFT");
                mistOrigin[i] = mist[i].position;
                mistScale[i] = mist[i].localScale;
            }
            prize = get("65");
            prizeOrigin = prize.position;
            hinge = get("HINGE");
            closed = hinge.localRotation;
            doorOrigin = get("66").position;
            seam = get("66").Find("SEAM66");
            arrival = get("75");
            rack = get("RACK");
            rackOrigin = rack.position;
            basePlate = get("70");
            lamp = get("69");
            handle = get("73");
            shadow = get("74");
            shadowScale = shadow.localScale;
            softShadow = shadow.Find("SOFT");
            Reset(false);
        }

        public void Reset(bool keepReward)
        {
            if (!keepReward) { Progress = 0; Reward = false; }
            Inside = Gripping = entering = heldF = false;
            clock = crossing = feedback = 0;
            hinge.localRotation = closed;
            Project();
            Animate();
        }

        void Project()
        {
            rack.position = rackOrigin - Vector3.forward * (Travel * Progress);
            float distance = Mathf.Max(.01f, lamp.position.z - rack.position.z);
            float scale = (lamp.position.z - rackOrigin.z) / distance;
            for (int i=0; i<3; ++i)
            {
                mist[i].position = mistOrigin[i] + Vector3.forward * (.25f * Progress);
                mist[i].localScale = Vector3.Scale(mistScale[i], new Vector3(scale,scale,1));
                if (soft[i]) soft[i].gameObject.SetActive(Progress < .84f);
                mist[i].gameObject.SetActive(!Solid);
                real[i].gameObject.SetActive(Solid);
            }
            shadow.localScale = Vector3.Scale(shadowScale, new Vector3(scale,scale,1));
            if (softShadow) softShadow.gameObject.SetActive(Progress < .84f);
        }

        void Animate()
        {
            if (seam) seam.gameObject.SetActive(!Busy && Mathf.Sin(clock * 3.7f) > -.35f);
            prize.gameObject.SetActive(!Reward);
            // The starting blurry projection covers the nominal prize in XY.
            // Float just above it, then use the authored pickup on the real C4.
            prize.position = prizeOrigin + Vector3.up *
                ((Solid ? 0 : Mathf.Max(0, mist[2].position.y + mist[2].localScale.y * .53f + .22f - prizeOrigin.y))
                 + .055f * Mathf.Sin(clock * 3.2f));
        }

        Vector3 Feet => motor.transform.position;
        bool Ready => !motor.Turning && motor.Grounded;
        bool NearDoor => Ready && (Inside || motor.Support == 62)
            && Mathf.Abs(Feet.x - doorOrigin.x) <= .92f
            && (!motor.InDepth || Mathf.Abs(Feet.z - doorOrigin.z) <= 1.45f);
        bool NearRack => Ready && motor.InDepth && Mathf.Abs(Feet.x-handle.position.x) <= .86f
            && Feet.z >= handle.position.z - .08f && Feet.z <= handle.position.z + 1.12f;

        void Offset(Vector3 target)
        {
            Vector3 delta = target - Feet;
            motor.transform.position = target;
            if (motor.shadow) motor.shadow.position += delta;
        }

        void Pass(float dt)
        {
            float prior = crossing;
            crossing = Mathf.Max(0, crossing - dt);
            float t = 1 - crossing / (2 * HalfPass);
            float open = Mathf.SmoothStep(0, 1, Mathf.Min(1, 2.8f * Mathf.Min(t, 1-t)));
            hinge.localRotation = closed * Quaternion.Euler(0, -86 * open, 0);
            if (prior > HalfPass && crossing <= HalfPass)
            {
                Inside = entering;
                from = doorOrigin + Vector3.forward * (Inside ? .4f : -.4f);
                to = Inside ? arrival.position : first.position;
                motor.Place(from, motor.InDepth, Inside ? -1 : 62);
            }
            float u = crossing > HalfPass ? 2*t : 2*t - 1;
            Offset(Vector3.Lerp(from, to, Mathf.SmoothStep(0,1,u)));
        }

        // Resolve each horizontal axis separately so the player slides along
        // an edge. On switching to XY, an existing overlap can be left freely.
        void Block(ref Vector3 p, Vector3 old, Transform item, float halfX, float halfZ)
        {
            Vector3 c = item.position;
            float rx = halfX + motor.radius, rz = halfZ + motor.radius;
            if (!motor.InDepth || Mathf.Abs(old.z - c.z) < rz-.0001f)
            {
                if (old.x <= c.x-rx+.0001f) p.x = Mathf.Min(p.x, c.x-rx);
                if (old.x >= c.x+rx-.0001f) p.x = Mathf.Max(p.x, c.x+rx);
            }
            if (!motor.InDepth || Mathf.Abs(p.x-c.x) >= rx-.0001f) return;
            if (old.z <= c.z-rz+.0001f) p.z = Mathf.Min(p.z, c.z-rz);
            if (old.z >= c.z+rz-.0001f) p.z = Mathf.Max(p.z, c.z+rz);
        }

        // A short non-tonal mechanical double click. No imported audio asset.
        void Latch()
        {
            if (!Application.isPlaying) return;
            const int rate = 22050;
            var samples = new float[rate / 8];
            var noise = new System.Random(58);
            float prev = 0;
            for (int i=0; i<samples.Length; i++)
            {
                float t = (float)i / rate;
                float envelope = .22f * Mathf.Exp(-120*t);
                if (t > .036f) envelope += .5f * Mathf.Exp(-76*(t-.036f));
                float next = (float)noise.NextDouble()*2 - 1;
                samples[i] = (next - prev*.65f) * envelope;
                prev = next;
            }
            var clip = AudioClip.Create("云架卡扣", samples.Length, 1, rate, false);
            clip.SetData(samples,0);
            var source = rack.GetComponent<AudioSource>();
            if (!source) source = rack.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.PlayOneShot(clip);
            UnityEngine.Object.Destroy(clip,.5f);
        }

        public bool Tick(float dt, Vector2 move, bool use, bool turn, bool jump, bool hold)
        {
            bool pressed = use && !heldF;
            heldF = use;
            clock += dt;
            feedback = Mathf.Max(0,feedback-dt);
            Animate();
            if (Busy) { Pass(dt); return true; }
            if (pressed && !turn && !Gripping && NearDoor)
            {
                entering = !Inside;
                crossing = 2*HalfPass;
                from = Feet;
                to = doorOrigin + Vector3.forward * (Inside ? .4f : -.4f);
                Pass(dt);
                return true;
            }
            if (!Inside)
            {
                if (!Reward && Solid && Ready && motor.Support == 634 &&
                    Mathf.Abs(Feet.x-prize.position.x) <= .86f &&
                    (!motor.InDepth || Mathf.Abs(Feet.z-prize.position.z) <= .84f))
                {
                    Reward = true;
                    prize.gameObject.SetActive(false);
                    feedback = 2.5f;
                }
                return false;
            }
            if (pressed && Gripping) { Gripping = false; return true; }
            if (pressed && !turn && NearRack) Gripping = true;
            if (Gripping)
            {
                bool latched = Solid;
                float next = Mathf.Clamp01(Progress + move.x * (dt * PushSpeed / Travel));
                if (Progress != next)
                {
                    Progress = next;
                    Project();
                    if (!latched && Solid) Latch();
                }
                Offset(new Vector3(handle.position.x,arrival.position.y,handle.position.z+.67f));
                return true;
            }
            Vector3 old = Feet;
            motor.Tick(dt,move,turn,jump,hold);
            Vector3 p = Feet;
            Block(ref p,old,basePlate,2.8f,.20f);
            Block(ref p,old,handle,.40f,.175f);
            Block(ref p,old,lamp,.40f,.40f);
            Offset(p);
            return true;
        }

        public string Hint
        {
            get
            {
                if (Busy) return entering ? "推开山门，走进幕后" : "返回第一朵云";
                if (Inside)
                {
                    if (Gripping) return Solid ? "咔嗒！三朵云已凝实，按 F 松手"
                        : "D 向幕布推   A 往回拉   F 松手     " + Mathf.RoundToInt(100*Progress) + "%";
                    if (NearDoor) return "F 从山门返回第一朵云";
                    if (Solid) return "云阶已凝实，回到原门按 F";
                    if (!motor.InDepth) return "E 切换到 3D，绕到云架握把后方";
                    if (NearRack) return "F 握住云架，D 向幕布推";
                    return "绕到云架靠灯的一侧，靠近握把按 F";
                }
                if (feedback > 0) return "已获得筋斗云，终战瞬移距离增加";
                if (NearDoor && !Solid) return "F 推开山门，进入幕后调云";
                if (motor.Support == 62 && !Solid) return "靠近云上的暖光门缝";
                if (Solid && !Reward && motor.Support >= 62) return "沿云阶向右跳，到最高处取得筋斗云";
                if (!Solid && Feet.x >= 60 && Feet.x <= 66.3f) return "地面直行，或跳上第一朵实云探索";
                return "";
            }
        }
    }
}
