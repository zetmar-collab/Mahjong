using System.Diagnostics;

namespace Mahjong.Core;

public static class Coaching
{
    public static int FreeCount(GameState game)
    {
        var active = Rules.Active(game);
        return active.Count(p => Rules.Free(p, active));
    }

    public static Pair Strategic(GameState game, IEnumerable<Pair> legal)
    {
        var board = new GameState { Positions = game.Positions, Tiles = new(game.Tiles) };
        return legal.MaxBy(pair =>
        {
            board.Tiles.Remove(pair.A); board.Tiles.Remove(pair.B);
            int score = FreeCount(board) + (Rules.Pairs(board).Count > 0 ? 200 : 0);
            board.Tiles[pair.A] = game.Tiles[pair.A]; board.Tiles[pair.B] = game.Tiles[pair.B];
            return score;
        })!;
    }

    // Only return a move with a complete continuation. Keep the live board untouched.
    public static Pair? Expert(GameState game, int milliseconds = 600)
    {
        var known = game.Solution?.Where(p => p != null && game.Tiles.ContainsKey(p.A) && game.Tiles.ContainsKey(p.B)).ToList();
        if (known?.Count > 0 && Generator.Replay(game, known)) return known[0];
        var board = new GameState { Positions = game.Positions, Tiles = new(game.Tiles) };
        var clock = Stopwatch.StartNew();
        var visited = new HashSet<string>();
        var path = new Stack<Pair>();
        bool Solve()
        {
            if (board.Tiles.Count == 0) return true;
            if (clock.ElapsedMilliseconds >= milliseconds || visited.Count >= 10000 ||
                !visited.Add(string.Join(",", board.Tiles.Keys.Order()))) return false;
            foreach (var p in Rules.Pairs(board))
            {
                if (clock.ElapsedMilliseconds >= milliseconds) return false;
                board.Tiles.Remove(p.A); board.Tiles.Remove(p.B);
                path.Push(p);
                if (Solve()) return true;
                path.Pop();
                board.Tiles[p.A] = game.Tiles[p.A]; board.Tiles[p.B] = game.Tiles[p.B];
            }
            return false;
        }
        return Solve() ? path.LastOrDefault() : null;
    }
}