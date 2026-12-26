using System.Text.Json;

namespace Mahjong.Core;

public sealed record GameResult(Guid GameId, string Player, DateTimeOffset FinishedAt, string LayoutId,
    string SetId, int TileCount, double Seconds, int Hints, bool ShuffleUsed, int Seed,
    int UndoCount = 0, string? ChallengeDate = null, bool NameConfirmed = true, List<FamilyPlayer>? FamilyPlayers = null, bool Zen = false, int Round = 1, int Rounds = 1, int[]? Standings = null);

public static class ResultStore
{
    public static List<GameResult> Load(string path)
    {
        if (!File.Exists(path)) return [];
        var results = JsonSerializer.Deserialize<List<GameResult>>(Storage.ReadBounded(path, 16 * 1024 * 1024), Storage.Json)
            ?? throw new InvalidDataException("Invalid result history.");
        if (results.Count > 20000 || results.Any(r => r == null || r.GameId == Guid.Empty || r.Player == null || r.Player.Length > 32 || r.Player.Any(char.IsControl)
            || r.TileCount < 2 || !Catalog.Sets.Contains(r.SetId) || r.TileCount != Catalog.CountFor(r.LayoutId)
            || !GameTime.Valid(r.Seconds) || r.Hints < 0 || r.UndoCount < 0 || r.FinishedAt == default
            || r.Rounds is not (1 or 3 or 5) || r.Round < 1 || r.Round > r.Rounds
            || (r.Rounds > 1 && (r.Standings == null || r.Standings.Length != r.FamilyPlayers?.Count || r.Standings.Any(x=>x is < 0 or > 10000)))
            || !GameTime.ValidDate(r.ChallengeDate)
            || (r.FamilyPlayers != null && !new FamilyMatch { Players = r.FamilyPlayers }.Valid(r.TileCount / 2)))
            || results.Select(r => r.GameId).Distinct().Count() != results.Count)
            throw new InvalidDataException("Invalid result history.");
        return results.OrderByDescending(r => r.FinishedAt).ToList();
    }

    public static string? ArchiveOldest(string path)
    {
        var current = Load(path);
        if (current.Count < 2) return null;
        int split = current.Count / 2;
        var archive = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(path))!, "History",
            $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}.json");
        Storage.Atomic(archive,current.Skip(split).ToList(),16 * 1024 * 1024);
        // Keep the original until the archive is readable and the replacement can be committed.
        if (Load(archive).Count != current.Count - split) throw new InvalidDataException();
        Storage.Atomic(path,current.Take(split).ToList(),16 * 1024 * 1024);
        return archive;
    }

    public static GameResult SaveFinished(string path, GameState game, string player, DateTimeOffset? finishedAt = null, bool automatic = false)
    {
        ArgumentNullException.ThrowIfNull(player);
        player = player.Trim();
        if (game.Tiles.Count != 0 || game.GameId == Guid.Empty || !GameTime.Valid(game.Seconds) || game.Hints < 0 || game.UndoCount < 0
            || player.Length > 32 || player.Any(char.IsControl) || game.Initial.Count < 2 || !Catalog.Sets.Contains(game.SetId)
            || game.Initial.Count != Catalog.CountFor(game.LayoutId)
            || (game.CompletedAt is { } date && date == default)
            || !GameTime.ValidDate(game.ChallengeDate)
            || (game.Family != null && !game.Family.Valid(game.Initial.Count / 2))
            || !Generator.Replay(new GameState { Positions = game.Positions, Tiles = new(game.Initial) }, game.InitialSolution))
            throw new InvalidOperationException("Only completed games can be recorded.");
        var results = Load(path);
        var existing = results.SingleOrDefault(r => r.GameId == game.GameId);
        if (existing != null)
        {
            if (automatic || existing.NameConfirmed) return existing;
            var named = existing with { Player = player, NameConfirmed = true };
            results[results.IndexOf(existing)] = named; Storage.Atomic(path, results, 16 * 1024 * 1024); return named;
        }
        if (results.Count >= 20000) throw new InvalidDataException("Result history is full. Export a backup first.");
        var result = new GameResult(game.GameId, player, game.CompletedAt ?? finishedAt ?? DateTimeOffset.UtcNow, game.LayoutId,
            game.SetId, game.Initial.Count, game.Seconds, game.Hints, game.ShuffleUsed, game.Seed, game.UndoCount, game.ChallengeDate,
            !automatic || game.Family != null, game.Family?.Players.ToList(), game.Zen, game.Family?.Round ?? 1, game.Family?.Rounds ?? 1, game.Family?.Rounds > 1 ? game.Family.Standings : null);
        results.Insert(0, result);
        Storage.Atomic(path, results, 16 * 1024 * 1024);
        return result;
    }
}
