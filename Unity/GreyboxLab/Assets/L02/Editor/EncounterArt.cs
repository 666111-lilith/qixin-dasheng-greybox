using System;
using System.Collections.Generic;
using GreyboxWorkbench;
using UnityEditor;
using UnityEngine;

namespace WhiteTiger
{
    // L02-10. Keep the stage props separate from the persistent human disguises.
    // These figures are renderer-only, including after the return to the mountain.
    public static class EncounterArt
    {
        public static Dictionary<string, Transform> Build(Transform root, Func<string, Material> mat)
        {
            var parts = new Dictionary<string, Transform>();
            Figure Add(string key, string label, float scale = 1)
            {
                var t = new GameObject(key + "  " + label).transform;
                t.SetParent(root, false);
                t.position = Vector3.zero;
                var so = new SerializedObject(t.gameObject.AddComponent<GreyboxElement>());
                so.FindProperty("elementId").stringValue = "L02-10-" + key;
                so.FindProperty("kind").intValue = (int)GreyboxKind.Block;
                so.FindProperty("phase").intValue = (int)GreyboxPhase.Shared;
                so.FindProperty("designNote").stringValue = label + " · 薄片，无碰撞";
                so.ApplyModifiedPropertiesWithoutUndo();
                parts.Add(key, t);
                return new Figure(t, mat, scale);
            }

            Add("BONE1", "少女内骨 · 悟空所见").Bones(1);
            Add("BONE2", "老妇内骨 · 悟空所见", 1.65f / 1.6f).Bones(2);
            Add("BONE3", "老翁内骨 · 悟空所见", 1.8f / 1.6f).Bones(3);
            Add("SHA", "沙僧与行担").Porter();
            Add("HORSE", "白龙马与鞍").Horse();
            Add("BAND", "紧箍受咒弧光").Band();
            Add("GHOST", "受咒时停残影 · 抱头的悟空").Frozen();
            Add("GIFT", "少女送饭 · 提篮手与饭篮").Gift();
            return parts;
        }

        sealed class Figure
        {
            const string Ink = "173B46", Teal = "35877D", Slate = "536974", Blue = "305B80";
            const string Ivory = "FFFEEA", Paper = "F4F9EA", Gold = "FFCA55", Pale = "CFDCDD";
            const string Amber = "B05C28", Sand = "E9B36B", Red = "9F4029", Skin = "F9DEB5";

            readonly Transform parent;
            readonly Func<string, Material> material;
            readonly float scale;

            public Figure(Transform parent, Func<string, Material> material, float scale)
            {
                this.parent = parent;
                this.material = material;
                this.scale = scale;
            }

            // Draw in the XY plane, negative Z facing the 2D camera.
            void Shape(string name, string color, int layer, float x, float y, float w, float h,
                       float roll = 0, PrimitiveType type = PrimitiveType.Cube)
            {
                var go = GameObject.CreatePrimitive(type);
                go.name = name;
                UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
                var t = go.transform;
                t.SetParent(parent, false);
                t.localPosition = new Vector3(x * scale, y * scale, -layer * .006f);
                t.localRotation = Quaternion.Euler(0, 0, roll);
                t.localScale = new Vector3(w * scale, h * scale, .009f);
                go.GetComponent<Renderer>().sharedMaterial = material(color);
            }

            void Oval(string name, string color, int layer, float x, float y, float w, float h, float roll = 0)
                => Shape(name, color, layer, x, y, w, h, roll, PrimitiveType.Sphere);

