using System.Numerics;

namespace FishStock.Engine.Board
{
    /// <summary>
    /// Provides deterministic Zobrist hash keys for chess board positions.
    /// </summary>
    /// <remarks>The keys are generated once with a fixed SplitMix64 state so identical positions produce
    /// identical hashes across runs.</remarks>
    public static class ZobristRandoms
    {
        static ZobristRandoms()
        {
            for (int i = 0; i < RandomPieces.Length; i++) RandomPieces[i] = Next();
            for (int i = 0; i < Castling.Length; i++) Castling[i] = Next();
            BlackToMove = Next();
            for (int i = 0; i < EnPassant.Length; i++) EnPassant[i] = Next();
        }
        public static ulong[] RandomPieces = new ulong[768]; // No. Squares, pieces, sides
        public static ulong[] Castling = new ulong[16]; // No. Castling permissions combinations 0000 -> 1111
        public static ulong BlackToMove; // Only a key for black to move
        public static ulong[] EnPassant = new ulong[8]; // One square for each enpassant file, only 8 as BlackToMove tells which side can move
        private static ulong state = 125UL; // any fixed constant - but always use "125UL" from now on otherwise all saved positions will need to be regenerated.

        private static ulong Next() // Splitmix64 algorithm (Simple PRNG)
        {
            unchecked
            {
                ulong z = (state += 0x9E3779B97F4A7C15UL);
                z = (z ^ (z >> 30)) * 0xBF58476D1CE4E5B9UL;
                z = (z ^ (z >> 27)) * 0x94D049BB133111EBUL;
                return z ^ (z >> 31);
            }
        }
        public static ulong PieceKey(bool isWhite, Globals.PieceType type, int square)
            => RandomPieces[((isWhite ? 0 : 1) * 6 + (byte)type) * 64 + square];
        public static ulong CastlingKey(byte castlingRights)
            => Castling[castlingRights];
        public static ulong EnPassantKey(ulong enPassantBit)
            => enPassantBit != 0UL ? EnPassant[BitOperations.TrailingZeroCount(enPassantBit) % 8] : 0UL;        
    }
}
