using FishStock.Engine.Bitboards;
using FishStock.Engine.Board;
using FishStock.Engine.Engine.Board;
using FishStock.Engine.Engine.SPRT;
using FishStock.Engine.Evaluation;
using FishStock.Engine.Moves;
using System.Diagnostics;
using System.Numerics;

namespace FishStock.Engine.Move_Selection
{
    public class MoveSelection
    {
        //-------------------------------------------------Move ordering scores-------------------------------------------------
        //Every score fits in a short (max 32767). The order is the same as before:
        //quiet moves (history, -16384..16384) < killers < captures < TT move < previous best move at the root.
        //Captures score CaptureScore + MVV-LVA (at most 158), so they always stay above killers and below the TT move.
        private const short KillerScore = 20_000;
        private const short CaptureScore = 24_000;
        private const short TTMoveScore = 30_000;
        private const short PreviousBestScore = 32_000;
        //-----------------------------------------------------------------------------------------------------------------------

        /// <summary>
        /// Larger than any real score (the biggest is MateScore), used for the full window and as the "search was stopped" value.
        /// </summary>
        private const int Infinity = PieceSquareTables.MateScore + 1;
        private const short MaxHistory = 16384;
        private const short IIRMinimumDepth = 4;
        private static readonly double[] MoveStabilityScale = { 2.50, 1.20, 0.90, 0.80, 0.75 };
        private static readonly (int score, Move? move) Draw = (0, null);
        private static readonly (int score, Move? move) StopFlag = (Infinity, null);

