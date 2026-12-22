
namespace FishStock.Engine.Move_Generation
{
    /// <summary>
    /// Provides initialized lookup tables for chess piece attacks and square relationships.
    /// </summary>
    /// <remarks>Call Initialise before using the move and relationship lookup methods.</remarks>
    public static class InitialiseMoves
    {
#pragma warning disable CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        private static MagicEntry[] _rook;
        private static MagicEntry[] _bishop;
        private static UInt64[] _knight;
        private static UInt64[] _king;
        private static UInt64[] _whitePawn;
        private static UInt64[] _blackPawn;
        private static UInt64[] _between;
        private static ulong[] _lines;
        private static bool _initialised;
#pragma warning restore CS8618 // Non-nullable field must contain a non-null value when exiting constructor. Consider adding the 'required' modifier or declaring as nullable.
        public static void Initialise()
        {
            if (_initialised) return;

            _rook = BuildLookupTables.Rook();
            _bishop = BuildLookupTables.Bishop();
            _knight = BuildLookupTables.Knight();
            _king = BuildLookupTables.King();
            _whitePawn = BuildLookupTables.WhitePawn();
            _blackPawn = BuildLookupTables.BlackPawn();
            _between = new UInt64[4096];
            _lines = new ulong[4096];
            for (int a = 0; a < 64; a++)
            {
                for (int b = 0; b < 64; b++)
                {
                    _between[(a * 64) + b] = BetweenSquares(a, b);
                }
            }
            for (int i = 0; i < 64; i++)
            {
                for (int j = 0; j < 64; j++)
                {
                    _lines[(i * 64) + j] = Lines(i, j);
                }
            }
            _initialised = true;
        }

        public static UInt64 Rook(int square, UInt64 occupied)
        {
            MagicEntry entry = _rook[square];
            return entry.Attacks[MagicMethods.PerfectHash(entry, occupied)];
        }

        public static UInt64 Bishop(int square, UInt64 occupied)
        {
            MagicEntry entry = _bishop[square];
            return entry.Attacks[MagicMethods.PerfectHash(entry, occupied)];
        }

        public static UInt64 Queen(int square, UInt64 occupied)
            => Rook(square, occupied) | Bishop(square, occupied);

        public static UInt64 Knight(int square) => _knight[square];

        public static UInt64 King(int square) => _king[square];

        public static UInt64 WhitePawn(int square) => _whitePawn[square];

        public static UInt64 BlackPawn(int square) => _blackPawn[square];

        public static UInt64 Between(int a, int b) => _between[(a * 64) + b];
        public static ulong Line(int i, int j) => _lines[(i * 64) + j];
        //Create lines for all possible moves between a piece and a king in check
        public static UInt64 BetweenSquares(int attacker, int blocker)
        {
            if (attacker == blocker) return 0UL;
            UInt64 attackerBit = 1UL << attacker;
            UInt64 blockerBit = 1UL << blocker;

            //Check for equal rank or file
            if ((Rook(attacker, 0UL) & blockerBit) != 0UL)
            {
                return Rook(attacker, blockerBit) & Rook(blocker, attackerBit);
            }

            //Check for equidistant rank and file
            if ((Bishop(attacker, 0UL) & blockerBit) != 0UL)
            {
                return Bishop(attacker, blockerBit) & Bishop(blocker, attackerBit);
            }

            return 0UL;
        }
        //Create lines for all possible movement lines of a pinned piece given a blocker arrangement
        public static ulong Lines(int sqFrom, int sqTo)
        {
            if (sqFrom == sqTo) return 0UL;
            ulong sqFromBit = 1UL << sqFrom;
            ulong sqToBit = 1UL << sqTo;

            if((Rook(sqFrom, 0UL) & sqToBit) != 0UL)
            {
                return (Rook(sqFrom, 0UL) & Rook(sqTo, 0UL)) | sqFromBit | sqToBit;
            }

            if((Bishop(sqFrom, 0UL) & sqToBit) != 0UL)
            {
                return (Bishop(sqFrom, 0UL) & Bishop(sqTo, 0UL)) | sqFromBit | sqToBit;
            }

            return 0UL;
        }
    }
}
