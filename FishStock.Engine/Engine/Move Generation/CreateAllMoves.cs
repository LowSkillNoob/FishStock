namespace FishStock.Engine.Move_Generation
{
    /// <summary>
    /// Generates bitboards describing chess piece attacks and pawn pushes.
    /// </summary>
    /// <remarks>Piece positions and occupancy are represented as 64-bit bitboards.</remarks>
    public class CreateAllMoves
    {
        public static UInt64 Rook(int square, UInt64 block)
        {
            UInt64 result = 0UL;
            int rank = square / 8, file = square % 8, r, f;
            for (r = rank + 1; r <= 7; r++)
            {
                result |= (1UL << (file + r * 8));
                if ((block & (1UL << (file + r * 8))) != 0) break;
            }
            for (r = rank - 1; r >= 0; r--)
            {
                result |= (1UL << (file + r * 8));
                if ((block & (1UL << (file + r * 8))) != 0) break;
            }
            for (f = file + 1; f <= 7; f++)
            {
                result |= (1UL << (f + rank * 8));
                if ((block & (1UL << (f + rank * 8))) != 0) break;
            }
            for (f = file - 1; f >= 0; f--)
            {
                result |= (1UL << (f + rank * 8));
                if ((block & (1UL << (f + rank * 8))) != 0) break;
            }
            return result;
        }

        public static UInt64 Bishop(int square, UInt64 block)
        {
            UInt64 result = 0UL;
            int rank = square / 8, file = square % 8, r, f;
            for (r = rank + 1, f = file + 1; r <= 7 && f <= 7; r++, f++)
            {
                result |= (1UL << (f + r * 8));
                if ((block & (1UL << (f + r * 8))) != 0) break;
            }
            for (r = rank - 1, f = file + 1; r >= 0 && f <= 7; r--, f++)
            {
                result |= (1UL << (f + r * 8));
                if ((block & (1UL << (f + r * 8))) != 0) break;
            }
            for (r = rank + 1, f = file - 1; r <= 7 && f >= 0; r++, f--)
            {
                result |= (1UL << (f + r * 8));
                if ((block & (1UL << (f + r * 8))) != 0) break;
            }
            for (r = rank - 1, f = file - 1; r >= 0 && f >= 0; r--, f--)
            {
                result |= (1UL << (f + r * 8));
                if ((block & (1UL << (f + r * 8))) != 0) break;
            }
            return result;
        }
        public static UInt64 Knight(int square)
        {
            UInt64 result = 0UL;
            UInt64 knight = 1UL << square;
            if ((knight & Board.Globals.hFile) == 0UL) result |= knight << 17;
            if ((knight & Board.Globals.aFile) == 0UL) result |= knight >> 17;
            if ((knight & Board.Globals.aFile) == 0UL) result |= knight << 15;
            if ((knight & Board.Globals.hFile) == 0UL) result |= knight >> 15;
            if ((knight & (Board.Globals.gFile | Board.Globals.hFile)) == 0UL) result |= knight << 10;
            if ((knight & (Board.Globals.aFile | Board.Globals.bFile)) == 0UL) result |= knight >> 10;
            if ((knight & (Board.Globals.aFile | Board.Globals.bFile)) == 0UL) result |= knight << 6;
            if ((knight & (Board.Globals.gFile | Board.Globals.hFile)) == 0UL) result |= knight >> 6;
            return result;
        }
        public static UInt64 King(int square)
        {
            UInt64 result = 0UL;
            UInt64 king = 1UL << square;
            result |= king << 8;
            result |= king >> 8;
            if ((king & Board.Globals.hFile) == 0UL) result |= king << 9;
            if ((king & Board.Globals.aFile) == 0UL) result |= king >> 9;
            if ((king & Board.Globals.aFile) == 0UL) result |= king << 7;
            if ((king & Board.Globals.hFile) == 0UL) result |= king >> 7;
            if ((king & Board.Globals.hFile) == 0UL) result |= king << 1;
            if ((king & Board.Globals.aFile) == 0UL) result |= king >> 1;
            return result;
        }
        public static UInt64 WhitePawn(int square)
        {
            UInt64 result = 0UL;
            UInt64 pawn = 1UL << square;
            if ((pawn & Board.Globals.hFile) == 0UL) result |= pawn << 9;
            if ((pawn & Board.Globals.aFile) == 0UL) result |= pawn << 7;
            return result;
        }
        public static UInt64 BlackPawn(int square)
        {
            UInt64 result = 0UL;
            UInt64 pawn = 1UL << square;
            if ((pawn & Board.Globals.aFile) == 0UL) result |= pawn >> 9;
            if ((pawn & Board.Globals.hFile) == 0UL) result |= pawn >> 7;
            return result;
        }
        public static UInt64 WhitePawnPushes(int square, UInt64 blocker)
        {
            UInt64 result = 0UL;
            int rank = square / 8;
            UInt64 pawn = 1UL << square;
            if (((pawn << 8) & blocker) == 0UL)
            {
                result |= pawn << 8;
                if (rank == 1 && ((pawn << 16) & blocker) == 0UL) result |= pawn << 16;
            }
            return result;
        }
        public static UInt64 BlackPawnPushes(int square, UInt64 blocker)
        {
            UInt64 result = 0UL;
            int rank = square / 8;
            UInt64 pawn = 1UL << square;
            if (((pawn >> 8) & blocker) == 0UL)
            {
                result |= pawn >> 8;
                if (rank == 6 && ((pawn >> 16) & blocker) == 0UL) result |= pawn >> 16;
            }
            return result;
        }
    }
}