            void Bar(string name, string color, int layer, float x, float y, float endX, float endY, float w)
            {
                var d = new Vector2(endX - x, endY - y);
                Shape(name, color, layer, (x + endX) * .5f, (y + endY) * .5f,
                    d.magnitude, w, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }

            // The dark backing keeps the bones legible both over clothes and in open air.
            public void Bones(int encounter)
            {
                void Bone(string name, float a, float b, float c, float d)
                {
                    Bar(name + "边", Ink, 0, a, b, c, d, .10f);
                    Bar(name, Ivory, 1, a, b, c, d, .055f);
                }
                void Joint(float x, float y)
                {
                    Oval("骨节边", Ink, 2, x, y, .114f, .114f);
                    Oval("骨节", Gold, 3, x, y, .074f, .074f);
                }

                Bone("脊柱", 0, .53f, 0, 1.22f);
                Oval("胸廓", Ink, 2, 0, .868f, .39f, .367f);
                Shape("胸骨", Gold, 3, 0, .887f, .044f, .315f);
                Oval("髋骨边", Ink, 2, 0, .56f, .34f, .154f);
                Oval("髋骨", Ivory, 3, 0, .56f, .272f, .098f);
                for (int s = -1; s <= 1; s += 2)
                {
                    for (int i = 0; i < 3; i++)
                        Bar("肋骨", Ivory, 4, 0, .978f - .09f * i,
                            s * (.167f - .016f * i), .936f - .09f * i, .045f);

                    bool staff = encounter != 1 && s < 0;
                    bool offering = encounter == 1 && s > 0;
                    float handX = staff ? -.475f : offering ? .48f : .264f * s;
                    float handY = staff ? 1.04f : offering ? .962f : .523f;
                    float elbow = s * (staff || offering ? .34f : .283f);
                    Bone("锁骨", 0, 1.04f, s * .219f, 1.007f);
                    Bone("上臂", s * .219f, 1.007f, elbow, .781f);
                    Bone("前臂", elbow, .781f, handX, handY);
                    Joint(elbow, .781f);
                    Joint(handX, handY);

                    float knee = s * (encounter == 3 ? .19f : .143f);
                    Bone("股骨", s * .106f, .54f, knee, .307f);
                    Bone("胫骨", knee, .307f, s * .14f, .056f);
                    Joint(knee, .307f);
                    Oval("足骨边", Ink, 2, s * .17f, .051f, .177f, .102f);
                    Oval("足骨", Ivory, 3, s * .17f, .051f, .124f, .053f);
                }

                Oval("颅骨边", Ink, 4, 0, 1.371f, .508f, .458f);
                Oval("颅骨", Ivory, 5, 0, 1.371f, .443f, .397f);
                Shape("颌骨边", Ink, 6, 0, 1.164f, .294f, .127f);
                for (int i = -1; i <= 1; i++)
                    Shape("齿", Ivory, 7, .081f * i, 1.166f, .057f, .075f);
                Oval("眼窝", Ink, 7, -.092f, 1.354f, .142f, .118f, -16);
                Oval("眼窝", Ink, 7, .092f, 1.354f, .142f, .118f, 16);
                Shape("鼻骨", Ink, 7, 0, 1.268f, .057f, .057f, 45);
                Shape("额印", Amber, 7, 0, 1.493f, .083f, .083f, 45);
                Shape("额印芯", Gold, 8, 0, 1.493f, .052f, .052f, 45);
            }

            public void Porter()
            {
                Bar("扁担", Amber, 0, -.623f, 1.241f, .623f, 1.167f, .055f);
                for (int s = -1; s <= 1; s += 2)
                {
                    float x = s * .498f;
                    Bar("吊绳", Ink, 1, x, 1.206f - s * .03f, x, .628f, .032f);
                    Shape("行囊", Sand, 2, x, .518f, .262f, .311f);
                    Shape("扎带", Amber, 3, x, .545f, .281f, .054f);
                    Shape("鞋", Ink, 1, s * .161f, .075f, .235f, .15f);
                }
                Shape("下摆", Blue, 2, 0, .423f, .681f, .632f);
                Shape("僧衣", Teal, 3, 0, .989f, .589f, .595f);
                Shape("束带", Ink, 4, 0, .759f, .663f, .10f);
                Bar("衣袖", Blue, 4, .226f, 1.01f, .433f, 1.189f, .155f);
                Oval("扶担", Sand, 5, .429f, 1.182f, .13f, .143f);
                Oval("头", Sand, 3, 0, 1.531f, .545f, .564f);
                Oval("发髻", Red, 2, 0, 1.808f, .269f, .244f);
                Shape("头带", Ink, 4, 0, 1.678f, .555f, .092f);
                Shape("金扣", Gold, 5, 0, 1.678f, .11f, .11f, 45);
                Oval("赤须", Red, 4, 0, 1.33f, .49f, .433f);
                for (int i = -2; i <= 2; i++)
                    Oval("念珠", Ink, 5, .121f * i, 1.016f + i * i * .044f, .123f, .123f);
                Oval("坠", Gold, 6, 0, .92f, .082f, .09f);
            }

            public void Horse()
            {
                // Facing right. Stagger the legs so all four hooves read at a distance.
                Bar("尾根", Slate, 0, -.594f, .985f, -.906f, .854f, .203f);
                Oval("尾鬃", Slate, 1, -.991f, .617f, .207f, .683f, -21);
                for (int i = 0; i < 4; i++)
                {
                    bool far = i % 2 == 0;
                    float hip = (i < 2 ? -.472f : .363f) + (far ? .053f : -.053f);
                    float hoof = hip + (far ? .117f : -.104f);
                    Bar("腿", far ? "95AFBB" : Paper, far ? 0 : 1, hip, .861f, hoof, .085f, .137f);
                    Shape("蹄", Slate, 2, hoof + .016f, .057f, .19f, .114f);
                }
                Oval("背腹", Paper, 3, -.072f, .914f, 1.405f, .693f);
                Bar("鬃毛", Slate, 2, .328f, 1.044f, .562f, 1.706f, .24f);
                Bar("颈", Paper, 4, .402f, .957f, .736f, 1.639f, .363f);
                Oval("耳", Paper, 4, .642f, 1.792f, .121f, .309f, 23);
                Oval("耳", Pale, 3, .784f, 1.777f, .107f, .265f, -14);
                Oval("头", Paper, 5, .851f, 1.537f, .639f, .356f, -24);
                Oval("眼", Ink, 6, .836f, 1.596f, .065f, .065f);
                Bar("笼头", Red, 6, .947f, 1.336f, 1.084f, 1.594f, .059f);
                Bar("缰绳", Amber, 6, .996f, 1.41f, .141f, 1.202f, .036f);
                Shape("鞍垫", Red, 5, -.107f, 1.071f, .555f, .482f);
                Shape("鞍边", Gold, 6, -.107f, .846f, .563f, .054f);
                Shape("马鞍", Amber, 7, -.107f, 1.306f, .636f, .123f);
                Shape("肚带", Ink, 8, -.106f, .907f, .076f, .683f);
                Shape("鞍扣", Gold, 9, -.106f, 1.056f, .108f, .108f, 45);
            }

            public void Band()
            {
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar("箍影", Amber, 0, 0, -.06f, s * .356f, .006f, .107f);
                    Bar("箍光", Gold, 1, 0, -.06f, s * .356f, .006f, .063f);
                    Bar("勒紧", Gold, 1, s * .464f, .035f, s * .646f, .041f, .052f);
                    Bar("弧光", Gold, 1, s * .397f, .176f, s * .545f, .273f, .045f);
                    Bar("弧光", Gold, 1, s * .397f, -.134f, s * .545f, -.231f, .045f);
                }
                Shape("亮心", Ivory, 2, 0, -.061f, .127f, .127f, 45);
            }

