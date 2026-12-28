using System;
using System.IO;
using UnityEngine;

namespace WhiteTiger
{
    // D76. Same 60 Hz input and 30 fps player-camera capture as the passage
    // tests. Keep the two waits in the recording to show where auto-pan ends.
    internal static class MountainCameraReplay
    {
        public static void Capture(MountainBasket r)
        {
            const string folder="road-camera";
            var path=Path.Combine(MountainBasketBuilder.Output,folder);
            Directory.CreateDirectory(path);
            var log=Path.Combine(path,"shots.txt");
            File.WriteAllText(log,"");
            int tick=0;
            void Record(string note,int count,float x=0,float y=0,bool grip=false,bool use=false,
                bool turn=false,bool jump=false)
            {
                File.AppendAllText(log,$"{(tick+1)/2}  {note}\n");
                for(int i=0;i<count;i++)
                {
                    if(r.pine.enabled) r.pine.Tick(1f/60,new Vector2(x,y),false,false,false,false);
                    else r.Tick(1f/60,new Vector2(x,y),use:(grip||use) && i==0,turn:turn && i==0,
                        jump:jump && i==0,hold:jump,useHeld:grip || (use && i==0));
                    if(tick%2==0) MountainBasketCheck.Snap(r,$"{folder}/{tick/2:D4}");
                    tick++;
                }
            }
            r.Restart();
            Physics.SyncTransforms();
            Record("mountain",42);
            Record("fixed D",80,x:1);
            Record("jump at right edge",60,x:1,jump:true);
            Record("push",78,y:1,grip:true);
            Record("enter",146,y:1);
            Record("teacher",48,use:true);
            Record("turn",48,turn:true);
            Record("align",28,x:1);
            Record("approach",40,y:1);
            if(!r.AtRoomDoor) throw new Exception("D76 replay missed RM-EXIT");
            Record("leave",50,use:true);
            Record("basket cue",48);
            Record("wait at landing",54);
            Record("walk",46,x:1);
            Record("fixed at basket",42,x:1);
            Record("back to rim",26,x:-1);
            Record("turn to rim",38,turn:true);
            Record("align rim",16,x:1);
            Record("enter basket",34,use:true);
            if(r.State!=MountainBasket.Area.Basket) throw new Exception("D76 replay missed F-IN");
            Record("basket",28);
            // Omit the combat section from the camera reel, but still play it.
            r.Inside.Enter();
            BasketRouteTests.Run(r.Inside,r.Motor.transform,r.Parts,false);
            Record("reveal",78);
            Record("vine cue",66);
            Record("wait for input",48);
            Record("follow to seam",82,x:1);
            Record("pine",96,x:1);
            if(!r.pine.enabled) throw new Exception("D76 replay failed to reach pine");
            File.AppendAllText(Path.Combine(MountainBasketBuilder.Output,"status.txt"),
                $"\n{folder} → {tick/2} frames at 30 fps.");
        }
    }
}
