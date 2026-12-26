namespace Mahjong.Core;

public sealed record FamilyPlayer(string Name, int Pairs = 0, int Bonus = 0, int Streak = 0)
{
    [System.Text.Json.Serialization.JsonIgnore]
    public int Points => Pairs * 10 + Bonus;
}

/// <summary>One shared board, one successful pair per turn. Passing never awards points.</summary>
public sealed class FamilyMatch
{
    public List<FamilyPlayer> Players { get; set; } = [];
    public bool Competitive { get; set; }
    public bool AssistedTurn { get; set; }
    public double TurnStart { get; set; }
    public int Round { get; set; } = 1;
    public int Rounds { get; set; } = 1;
    public int[] Totals { get; set; } = [];
    [System.Text.Json.Serialization.JsonIgnore]
    public int[] Standings => Players.Select((p,i) => p.Points + (Totals.Length == 0 ? 0 : Totals[i])).ToArray();
    public FamilyMatch NextRound()
    {
        if (Round >= Rounds) throw new InvalidOperationException();
        var next = Restart();
        next.Round = Round + 1;
        next.Totals = Standings;
        next.Turn = Round % Players.Count;
        return next;
    }
    public int Turn { get; set; }
    public static FamilyMatch Create(IEnumerable<string> names)
    {
        var match = new FamilyMatch { Players = names.Select(n => new FamilyPlayer(n.Trim())).ToList() };
        if (!match.Valid(0)) throw new ArgumentException("Use two to four distinct names of 1–24 characters.");
        return match;
    }
    public bool Valid(int removedPairs) => Players is { Count: >= 2 and <= 4 } && Turn >= 0 && Turn < Players.Count
        && Rounds is 1 or 3 or 5 && Round >= 1 && Round <= Rounds && GameTime.Valid(TurnStart)
        && Totals != null && (Round == 1 ? Totals.Length == 0 : Totals.Length == Players.Count && Totals.All(x => x is >= 0 and <= 10000))
        && Players.All(p => p != null && ValidName(p.Name) && p.Pairs is >= 0 and <= 72 && p.Bonus >= 0 && p.Bonus <= p.Pairs * 13 && p.Streak >= 0 && p.Streak <= p.Pairs)
        && Players.Select(p => p.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() == Players.Count
        && Players.Sum(p => p.Pairs) == removedPairs;
    public static bool ValidName(string? name) => !string.IsNullOrWhiteSpace(name) && name == name.Trim()
        && name.Length <= 24 && !name.Any(char.IsControl);
    public void AwardPair(int unlocked = 0, double seconds = 0)
    {
        int bonus = Competitive && !AssistedTurn ? 2 + Math.Min(5, unlocked) + (seconds - TurnStart <= 10 ? 3 : 0) : 0;
        var player = Players[Turn];
        int streak = Competitive && !AssistedTurn ? player.Streak + 1 : 0;
        Players[Turn] = player with { Pairs = player.Pairs + 1, Bonus = player.Bonus + bonus + (streak >= 3 ? 3 : 0), Streak = streak };
        TurnStart = seconds;
        Advance();
    }
    public void Pass()
    {
        Players[Turn] = Players[Turn] with { Streak = 0 };
        Advance();
    }
    void Advance() { AssistedTurn = false; Turn = (Turn + 1) % Players.Count; }
    public FamilyMatch Restart()
    {
        var next = Create(Players.Select(p => p.Name));
        next.Competitive = Competitive; next.Rounds = Rounds;
        return next;
    }
    [System.Text.Json.Serialization.JsonIgnore]
    public IEnumerable<FamilyPlayer> Winners => Players.Where(p => p.Pairs == Players.Max(x => x.Pairs));
}
