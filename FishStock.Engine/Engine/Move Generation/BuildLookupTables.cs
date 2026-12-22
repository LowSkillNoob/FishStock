using FishStock.Engine.Bitboards;

namespace FishStock.Engine.Move_Generation
{
    /// <summary>
    /// Provides lookup tables for chess piece attack masks.
    /// </summary>
    /// <remarks>The tables contain precomputed attacks for rook, bishop, knight, king, and pawn moves on all
    /// 64 squares.</remarks>
    public class BuildLookupTables
    {
        public static MagicEntry[] Rook()
        {
            // One entry per square
            MagicEntry[] entries = new MagicEntry[64];
            for (int square = 0; square < 64; square++)
            {
                MagicEntry entry = new();

                // MASK: the squares along the rook's lines where a piece could change what the
                // rook attacks. It leaves out the rook's own square and the far end of each line
                // (a piece on the very edge can't hide anything behind it, so it never matters).
                entry.Mask = MagicMethods.RookMask(square);

                // Every possible way pieces could be arranged on those mask squares.
                // If there are n mask squares there are 2^n arrangements. These are all the
                // "questions" the table needs an answer for.
                UInt64[] allBlockerBitboards = MagicMethods.CreateAllBlockerBitboards(entry.Mask);

                // ATTACKS: contains one slot for each arrangement. RBits[square] is how many mask
                // squares this square has, so (1 << bits) has 2^bits slots.
                entry.Attacks = new UInt64[1 << MagicMethods.RBits[square]];

                // MAGIC: a special number found in advance by trial and error (stored in
                // MagicNumbers). Multiplying an arrangement by it scrambles the bits so that, after
                // the shift below, arrangements with different answers get different slot numbers.
                entry.Magic = MagicNumbers.RookMagic[square];

                // SHIFT: throws away all but the top few bits of the multiplied result, leaving a
                // number small enough to be a slot number in the table.
                entry.Shift = 64 - MagicMethods.RBits[square];

                // Fill the table. For every uniquely blocked path, work out the answer the slow, simple way
                // (CreateAllMoves.Rook "walks" outwards in each direction until it hits a piece) and
                // store it in the slot that arrangement maps to.
                //
                // During play, InitialiseMoves.Rook repeats the same steps on the real board:
                // keep only the mask squares, multiply by the magic number, shift, read the slot.
                for (int i = 0; i < allBlockerBitboards.Length; i++)
                {
                    entry.Attacks[MagicMethods.PerfectHash(entry, allBlockerBitboards[i])] = CreateAllMoves.Rook(square, allBlockerBitboards[i]);
                }
                entries[square] = entry;
            }
            return entries;
        }
        //Read Rook() for a more detailed description
        public static MagicEntry[] Bishop()
        {
            // One entry per square.
            MagicEntry[] entries = new MagicEntry[64];
            for (int square = 0; square < 64; square++)
            {
                MagicEntry entry = new();

                // MASK: the diagonal squares where a piece could change what the bishop attacks
                // (again leaving out its own square and the board edge).
                entry.Mask = MagicMethods.BishopMask(square);

                // Every possible arrangement of pieces on the mask squares.
                UInt64[] allBlockerBitboards = MagicMethods.CreateAllBlockerBitboards(entry.Mask);

                // The table, with one slot per arrangement.
                entry.Attacks = new UInt64[1 << MagicMethods.BBits[square]];

                // The magic number and shift that turn an arrangement into a slot number.
                entry.Magic = MagicNumbers.BishopMagic[square];
                entry.Shift = 64 - MagicMethods.BBits[square];

                // Fill each slot with the slowly calculated answer for its arrangement.
                for (int i = 0; i < allBlockerBitboards.Length; i++)
                {
                    entry.Attacks[MagicMethods.PerfectHash(entry, allBlockerBitboards[i])] = CreateAllMoves.Bishop(square, allBlockerBitboards[i]);
                }
                entries[square] = entry;
            }
            return entries;
        }
        public static UInt64[] Knight()
        {
            UInt64[] entries = new UInt64[64];
            for (int square = 0; square < 64; square++)
            {
                entries[square] = CreateAllMoves.Knight(square);
            }
            return entries;
        }
        public static UInt64[] King()
        {
            UInt64[] entries = new UInt64[64];
            for (int square = 0; square < 64; square++)
            {
                entries[square] = CreateAllMoves.King(square);
            }
            return entries;
        }
        public static UInt64[] WhitePawn()
        {
            UInt64[] entries = new UInt64[64];
            for (int square = 0; square < 64; square++)
            {
                entries[square] = CreateAllMoves.WhitePawn(square);
            }
            return entries;
        }
        public static UInt64[] BlackPawn()
        {
            UInt64[] entries = new UInt64[64];
            for (int square = 0; square < 64; square++)
            {
                entries[square] = CreateAllMoves.BlackPawn(square);
            }
            return entries;
        }
    }
}
