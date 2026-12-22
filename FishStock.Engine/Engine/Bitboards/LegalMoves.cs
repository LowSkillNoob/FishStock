using FishStock.Engine.Board;
using FishStock.Engine.Engine.Board;
using FishStock.Engine.Move_Generation;
using FishStock.Engine.Moves;
using System.Numerics;

namespace FishStock.Engine.Bitboards
{
    /// <summary>
    /// Generates legal chess moves for a position and stores them in a move list.
    /// </summary>
    /// <remarks>Handles checks, pinned pieces, castling, pawn pushes and captures, en passant, promotions,
    /// and king safety.</remarks>
    public class LegalMoves
    {
        public ulong InDoubleCheck = 0UL;
        public ulong NotInCheck = 0xFFFFFFFFFFFFFFFF;
        public void CreateNewMoveList(bool whiteToMove, Pieces position, MoveList listOfMoves)
        {
            listOfMoves.Clear();
            ulong checkMask = GenerateCheckMask(whiteToMove, position);
            int kingSquare = BitOperations.TrailingZeroCount(whiteToMove ? position.WhiteKing : position.BlackKing);
            ulong pinnedPieces = position.Pinned(whiteToMove, kingSquare); 
            Knight(whiteToMove, position, checkMask, pinnedPieces, listOfMoves);
            Rook(whiteToMove, position, checkMask, pinnedPieces, listOfMoves, kingSquare);
            Bishop(whiteToMove, position, checkMask, pinnedPieces, listOfMoves, kingSquare);
            Queen(whiteToMove, position, checkMask, pinnedPieces, listOfMoves, kingSquare);
            Pawn(whiteToMove, position, checkMask, pinnedPieces, listOfMoves, kingSquare);
            Castle(whiteToMove, position, listOfMoves);
            King(whiteToMove, position, listOfMoves);
        }
        public UInt64 GenerateCheckMask(bool whiteToMove, Pieces position)
        {
            int kingSquare;
            ulong legalMoves = 0UL, knightCheckers, pawnCheckers, slidingCheckers;

            //Return all the positions of checking pieces
            if (whiteToMove)
            {
                kingSquare = BitOperations.TrailingZeroCount(position.WhiteKing);
                knightCheckers = InitialiseMoves.Knight(kingSquare) & (position.BlackKnights);
                pawnCheckers = InitialiseMoves.WhitePawn(kingSquare) & (position.BlackPawns);
                slidingCheckers = InitialiseMoves.Rook(kingSquare, position.All) & (position.BlackRooks | position.BlackQueens);
                slidingCheckers |= InitialiseMoves.Bishop(kingSquare, position.All) & (position.BlackBishops | position.BlackQueens);
            }
            else
            {
                kingSquare = BitOperations.TrailingZeroCount(position.BlackKing);
                knightCheckers = InitialiseMoves.Knight(kingSquare) & (position.WhiteKnights);
                pawnCheckers = InitialiseMoves.BlackPawn(kingSquare) & (position.WhitePawns);
                slidingCheckers = InitialiseMoves.Rook(kingSquare, position.All) & (position.WhiteRooks | position.WhiteQueens);
                slidingCheckers |= InitialiseMoves.Bishop(kingSquare, position.All) & (position.WhiteBishops | position.WhiteQueens);
            }
            //Double Check - return empty bitboard
            if (BitOperations.PopCount(slidingCheckers | knightCheckers | pawnCheckers) == 2) return InDoubleCheck;
            //No Check - return full bitboard
            if (BitOperations.PopCount(slidingCheckers | knightCheckers | pawnCheckers) == 0) return NotInCheck;
            //Since there can only be 1 checker, we can safely return the legal moves to block check as the path between the king and the checkers square.
            if (slidingCheckers != 0UL) legalMoves |= InitialiseMoves.Between(BitOperations.TrailingZeroCount(slidingCheckers), kingSquare);
            legalMoves |= slidingCheckers | knightCheckers | pawnCheckers;
            return legalMoves;
        }
        public bool IsSquareAttacked(bool whiteToMove, Pieces position, int square, ulong positionMinusKing)
        {
            if (whiteToMove)
            {
                if ((InitialiseMoves.Knight(square) & position.BlackKnights) != 0UL) return true;
                if ((InitialiseMoves.King(square) & position.BlackKing) != 0UL) return true;
                if ((InitialiseMoves.Rook(square, positionMinusKing) & (position.BlackRooks | position.BlackQueens)) != 0UL) return true;
                if ((InitialiseMoves.Bishop(square, positionMinusKing) & (position.BlackBishops | position.BlackQueens)) != 0UL) return true;
                if ((InitialiseMoves.WhitePawn(square) & position.BlackPawns) != 0UL) return true;
            }
            else
            {
                if ((InitialiseMoves.Knight(square) & position.WhiteKnights) != 0UL) return true;
                if ((InitialiseMoves.King(square) & position.WhiteKing) != 0UL) return true;
                if ((InitialiseMoves.Rook(square, positionMinusKing) & (position.WhiteRooks | position.WhiteQueens)) != 0UL) return true;
                if ((InitialiseMoves.Bishop(square, positionMinusKing) & (position.WhiteBishops | position.WhiteQueens)) != 0UL) return true;
                if ((InitialiseMoves.BlackPawn(square) & position.WhitePawns) != 0UL) return true;
            }
            return false;
        }

