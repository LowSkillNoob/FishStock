using FishStock.Engine.Board;
using FishStock.Engine.Move_Generation;
using System.Numerics;
using static FishStock.Engine.Board.Globals;

namespace FishStock.Engine.Engine.Board
{
    /// <summary>
    /// Represents a chess board state and provides operations for loading positions, making and undoing moves, and
    /// managing piece placement.
    /// </summary>
    /// <remarks>Stores piece locations as bitboards and piece types by square, and maintains move history,
    /// castling rights, en passant state, move counters, and the Zobrist key.</remarks>
    public class Pieces
    {
        /// <summary>
        /// Stores the state of a chess move for undo operations.
        /// </summary>
        /// <remarks>Contains captured-piece, castling, en-passant, clock, position-key, source,
        /// destination, and move flag information.</remarks>
        public struct Undo
        {
            public PieceType CapturedPiece { get; set; }
            public byte OldCastlingRights { get; set; }
            public ulong OldEnPassant { get; set; }
            public ushort OldHalfMoveClock { get; set; }
            public ulong OldKey { get; set; }
            public byte From { get; set; }
            public byte To { get; set; }
            public Flags Flag { get; set; }
        }
        public Undo[] History = new Undo[2048];
        public ushort CurrentHistoryIndex = 0;
        public byte[] CastlingMaskTable { get; private set; }
        public bool WhiteToMove = true; //true = white, flase = black
        public ushort HalfMoveClock = 0;
        public ushort FullMoves = 1;
        public ulong Key { get; private set; }
        public UInt64 WhiteRooks { get; private set; }
        public UInt64 WhiteKnights { get; private set; }
        public UInt64 WhiteBishops { get; private set; }
        public UInt64 WhiteQueens { get; private set; }
        public UInt64 WhitePawns { get; private set; }
        public UInt64 WhiteKing { get; private set; }
        public UInt64 BlackRooks { get; private set; }
        public UInt64 BlackKnights { get; private set; }
        public UInt64 BlackBishops { get; private set; }
        public UInt64 BlackQueens { get; private set; }
        public UInt64 BlackPawns { get; private set; }
        public UInt64 BlackKing { get; private set; }
        public UInt64 EnPassant { get; private set; }
        public UInt64 White { get; private set; }
        public UInt64 Black { get; private set; }
        public UInt64 All { get; private set; }
        /// <remarks>
        /// bit 0 = white short, bit 1 = white long, bit 2 = black short, bit 3 = black long.
        /// </remarks>
        public byte CastlingRights = 15;
        public PieceType[] PieceList { get; private set; }
        public Pieces()
        {
            PieceList = new PieceType[64];
            Array.Fill(PieceList, value: PieceType.Empty); // Fill with Globals.PieceType "empty" values
            CastlingMaskTable = new byte[64];
            Array.Fill(CastlingMaskTable, value: (byte)15);
            CastlingMaskTable[4] = 12;
            CastlingMaskTable[0] = 13;
            CastlingMaskTable[7] = 14;
            CastlingMaskTable[60] = 3;
            CastlingMaskTable[56] = 7;
            CastlingMaskTable[63] = 11;
        }
        public void PutPiece(bool whitePiece, PieceType type, ulong bit)
        {
            switch (whitePiece, type)
            {
                case (true, PieceType.Pawn): WhitePawns |= bit; break;
                case (true, PieceType.Knight): WhiteKnights |= bit; break;
                case (true, PieceType.Bishop): WhiteBishops |= bit; break;
                case (true, PieceType.Rook): WhiteRooks |= bit; break;
                case (true, PieceType.Queen): WhiteQueens |= bit; break;
                case (true, PieceType.King): WhiteKing |= bit; break;
                case (false, PieceType.Pawn): BlackPawns |= bit; break;
                case (false, PieceType.Knight): BlackKnights |= bit; break;
                case (false, PieceType.Bishop): BlackBishops |= bit; break;
                case (false, PieceType.Rook): BlackRooks |= bit; break;
                case (false, PieceType.Queen): BlackQueens |= bit; break;
                case (false, PieceType.King): BlackKing |= bit; break;
                default: throw new ArgumentException($"Unknown piece {whitePiece} {type}");
            }
            if (whitePiece) White |= bit;
            else Black |= bit;
            All |= bit;
            PieceList[BitOperations.TrailingZeroCount(bit)] = type;
            Key ^= ZobristRandoms.PieceKey(whitePiece, type, BitOperations.TrailingZeroCount(bit));
        }
        public void RemovePiece(bool whitePiece, PieceType type, ulong bit)
        {
            switch (whitePiece, type)
            {
                case (true, PieceType.Pawn): WhitePawns &= ~bit; White &= ~bit; break;
                case (true, PieceType.Rook): WhiteRooks &= ~bit; White &= ~bit; break;
                case (true, PieceType.Knight): WhiteKnights &= ~bit; White &= ~bit; break;
                case (true, PieceType.Bishop): WhiteBishops &= ~bit; White &= ~bit; break;
                case (true, PieceType.Queen): WhiteQueens &= ~bit; White &= ~bit; break;
                case (true, PieceType.King): WhiteKing &= ~bit; White &= ~bit; break;
                case (false, PieceType.Pawn): BlackPawns &= ~bit; Black &= ~bit; break;
                case (false, PieceType.Rook): BlackRooks &= ~bit; Black &= ~bit; break;
                case (false, PieceType.Knight): BlackKnights &= ~bit; Black &= ~bit; break;
                case (false, PieceType.Bishop): BlackBishops &= ~bit; Black &= ~bit; break;
                case (false, PieceType.Queen): BlackQueens &= ~bit; Black &= ~bit; break;
                case (false, PieceType.King): BlackKing &= ~bit; Black &= ~bit; break;
                default: throw new ArgumentException($"Unknown piece {whitePiece} {type}");
            }
            PieceList[BitOperations.TrailingZeroCount(bit)] = PieceType.Empty;
            All &= ~bit;
            Key ^= ZobristRandoms.PieceKey(whitePiece, type, BitOperations.TrailingZeroCount(bit));
        }
        public void MakeNullMove()
        {
            //WhiteToMove determines if we're working with white's pieces or blacks: true = white, false = black

            Undo tempMove = new()
            {
                //Setup temporary state
                CapturedPiece = PieceType.Empty,
                OldCastlingRights = CastlingRights,
                OldEnPassant = EnPassant,
                OldHalfMoveClock = HalfMoveClock,
                OldKey = Key,
                From = 0,
                To = 0,
                Flag = Flags.Quiet,
            };

            HalfMoveClock++;

            //Update enpassant square and key
            if (EnPassant != 0UL) Key ^= ZobristRandoms.EnPassantKey(tempMove.OldEnPassant);

            EnPassant = 0UL;

            if (!WhiteToMove) FullMoves++;
            //Flip the side to move and update the key
            WhiteToMove = !WhiteToMove;
            Key ^= ZobristRandoms.BlackToMove;

            History[CurrentHistoryIndex] = tempMove;
            CurrentHistoryIndex++;
        }
        public void UnmakeNullMove()
        {
            WhiteToMove = !WhiteToMove;
            CurrentHistoryIndex--; // Go back a move
            Undo move = History[CurrentHistoryIndex]; // Load move

            if (!WhiteToMove) FullMoves--;

            //Revert any gamestate values
            EnPassant = move.OldEnPassant;
            HalfMoveClock = move.OldHalfMoveClock;
            Key = move.OldKey;
        }
        public void MakeMove(byte from, byte to, Flags flag)
        {
            //WhiteToMove determines if we're working with white's pieces or blacks: true = white, false = black
            
            Undo tempMove = new();
            PieceType movingPiece = PieceList[from];

            //Setup temporary state
            tempMove.CapturedPiece = PieceList[to];
            tempMove.OldCastlingRights = CastlingRights;
            tempMove.OldEnPassant = EnPassant;
            tempMove.OldHalfMoveClock = HalfMoveClock;
            tempMove.OldKey = Key;
            tempMove.From = from;
            tempMove.To = to;
            tempMove.Flag = flag;
            HalfMoveClock++;
            bool isCapture = tempMove.CapturedPiece != PieceType.Empty;

            //If PieceList[to] is not an empty piece, the move is a capture
            //Remove captured piece
            if (isCapture) RemovePiece(!WhiteToMove, tempMove.CapturedPiece, 1UL << to);
            //Update moved piece's position
            RemovePiece(WhiteToMove, movingPiece, 1UL << from);
            if (movingPiece == PieceType.Pawn && flag >= Flags.PromoteQueen)
            {
                switch (flag)
                {
                    case Flags.PromoteBishop: PutPiece(WhiteToMove, PieceType.Bishop, 1UL << to); break;
                    case Flags.PromoteBishopCapture: PutPiece(WhiteToMove, PieceType.Bishop, 1UL << to); break;
                    case Flags.PromoteRook: PutPiece(WhiteToMove, PieceType.Rook, 1UL << to); break;
                    case Flags.PromoteRookCapture: PutPiece(WhiteToMove, PieceType.Rook, 1UL << to); break;
                    case Flags.PromoteQueen: PutPiece(WhiteToMove, PieceType.Queen, 1UL << to); break;
                    case Flags.PromoteQueenCapture: PutPiece(WhiteToMove, PieceType.Queen, 1UL << to); break;
                    case Flags.PromoteKnight: PutPiece(WhiteToMove, PieceType.Knight, 1UL << to); break;
                    case Flags.PromoteKnightCapture: PutPiece(WhiteToMove, PieceType.Knight, 1UL << to); break;
                }
            }
            else
            {
                PutPiece(WhiteToMove, movingPiece, 1UL << to);
            }
            //Update castling rights and update the key
            CastlingRights &= (byte)(CastlingMaskTable[from] & CastlingMaskTable[to]);
            if (CastlingRights != tempMove.OldCastlingRights)
            {
                Key ^= ZobristRandoms.CastlingKey(tempMove.OldCastlingRights);
                Key ^= ZobristRandoms.CastlingKey(CastlingRights);
            }
            if (flag == Flags.ShortCastle)
            {
                RemovePiece(WhiteToMove, PieceType.Rook, 1UL << (to + 1));
                PutPiece(WhiteToMove, PieceType.Rook, 1UL << (to - 1));
            }
            if (flag == Flags.LongCastle)
            {
                RemovePiece(WhiteToMove, PieceType.Rook, 1UL << (to - 2));
                PutPiece(WhiteToMove, PieceType.Rook, 1UL << (to + 1));
            }
            //Update enpassant square and key
            if (tempMove.OldEnPassant != 0UL) Key ^= ZobristRandoms.EnPassantKey(tempMove.OldEnPassant);
            if (flag == Flags.DoublePush)
            {
                EnPassant = 1UL << ((to + from) / 2);
                Key ^= ZobristRandoms.EnPassantKey(1UL << ((to + from) / 2));
            }
            else
            {
                EnPassant = 0UL;
            }
            //Remove the piece that has been en passanted.
            if (flag == Flags.EnPassant) RemovePiece(!WhiteToMove, PieceType.Pawn, WhiteToMove ? 1UL << (to - 8) : 1UL << (to + 8));

            //If a move has been made to reset the number of moves to a draw counter, reset it
            if (movingPiece == PieceType.Pawn || isCapture) HalfMoveClock = 0;

            if (!WhiteToMove) FullMoves++;
            //Flip the side to move and update the key
            WhiteToMove = !WhiteToMove;
            Key ^= ZobristRandoms.BlackToMove;

            History[CurrentHistoryIndex] = tempMove;
            CurrentHistoryIndex++;
        }
        public void UnmakeMove()
        {
            WhiteToMove = !WhiteToMove;
            CurrentHistoryIndex--; // Go back a move
            Undo move = History[CurrentHistoryIndex]; // Load move
            //If there's a promotion flag, just take the piece as a pawn and not the promoted piece.
            PieceType movingPiece = move.Flag >= Flags.PromoteQueen ? PieceType.Pawn : (PieceType)PieceList[move.To];
            bool isCapture = move.CapturedPiece != PieceType.Empty;

            //Update moved piece's position
            RemovePiece(WhiteToMove, movingPiece, 1UL << move.To);
            PutPiece(WhiteToMove, movingPiece, 1UL << move.From);

            //Replace captured piece
            if (isCapture) PutPiece(!WhiteToMove, move.CapturedPiece, 1UL << move.To);

            if (!WhiteToMove) FullMoves--;

            //Reverse the special moves
            if (movingPiece == PieceType.Pawn && move.Flag >= Flags.PromoteQueen)
            {
                switch (move.Flag)
                {
                    case Flags.PromoteBishop: RemovePiece(WhiteToMove, PieceType.Bishop, 1UL << move.To); break;
                    case Flags.PromoteBishopCapture: RemovePiece(WhiteToMove, PieceType.Bishop, 1UL << move.To); break;
                    case Flags.PromoteRook: RemovePiece(WhiteToMove, PieceType.Rook, 1UL << move.To); break;
                    case Flags.PromoteRookCapture: RemovePiece(WhiteToMove, PieceType.Rook, 1UL << move.To); break;
                    case Flags.PromoteQueen: RemovePiece(WhiteToMove, PieceType.Queen, 1UL << move.To); break;
                    case Flags.PromoteQueenCapture: RemovePiece(WhiteToMove, PieceType.Queen, 1UL << move.To); break;
                    case Flags.PromoteKnight: RemovePiece(WhiteToMove, PieceType.Knight, 1UL << move.To); break;
                    case Flags.PromoteKnightCapture: RemovePiece(WhiteToMove, PieceType.Knight, 1UL << move.To); break;
                }
                if (move.Flag >= Flags.PromoteQueenCapture) PutPiece(!WhiteToMove, move.CapturedPiece, 1UL << move.To);
            }
            if (move.Flag == Flags.LongCastle)
            {
                RemovePiece(WhiteToMove, PieceType.Rook, 1UL << (move.To + 1));
                PutPiece(WhiteToMove, PieceType.Rook, 1UL << (move.To - 2));
            }
            if (move.Flag == Flags.ShortCastle)
            {
                RemovePiece(WhiteToMove, PieceType.Rook, 1UL << (move.To - 1));
                PutPiece(WhiteToMove, PieceType.Rook, 1UL << (move.To + 1));
            }
            if (move.Flag == Flags.EnPassant) PutPiece(!WhiteToMove, PieceType.Pawn, WhiteToMove ? 1UL << (move.To - 8) : 1UL << (move.To + 8));

            //Revert any gamestate values
            CastlingRights = move.OldCastlingRights;
            EnPassant = move.OldEnPassant;
            HalfMoveClock = move.OldHalfMoveClock;
            Key = move.OldKey;
        }
        public UInt64 Pinned(bool whiteToMove, int kingSquare)
        {
            UInt64 pinnedPieces = 0UL;
            UInt64 potentialPinners;
            //Find potential pinners utilising reverse lookups
            if (whiteToMove)
            {
                potentialPinners = (InitialiseMoves.Rook(kingSquare, 0UL) & (BlackRooks | BlackQueens)) |
                                    InitialiseMoves.Bishop(kingSquare, 0UL) & (BlackBishops | BlackQueens);
            }
            else
            {
                potentialPinners = (InitialiseMoves.Rook(kingSquare, 0UL) & (WhiteRooks | WhiteQueens)) |
                                    InitialiseMoves.Bishop(kingSquare, 0UL) & (WhiteBishops | WhiteQueens);
            }
            //Cycle through all pinners and pop the bit of the previous pinner until none left
            while (potentialPinners != 0UL)
            {
                int pinnerSquare = BitOperations.TrailingZeroCount(potentialPinners);
                UInt64 potentialPinnedPiece = InitialiseMoves.Between(kingSquare, pinnerSquare) & All;
                //if there's only 1 piece and the piece is of opposing colour, add it to the pinned pieces list
                if (BitOperations.PopCount(potentialPinnedPiece) == 1 && (potentialPinnedPiece & (whiteToMove ? White : Black)) != 0UL)
                {
                    pinnedPieces |= potentialPinnedPiece;
                }
                potentialPinners &= potentialPinners - 1;
            }
            return pinnedPieces;
        }
        public void CreateEnPassant(UInt64 vulnerablePawnSquare, bool pawnIsWhite)
        {
            //EnPassant field stores the attacked square during an en passant capture
            //vulnerablePawnSquare stores the square that the attacking pawn can move to after a Flag.DoublePush
            if (pawnIsWhite) EnPassant = vulnerablePawnSquare >> 8;
            else EnPassant = vulnerablePawnSquare << 8;
        }
        public void FENLoader(string FEN)
        {
            ResetBoardState();
            int file = 0;
            int rank = 7;
            int square = (rank * 8) + file;
            var parts = FEN.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0) throw new InvalidDataException("Empty FEN string");
            foreach (char c in parts[0])
            {
                if (c == '/')
                {
                    if (file != 8) throw new InvalidDataException("Wrong amount of squares");
                    rank--;
                    if (rank < 0) throw new InvalidDataException("Too many ranks");
                    file = 0;
                }
                else if (char.IsDigit(c))
                {
                    file += int.Parse(c.ToString());
                }
                else if (char.ToUpper(c) == c)
                {
                    switch (c)
                    {
                        case 'P': WhitePawns |= 1UL << square; PieceList[square] = PieceType.Pawn; file++; break;
                        case 'N': WhiteKnights |= 1UL << square; PieceList[square] = PieceType.Knight; file++; break;
                        case 'B': WhiteBishops |= 1UL << square; PieceList[square] = PieceType.Bishop; file++; break;
                        case 'R': WhiteRooks |= 1UL << square; PieceList[square] = PieceType.Rook; file++; break;
                        case 'Q': WhiteQueens |= 1UL << square; PieceList[square] = PieceType.Queen; file++; break;
                        case 'K': WhiteKing |= 1UL << square; PieceList[square] = PieceType.King; file++; break;
                        default: throw new InvalidDataException($"Unrecognised FEN character '{c}'");
                    }
                    White |= 1UL << square;
                    All |= 1UL << square;
                }
                else
                {
                    switch (c)
                    {
                        case 'p': BlackPawns |= 1UL << square; PieceList[square] = PieceType.Pawn; file++; break;
                        case 'n': BlackKnights |= 1UL << square; PieceList[square] = PieceType.Knight; file++; break;
                        case 'b': BlackBishops |= 1UL << square; PieceList[square] = PieceType.Bishop; file++; break;
                        case 'r': BlackRooks |= 1UL << square; PieceList[square] = PieceType.Rook; file++; break;
                        case 'q': BlackQueens |= 1UL << square; PieceList[square] = PieceType.Queen; file++; break;
                        case 'k': BlackKing |= 1UL << square; PieceList[square] = PieceType.King; file++; break;
                        default: throw new InvalidDataException($"Unrecognised FEN character '{c}'");
                    }
                    Black |= 1UL << square;
                    All |= 1UL << square;
                }
                square = (rank * 8) + file;
            }
            if (file != 8) throw new InvalidDataException("Wrong amount of squares");
            if (rank != 0) throw new InvalidDataException("Too little ranks");
            if (BitOperations.PopCount(WhiteKing) != 1 || BitOperations.PopCount(BlackKing) != 1)
            {
                throw new InvalidDataException("Incorrect number of kings");
            }

