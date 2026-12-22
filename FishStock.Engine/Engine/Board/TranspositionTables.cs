using FishStock.Engine.Moves;
using System;
using System.Collections.Generic;
using System.Text;

namespace FishStock.Engine.Engine.Board
{
    /// <summary>
    /// Represents cached search information for a chess position.
    /// </summary>
    /// <remarks>Contains the position key, score, move, search depth, and node bound used by transposition
    /// table lookups.</remarks>
    public struct TranspositionInfo
    {
        public ulong Key { get; set; }
        public int Score { get; set; }
        public Move Move { get; set; }
        public byte Depth { get; set; }
        public byte Bound { get; set; }
    }
}

