
namespace FishStock.Engine.Moves
{
    /// <summary>
    /// Represents a chess move with its source square, destination square, and flag.
    /// </summary>
    /// <remarks>The move encodes the source and destination in 6-bit fields and the flag in a 4-bit
    /// field.</remarks>
    public readonly struct Move
    {
        private readonly ushort Data;
        private Move(ushort data)
        {
            Data = data;
        }
        public static Move ConstructMove(ushort from, ushort to, ushort flag)
        {
            return new Move((ushort)(from | to << 6 | flag << 12));
        }
        public readonly ushort From => (ushort)(Data & 63);
        public readonly ushort To => (ushort)((Data >> 6) & 63);
        public readonly ushort Flag => (ushort)(Data >> 12);
        public readonly bool IsCapture => (Flag & 4) != 0;
        public readonly bool IsPromotion => (Flag & 8) != 0;
    }
}