            public void Frozen()
            {
                // Cool, kneeling double. No staff or bright player colours.
                const string shadow = "445271", light = "A9D4D9";
                Bar("尾", shadow, 0, -.172f, .247f, -.494f, .375f, .066f);
                Bar("尾尖", shadow, 1, -.464f, .34f, -.534f, .582f, .07f);
                Oval("屈膝", shadow, 1, 0, .138f, .703f, .276f);
                Oval("俯身", shadow, 2, -.055f, .458f, .495f, .776f, -18);
                Bar("腰带", light, 3, -.316f, .285f, .147f, .413f, .071f);
                Oval("低头", shadow, 3, .043f, .933f, .545f, .557f, -12);
                Oval("面", Slate, 4, .056f, .864f, .398f, .325f);
                Bar("紧箍", Gold, 5, -.209f, 1.112f, .314f, 1.023f, .054f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar("闭目", light, 6, .053f + s * .04f, .884f, .053f + s * .135f, .909f, .032f);
                    float elbow = s * .385f;
                    float hand = .03f + s * .212f;
                    float y = 1.091f - .048f * s;
                    Bar("抱头", shadow, 5, .123f * s, .653f, elbow, .712f, .163f);
                    Bar("前臂", Blue, 6, elbow, .682f, hand, y, .133f);
                    Oval("护额", light, 7, hand, y, .141f, .181f, -31 * s);
                }
            }

            public void Gift()
            {
                // Align the hand with the small handle, the sleeve with GIRL's upper robe.
                Bar("短袖", Red, 8, .172f, 1.051f, .503f, .924f, .218f);
                Bar("袖边", Gold, 9, .456f, 1.066f, .547f, .788f, .063f);
                Bar("前臂", Skin, 10, .501f, .934f, .781f, .949f, .093f);
                const float x = .78f;
                for (int i = 0; i < 4; i++)
                    Shape("篾条", i % 2 == 0 ? Amber : Sand, 5, x, .333f + .083f * i,
                        .535f + .056f * i, .085f);
                Oval("白饭", Paper, 5, x, .634f, .596f, .18f);
                for (int s = -1; s <= 1; s += 2)
                {
                    Bar("提手", Amber, 6, x + .297f * s, .639f, x + .198f * s, .873f, .049f);
                    Bar("提手", Amber, 7, x + .211f * s, .861f, x, .96f, .05f);
                }
                Shape("篮沿", Gold, 8, x, .627f, .743f, .069f);
                Oval("提篮手", Skin, 11, x, .94f, .145f, .126f);
            }
        }
    }
}
