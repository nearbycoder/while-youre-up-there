using UnityEngine;

namespace WYUT
{
    /// <summary>What the player wants this tick, whoever the player is: hands on a keyboard, thumbs on glass, or a robot.</summary>
    public struct Inp
    {
        /// <summary>Walking, or climbing when you are hanging. x right, y forward/up.</summary>
        public Vector2 Move;
        /// <summary>Where the camera looks: yaw and pitch in degrees, pitch up is positive.</summary>
        public float Yaw, Pitch;
        public bool Left, Right;
        /// <summary>Space: hop, or push off whatever you are hanging from.</summary>
        public bool Jump;
        /// <summary>Shift: run on the ground, heave on the ladder in the air.</summary>
        public bool Heave;
        /// <summary>+1 lets the ladder out, -1 pulls it in.</summary>
        public float Extend;
        /// <summary>+1/-1: walk both hands along the ladder without looking. Mouse wheel.</summary>
        public float Shuffle;
        /// <summary>Hold to look around without waving the ladder about.</summary>
        public bool Peek;
    }
}
