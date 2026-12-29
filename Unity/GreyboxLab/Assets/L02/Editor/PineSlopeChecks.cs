using System;
using UnityEditor;
using UnityEngine;
using WhiteTiger;

// Drive the same input and collision code as Update. Only runs on request in
// Play mode; no scene edits, transform warps or test-only platform placement.
public static class PineSlopeChecks
{
    [MenuItem("Tools/L02/Run slope checks and restart",true)]
    static bool CanRun() => Application.isPlaying && UnityEngine.Object.FindObjectOfType<PineSlope>();

    [MenuItem("Tools/L02/Run slope checks and restart")]
    public static void Run()
    {
        if (!CanRun()) throw new InvalidOperationException("Open L02_30_PineSlope and press Play first.");
        var scene = UnityEngine.Object.FindObjectOfType<PineSlope>();
        var m = scene.player;
        var right = Vector2.right;
        var forward = Vector2.up;
        void Check(bool ok, string message)
        {
            if (!ok) throw new Exception($"L02-30: {message} at {m.transform.position}, support {m.Support}");
        }
        void RunFor(int frames, Vector2 axis = default, bool jump = false, bool turn = false, bool hit = false)
        {
            for(int i=0;i<frames;i++)
                scene.Tick(1f / 60, axis, turn && i==0, jump && i==0, jump, hit && i==0);
        }
        void CheckForms(bool depth)
        {
            Check(m.InDepth==depth && !m.Turning,"camera settled");
            Check(m.steps[0].gameObject.activeSelf==depth,"step 0 visibility");
            var body = scene.staff.parent.Find("身形").GetComponent<Renderer>();
            Check(Mathf.Abs(body.bounds.size.y-1.5f)<.001f && Mathf.Abs(m.height-1.5f)<.001f,"hero height");
            foreach (var r in new[]{body, m.steps[1].GetComponentInChildren<Renderer>(),
                         m.steps[3].GetComponentInChildren<Renderer>(), scene.stone.GetComponentInChildren<Renderer>()})
                Check(r && r.enabled && (depth ? r.bounds.size.z>.3f : r.bounds.size.z<.16f),"D65 dual form "+r);
            foreach (var sheet in new[]{m.walls[0], m.walls[1], m.steps[2]})
            {
                Check(sheet.bounds.size.z<.16f && sheet.gameObject.activeInHierarchy,"thin collision "+sheet.name);
                var parts = sheet.GetComponentsInChildren<Renderer>(true);
                Check(parts.Length>0 && Array.TrueForAll(parts,r=>r.enabled && r.gameObject.activeInHierarchy &&
                    r.bounds.size.z<.16f),"persistent sheet "+sheet.name);
            }
        }
        void AlignWithLowStep()
        {
            float dz = m.steps[0].bounds.center.z - m.transform.position.z;
            RunFor(Mathf.RoundToInt(Mathf.Abs(dz)*60/m.speed), dz<0 ? right : Vector2.left);
            Check(Mathf.Abs(m.transform.position.z-m.steps[0].bounds.center.z)<.06f,"align with step 0");
        }
        void CheckStage()
        {
            var screen = Array.Find(UnityEngine.Object.FindObjectsOfType<GreyboxWorkbench.GreyboxElement>(),
                e => e.ElementId == "L02-30-G02");
            Check(screen && screen.GetComponent<Renderer>().enabled, "G02 screen");
            var wall = screen.GetComponent<BoxCollider>().bounds;
            var road = m.ground.bounds;
            Check(Mathf.Abs(wall.min.z-road.max.z)<.001f && Mathf.Abs(wall.min.y-road.max.y)<.001f &&
                  Mathf.Abs(wall.min.x-road.min.x)<.001f && Mathf.Abs(wall.max.x-road.max.x)<.001f,
                  "screen must meet the back edge of G01");
            foreach (var step in m.steps)
            {
                var b = step.bounds;
                Check(b.max.z<=road.max.z+.001f && b.min.z>=road.min.z-.001f, "platform outside G01: "+step.name);
                foreach (var r in step.GetComponentsInChildren<Renderer>())
                    Check(r.bounds.max.z<=road.max.z+.001f && r.bounds.min.z>=road.min.z-.001f, "mesh outside G01");
            }
            var low = m.steps[0].bounds;
            var high = m.steps[1].bounds;
            var summit = m.steps[3].bounds;
            Check(Mathf.Abs(low.min.z-road.min.z)<.001f && Mathf.Abs(high.min.z-low.max.z)<.03f &&
                  Mathf.Abs(low.min.x-high.min.x)<.001f && Mathf.Abs(low.max.x-high.max.x)<.001f, "P0/P1 alignment");
            Check(Mathf.Abs(summit.size.z-1.8f)<.001f && Mathf.Abs(summit.max.z-wall.min.z)<.001f, "P3 depth");
            foreach (var r in scene.stone.GetComponentsInChildren<Renderer>())
                Check(r.bounds.min.z>=summit.min.z && r.bounds.max.z<=summit.max.z &&
                      r.bounds.min.x>=summit.min.x && r.bounds.max.x<=summit.max.x, "stone outside P3");
        }
        void Approach()
        {
            scene.Restart();
            RunFor(50,right);
            Check(Mathf.Abs(m.transform.position.x+m.radius-m.walls[0].bounds.min.x)<.01f,"front wall");
            RunFor(36,turn:true);
            RunFor(86,forward);
        }
        void ToFirst()
        {
            Approach();
            RunFor(36,turn:true);
            RunFor(50,right);
            var contact = m.transform.position;
            Check(Mathf.Abs(contact.x+m.radius-m.steps[1].bounds.min.x)<.01f,"2D contact with step 1");
            RunFor(36,turn:true);
            Check(m.Support==-1 && (m.transform.position-contact).sqrMagnitude<.00001f &&
                contact.x + m.radius <= m.steps[0].bounds.min.x+.001f,"switch at foot must not intersect or lift onto step 0");
            AlignWithLowStep();
            RunFor(36,forward,true);
            Check(m.Support==0,"step 0");
            RunFor(36,Vector2.left,true);
            Check(m.Support==1,"step 1");
        }
        void JumpToSecond()
        {
            RunFor(36,turn:true);
            RunFor(36,right,true);
            Check(m.Support==2,"projected step 2");
        }
        void ReturnFromFarSide()
        {
            Check(m.InDepth && m.Support==-1 && m.transform.position.x > m.steps[1].bounds.max.x,"far landing");
            RunFor(65,Vector2.down);
            AlignWithLowStep();
            RunFor(36,Vector2.down,true);
            Check(m.Support==0,"jump back onto 0");
            RunFor(36,Vector2.left,true);
            Check(m.Support==1,"return from 0 to 1");
            JumpToSecond();
            RunFor(36,right,true);
            Check(m.Support==3,"summit after re-climbing");
        }
        void CheckSight()
        {
            const float dt=1f/60;
            scene.Restart();
            float start=m.transform.position.x;
            scene.Tick(dt,right,false,false,false,false,true,Vector2.zero);
            Check(scene.SightActive && Mathf.Abs(m.transform.position.x-start-m.speed*dt*.2f)<.001f,
                "V slows motion");
            RunFor(1,turn:true);
            Check(scene.SightActive && !m.Turning && !m.InDepth,"E while scanning");
            RunFor(1,right,jump:true);
            Check(!scene.SightActive && !m.Grounded,"jump leaves sight");
            ToFirst();
            JumpToSecond();
            RunFor(36,right,true);
            Vector2 point=scene.view.WorldToViewportPoint(scene.stone.position);
            void Scan(Vector2 p,bool toggle=false)
                => scene.Tick(dt,Vector2.zero,false,false,false,false,toggle,p);
            Scan(point,true);
            Check(scene.ScanProgress>0 && !scene.StoneFound,"stone dwell");
            Scan(Vector2.zero);
            Check(scene.ScanProgress==0,"lost contact");
            for(int i=0;i<Mathf.CeilToInt(MountainSight.Dwell/dt)+1;i++) Scan(point);
            Scan(point,true);
            Check(scene.StoneFound && !scene.SightActive && !scene.Collected,"discovery persists");
            Scan(point,true);
            RunFor(1,hit:true);
            Check(scene.Collected && !scene.SightActive,"strike while scanning");
            scene.Retry();
            Check(scene.StoneFound && scene.Collected && !scene.stone.gameObject.activeSelf &&
                  !m.InDepth && m.Grounded && !scene.Complete,"retry retains discovery and reward");
            Check(scene.view.GetComponents<MountainSight>().Length==1,"single shared lens");
            scene.Restart();
            Check(!scene.StoneFound && !scene.Collected && scene.stone.gameObject.activeSelf,"new run resets discovery");
        }
        try
        {
            scene.Restart();
            Check(scene.staff.IsChildOf(m.transform),"staff must belong to the player");
            CheckForms(false);
            RunFor(30,turn:true);
            CheckForms(true);
            CheckStage();
            RunFor(55,Vector2.left);
            Check(Mathf.Abs(m.transform.position.z+m.radius-m.ground.bounds.max.z)<.001f,"stop at curtain");
            scene.Restart();
            RunFor(30,turn:true);
            RunFor(40,forward);
            RunFor(30,right);
            Check(Mathf.Abs(m.transform.position.z-m.radius-m.walls[0].bounds.max.z)<.01f,"V01 side");
            RunFor(12,Vector2.left);
            RunFor(40,forward);
            RunFor(30,Vector2.left);
            Check(Mathf.Abs(m.transform.position.z+m.radius-m.walls[1].bounds.min.z)<.01f,"V02 side");
            ToFirst();
            RunFor(60,forward);
            ReturnFromFarSide();
            ToFirst();
            RunFor(60,Vector2.down);
            Check(m.Support==-1 && m.transform.position.x < m.steps[0].bounds.min.x,"near landing");
            RunFor(65,forward);
            AlignWithLowStep();
            RunFor(36,forward,true);
            Check(m.Support==0,"return from near landing");
            RunFor(36,turn:true);
            RunFor(36,turn:true);
            Check(m.Support==0 && Mathf.Abs(m.transform.position.y-m.steps[0].bounds.max.y)<.001f,
                "reappearing step 0 must not contain player");
            RunFor(36,Vector2.left,true);
            Check(m.Support==1,"near-side return to 1");
            JumpToSecond();
            CheckForms(false);
            RunFor(2,turn:true);
            Check(!m.Grounded && m.Turning,"early turn must drop immediately");
            RunFor(80);
            CheckForms(true);
            Check(m.Support==-1,"early landing");
            RunFor(140,forward);
            bool bypass = scene.Complete && !scene.VisitedSummit;
            // Carry the furthest reachable depth from the rear lip of P1.
            foreach (int end in new[]{2,3})
            {
                ToFirst();
                float rear = m.steps[1].bounds.max.z + m.radius - .001f;
                RunFor(Mathf.FloorToInt((rear-m.transform.position.z)*60/m.speed),Vector2.left);
                Check(m.Support==1 && rear-m.transform.position.z<.1f,"P1 rear takeoff");
                float z = m.transform.position.z;
                JumpToSecond();
                if (end==3) RunFor(36,right,true);
                Check(m.Support==end,"projected step from P1 rear");
                RunFor(80,turn:true);
                Check(m.Support==-1 && Mathf.Abs(m.transform.position.z-z)<.001f &&
                      z+m.radius<m.steps[end].bounds.min.z, "drop in front of P"+end);
            }
            ToFirst();
            JumpToSecond();
            RunFor(80,turn:true);
            ReturnFromFarSide();
            foreach(bool takeItem in new[]{true,false})
            {
                ToFirst();
                JumpToSecond();
                RunFor(36,right,true);
                Check(m.Support==3 && scene.VisitedSummit,"summit");
                if (takeItem) RunFor(20,hit:true);
                else RunFor(18,right);
                Vector3 before=m.transform.position;
                Check((before.x < m.steps[3].bounds.center.x)==takeItem,"test both halves of step 3");
                RunFor(80,turn:true);
                Check(scene.stone.gameObject.activeSelf!=takeItem,"stone state after turn");
                Check(m.Support==-1 && Mathf.Abs(m.transform.position.z-before.z)<.001f &&
                    Mathf.Abs(m.transform.position.x-before.x)<.001f,"vertical drop");
                RunFor(100,forward);
                Check(scene.Complete && scene.Collected==takeItem,"finish and optional stone");
            }
            CheckSight();
            Debug.Log("L02-30 PASS | G02 curtain, D65 forms, hero height, V01/V02, P0 materialization, P1 both returns, rear takeoffs, P2 recovery, P3 both drops, with/without hair, V, retry. Early bypass: "+bypass);
        }
        finally { scene.Restart(); }
    }
}
