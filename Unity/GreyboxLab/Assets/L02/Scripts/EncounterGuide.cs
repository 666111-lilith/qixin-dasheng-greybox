using UnityEngine;

namespace WhiteTiger
{
    // A prompt observes real actions. It cannot unlock a disguise, require a
    // second press or delay a player who already knows the controls.
    public sealed class EncounterGuide
    {
        public enum Step { None, Open, Aim, Hold, Approach, Land, Strike, Recover, Mountain }
        public enum Miss { None, Lost, Closed, Jumped, Early, Far, Air, WrongKey, Retry }
        public Step Current {get; private set;}
        public string Key {get; private set;}
        public string Heading {get; private set;}
        public string Detail {get; private set;}
        public bool Full {get; private set;}
        public bool Visible => !string.IsNullOrEmpty(Heading);
        public int Number => Current==Step.Open ? 1 : Current==Step.Aim || Current==Step.Hold ? 2 :
            Current==Step.Approach ? 3 : Current==Step.Land || Current==Step.Strike ? 4 : 0;
        static readonly string[] names={"少女","老妇","老翁"};
        float idle;
        Miss miss;

        public void Reset()
        {
            Current=Step.None;
            Key=Heading=Detail="";
            Full=false;
            idle=0;
            miss=Miss.None;
        }

        public void Observe(Step next,int index,bool eye,float dt,Miss error=Miss.None)
        {
            if(Current!=next)
            {
                // During the brief swing lock, do not advertise an unavailable action.
                if(Current!=Step.Recover) miss=Miss.None;
                Current=next;
                idle=0;
            }
            else idle+=dt;
            if(error!=Miss.None) miss=error;
            bool full=index==0 || miss!=Miss.None || idle>=(index==1 ? 3f : 4f);
            Full=full && Number>0;
            Key=Heading=Detail="";
            if(next==Step.None) return;
            if(next==Step.Mountain)
            {
                Key="V";
                Heading="用火眼金睛找找山上的线索";
                return;
            }
            if(next==Step.Recover)
            {
                Heading=miss==Miss.Early ? "还没看清真身" : miss==Miss.Air ? "先落地" : "距离太远";
                return;
            }
            if(next==Step.Hold)
            {
                Heading="保持光圈覆盖";
                if(full) Detail=$"停留 {MountainSight.Dwell:0.0} 秒即可识破，无需点击";
                return;
            }
            if(!full)
            {
                // The second encounter gives an objective. The last one leaves room for recall.
                if(index==1)
                {
                    if(next==Step.Open) Heading="换了模样，再辨一次真身";
                    if(next==Step.Aim) Heading="用光圈查看老妇";
                    if(next==Step.Approach) Heading="已识破，靠近老妇";
                    if(next==Step.Strike) Heading="现在可以挥棒";
                    if(next==Step.Land) Heading="落地后再挥棒";
                }
                return;
            }

            switch(next)
            {
                case Step.Open:
                    Key="V";
                    Heading="轻按一次，开启火眼金睛";
                    Detail=miss==Miss.Early ? "先识破伪装，再挥棒" :
                           miss==Miss.Jumped ? "跳跃会自动关眼，再开眼试试" :
                           miss==Miss.Closed ? "还没识破，再次开眼查看" :
                           "看看"+names[index]+"身上有什么异常";
                    break;
                case Step.Aim:
                    Key="鼠标";
                    Heading="移动光圈，罩住"+names[index];
                    Detail=miss==Miss.Lost ? "刚才移开了，重新罩住并停留" : "光圈跟随鼠标，无需点击";
                    break;
                case Step.Approach:
                    Key="D";
                    Heading="按住向右走，靠近"+names[index];
                    Detail=miss==Miss.Far ? "刚才打不到，再往前走几步" :
                           eye ? "开眼时走得慢，按 V 关眼仍能看到白骨" : "白骨仍然可见，按 A 可以后退";
                    break;
                case Step.Land:
                    Heading="等悟空落地";
                    Detail="站稳后再挥棒";
                    break;
                case Step.Strike:
                    Key="J";
                    Heading="距离合适，按一下挥棒";
                    Detail=eye ? "挥棒会自动关眼" : "开眼时也能直接挥棒";
                    break;
            }
        }
    }
}
