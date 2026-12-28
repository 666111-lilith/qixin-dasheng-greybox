using UnityEngine;

namespace WhiteTiger
{
    // D76. All boundaries are in world X, even when W/S replaces A/D.
    // Only the two short previews use elapsed time. The walk after each
    // preview advances the framing by the distance the player actually covers.
    internal sealed class MountainRoadView
    {
        const float Inset=.75f, MountainSize=3.75f;
        const float BasketPan=.8f, VinePan=1.05f;
        readonly PineSlope pine;
        readonly Transform exit,bowl,landing;
        readonly BoxCollider road;
        float elapsed,approach;
        public float Seam => road.bounds.max.x;

        public MountainRoadView(PineSlope pine,Transform exit,Transform bowl,Transform landing,BoxCollider road)
        {
            this.pine=pine;
            this.exit=exit;
            this.bowl=bowl;
            this.landing=landing;
            this.road=road;
        }

        public void Reset()
        {
            elapsed=approach=0;
        }

        public void Advance(float dt)
        {
            elapsed=Mathf.Min(VinePan,elapsed+dt);
        }

        float Aspect => pine.view.aspect;
        // Keep both ends of the mountain visible at narrower aspect ratios.
        public float Size => Mathf.Max(MountainSize,6f/Aspect);
        float Width => 2*Size*Aspect;
        float End => bowl.position.x+3.25f;

        public void Limit(ref Vector3 p,bool learned)
        {
            float right=learned ? End : exit.position.x;
            float left=FixedFocus(learned).x-Width*.5f;
            p.x=Mathf.Clamp(p.x,Mathf.Max(road.bounds.min.x,left)+Inset,right-Inset);
            if(learned)
                approach=Mathf.Max(approach,Mathf.InverseLerp(exit.position.x,bowl.position.x-1.5f,p.x));
        }

        public Vector3 FixedFocus(bool learned)
        {
            float right=exit.position.x;
            if(learned)
            {
                // First frame after the door includes the landing. Leave enough
                // room even when the player immediately holds right.
                float peek=bowl.position.x+1.25f;
                right=Mathf.SmoothStep(right+1.45f,peek,elapsed/BasketPan)+(End-peek)*approach;
            }
            return new Vector3(right-Width*.5f,2.93f,0);
        }

        public void ReturnFrame(Vector3 feet,out Vector3 focus,out float size)
        {
            // The first vine is over 16 U from the landing. Fit both ends
            // while waiting, then converge to PineSlope.Frame at the seam.
            float start=landing.position.x;
            float left=start-2f;
            float right=pine.player.walls[0].bounds.min.x+2.1f;
            float wide=Mathf.Max(pine.frontSize,(right-left)*.5f/Aspect);
            float normal=Mathf.Max(pine.frontSize,6.5f/Aspect);
            float walk=Mathf.InverseLerp(start,Seam,feet.x);
            float pan=Mathf.Max(walk,Mathf.SmoothStep(0,1,elapsed/VinePan));
            var whole=bowl.position+Vector3.up*1.65f;
            var preview=new Vector3((left+right)*.5f,2.05f,feet.z);
            var handoff=new Vector3(Seam+3.6f,feet.y+2.05f,feet.z);
            focus=Vector3.Lerp(whole,Vector3.Lerp(preview,handoff,walk),pan);
            size=Mathf.Lerp(Size,Mathf.Lerp(wide,normal,walk),pan);
            // Backtracking after the reveal is allowed, including from pine.
            focus.x=Mathf.Min(focus.x,feet.x+size*Aspect-Inset);
        }
    }
}
