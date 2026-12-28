namespace FishStock.Engine.Evaluation
{
    /// <summary>
    /// Provides material values, mating score, and positional square tables for chess pieces.
    /// </summary>
    /// <remarks>Piece values equal the material value plus the positional table value for the piece's square.
    /// Piece and table entries correspond to piece types ordered as pawn, knight, bishop, rook, queen, and
    /// king.</remarks>
    public static class PieceSquareTables
    {
        // Pooled piece means printed in each image title, indexed like Globals.PieceType (Pawn 0 ... King 5).
        // Value of a piece on a square = Material[type] + Table[square].
        public static readonly short[] Material = { 324, 994, 1072, 1392, 1845, -16 };

        /// <summary>
        /// Score for being checkmated at ply 0. A mate in N plies scores MateScore - N.
        /// </summary>
        /// <remarks>Does not fit in a short, so every score that can hold a mate value must be an int.</remarks>
        public const ushort MateScore = 65535;

        /// <summary>
        /// Any score at or above this (or at or below its negative) is a mate score.
        /// Search depth is limited to 127 plies, so real mate scores are always at least MateScore - 127.
        /// </summary>
        public const ushort MateBound = MateScore - 128;

        // Pawn (324)
        public static readonly short[] Pawn =
        {
               0,    0,    0,    0,    0,    0,    0,    0,   // rank 1
            -115,  -17,  -33, -100,   -5,   40,  107,  -73,   // rank 2
             -71,   -5,   -7,  -21,   27,   17,   85,  -29,   // rank 3
             -35,    0,  -25,    4,   -9,   22,   42,  -21,   // rank 4
              20,   35,   22,  -26,   28,   27,   49,    6,   // rank 5
             215,  242,  196,  179,  144,  140,  201,  107,   // rank 6
             506,  438,  444,  408,  367,  307,  274,  232,   // rank 7
               0,    0,    0,    0,    0,    0,    0,    0,   // rank 8
        };

        // Knight (994)
        public static readonly short[] Knight =
        {
            -151, -242,  -55,  -69,  -77,  -50, -232, -161,   // rank 1
            -154,  -68,  -16,  -26,  -21,    9,  -17,  -65,   // rank 2
            -154,  -18,   15,  103,  107,   21,   27, -132,   // rank 3
             -59,   48,   89,   83,  111,   81,   46,  -45,   // rank 4
             -17,   26,  117,  138,  111,  156,   35,   22,   // rank 5
             -27,   18,   97,  118,   98,   85,   10,  -42,   // rank 6
            -114,  -53,  -48,  -37,  -49,  -28,  -92, -100,   // rank 7
            -439, -217, -186, -227, -170, -315, -250, -423,   // rank 8
        };

        // Bishop (1072)
        public static readonly short[] Bishop =
        {
             -89,  -18, -125,  -20,  -47, -127,    6,  -79,   // rank 1
             -53,  -29,   22,  -25,   -1,   51,   64,  -26,   // rank 2
             -55,   12,   50,   36,   74,   44,   30,  -38,   // rank 3
             -53,   26,   34,  106,   99,   50,   -4,  -50,   // rank 4
             -24,   30,   70,   93,   88,   66,   41,  -35,   // rank 5
             -14,   43,   42,   68,   24,   38,   23,   23,   // rank 6
             -61,    7,  -38,  -86,  -78,  -43,  -36,  -90,   // rank 7
            -186,  -66, -128, -207, -172, -197, -106, -192,   // rank 8
        };

        // Rook (1392)
        public static readonly short[] Rook =
        {
            -142,  -22,   23,   12,    4,  -62,  -19, -164,   // rank 1
              10,   63,   90,   88,   66,   36,   39,  -21,   // rank 2
             106,  113,  144,  130,  104,   61,   63,   43,   // rank 3
             205,  220,  236,  212,  183,  140,  145,  106,   // rank 4
             285,  277,  277,  268,  238,  241,  240,  238,   // rank 5
             311,  324,  317,  269,  273,  269,  323,  275,   // rank 6
             288,  276,  294,  304,  256,  290,  290,  280,   // rank 7
             236,  255,  233,  200,  180,  242,  287,  255,   // rank 8
        };

        // Queen (1845)
        public static readonly short[] Queen =
        {
            -114, -174, -195, -201, -153, -154,  -93,  -92,   // rank 1
             -33,  -79, -114,  -80, -100,   -3,    0,   20,   // rank 2
              -9,  -70,   32,  -31,   24,   -7,   22,   23,   // rank 3
             -80,   88,   82,  154,  174,  120,  108,   68,   // rank 4
              94,   78,  216,  250,  275,  274,  193,  153,   // rank 5
             129,  230,  256,  268,  332,  413,  386,  256,   // rank 6
             130,  145,  206,  308,  299,  369,  402,  364,   // rank 7
             270,  284,  319,  323,  355,  350,  353,  318,   // rank 8
        };

        // King (-16)
        public static readonly short[] King =
        {
            -169,  -18,    1, -213,   50, -144,  109,  -51,   // rank 1
            -139, -115, -109, -109,  -95,  -61,  -41,  -67,   // rank 2
            -309, -171, -125,  -87,  -67,  -81, -103, -188,   // rank 3
            -301, -177, -100,  -56,  -28,  -63, -103, -203,   // rank 4
            -248, -115,  -56,   -5,   25,   39,   -4, -155,   // rank 5
            -260, -109,  -62,  -72,   11,   76,   56, -141,   // rank 6
            -349, -191, -195, -175, -120,  -40,  -50, -198,   // rank 7
            -482, -382, -329, -339, -265, -180, -199, -376,   // rank 8
        };

        // Indexed by Globals.PieceType: Pawn 0, Knight 1, Bishop 2, Rook 3, Queen 4, King 5.
        // Declared after the six arrays above, because static fields are initialised in the order they appear.
        public static readonly short[][] Tables = { Pawn, Knight, Bishop, Rook, Queen, King };
    }
}