using UnityEngine;

namespace Assets.Scripts.UI
{
    public static class AppColors
    {
        public static readonly Color Accent = new(0.965f, 0.969f, 0.459f);         // #F6F775
        public static readonly Color TeacherSide = new(0.910f, 0.251f, 0.251f);   // #E84040
        public static readonly Color PianoKeyPlaying = new(1.000f, 0.302f, 0.651f); // #FF4DA6
        public static readonly Color PianoKeyPlayed  = new(1.000f, 0.678f, 0.831f); // #FFADD4
        public static readonly Color PianoKeyMin     = new(0.620f, 0.890f, 0.560f); // #9EE38F
        public static readonly Color PianoKeyMax     = new(0.530f, 0.840f, 0.960f); // #87D6F5
        public static readonly Color Disabled        = new(0.627f, 0.627f, 0.627f); // #A0A0A0
        public static readonly Color Warning         = new(0.910f, 0.251f, 0.251f); // #E84040 注意喚起の赤

        public static Color ActiveOrWhite(bool isActive) => isActive ? Accent : Color.white;
    }
}
