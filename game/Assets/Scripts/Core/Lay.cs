namespace WYUT
{
    /// <summary>Physics layers. World is everything you can stand on, Mover is the part of the world that will not hold still.</summary>
    public static class Lay
    {
        public const int World = 8, Mover = 9, Ladder = 10, Dad = 11, Prop = 12, Ghost = 13, Bulb = 14, Water = 4;
        public const int Solid = 1 << World | 1 << Mover | 1 << Prop;
        public const int Stand = Solid | 1 << Ladder;
        public static readonly string[] Names = { "World", "Mover", "Ladder", "Dad", "Prop", "Ghost", "Bulb" };
    }
}