            if (((parts.Length >= 2) && parts[1] == "w") || parts.Length < 2) WhiteToMove = true;
            else if (parts.Length >= 2 && parts[1] == "b") WhiteToMove = false;
            else throw new InvalidDataException("No side specified");

            if (parts.Length >= 3)
            {
                if (parts[2].Contains('K')) CastlingRights |= 1;   // white short
                if (parts[2].Contains('Q')) CastlingRights |= 2;   // white long
                if (parts[2].Contains('k')) CastlingRights |= 4;   // black short
                if (parts[2].Contains('q')) CastlingRights |= 8;   // black long
            }
            // En passant square: the "ep" query parameter wins, otherwise the 4th FEN field

            if (parts.Length >= 4 && parts[3] != "-")
            {
                //Split up the En passant and validate each character
                if (parts[3].Length != 2 || parts[3][0] < 'a' || parts[3][0] > 'h' || parts[3][1] != (WhiteToMove ? '6' : '3'))
                    throw new InvalidDataException("Enpassant square is non-valid");
                EnPassant = 1UL << ((byte)(((parts[3][1]) - '1') * 8) + (parts[3][0] - 'a'));
            }
            if (parts.Length >= 5 && parts[4] != "-") HalfMoveClock = ushort.Parse(parts[4]);
            if (parts.Length >= 6 && parts[5] != "-") FullMoves = ushort.Parse(parts[5]);
            Key = ComputeKey();
        }
        public void ResetBoardState()
        {
            All = 0UL;
            HalfMoveClock = 0;
            FullMoves = 1;
            White = 0UL;
            WhiteBishops = 0UL;
            WhiteKing = 0UL;
            WhiteKnights = 0UL;
            WhitePawns = 0UL;
            WhiteQueens = 0UL;
            WhiteRooks = 0UL;
            Black = 0UL;
            BlackBishops = 0UL;
            BlackKing = 0UL;
            BlackKnights = 0UL;
            BlackPawns = 0UL;
            BlackQueens = 0UL;
            BlackRooks = 0UL;
            CastlingRights = 0;
            EnPassant = 0UL;
            Key = 0UL;
            Array.Fill(PieceList, value: PieceType.Empty);
            CurrentHistoryIndex = 0;
        }
        /// <summary>
        /// Generates a Zobrist key for the current chess position.A method used to generate keys from a FEN position or check generated keys for correctness
        /// </summary>
        /// <returns>A 64-bit Zobrist hash key representing the pieces, castling rights, en passant target, and side to move.</returns>
        public ulong ComputeKey()
        {
            ulong computedKey = 0UL;
            for (int square = 0; square < 64; square++)
            {
                if (PieceList[square] != PieceType.Empty)
                    computedKey ^= ZobristRandoms.PieceKey((White & 1UL << square) != 0UL, PieceList[square], square);
            }
            computedKey ^= ZobristRandoms.CastlingKey(CastlingRights);
            computedKey ^= ZobristRandoms.EnPassantKey(EnPassant);
            if (!WhiteToMove) computedKey ^= ZobristRandoms.BlackToMove;
            return computedKey;
        }
    }
}
