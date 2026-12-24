namespace Maestra.Policy.Tests;

public class CommentPolicyTests
{
    [Fact]
    public void Source_has_no_comments()
    {
        var offenders = RepoFiles.Paths
            .Where(p => !CommentScanner.IsExempt(p) && CommentScanner.IsSupported(p))
            .Where(p => CommentScanner.HasComment(p, File.ReadAllText(Path.Combine(RepoFiles.Root, p))))
            .ToList();

        Assert.True(offenders.Count == 0, "Files with comments: " + string.Join(", ", offenders));
    }

    [Fact]
    public void Every_file_has_a_known_type()
    {
        var offenders = RepoFiles.Paths
            .Where(p => !CommentScanner.IsExempt(p) && !CommentScanner.IsSupported(p))
            .ToList();

        Assert.True(offenders.Count == 0, "Files with no comment scanner (add one to CommentScanner or exempt them): " + string.Join(", ", offenders));
    }
}
