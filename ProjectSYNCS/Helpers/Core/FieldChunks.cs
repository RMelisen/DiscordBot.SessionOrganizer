namespace ProjectSYNCS.Helpers;

// An embed field holds 1024 characters: a list that may outgrow one is cut, between lines, into as many
// values as it needs. The caller names them (the first its title, the rest « (suite) »). A single line
// longer than the cap is the caller's bug and is left whole.
public static class FieldChunks
{
    public const int FieldMax = 1024;

    /// <summary>One value of at most <paramref name="max"/>, cut on a line break when there is one so no row shows half, « … » below.</summary>
    public static string Cut(string text, int max)
    {
        if (text.Length <= max) return text;
        var cut = text.LastIndexOf('\n', max - 2);
        return (cut > 0 ? text[..cut] : text[..(max - 2)]) + "\n…";
    }

    public static IReadOnlyList<string> Split(IEnumerable<string> lines, int max = FieldMax)
    {
        var chunks = new List<string>();
        var chunk = new List<string>();
        var length = 0;
        foreach (var line in lines)
        {
            var added = chunk.Count == 0 ? line.Length : length + 1 + line.Length;
            if (chunk.Count > 0 && added > max)
            {
                chunks.Add(string.Join("\n", chunk));
                chunk.Clear();
                added = line.Length;
            }
            chunk.Add(line);
            length = added;
        }
        if (chunk.Count > 0) chunks.Add(string.Join("\n", chunk));
        return chunks;
    }
}
