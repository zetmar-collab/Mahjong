namespace Mahjong.Core;

public static class Workshop
{
    // One bit per cell. The layout travels with the deal code, history and saved game.
    public static string Encode(IEnumerable<int> selected)
    {
        byte[] bytes = new byte[12];
        foreach (var index in selected)
        {
            if (index is < 0 or >= 96) throw new ArgumentOutOfRangeException(nameof(selected));
            bytes[index/8] |= (byte)(1 << (index%8));
        }
        return "grid-" + Convert.ToHexString(bytes);
    }
    public static Layout? Decode(string? id)
    {
        if (id?.Length != 29 || !id.StartsWith("grid-", StringComparison.Ordinal) ||
            !id.AsSpan(5).ContainsOnlyHex()) return null;
        var bytes = Convert.FromHexString(id[5..]);
        var positions = new List<Position>();
        for (int i=0;i<96;i++)
            if ((bytes[i/8] & (1 << (i%8))) != 0)
                positions.Add(new(positions.Count, i%12*2, i/12*2, 0));
        return positions.Count >= 2 && positions.Count%2 == 0 ? new(id,positions.Count,positions) : null;
    }
    static bool ContainsOnlyHex(this ReadOnlySpan<char> chars)
    {
        foreach (var c in chars) if (!char.IsAsciiHexDigitUpper(c)) return false;
        return true;
    }
}