        public void King(bool whiteToMove, Pieces position, MoveList listOfMoves)
        {
            // Squares in the king's range that are not attacked and not occupied by its own pieces
            ulong destinations;
            int kingSquare;
            ulong oppositeColourPieces;
            if (whiteToMove)
            {
                kingSquare = BitOperations.TrailingZeroCount(position.WhiteKing);
                destinations = InitialiseMoves.King(kingSquare) & ~position.White;          
                oppositeColourPieces = position.Black;
            }
            else
            {
                kingSquare = BitOperations.TrailingZeroCount(position.BlackKing);
                destinations = InitialiseMoves.King(kingSquare) & ~position.Black;
                oppositeColourPieces = position.White;
            }

            //For each legal move, check if the square is attacked using a bitboard containing every attacked square and
            //every piece except the king...
            //So sliding pieces like rooks, bishops and queens attacks go through the king so it cannot move onto an attacked line
            while (destinations != 0UL)
            {
                int to = BitOperations.TrailingZeroCount(destinations);
                if(!IsSquareAttacked(whiteToMove, position, to, position.All & ~(whiteToMove ? position.WhiteKing : position.BlackKing)))
                {
                    listOfMoves.AddKing(kingSquare, to, oppositeColourPieces);
                }
                destinations &= destinations - 1;
            }
        }

        public void Knight(bool whiteToMove, Pieces position, ulong checkMask, ulong pinnedPieces, MoveList listOfMoves)
        {
            ulong knightSquares = whiteToMove ? position.WhiteKnights : position.BlackKnights;
            ulong sameColourPieces = whiteToMove ? position.White : position.Black;
            ulong enemy = whiteToMove ? position.Black : position.White;

            while (knightSquares != 0UL)
            {
                int knightSquare = BitOperations.TrailingZeroCount(knightSquares);
                // A pinned knight can never move
                if (((1UL << knightSquare) & pinnedPieces) == 0UL)
                    listOfMoves.AddPiece(knightSquare, InitialiseMoves.Knight(knightSquare) & ~sameColourPieces & checkMask, enemy);
                knightSquares &= knightSquares - 1;
            }
        }

        public void Rook(bool whiteToMove, Pieces position, ulong checkMask, ulong pinnedPieces, MoveList listOfMoves, int kingSquare)
        {
            ulong rookSquares = whiteToMove ? position.WhiteRooks : position.BlackRooks;
            ulong sameColourPieces = whiteToMove ? position.White : position.Black;
            ulong enemy = whiteToMove ? position.Black : position.White;

            //For each legal move, check if the square is attacked using a bitboard containing every attacked square
            //And if the rook is pinned, if so, then remove every move but the pin line
            while (rookSquares != 0UL)
            {
                int rookSquare = BitOperations.TrailingZeroCount(rookSquares);
                ulong destinations = InitialiseMoves.Rook(rookSquare, position.All) & ~sameColourPieces & checkMask;
                if (((1UL << rookSquare) & pinnedPieces) != 0UL) destinations &= InitialiseMoves.Line(kingSquare, rookSquare);
                listOfMoves.AddPiece(rookSquare, destinations, enemy);
                rookSquares &= rookSquares - 1;
            }
        }

        public void Bishop(bool whiteToMove, Pieces position, ulong checkMask, ulong pinnedPieces, MoveList listOfMoves, int kingSquare)
        {
            ulong bishopSquares = whiteToMove ? position.WhiteBishops : position.BlackBishops;
            ulong sameColourPieces = whiteToMove ? position.White : position.Black;
            ulong enemy = whiteToMove ? position.Black : position.White;

            //For each legal move, check if the square is attacked using a bitboard containing every attacked square
            //And if the bishop is pinned, if so, then remove every move but the pin line
            while (bishopSquares != 0UL)
            {
                int bishopSquare = BitOperations.TrailingZeroCount(bishopSquares);
                ulong destinations = InitialiseMoves.Bishop(bishopSquare, position.All) & ~sameColourPieces & checkMask;
                if (((1UL << bishopSquare) & pinnedPieces) != 0UL) destinations &= InitialiseMoves.Line(kingSquare, bishopSquare);
                listOfMoves.AddPiece(bishopSquare, destinations, enemy);
                bishopSquares &= bishopSquares - 1;
            }
        }

