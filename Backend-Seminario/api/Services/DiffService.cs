using DiffPlex.DiffBuilder;
using DiffPlex.DiffBuilder.Model;

namespace RedDiff.Api.Services;
public record DiffLine(string Type, string? Text, int? OldLine, int? NewLine);
public interface IDiffService
{
    List<DiffLine> Compare(string oldText, string newText);
}
public class DiffService : IDiffService
{
    public List<DiffLine> Compare(string oldText, string newText)
    {
        var inline = InlineDiffBuilder.Diff(oldText ?? "", newText ?? "");
        var result = new List<DiffLine>();
        int oldLine = 0, newLine = 0;
        foreach (var line in inline.Lines)
        {
            switch (line.Type)
            {
                case ChangeType.Unchanged:
                    oldLine++; newLine++;
                    result.Add(new DiffLine("equal", line.Text, oldLine, newLine));
                    break;
                case ChangeType.Deleted:
                    oldLine++;
                    result.Add(new DiffLine("remove", line.Text, oldLine, null));
                    break;
                case ChangeType.Inserted:
                    newLine++;
                    result.Add(new DiffLine("add", line.Text, null, newLine));
                    break;
                case ChangeType.Modified:
                    // DiffPlex marca modified como remove+add en Inline; ya cubierto
                    break;
            }
        }
        return result;
    }
}
