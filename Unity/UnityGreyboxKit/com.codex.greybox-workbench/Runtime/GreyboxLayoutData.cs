using System;
using System.Collections.Generic;

namespace GreyboxWorkbench
{
    [Serializable]
    public sealed class GreyboxLayoutSnapshot
    {
        public int schemaVersion = 1;
        public string sourceScene;
        public string baseFingerprint;
        public List<GreyboxLayoutItem> items = new List<GreyboxLayoutItem>();
        public List<string> deleteIds = new List<string>();
    }

    [Serializable]
    public sealed class GreyboxLayoutItem
    {
        public string id;
        public string name;
        public int kind;
        public int phase;
        public float[] position = new float[3];
        public float[] rotation = new float[3];
        public float[] scale = new float[3];
        public string note;
        public int viewMode;
        public float fieldOfView = 60f;
        public float orthographicSize = 5f;
        public float cameraDistance = 8f;
        public float cameraYaw;
        public float cameraPitch = 20f;
        public float transitionSeconds = 0.5f;
    }
}
