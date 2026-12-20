using FishStock.Engine;
using FishStock.Engine.Bitboards;
using FishStock.Engine.Board;
using FishStock.Engine.Move_Generation;
using FishStock.Engine.Move_Selection;
using FishStock.Engine.Engine.Board;
using FishStock.Engine.Moves;
using System.Diagnostics;
using static FishStock.Engine.Board.Globals;

InitialiseMoves.Initialise();
MoveSelection moveSelector = new();
int hash = 8;
if (args.Length > 0)
{
    if (args[0] == "bench")
    {
        Stopwatch timer = new Stopwatch();
        timer = Stopwatch.StartNew();
        long totalNodes = moveSelector.Bench(5);
        timer.Stop();
        Console.WriteLine($"{totalNodes} nodes {(totalNodes * 1000) / timer.ElapsedMilliseconds} nps");
        return;
    }
}
while (true)
{
    TextWriter commandErrorWriter = Console.Error;
    MoveList listOfMoves = new();
    LegalMoves legalMoves = new();
    string? input = Console.ReadLine();
    if (input == null) return;
    input = input.Trim();
    string[] parts = input.Split(' ');
    string command = parts[0];
    int moveIndex = -1;
    int wtime = 10000, btime = 10000, winc = 100, binc = 100, moveTime = 0, depth = 64;// nodes, mate, movesToGo

    switch (command)
    {
        case "uci":
            Console.WriteLine("id name FishStock\nid author Bob Dover\noption name Threads type spin default 1 min 1 max 1\noption name Hash type spin default 8 min 1 max 1024\nuciok");
            break;
        case "isready": Console.WriteLine("readyok"); break;
        case "ucinewgame":
            moveSelector.Position.FENLoader("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
            Array.Clear(moveSelector.TranspositionTable);
            Array.Clear(moveSelector.History);
            break;
        case "quit": return;
        case "position":
            if (parts.Length > 1)
            {
                moveIndex = Array.IndexOf(parts, "moves");
                if (parts[1] == "startpos") moveSelector.Position.FENLoader("rnbqkbnr/pppppppp/8/8/8/8/PPPPPPPP/RNBQKBNR w KQkq - 0 1");
                else if (parts[1] == "fen") moveSelector.Position.FENLoader($"{string.Join(' ', parts[2..(moveIndex == -1 ? parts.Length : moveIndex)])}");
                else commandErrorWriter.WriteLine("Invalid position input");
            }
            if (moveIndex != -1)
            {
                for (int i = moveIndex + 1; i < parts.Length; i++) //Loop through all the moves from input
                {
                    legalMoves.CreateNewMoveList(moveSelector.Position.WhiteToMove, moveSelector.Position, listOfMoves);
                    bool whiteToMove = moveSelector.Position.WhiteToMove;
                    byte fromSquare = (byte)(((parts[i][1] - '1') * 8) + (parts[i][0] - 'a'));
                    byte toSquare = (byte)(((parts[i][3] - '1') * 8) + (parts[i][2] - 'a'));
                    bool promotion = parts[i].Length > 4;
                    bool foundMove = false;
                    Flags specificPromotionFlag = Flags.Quiet;

                    if (promotion)
                    {
                        switch (parts[i][4])
                        {
                            case 'q': specificPromotionFlag = Flags.PromoteQueen; break;
                            case 'r': specificPromotionFlag = Flags.PromoteRook; break;
                            case 'b': specificPromotionFlag = Flags.PromoteBishop; break;
                            case 'n': specificPromotionFlag = Flags.PromoteKnight; break;
                        }
                    }

                    for (int j = 0; j < listOfMoves.LegalMovesCount; j++) //Loop through all legal moves in the position
                    {
                        //Compare if move description matches legalMoves[j] and is the correct turn to make the move and add the correct flag
                        bool correctMove = listOfMoves.AllMoves[j].From == fromSquare && listOfMoves.AllMoves[j].To == toSquare;
                        bool correctColourMoving = ((1UL << fromSquare) & (whiteToMove ? moveSelector.Position.White : moveSelector.Position.Black)) != 0UL;
                        if (correctMove && correctColourMoving)
                        {
                            Move m = listOfMoves.AllMoves[j];
                            Flags flag = promotion ? (Flags)((int)specificPromotionFlag + (m.IsCapture ? 4 : 0)) : (Flags)m.Flag;
                            moveSelector.Position.MakeMove(fromSquare, toSquare, flag);
                            foundMove = true;
                            break;
                        }
                    }
                    if (!foundMove) commandErrorWriter.WriteLine("No legal moves found for the given input");
                    whiteToMove = !whiteToMove;
                }
            }
            break;
        case "go":
            if (moveSelector.Position.All == 0UL)
            {
                commandErrorWriter.WriteLine("No position loaded");
                break;
            }

            for (int i = 1; i < parts.Length; i += 2)
            {
                try { int.Parse(parts[i + 1]); }
                catch { commandErrorWriter.WriteLine("Invalid command format"); break; }
                switch (parts[i])
                {
                    case "wtime": wtime = int.Parse(parts[i + 1]); break;
                    case "btime": btime = int.Parse(parts[i + 1]); break;
                    case "winc": winc = int.Parse(parts[i + 1]); break;
                    case "binc": binc = int.Parse(parts[i + 1]); break;
                    case "movetime": moveTime = int.Parse(parts[i + 1]); break;
                    case "depth": depth = int.Parse(parts[i + 1]); break;
                    default: commandErrorWriter.WriteLine("Invalid 'go' command"); break;
                }
            }
            if (depth != 64) moveTime = 10000000;
            bool white = moveSelector.Position.WhiteToMove;
            int myTime = white ? wtime : btime;
            int myInc = white ? winc : binc;
            int budget = moveTime > 0 ? moveTime : myTime / 30 + myInc * 3 / 4;
            if (moveTime <= 0) budget = Math.Min(budget, myTime / 2);   // never spend more than half the clock
            budget = Math.Max(budget, 1); // 0 means "no limit" in IterativeDeepening
            Move? bestMove = moveSelector.IterativeDeepening(depth, budget).Item2;
            if (bestMove == null) Console.WriteLine("bestmove 0000");
            else
            {
                string promotionLetter = "";
                if ((Flags)bestMove.Value.Flag >= Flags.PromoteQueen)
                {
                    switch ((Flags)bestMove.Value.Flag)
                    {
                        case Flags.PromoteBishop: promotionLetter = "b"; break;
                        case Flags.PromoteBishopCapture: promotionLetter = "b"; break;
                        case Flags.PromoteRook: promotionLetter = "r"; break;
                        case Flags.PromoteRookCapture: promotionLetter = "r"; break;
                        case Flags.PromoteQueen: promotionLetter = "q"; break;
                        case Flags.PromoteQueenCapture: promotionLetter = "q"; break;
                        case Flags.PromoteKnight: promotionLetter = "n"; break;
                        case Flags.PromoteKnightCapture: promotionLetter = "n"; break;
                    }
                }
                Console.WriteLine($"bestmove {(char)('a' + (bestMove.Value.From % 8))}{(bestMove.Value.From / 8) + 1}{(char)('a' + (bestMove.Value.To % 8))}{(bestMove.Value.To / 8) + 1}{promotionLetter}");
            }
            break;
        case "setoption":
            if (parts.Length > 2)
            {
                switch (parts[2])
                {
                    case "Threads": break;
                    case "Hash":
                        hash = int.Parse(parts[4]);
                        moveSelector.TranspositionTable = new TranspositionInfo[long.Parse(parts[4]) * 65536]; 
                        break;
                }
            }
            break;
        default: commandErrorWriter.WriteLine("Invalid UCI input"); break;
    }
}