        public void Queen(bool whiteToMove, Pieces position, ulong checkMask, ulong pinnedPieces, MoveList listOfMoves, int kingSquare)
        {
            ulong queenSquares = whiteToMove ? position.WhiteQueens : position.BlackQueens;
            ulong sameColourPieces = whiteToMove ? position.White : position.Black;
            ulong enemy = whiteToMove ? position.Black : position.White;

            //For each legal move, check if the square is attacked using a bitboard containing every attacked square
            //And if the queen is pinned, if so, then remove every move but the pin line
            while (queenSquares != 0UL)
            {
                int queenSquare = BitOperations.TrailingZeroCount(queenSquares);
                ulong destinations = InitialiseMoves.Queen(queenSquare, position.All) & ~sameColourPieces & checkMask;
                if (((1UL << queenSquare) & pinnedPieces) != 0UL) destinations &= InitialiseMoves.Line(kingSquare, queenSquare);
                listOfMoves.AddPiece(queenSquare, destinations, enemy);
                queenSquares &= queenSquares - 1;
            }
        }
        public void Pawn(bool whiteToMove, Pieces position, ulong checkMask, ulong pinnedPieces, MoveList listOfMoves, int kingSquare)
        {
            ulong pawnSquares = whiteToMove ? position.WhitePawns : position.BlackPawns;
            ulong enemy = whiteToMove ? position.Black : position.White;

            //Add pawn attacks, pawn pushes, check for en-passant, double pushes and promotions
            while (pawnSquares != 0UL)
            {
                int pawnSquare = BitOperations.TrailingZeroCount(pawnSquares);
                ulong attacks = whiteToMove ? InitialiseMoves.WhitePawn(pawnSquare) : InitialiseMoves.BlackPawn(pawnSquare);
                ulong pushes = (whiteToMove ? CreateAllMoves.WhitePawnPushes(pawnSquare, position.All)
                                            : CreateAllMoves.BlackPawnPushes(pawnSquare, position.All)) & checkMask;
                ulong captures = attacks & enemy & checkMask;
                ulong enPassant = 0UL;

                // The pawn that would be captured en passant sits one rank behind the target square
                ulong capturedPawn = whiteToMove ? position.EnPassant >> 8 : position.EnPassant << 8;
                if ((position.EnPassant & attacks) != 0UL
                    && !EnPassantIntoCheck(whiteToMove, position, 1UL << pawnSquare)
                    && (checkMask & (position.EnPassant | capturedPawn)) != 0UL)
                    enPassant = position.EnPassant;

                // A pinned pawn may only move along its pin line
                if (((1UL << pawnSquare) & pinnedPieces) != 0UL)
                {
                    pushes &= InitialiseMoves.Line(kingSquare, pawnSquare);
                    captures &= InitialiseMoves.Line(kingSquare, pawnSquare);
                    enPassant &= InitialiseMoves.Line(kingSquare, pawnSquare);
                }

                // Double pushes land two ranks ahead of a pawn on its start rank
                ulong doublePushSquare = 0UL;
                if (whiteToMove && pawnSquare / 8 == 1) doublePushSquare = 1UL << (pawnSquare + 16);
                else if (!whiteToMove && pawnSquare / 8 == 6) doublePushSquare = 1UL << (pawnSquare - 16);

                // 0 unless the pawn is one square from promotion
                ulong promotionSquare = 0UL;
                if (whiteToMove && pawnSquare / 8 == 6) promotionSquare = 1UL << (pawnSquare + 8);
                else if (!whiteToMove && pawnSquare / 8 == 1) promotionSquare = 1UL << (pawnSquare - 8);

                // Add all the promotion options and possibly capture-promotions combinations
                if (promotionSquare != 0UL)
                {
                    listOfMoves.Add(pawnSquare, pushes, 8);
                    listOfMoves.Add(pawnSquare, pushes, 9);
                    listOfMoves.Add(pawnSquare, pushes, 10);
                    listOfMoves.Add(pawnSquare, pushes, 11);
                    if (captures != 0UL)
                    {
                        listOfMoves.Add(pawnSquare, captures, 12);
                        listOfMoves.Add(pawnSquare, captures, 13);
                        listOfMoves.Add(pawnSquare, captures, 14);
                        listOfMoves.Add(pawnSquare, captures, 15);
                    }
                }
                else
                {
                    listOfMoves.Add(pawnSquare, pushes & ~doublePushSquare, 0);
                    listOfMoves.Add(pawnSquare, pushes & doublePushSquare, 1);
                    listOfMoves.Add(pawnSquare, captures, 4);
                    listOfMoves.Add(pawnSquare, enPassant, 5);
                }

                pawnSquares &= pawnSquares - 1;
            }
        }

