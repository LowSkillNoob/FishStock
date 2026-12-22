using FishStock.Engine.Engine.Board;
using FishStock.Engine.Evaluation;
using System.Numerics;
using PieceType = FishStock.Engine.Board.Globals.PieceType;

namespace FishStock.Engine.Board
{
    /// <summary>
    /// Evaluates a chess position using material and piece-square values.
    /// </summary>
    /// <remarks>The result is positive for the side to move. It is an int, not a short: it is compared against
    /// and combined with search scores (alpha, beta, margins, mate scores) that need more than 16 bits.</remarks>
    public class Evalutation
    {
        public int Evaluate(Pieces position)
        {
            int white =
                ScorePieces(position.WhitePawns, 0, false) +
                ScorePieces(position.WhiteKnights, 1, false) +
                ScorePieces(position.WhiteBishops, 2, false) +
                ScorePieces(position.WhiteRooks, 3, false) +
                ScorePieces(position.WhiteQueens, 4, false) +
                ScorePieces(position.WhiteKing, 5, false);

            int black =
                ScorePieces(position.BlackPawns, 0, true) +
                ScorePieces(position.BlackKnights, 1, true) +
                ScorePieces(position.BlackBishops, 2, true) +
                ScorePieces(position.BlackRooks, 3, true) +
                ScorePieces(position.BlackQueens, 4, true) +
                ScorePieces(position.BlackKing, 5, true);

            return position.WhiteToMove ? (white - black) : (black - white);
        }

        private static int ScorePieces(ulong bitboard, byte pieceIndex, bool flipSquare)
        {
            int material = PieceSquareTables.Material[pieceIndex];
            short[] table = PieceSquareTables.Tables[pieceIndex];
            int total = 0;

            while (bitboard != 0UL)
            {
                int square = BitOperations.TrailingZeroCount(bitboard);
                total += material + table[flipSquare ? square ^ 56 : square];
                bitboard &= bitboard - 1;
            }

            return total;
        }
    }
}