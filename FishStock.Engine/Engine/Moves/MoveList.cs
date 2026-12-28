using FishStock.Engine.Bitboards;
using FishStock.Engine.Board;
using System.Numerics;

namespace FishStock.Engine.Moves
{
    /// <summary>
    /// Stores the moves generated for a position.
    /// </summary>
    /// <remarks>Provides fixed-size storage for moves and their MVV-LVA scores, along with the number of
    /// legal moves.</remarks>
    public class MoveList
    {
        public Move[] AllMoves = new Move[256];
        /// <summary>
        /// Move ordering scores. Every score the search assigns fits in a short (see the constants in MoveSelection).
        /// </summary>
        public short[] MVVLVA_MoveScores = new short[256]; //Most-Valuable-Victim, Least-Valuable-Attacker.
        /// <summary>
        /// A position never has more than 218 legal moves, so a byte is enough.
        /// </summary>
        public byte LegalMovesCount = 0;
        public void Add(int from, ulong destinations, int flag)
        {
            while (destinations != 0UL)
            {
                int to = BitOperations.TrailingZeroCount(destinations);
                AllMoves[LegalMovesCount] = Move.ConstructMove((ushort)from, (ushort)to, (ushort)flag);
                destinations &= destinations - 1;
                LegalMovesCount++;
            }
        }
        // Adds moves for a non-pawn piece: squares holding an enemy piece get Capture (4), the rest get Quiet (0)
        public void AddPiece(int from, ulong destinations, ulong enemy)
        {
            Add(from, destinations & enemy, 4);
            Add(from, destinations & ~enemy, 0);
        }
        public void AddKing(int from, int to, ulong enemy)
        {
            AllMoves[LegalMovesCount] = Move.ConstructMove((ushort)from, (ushort)to, (ushort)((enemy & (1UL << to)) == 0UL ? 0 : 4));
            LegalMovesCount++;
        }
        public void AddCastle(int from, ulong destinations)
        {
            while (destinations != 0UL)
            {
                int to = BitOperations.TrailingZeroCount(destinations);
                AllMoves[LegalMovesCount] = Move.ConstructMove((ushort)from, (ushort)to, (ushort)(((1UL << to) & Globals.cFile) == 0UL ? 2 : 3));
                destinations &= destinations - 1;
                LegalMovesCount++;
            }
        }
        public void Clear()
        {
            LegalMovesCount = 0;
        }
    }
}