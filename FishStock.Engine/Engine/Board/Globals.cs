
namespace FishStock.Engine.Board
{
    /// <summary>
    /// Provides shared chess piece types, move flags, and bitboard constants.
    /// </summary>
    /// <remarks>The constants use 64-bit unsigned bitboards to represent ranks, files, pieces, castling
    /// squares, and occupied squares.</remarks>
    public static class Globals
    {
        /// <summary>
        /// Identifies the type of a chess piece.
        /// </summary>
        /// <remarks>Uses a byte value to represent each piece type and the empty board state.</remarks>
        public enum PieceType : byte
        {
            Pawn = 0,
            Knight = 1,
            Bishop = 2,
            Rook = 3,
            Queen = 4,
            King = 5,
            Empty = 6
        }
        /// <summary>
        /// Specifies the type or special action of a chess move.
        /// </summary>
        /// <remarks>The values encode quiet moves, pawn pushes and captures, castling, en passant, and
        /// pawn promotions.</remarks>
        public enum Flags : byte
        {
            Quiet = 0,
            DoublePush = 1,
            ShortCastle = 2,
            LongCastle = 3,
            Capture = 4,
            EnPassant = 5,
            PromoteQueen = 8,
            PromoteRook = 9,
            PromoteBishop = 10,
            PromoteKnight = 11,
            PromoteQueenCapture = 12,
            PromoteRookCapture = 13,
            PromoteBishopCapture = 14,
            PromoteKnightCapture = 15
        }
        public const UInt64 rank1 = 0x00000000000000FF;
        public const UInt64 rank2 = 0x000000000000FF00;
        public const UInt64 rank3 = 0x0000000000FF0000;
        public const UInt64 rank4 = 0x00000000FF000000;
        public const UInt64 rank5 = 0x000000FF00000000;
        public const UInt64 rank6 = 0x0000FF0000000000;
        public const UInt64 rank7 = 0x00FF000000000000;
        public const UInt64 rank8 = 0xFF00000000000000;
        public const UInt64 aFile = 0x0101010101010101;
        public const UInt64 bFile = 0x0202020202020202;
        public const UInt64 cFile = 0x0404040404040404;
        public const UInt64 dFile = 0x0808080808080808;
        public const UInt64 eFile = 0x1010101010101010;
        public const UInt64 fFile = 0x2020202020202020;
        public const UInt64 gFile = 0x4040404040404040;
        public const UInt64 hFile = 0x8080808080808080;
        public const UInt64 WhitePawns = 0x000000000000FF00UL;
        public const UInt64 WhiteRooks = 0x0000000000000081UL; // a1, h1
        public const UInt64 WhiteKnights = 0x0000000000000042UL; // b1, g1
        public const UInt64 WhiteBishops = 0x0000000000000024UL; // c1, f1
        public const UInt64 WhiteQueens = 0x0000000000000008UL; // d1
        public const UInt64 WhiteKing = 0x0000000000000010UL; // e1
        public const UInt64 WhiteShortCastlingDangerSquares = 0x0000000000000060; // f1, g1
        public const UInt64 WhiteLongCastlingDangerSquares = 0x000000000000000C;// c1, d1
        public const UInt64 WhiteLongCastlingEmptySquares = 0x000000000000000E; // b1, c1, d1
        public const UInt64 WhiteKingShortCastlingSquare = 0x0000000000000040;
        public const UInt64 WhiteKingLongCastlingSquare = 0x0000000000000004;
        public const UInt64 BlackPawns = 0x00FF000000000000UL;
        public const UInt64 BlackRooks = 0x8100000000000000UL; // a8, h8
        public const UInt64 BlackKnights = 0x4200000000000000UL; // b8, g8
        public const UInt64 BlackBishops = 0x2400000000000000UL; // c8, f8
        public const UInt64 BlackQueens = 0x0800000000000000UL; // d8
        public const UInt64 BlackKing = 0x1000000000000000UL; // e8
        public const UInt64 BlackShortCastlingDangerSquares = 0x6000000000000000;// f8, g8
        public const UInt64 BlackLongCastlingDangerSquares = 0x0C00000000000000; // c8, d8
        public const UInt64 BlackLongCastlingEmptySquares = 0x0E00000000000000; // b8, c8, d8
        public const UInt64 BlackKingShortCastlingSquare = 0x4000000000000000;
        public const UInt64 BlackKingLongCastlingSquare = 0x0400000000000000;

        public const UInt64 WhitePieces = 0x000000000000FFFF;
        public const UInt64 BlackPieces = 0xFFFF000000000000;
        public const UInt64 Occupied = 0xFFFF00000000FFFF;
    }
}
