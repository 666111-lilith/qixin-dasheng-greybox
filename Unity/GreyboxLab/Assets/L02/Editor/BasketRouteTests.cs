using System;
using System.Collections.Generic;
using UnityEngine;

namespace WhiteTiger
{
    // Deterministic input replay. The test observes scene geometry, but never
    // moves the character, advances a gate or removes an enemy itself.
    public static class BasketRouteTests
    {
        public static void Run(BasketPlay b, Transform hero, Dictionary<string, Transform> parts, bool takeItem = true,
                               Action afterStep = null, bool checkGuidance = false, MountainBasket scene = null,
                               Action<string> snap = null)
        {
            const float dt = 1f / 60f;
            int frame = 0;
            float X() => hero.position.x;
            float Y() => hero.position.y;
            float Px(string id) => parts[id].position.x;
            void Check(bool ok, string what)
            {
                if (!ok) throw new InvalidOperationException(
                    $"L02-20 basket: {what}, frame {frame}, layer {b.Layer}, player {hero.position:F3}, " +
                    $"HP {b.HP}, remaining {b.Remaining}, depth {b.Depth}, item {b.Reward}. {b.Hint}");
            }
            void FollowDescent(float startY)
            {
                Check(scene.Descending,"layer changed without camera descent");
                float endY=parts["SP"+b.Layer].position.y;
                float previousY=startY;
                int elapsed=0;
                while (scene.Descending && elapsed<60)
                {
                    scene.Tick(dt, Vector2.zero);
                    elapsed++;
                    frame++;
                    Check(Mathf.Abs(Y()-previousY)<.55f,"abrupt drop during layer change");
                    previousY=Y();
                    if (elapsed!=16) continue;
                    Check(Y()<startY && Y()>endY,"no intermediate position");
                    snap?.Invoke((checkGuidance?"side-layer-":"layer-")+b.Layer);
                }
                var camera=scene.pine.view;
                float expectedY=b.Layer==2?7.35f:1.98f;
                Check(elapsed>16 && !scene.Descending && camera.orthographic &&
                      Mathf.Abs(camera.transform.position.y-expectedY)<.01f,"camera did not reach next layer");
            }
            void Step(float horizontal = 0, bool jump = false, bool attack = false, bool turn = false, float forward = 0)
            {
                var move=new Vector2(horizontal,forward);
                if (scene)
                {
                    int previous=b.Layer;
                    float startY=Y();
                    scene.Tick(dt,move,turn:turn,jump:jump,hold:true,strike:attack);
                    if (b.Layer!=previous) FollowDescent(startY);
                }
                else b.Tick(dt,move,turn,jump,true,attack);
                frame++; afterStep?.Invoke();
            }
            float Aim(float x) => Mathf.Abs(x-X())<.05f ? 0 : Mathf.Sign(x-X());
            void Walk(float x, bool attack = false, bool jump = false)
            {
                int layer = b.Layer;
                for (int i=0; i<160 && !b.Done && b.Layer==layer; i++)
                {
                    if (Mathf.Abs(x-X())<.055f && b.Grounded && !jump) return;
                    if (b.Depth) Step(jump:jump,forward:Aim(x));
                    else Step(Aim(x), jump, attack && i%6==0);
                    jump = false;
                }
                Check(b.Done || b.Layer!=layer, "cannot reach X " + x);
            }
            void Land(float height, string name)
                => Check(b.Grounded && Mathf.Abs(Y()-height)<.05f, "missed " + name);
            void WaitFor(Func<bool> ready, string what)
            {
                for (int i=0; i<420 && !ready(); i++) Step();
                Check(ready(), what);
            }
            void Fight(string id)
            {
                Transform target = parts[id];
                for (int i=0; i<160 && target.gameObject.activeSelf; i++)
                {
                    Step(Mathf.Sign(Px(id)-X()), false, i%6==0);
                }
                Check(!target.gameObject.activeSelf, "still fighting " + id);
            }
            void Ride(string id, float stop, float height, bool right)
            {
                for (int i=0; i<75; i++)
                {
                    Step(Aim(Px(id)), i==0);
                    if (i>1 && b.Grounded) break;
                }
                Land(height,id);
                WaitFor(() => right ? X()>=stop : X()<=stop, "ride " + id);
            }
            void Switch(bool toDepth)
            {
                for (int i=0; i<22; i++) Step();
                Step(turn:true);
                WaitFor(() => b.Depth==toDepth && Mathf.Abs(b.Blend-(toDepth?1:0))<.001f,"turn");
            }
            void CheckArrival(int layer, int support)
            {
                Check(b.Layer==layer && !b.Depth && !b.Turning && b.Support==support &&
                      b.Facing==(layer==2?-1:1) && Vector3.Distance(hero.position,parts["SP"+layer].position)<.01f,
                      "incorrect spawn, facing or support");
            }
            void CheckGateHint(int side)
            {
                Switch(true);
                for (int i=0; i<6; i++) Step(side);
                Check(b.Hint.Contains(side>0?"按 A":"按 D"),"wrong gate depth correction");
                Check(b.GuideTarget==parts["DOOR"+b.Layer],"gate marker is missing");
                snap?.Invoke("gate-"+b.Layer);
                for (int i=0; i<6; i++) Step(-side);
                Check(b.Hint.Contains(b.Layer==1?"按 W":"按 S"),"wrong gate approach");
            }

            Check(b.Layer==1 && !b.Depth && b.Remaining==3, "entry");
            CheckArrival(1,1);
            Walk(-6.25f);
            Walk(-4.90f, true, true);
            Fight("E2-1");
            Walk(-2.15f);
            Walk(-.38f,true,true);
            Land(12,"P02");
            Fight("E2-2");
            Walk(1.85f);
            Walk(4.1f,true,true);
            Land(10.9f,"P03");
            Fight("E2-3");
            Check(b.Remaining==0,"gate one");
            if (checkGuidance) CheckGateHint(-1);
            Walk(Px("DOOR1"));
            Check(b.Layer==2 && b.Remaining==2,"P04 arrival");
            CheckArrival(2,4);
            Debug.Log("L02-20 basket: first gate passed");

            // Land on P05 from the right. Drop just beyond its left edge
            // while M2 is to the right. P06 then catches the descent.
            if (takeItem)
            {
                Walk(Px("M1"));
                Check(b.Support==13, "board M1");
                WaitFor(() => Y()<7.45f, "ride M1");
                Check(b.Support==13, "M1 descending");
            }
            else Walk(5.88f); // The unassisted P04 -> P05 jump is also possible.
            Walk(1.55f,true,true);
            Land(8.2f,"P05");
            Fight("E2-4");
            Walk(-3.08f);
            WaitFor(() => Px("M2")>-2.42f, "M2 clear of drop");
            for (int i=0; i<50 && Y()>6.55f; i++) Step(Aim(-4.30f));
            Walk(-2.75f,true);
            Land(5.32f,"P06");
            Fight("E2-5");
            Check(b.Remaining==0,"gate two");
            Walk(-3.3f);
            Ride("M2",-4.45f,6.78f,false);
            if (checkGuidance)
            {
                Walk(-5.85f);
                CheckGateHint(1);
            }
            Walk(Px("DOOR2"));
            Check(b.Layer==3 && b.Remaining==2,"P08 arrival");
            CheckArrival(3,8);
            Debug.Log("L02-20 basket: second gate passed");

            void ClearBottom()
            {
                Walk(-3.45f,true);
                if (Y()>1)
                {
                    // The shuttle may have caught the first drop into the pit.
                    WaitFor(() => Px("M3")>-1.3f, "M3 clear of drop");
                    Walk(-3.7f,true);
                }
                Land(0,"P09");
                Fight("E2-6");
                Walk(-2.4f);
                Ride("M3",-.91f,1.5f,true);
                Walk(1.45f,true,true);
                Land(2.70f,"P10");
                Fight("E2-7");
                Check(b.Remaining==0,"optional guards must not block gate");
                Walk(Px("ITEM"));
                Land(1.64f,"P11");
            }
            ClearBottom();
            Check(!b.Reward, "2D cannot pick the item");
            if (takeItem)
            {
                Switch(true);
                Walk(Px("DOOR3"));
                Land(.58f,"P12");
                Check(!b.Done && parts["DOOR3"].gameObject.activeSelf,"3D sees exit but cannot leave");
                Check(!b.GuideTarget,"3D should not mark P12 as usable");
                Walk(Px("ITEM"),jump:true);
                Land(1.64f,"P11 return");
                if (checkGuidance)
                {
                    // Reproduce the off-centre approach: D alone can never close the X gap.
                    Check(b.Hint.Contains("按 D"),"aligned P11 should guide along Z");
                    Walk(3.52f);
                    for (int i=0; i<25; i++) Step(1);
                    Check(!b.Reward && b.Hint.Contains("按 W"),"P11 still points along Z");
                    Check(b.GuideTarget==parts["ITEM"] && b.ShadowPoint(out var foot) &&
                          Mathf.Abs(foot.y-Y()-.014f)<.01f,"P11 target and projected foot");
                    snap?.Invoke("p11-offset");
                    Walk(Px("ITEM"));
                    Check(b.Reward,"W did not recover off-centre pickup");
                }
                for (int i=0; i<30 && !b.Reward; i++) Step(1);
                Check(b.Reward && !b.Done && !b.GuideTarget,"3D pickup");
                Check(parts["E3-1"].gameObject.activeSelf && parts["E3-2"].gameObject.activeSelf,
                      "both optional guards should be present");
                if (checkGuidance)
                {
                    if (scene) scene.Retry();
                    else b.RetryLayer();
                    CheckArrival(3,8);
                    Check(b.HP==3 && b.Remaining==2 && b.Reward && !b.Done,"P11 reward or restart state");
                    ClearBottom();
                    Switch(true);
                    Check(b.Reward && !parts["ITEM"].gameObject.activeSelf,"item reissued after retry");
                    Debug.Log("L02-20 basket: 3D door hints, offset P11 pickup and layer retry passed");
                }
                Switch(false);
            }
            Walk(Px("DOOR3"));
            Check(b.Done && !b.Depth && b.Reward==takeItem, "exit state");
            Debug.Log($"L02-20 basket: route passed at frame {frame}, reward = {b.Reward}");
        }
    }
}
