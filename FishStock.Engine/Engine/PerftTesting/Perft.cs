using FishStock.Engine.Bitboards;
using FishStock.Engine.Board;
using FishStock.Engine.Engine.Board;
using FishStock.Engine.Moves;

namespace FishStock.Engine.PerftTesting
{
    /// <summary>
    /// Provides move-generation and perft testing for chess positions.
    /// </summary>
    public class Perft
    {
        public MoveList[] MoveLists { get; set; }
        public LegalMoves Moves { get; set; }
        public Pieces Position { get; set; }
        public Perft(){
            MoveLists = new MoveList[128];
            Moves = new LegalMoves();
            Position = new Pieces();
            for (int i = 0; i < MoveLists.Length; i++)
            {
                MoveLists[i] = new MoveList();
            }

        }
        //Tests if move counts are correct
        public ulong Generate(int depth, int ply)
        {
            //nonbulk case
            //if(depth == 0) return 1;
            
            //bulk case
            if (depth == 1) 
            {
                //Create the final movelist
                Moves.CreateNewMoveList(Position.WhiteToMove, Position, MoveLists[ply]);
                //Return the first count
                return (ulong)MoveLists[ply].LegalMovesCount;
            }
            else
            {
                ulong totalMoveCount = 0;
                //Create a new move list for this depth
                Moves.CreateNewMoveList(Position.WhiteToMove, Position, MoveLists[ply]);
                //Loop through each half-move in MoveLists
                for (int i = 0; i < MoveLists[ply].LegalMovesCount; i++)
                {
                    //Make each move, then add the total and call Generate() again then unmake the move
                    Position.MakeMove((byte)MoveLists[ply].AllMoves[i].From, (byte)MoveLists[ply].AllMoves[i].To, (Globals.Flags)MoveLists[ply].AllMoves[i].Flag);
                    totalMoveCount += Generate(depth - 1, ply + 1);
                    Position.UnmakeMove();
                }
                //Return the full move count after all recursions
                return totalMoveCount;
            }    
        }
    }
}