        public MoveList[] ML { get; set; }
        public MoveList KillerMoves { get; set; }
        public LegalMoves Moves { get; set; }
        public Pieces Position { get; set; }
        public Evalutation Eval { get; set; }
        /// <summary>
        /// Stores moves previously searched by the engine
        /// </summary>
        ///<remarks>Indexed by [key % TranspositionTable.Length]</remarks>
        public TranspositionInfo[] TranspositionTable { get; set; }
        /// <summary>
        /// Increases the score of a quiet move searched at a higher depth
        /// and lowers the score of quiet moves searched longer ago.
        /// </summary>
        /// <remarks>Acts as a 3D array indexed by [(side {white = 1, black = 0} * 64 + from) * 64 + to]</remarks>
        public short[] History { get; set; }
        /// <summary>
        /// Stores the depth reductions for Late Move Reductions
        /// </summary>
        /// <remarks>{ NonQuiets(0, i) = Math.Log(i) * 10.60 + 4.10 } { Quiets(1, i) = Math.Log(i) * 19.70 + 11.14 }.
        /// The largest value is about 120, so a byte is enough.</remarks>
        private byte[,] Reductions { get; set; }
        private Stopwatch Timer { get; set; }
        //Milliseconds. Bench passes 100,000,000, which needs more than 16 bits, so these are ints.
        private int HardTimeLimitMS { get; set; }
        private int OptimalTimeLimitMS { get; set; }
        /// <summary>
        /// Gets or sets the number of nodes.
        /// </summary>
        private int Nodes { get; set; }
        private bool StopSearch { get; set; }
        private string[] FenPositions { get; set; }
        public MoveSelection()
        {
            Timer = new Stopwatch();
            ML = new MoveList[128];
            KillerMoves = new MoveList();
            Moves = new LegalMoves();
            Position = new Pieces();
            Eval = new Evalutation();
            FenPositions = new string[50];
            History = new short[8192];
            TranspositionTable = new TranspositionInfo[524288];
            Reductions = new byte[2, 256];
            for (int i = 0; i < ML.Length; i++)
            {
                ML[i] = new MoveList();
            }
            //Index 0 stays 0, because Math.Log(0) is minus infinity.
            for (int i = 1; i < 256; i++)
            {
                Reductions[0, i] = (byte)(Math.Log(i) * 10.60 + 4.10);
                Reductions[1, i] = (byte)(Math.Log(i) * 19.70 + 11.14);
            }
            for (int i = 0; i < 50; i++)
            {
                FenPositions[i] = Positions.fens[i * 23];
            }
        }
        private void UpdateMoveScore(int ply, int index, short score, bool additive)
        {
            if (additive) ML[ply].MVVLVA_MoveScores[index] += score;
            else ML[ply].MVVLVA_MoveScores[index] = score;
        }
        private bool SameMove(Move? move1, Move? move2)
        {
            if (move1 == null || move2 == null)
            {
                return false;
            }
            else
            {
                return (move1.Value.From == move2.Value.From && move1.Value.To == move2.Value.To && move1.Value.Flag == move2.Value.Flag);
            }
        }
        private void SetStopFlag()
        {
            if ((Nodes & 2047) == 0)
            {
                if ((HardTimeLimitMS > 0) && (Timer.ElapsedMilliseconds > HardTimeLimitMS)) StopSearch = true;
            }
        }
        private bool DrawByRepetition()
        {
            if (Position.HalfMoveClock >= 4)
            {
                int n = Position.CurrentHistoryIndex;
                for (int i = n - 2; i >= (n - Position.HalfMoveClock) && (i >= 0); i -= 2)
                {
                    if (Position.History[i].OldKey == Position.Key) return true;
                }
            }
            return false;
        }
        private TranspositionInfo? FindTTMove(int depth, ref int alpha, ref int beta, int ply, out bool cutoff, out int cutoffScore)
        {
            cutoff = false;
            cutoffScore = 0;

            TranspositionInfo? probed = Probe(Position.Key, ply);
            if (!probed.HasValue) return null;

            TranspositionInfo entry = probed.Value;
            if (entry.Depth >= depth)
            {
                if (entry.Bound == (byte)'E')
                {
                    cutoff = true;
                    cutoffScore = entry.Score;
                }
                else if (entry.Bound == (byte)'L')
                {
                    if (entry.Score >= beta)
                    {
                        cutoff = true;
                        cutoffScore = entry.Score;
                    }
                    else if (entry.Score > alpha)
                    {
                        alpha = entry.Score;
                    }
                }
                else if (entry.Bound == (byte)'U')
                {
                    if (entry.Score <= alpha)
                    {
                        cutoff = true;
                        cutoffScore = entry.Score;
                    }
                    else if (entry.Score < beta)
                    {
                        beta = entry.Score;
                    }
                }
            }

            return entry;
        }
        private void ScoreAndOrder(TranspositionInfo? ttMove, int ply)
        {
            MVVLVAScoring(ML[ply]);

            if (ttMove.HasValue) OrderTTMoves((TranspositionInfo)ttMove, ply);

            OrderKillerMoves(ply);

            OrderButterflyHistory(ply);
        }
        private void OrderTTMoves(TranspositionInfo ttMove, int ply)
        {
            for (int i = 0; i < ML[ply].LegalMovesCount; i++)
            {
                Move currentMove = ML[ply].AllMoves[i];

                if (SameMove(currentMove, ttMove.Move))
                {
                    UpdateMoveScore(ply, i, TTMoveScore, false);
                    break;
                }
            }
        }
        private void OrderKillerMoves(int ply)
        {
            for (int i = 0; i < ML[ply].LegalMovesCount; i++)
            {
                Move currentMove = ML[ply].AllMoves[i];

                bool killerMove = KillerCheck(ply, currentMove) != null;
                bool unscoredMove = ML[ply].MVVLVA_MoveScores[i] == 0;

                if (QuietMove(currentMove) && killerMove && unscoredMove)
                {
                    UpdateMoveScore(ply, i, KillerScore, false);
                }
            }
        }
        private void OrderButterflyHistory(int ply)
        {
            for (int i = 0; i < ML[ply].LegalMovesCount; i++)
            {
                Move currentMove = ML[ply].AllMoves[i];

                int side = Position.WhiteToMove ? 1 : 0;
                int index = (side * 64 + currentMove.From) * 64 + currentMove.To;

                bool unscoredMove = ML[ply].MVVLVA_MoveScores[i] == 0;

                if (QuietMove(currentMove) && unscoredMove)
                {
                    UpdateMoveScore(ply, i, History[index], true);
                }
            }
        }
        private void OrderPreviousMove(bool rootMove, Move? currentBestMove)
        {
            if (rootMove && currentBestMove.HasValue)
            {
                for (int i = 0; i < ML[0].LegalMovesCount; i++)
                {
                    Move m = ML[0].AllMoves[i];

                    if (SameMove(currentBestMove, m))
                    {
                        UpdateMoveScore(0, i, PreviousBestScore, false);
                        break;
                    }
                }
            }
        }
        private bool QuietMove(Move move) => !move.IsCapture && !move.IsPromotion;
        private static bool IsMateScore(int score) => score >= PieceSquareTables.MateBound || score <= -PieceSquareTables.MateBound;
        private void BetaCutoff(int ply, Move currentMove, int depth, int i)
        {
            KillerOrdering(ply, currentMove);

            if (QuietMove(currentMove))
            {
                int bonus = 300 * depth - 250;

                UpdateHistory(Position.WhiteToMove, currentMove.From, currentMove.To, bonus);

                for (int j = 0; j < i; j++)
                {
                    Move earlier = ML[ply].AllMoves[j];

                    if (QuietMove(earlier))
                    {
                        UpdateHistory(Position.WhiteToMove, earlier.From, earlier.To, -bonus);
                    }
                }
            }
        }
        private int StaleOrCheckMate(int ply)
        {
            return Moves.GenerateCheckMask(Position.WhiteToMove, Position) == Moves.NotInCheck ? 0 : -(PieceSquareTables.MateScore - ply);
        }
        private (int Score, Move? BestMove) Search(int alpha, int beta, int depth, int ply, bool zeroWindow, bool previousNull = false, Move? currentBestMove = null)
        {
            int score;
            if (ply >= ML.Length - 1)
            {
                return (Eval.Evaluate(Position), null);
            }

            bool rootMove = ply == 0;
            int originalAlpha = alpha;
            int originalBeta = beta;
            TranspositionInfo? ttMove = null;

            if (depth > 0)
            {
                if (StopSearch)
                {
                    return (StopFlag.score, rootMove ? currentBestMove : StopFlag.move);
                }

                Nodes++;
                SetStopFlag();

                if (!rootMove && DrawByRepetition())
                {
                    return Draw;
                }

                if (!rootMove)
                {
                    ttMove = FindTTMove(depth, ref alpha, ref beta, ply, out bool ttCutoff, out int ttScore);
                    if (ttCutoff)
                    {
                        return (ttScore, null);
                    }
                }
            }
            else
            {
                if (StopSearch)
                {
                    return StopFlag;
                }

                return (Quiesce(alpha, beta, ply), null);
            }

            bool pvNode = !zeroWindow;
            bool mateScoreBeta = IsMateScore(originalBeta);
            bool mateScoreAlpha = IsMateScore(originalAlpha);
            int depthCap = 4;
            int eval = Eval.Evaluate(Position);
            bool inCheck = Moves.GenerateCheckMask(Position.WhiteToMove, Position) != Moves.NotInCheck;
            bool canRFP = !pvNode && !mateScoreBeta && depth <= depthCap && Position.HalfMoveClock < 100;
            //RFP
            //bool ttMoveQuiet = ttMove.HasValue && !ttMove.Value.Move.IsCapture && !ttMove.Value.Move.IsPromotion;
            if (canRFP)
            {
                int safetyMargin = depth * 150;
                if (eval >= (originalBeta + safetyMargin) && !inCheck)
                {
                    return (eval, null); //fail soft
                }
            }

            //NMP
            bool onlyPawnMaterial = Position.WhiteToMove ? ((Position.White & (Position.WhitePawns | Position.WhiteKing)) == Position.White)
                                                         : ((Position.Black & (Position.BlackPawns | Position.BlackKing)) == Position.Black);
            bool canNMP = !inCheck && !pvNode && !mateScoreBeta && depth >= 3 && eval >= (originalBeta + 30) && !onlyPawnMaterial && !previousNull;
            if (canNMP)
            {
                Position.MakeNullMove();

                int R = (855 + 61 * depth) / 256;
                score = -Search(-originalBeta, -originalBeta + 1, depth - R, ply + 1, true, true).Score;

                Position.UnmakeNullMove();

                if (StopSearch)
                {
                    return StopFlag;
                }

                if (score >= originalBeta)
                {
                    return (originalBeta, null);
                }
            }

            //IIR
            if (!ttMove.HasValue && depth >= IIRMinimumDepth && !rootMove)
            {
                depth--;
            }

            Moves.CreateNewMoveList(Position.WhiteToMove, Position, ML[ply]);

            bool noLegalMoves = ML[ply].LegalMovesCount == 0;
            if (noLegalMoves)
            {
                return (StaleOrCheckMate(ply), null);
            }

            if (!rootMove && Position.HalfMoveClock >= 100)
            {
                return Draw;
            }

            ScoreAndOrder(ttMove, ply);

            OrderPreviousMove(rootMove, currentBestMove);

            int bestValue = -Infinity;
            Move? bestMove = currentBestMove ?? ML[ply].AllMoves[0];

            bool canLMP = !rootMove && !pvNode && !inCheck && !mateScoreBeta && depth <= 10;
            int lmpThreshold = (13 + 4 * depth * depth) / 16;
            int quietCount = 0;

            int margin = 370 + 130 * depth;
            bool canFP = !rootMove && depth <= 5 && !mateScoreBeta && (eval + margin) <= alpha && !inCheck && !mateScoreAlpha && !pvNode;

            for (int i = 0; i < ML[ply].LegalMovesCount; i++)
            {
                MVVLVAOrdering(i, ML[ply]);
                Move currentMove = ML[ply].AllMoves[i];
                bool isQuiet = QuietMove(currentMove);

                if (isQuiet && i > 0)
                {
                    if (canLMP && quietCount >= lmpThreshold)
                    {
                        continue;
                    }
                    if (canFP)
                    {
                        continue;
                        /* Add back later when cheaper check feature is implemented
                        int kingSquare = BitOperations.TrailingZeroCount(Position.WhiteToMove ? Position.BlackKing : Position.WhiteKing);
                        Position.MakeMove((byte)currentMove.From, (byte)currentMove.To, (Globals.Flags)currentMove.Flag);
                        bool givesCheck = Moves.IsSquareAttacked(Position.WhiteToMove, Position, kingSquare, Position.All & ~(1UL << kingSquare));
                        Position.UnmakeMove();
                        
                        if (!givesCheck)
                        {
                            continue;
                        }
                        */
                    }
                }

                if (isQuiet)
                {
                    quietCount++;
                }

                Position.MakeMove((byte)currentMove.From, (byte)currentMove.To, (Globals.Flags)currentMove.Flag);

                if (i == 0)
                {
                    score = -Search(-beta, -alpha, depth - 1, ply + 1, zeroWindow).Score;
                }
                else
                {
                    int reduction = 0;
                    if (depth >= 3 && i >= (pvNode ? 4 : 1))
                    {
                        int row = isQuiet ? 1 : 0;
                        reduction = (-400 + Reductions[row, depth] * Reductions[row, i + 1]) / 1024;

                        if (!pvNode)
                        {
                            reduction++;
                        }

                        bool ttNoisy = ttMove.HasValue && !QuietMove(ttMove.Value.Move);
                        if (ttNoisy)
                        {
                            reduction++;
                        }
                        reduction = Math.Clamp(reduction, 0, depth - 2);
                    }

                    score = -Search(-alpha - 1, -alpha, depth - 1 - reduction, ply + 1, true).Score;

                    if (reduction > 0 && score > alpha && !StopSearch)
                    {
                        score = -Search(-alpha - 1, -alpha, depth - 1, ply + 1, true).Score;
                    }

                    if (pvNode && score > alpha && score < beta && !StopSearch)
                    {
                        score = -Search(-beta, -alpha, depth - 1, ply + 1, false).Score;
                    }
                }

                Position.UnmakeMove();

                if (StopSearch)
                {
                    return (bestValue, rootMove ? bestMove : null);
                }

                if (score > bestValue)
                {
                    bestValue = score;
                    bestMove = currentMove;
                }

                if (score > alpha)
                {
                    alpha = score;
                }

                if (score >= beta)
                {
                    BetaCutoff(ply, currentMove, depth, i);
                    break;
                }
            }

            byte bound;
            if (bestValue >= beta)
            {
                bound = (byte)'L';
            }
            else if (bestValue > originalAlpha)
            {
                bound = (byte)'E';
            }
            else
            {
                bound = (byte)'U';
            }

            if (!rootMove)
            {
                Store(Position.Key, bestValue, (byte)depth, bound, bound == (byte)'U' ? new Move() : (bestMove ?? new Move()), ply);
            }

            return (bestValue, rootMove ? bestMove : null);
        }
        public (int, Move?) IterativeDeepening(int maxDepth, int time, int movesToGo, int inc, int timeLimit)
        {
            Array.Clear(KillerMoves.AllMoves);
            Timer = Stopwatch.StartNew();
            Nodes = 0;
            StopSearch = false;
            int alpha, beta, baseDelta = 50;

            //-------------------------------------------------Time Management-------------------------------------------------
            int moveStability = 0;
            int moveOverhead = 10;
            bool fixedTime = timeLimit > 0; //movetime, depth and bench searches
            int averageTime = 0;

            if (fixedTime)
            {
                HardTimeLimitMS = Math.Max(1, timeLimit - moveOverhead);
                OptimalTimeLimitMS = HardTimeLimitMS;
            }
            else
            {
                int safeMovesToGo = Math.Max(1, movesToGo);
                int usableTime = Math.Max(1, time - moveOverhead);
                int safeInc = Math.Max(0, inc);
                int cap = Math.Max(1, usableTime - 1);

                averageTime = Math.Clamp(usableTime / safeMovesToGo + safeInc, 1, cap);
                int maximalTime = (int)(usableTime / Math.Pow(safeMovesToGo, 0.4)) + safeInc;

                OptimalTimeLimitMS = averageTime;
                HardTimeLimitMS = Math.Clamp(maximalTime, averageTime, cap);
            }
            //-------------------------------------------------Time Management-------------------------------------------------

            (int score, Move? bestMove) depthResult = (0, null);

            for (int depth = 1; depth <= maxDepth; depth++)
            {
                if (depth > 1 && Timer.ElapsedMilliseconds > OptimalTimeLimitMS) return depthResult;

                int lowDelta = baseDelta;
                int highDelta = baseDelta;
                bool mateScore = IsMateScore(depthResult.score);

                if (depth <= 3 || mateScore)
                {
                    alpha = -Infinity;
                    beta = Infinity;
                }
                else
                {
                    alpha = depthResult.score - baseDelta;
                    beta = depthResult.score + baseDelta;
                }

                Move? searchMove = depthResult.bestMove;
                while (true)
                {
                    (int score, Move? bestMove) newResult = Search(alpha, beta, depth, ply: 0, zeroWindow: false, false, searchMove);

                    if (StopSearch)
                    {
                        bool noMoveFound = depthResult.bestMove == null && ML[0].LegalMovesCount > 0;
                        if (noMoveFound)
                        {
                            return (depthResult.score, ML[0].AllMoves[0]);
                        }
                        return depthResult;
                    }

                    if (newResult.score <= alpha)
                    {
                        lowDelta *= 2;
                        alpha = Math.Max(-Infinity, newResult.score - lowDelta);
                    }
                    else if (newResult.score >= beta)
                    {
                        highDelta *= 2;
                        beta = Math.Min(Infinity, newResult.score + highDelta);
                        if (newResult.bestMove.HasValue)
                        {
                            searchMove = newResult.bestMove;
                        }
                    }
                    else
                    {
                        //Depth accepted: update stability first, then the soft limit
                        if (SameMove(newResult.bestMove, depthResult.bestMove)) moveStability++;
                        else moveStability = 0;

                        if (!fixedTime && depth > 1)
                        {
                            double scale = UpdateTimeScaling(newResult.score, ML[0].LegalMovesCount, moveStability, depthResult.score);
                            OptimalTimeLimitMS = Math.Max(1, (int)Math.Min(averageTime * scale, HardTimeLimitMS));
                        }

                        depthResult = newResult;
                        break;
                    }
                }
            }
            return depthResult;
        }
        private double UpdateTimeScaling(int score, int legalMovesCount, int moveStability, int previousScore)
        {
            double scale = 1.0;
            if (legalMovesCount == 1)
            {
                scale *= 0.2;
            }

            scale *= MoveStabilityScale[Math.Min(moveStability, 4)];

            if (!IsMateScore(previousScore) && !IsMateScore(score))
            {
                scale *= Math.Pow(2.0, Math.Clamp(-(score - previousScore), -300, 300) / (double)300);
            }
            return scale;
        }
        private void MVVLVAScoring(MoveList moves)
        {
            for (int i = 0; i < moves.LegalMovesCount; i++)
            {
                Move m = moves.AllMoves[i];

                if (m.Flag == (ushort)(Globals.Flags.EnPassant))
                {
                    moves.MVVLVA_MoveScores[i] = (short)(9 + CaptureScore);
                }
                else if (m.Flag == (ushort)(Globals.Flags.PromoteQueen) || m.Flag == (ushort)(Globals.Flags.PromoteQueenCapture))
                {
                    int victim = 0;
                    int attacker = 0;

                    if (m.IsCapture)
                    {
                        victim = (int)(Position.PieceList[(m.To)] + 1);
                        attacker = (int)(Position.PieceList[(m.From)] + 1);
                    }

                    moves.MVVLVA_MoveScores[i] = (short)(((victim * 10) - attacker) + 100 + CaptureScore);
                }
                else if (m.IsCapture)
                {
                    int victim = (int)(Position.PieceList[(m.To)] + 1);
                    int attacker = (int)(Position.PieceList[(m.From)] + 1);
                    moves.MVVLVA_MoveScores[i] = (short)(((victim * 10) - attacker) + CaptureScore);
                }
                else
                {
                    moves.MVVLVA_MoveScores[i] = 0;
                }

            }
        }
        private void MVVLVAOrdering(int i, MoveList moves)
        {
            int highScore = moves.MVVLVA_MoveScores[i];
            int highScoreIndex = i;
            for (int j = i + 1; j < moves.LegalMovesCount; j++)
            {
                if (moves.MVVLVA_MoveScores[j] > highScore)
                {
                    highScore = moves.MVVLVA_MoveScores[j];
                    highScoreIndex = j;
                }
            }
            if (highScoreIndex != i)
            {
                Move tempMove = moves.AllMoves[i];
                short tempScore = moves.MVVLVA_MoveScores[i];
                moves.AllMoves[i] = moves.AllMoves[highScoreIndex];
                moves.MVVLVA_MoveScores[i] = moves.MVVLVA_MoveScores[highScoreIndex];
                moves.AllMoves[highScoreIndex] = tempMove;
                moves.MVVLVA_MoveScores[highScoreIndex] = tempScore;
            }
        }
        public long Bench(int depth)
        {
            long totalNodes = 0;

            foreach (var pos in FenPositions)
            {
                Array.Clear(History);
                Array.Clear(TranspositionTable);
                Position.FENLoader(pos);
                IterativeDeepening(depth, 100_000_000, 40, 0, 100_000_000);
                totalNodes += Nodes;
            }
            return totalNodes;
        }
        /// <summary>
        /// Avoids the horizon effect, searches all moves
        /// at the current depth until only quiet moves left
        /// This avoids move chains ending one move before a potential losing capture
        /// </summary>
        private int Quiesce(int alpha, int beta, int ply)
        {

            if (StopSearch)
            {
                return Infinity;
            }

            if (ply >= ML.Length - 1)
            {
                return (Eval.Evaluate(Position));
            }

            Nodes++;

            SetStopFlag();

            bool inCheck = Moves.GenerateCheckMask(Position.WhiteToMove, Position) != Moves.NotInCheck;

            int bestValue;
            if (inCheck)
            {
                bestValue = -(PieceSquareTables.MateScore - ply);
            }
            else
            {
                int staticEval = Eval.Evaluate(Position);
                bestValue = staticEval;

                if (bestValue >= beta)
                    return bestValue;

                if (bestValue > alpha)
                    alpha = bestValue;
            }

            Moves.CreateNewMoveList(Position.WhiteToMove, Position, ML[ply]);

            if (ML[ply].LegalMovesCount == 0)
            {
                return inCheck ? -(PieceSquareTables.MateScore - ply) : 0;
            }

            MVVLVAScoring(ML[ply]);

            int evasionsFound = 0;
            bool skipQuiets = false;

            for (int i = 0; i < ML[ply].LegalMovesCount; i++)
            {
                MVVLVAOrdering(i, ML[ply]);

                Move currentMove = ML[ply].AllMoves[i];
                bool isTactical = currentMove.IsCapture || currentMove.IsPromotion;

                if (!inCheck)
                {
                    if (!isTactical) break;
                }
                else if (skipQuiets && !isTactical)
                {
                    continue;
                }

                Position.MakeMove((byte)currentMove.From, (byte)currentMove.To, (Globals.Flags)currentMove.Flag);
                int score = -Quiesce(-beta, -alpha, ply + 1);
                Position.UnmakeMove();

                if (StopSearch) return bestValue;

                if (inCheck && score > bestValue)
                {
                    evasionsFound++;
                    if (evasionsFound >= 2) skipQuiets = true;
                }

                if (score >= beta) return score;
                if (score > bestValue) bestValue = score;
                if (score > alpha) alpha = score;
            }

            return bestValue;
        }
        private TranspositionInfo? Probe(ulong key, int ply)
        {
            int index = (int)(key % (ulong)TranspositionTable.Length);
            TranspositionInfo entry = TranspositionTable[index];
            if (entry.Key != key) return null;
            //For mate scores, since they are based off of ply, adjust accordingly.
            if (entry.Score >= PieceSquareTables.MateBound) entry.Score -= ply;
            else if (entry.Score <= -PieceSquareTables.MateBound) entry.Score += ply;
            return entry;
        }
        private void Store(ulong key, int score, byte remainingDepth, byte boundType, Move bestMove, int ply)
        {
            int index = (int)(key % (ulong)TranspositionTable.Length);
            TranspositionInfo existing = TranspositionTable[index];

            if (score >= PieceSquareTables.MateBound)
            {
                score += ply;
            }
            else if (score <= -PieceSquareTables.MateBound)
            {
                score -= ply;
            }

            bool sameKey = existing.Key == key;
            bool deeperOrEqual = remainingDepth >= existing.Depth;
            bool betterBoundOnSameDepth = remainingDepth == existing.Depth && boundType == (byte)'E' && existing.Bound != (byte)'E';

            if (sameKey && !deeperOrEqual && !betterBoundOnSameDepth)
            {
                return;
            }

            bool hasMove = !(bestMove.From == 0 && bestMove.To == 0 && bestMove.Flag == 0);
            if (hasMove || !sameKey)
            {
                TranspositionTable[index].Move = bestMove;
            }

            TranspositionTable[index].Key = key;
            TranspositionTable[index].Score = score;
            TranspositionTable[index].Depth = remainingDepth;
            TranspositionTable[index].Bound = boundType;
        }
        private void KillerOrdering(int ply, Move currentMove)
        {
            //Only swap killer Moves if it's a new one
            //Indexed by the ply * 2 (2 killer moves per ply) + MOD count for either an additional 1 or 0 depending on parity
            bool sameMove = (currentMove.From == KillerMoves.AllMoves[2 * ply].From) && (currentMove.To == KillerMoves.AllMoves[2 * ply].To);
            if (!currentMove.IsCapture && !currentMove.IsPromotion && !sameMove)
            {
                Move temp = KillerMoves.AllMoves[2 * ply];
                KillerMoves.AllMoves[2 * ply] = currentMove;
                KillerMoves.AllMoves[(2 * ply) + 1] = temp;
            }
        }
        private Move? KillerCheck(int ply, Move currentMove)
        {
            if ((KillerMoves.AllMoves[2 * ply].From == currentMove.From) && (KillerMoves.AllMoves[2 * ply].To == currentMove.To))
            {
                return KillerMoves.AllMoves[2 * ply];
            }

            if ((KillerMoves.AllMoves[(2 * ply) + 1].From == currentMove.From) && (KillerMoves.AllMoves[(2 * ply) + 1].To == currentMove.To))
            {
                return KillerMoves.AllMoves[(2 * ply) + 1];
            }

            return null;
        }
        private void UpdateHistory(bool whiteToMove, ushort from, ushort to, int bonus)
        {
            int clampedBonus = Math.Clamp(bonus, -MaxHistory, MaxHistory);
            int side = whiteToMove ? 1 : 0;
            int index = (side * 64 + from) * 64 + to;
            History[index] += (short)(clampedBonus - History[index] * Math.Abs(clampedBonus) / MaxHistory);
        }
    }
}