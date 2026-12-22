namespace FishStock.Engine.Move_Generation
{
    /// <summary>
    /// Provides bitboard masks and hashing utilities for chess move generation.
    /// </summary>
    public class MagicMethods
    {
        public static int[] RBits = {
            12, 11, 11, 11, 11, 11, 11, 12,
            11, 10, 10, 10, 10, 10, 10, 11,
            11, 10, 10, 10, 10, 10, 10, 11,
            11, 10, 10, 10, 10, 10, 10, 11,
            11, 10, 10, 10, 10, 10, 10, 11,
            11, 10, 10, 10, 10, 10, 10, 11,
            11, 10, 10, 10, 10, 10, 10, 11,
            12, 11, 11, 11, 11, 11, 11, 12
        };

        public static int[] BBits = {
            6, 5, 5, 5, 5, 5, 5, 6,
            5, 5, 5, 5, 5, 5, 5, 5,
            5, 5, 7, 7, 7, 7, 5, 5,
            5, 5, 7, 9, 9, 7, 5, 5,
            5, 5, 7, 9, 9, 7, 5, 5,
            5, 5, 7, 7, 7, 7, 5, 5,
            5, 5, 5, 5, 5, 5, 5, 5,
            6, 5, 5, 5, 5, 5, 5, 6
        };
        public static UInt64 RookMask(int square)
        {
            UInt64 result = 0UL;
            int rank = square / 8, file = square % 8, r, f;
            for (r = rank + 1; r <= 6; r++) result |= (1UL << (file + r * 8)); // scan upward, same file
            for (r = rank - 1; r >= 1; r--) result |= (1UL << (file + r * 8)); // scan downward, same file
            for (f = file + 1; f <= 6; f++) result |= (1UL << (f + rank * 8)); // scan right, same rank
            for (f = file - 1; f >= 1; f--) result |= (1UL << (f + rank * 8)); // scan left, same rank
            return result;
        }
        public static UInt64[] CreateAllBlockerBitboards(UInt64 movementMask)
        {
            List<int> moveSquareIndicies = [];
            for (int i = 0; i < 64; i++)
            {
                if (((movementMask >> i) & 1) == 1)
                {
                    moveSquareIndicies.Add(i);
                }
            }
            int numberOfPatterns = 1 << moveSquareIndicies.Count;
            UInt64[] blockerBitboards = new UInt64[numberOfPatterns];
            for (int patternIndex = 0; patternIndex < numberOfPatterns; patternIndex++)
            {
                for (int bitIndex = 0; bitIndex < moveSquareIndicies.Count; bitIndex++)
                {
                    int bit = (patternIndex >> bitIndex) & 1;
                    blockerBitboards[patternIndex] |= (UInt64)bit << moveSquareIndicies[bitIndex];
                }
            }
            return blockerBitboards;
        }
        public static UInt64 BishopMask(int square)
        {
            UInt64 result = 0UL;
            int rank = square / 8, file = square % 8, r, f;
            for (r = rank + 1, f = file + 1; f <= 6 && r <= 6; r++, f++) result |= (1UL << (f + r * 8));
            for (r = rank - 1, f = file + 1; f <= 6 && r >= 1; r--, f++) result |= (1UL << (f + r * 8));
            for (r = rank + 1, f = file - 1; f >= 1 && r <= 6; r++, f--) result |= (1UL << (f + r * 8));
            for (r = rank - 1, f = file - 1; f >= 1 && r >= 1; r--, f--) result |= (1UL << (f + r * 8));
            return result;
        }
        public static int PerfectHash(MagicEntry piece, UInt64 occupiedSquaresBitboard)
        {
            UInt64 blockers = occupiedSquaresBitboard & piece.Mask;
            int localIndex = (int)((blockers * piece.Magic) >> piece.Shift);
            return localIndex;
        }
    }
}
