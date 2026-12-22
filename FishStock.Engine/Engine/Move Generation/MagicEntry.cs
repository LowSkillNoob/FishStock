namespace FishStock.Engine.Move_Generation
{
    /// <summary>
    /// Represents a magic bitboard entry used to generate attack patterns.
    /// </summary>
    public class MagicEntry
    {
        public UInt64 Mask;
        public UInt64 Magic;
        public int Shift;
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public UInt64[] Attacks;
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
    }
}
