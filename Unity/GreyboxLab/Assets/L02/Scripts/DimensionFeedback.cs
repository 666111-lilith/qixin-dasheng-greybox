namespace WhiteTiger
{
    // Collision changes on E. Directional movement resumes when the view settles.
    public static class DimensionFeedback
    {
        public static string Status(bool depth,bool turning)
        {
            if(turning) return depth ? "2D → 3D" : "3D → 2D";
            return depth ? "3D" : "2D";
        }

        public static string Turning(bool depth) => depth
            ? "转向 3D    ·    到位后 W / S 前后，A / D 左右"
            : "转向 2D    ·    到位后 A / D 左右移动";
    }
}