        //A function for a very rare edge case when a pawn taking with en-passant would create a discovered check,
        //Removing two pawns from one rank, a case which can only happen in this one scenario.
        //Efficiency doesn't matter too much as it's so rare it will hardly hinder move generation speeds when it's called
        public bool EnPassantIntoCheck(bool whiteToMove, Pieces position, ulong pawnSquare)
        {
            int kingSquare;
            if (whiteToMove)
            {
                kingSquare = BitOperations.TrailingZeroCount(position.WhiteKing);
                //return true if there is a checking piece, found by reverse lookup only on horiztonal or vertical lines
                return (InitialiseMoves.Rook(kingSquare, position.All & ~pawnSquare & ~(position.EnPassant >> 8) | position.EnPassant)
                       & (position.BlackRooks | position.BlackQueens)) != 0UL;
            }
            else
            {
                kingSquare = BitOperations.TrailingZeroCount(position.BlackKing);
                //return true if there is a checking piece, found by reverse lookup only on horiztonal or vertical lines
                return (InitialiseMoves.Rook(kingSquare, position.All & ~pawnSquare & ~(position.EnPassant << 8) | position.EnPassant)
                       & (position.WhiteRooks | position.WhiteQueens)) != 0UL;
            }
        }
        public void Castle(bool whiteToMove, Pieces position, MoveList listOfMoves)
        {

            ulong legalMoves = 0UL;
            int kingSquare;
            ulong positionMinusKing;
            if (whiteToMove)
            {
                positionMinusKing = position.All & ~position.WhiteKing;
                kingSquare = BitOperations.TrailingZeroCount(position.WhiteKing);
                //White short castle, checking for only attacked squares
                if((position.CastlingRights & 1) != 0 && (position.All & Globals.WhiteShortCastlingDangerSquares) == 0UL)
                {
                    if (IsSquareAttacked(whiteToMove, position, kingSquare, positionMinusKing)) return;
                    if (!IsSquareAttacked(whiteToMove, position, 5, positionMinusKing) && !IsSquareAttacked(whiteToMove, position, 6, positionMinusKing))
                    {
                        legalMoves |= Globals.WhiteKingShortCastlingSquare;
                    }
                }
                //White long castle, checking for b,c,d empty and c,d unattacked
                if((position.CastlingRights & 2) != 0 && (position.All & Globals.WhiteLongCastlingEmptySquares) == 0UL)
                {
                    if (IsSquareAttacked(whiteToMove, position, kingSquare, positionMinusKing)) return;
                    if (!IsSquareAttacked(whiteToMove, position, 2, positionMinusKing) && !IsSquareAttacked(whiteToMove, position, 3, positionMinusKing))
                    {
                        legalMoves |= Globals.WhiteKingLongCastlingSquare;
                    }
                }
            }
            else
            {
                positionMinusKing = position.All & ~position.BlackKing;
                kingSquare = BitOperations.TrailingZeroCount(position.BlackKing);
                //Black short castle, checking for only attacked squares
                if ((position.CastlingRights & 4) != 0 && (position.All & Globals.BlackShortCastlingDangerSquares) == 0UL)
                {
                    if (IsSquareAttacked(whiteToMove, position, kingSquare, positionMinusKing)) return;
                    if (!IsSquareAttacked(whiteToMove, position, 61, positionMinusKing) && !IsSquareAttacked(whiteToMove, position, 62, positionMinusKing))
                    {
                        legalMoves |= Globals.BlackKingShortCastlingSquare;
                    }
                }
                //White long castle, checking for b,c,d empty and c,d unattacked
                if ((position.CastlingRights & 8) != 0 && (position.All & Globals.BlackLongCastlingEmptySquares) == 0UL)
                {
                    if (IsSquareAttacked(whiteToMove, position, kingSquare, positionMinusKing)) return;
                    if (!IsSquareAttacked(whiteToMove, position, 58, positionMinusKing) && !IsSquareAttacked(whiteToMove, position, 59, positionMinusKing))
                    {
                        legalMoves |= Globals.BlackKingLongCastlingSquare;
                    }
                }
            }
            listOfMoves.AddCastle(kingSquare, legalMoves);
        }
    }
}
