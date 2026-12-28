using UnityEngine;

namespace WYUT
{
    /// <summary>One hand. It is either empty, on the ladder, or on a ledge, and while it holds something there is a real joint between that and the shoulder.</summary>
    public class Hand
    {
        public enum Hold { None, Ladder, Ledge }
        public readonly int Side; public Hold Kind; public int Sec; public float Y, X; public Vector3 At; public Rigidbody Body; public ConfigurableJoint J;
        /// <summary>Counts down after a slip, when the hand cannot grab yet.</summary>
        public float Cool; public float Strain; public float Since = 9; public bool Want; public Vector3 LastFree; public bool Pressed;
        /// <summary>It was pulled off. It will not try again until the button has been let go.</summary>
        public bool Torn;
        public Hand(int side) => Side = side;
        public bool On => Kind != Hold.None; public bool OnLadder => Kind == Hold.Ladder; public bool OnLedge => Kind == Hold.Ledge;
        public Vector3 World(Ladder l) => Kind == Hold.Ladder ? l.World(Sec, Y, X) : Kind == Hold.Ledge ? Body ? Body.position + Body.rotation * At : At : LastFree;
        /// <summary>Distance from the feet of the ladder to this grip.</summary>
        public float Along(Ladder l) => Y + (Sec == 1 ? l.Ext : 0);
    }
}
