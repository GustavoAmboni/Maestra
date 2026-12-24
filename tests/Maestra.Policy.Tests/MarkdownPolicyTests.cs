namespace Maestra.Policy.Tests;

public class MarkdownPolicyTests
{
    [Fact]
    public void Only_root_docs_and_community_files_may_be_markdown()
    {
        var allowed = new[]
        {
            "README.md",
            "AGENTS.md",
            "CONTRIBUTING.md",
            "CHANGELOG.md",
            "CODE_OF_CONDUCT.md",
            "SECURITY.md",
            ".github/PULL_REQUEST_TEMPLATE.md",
        };
        var offenders = RepoFiles.Paths
            .Where(p => p.EndsWith(".md", StringComparison.OrdinalIgnoreCase)
                     || p.EndsWith(".markdown", StringComparison.OrdinalIgnoreCase))
            .Where(p => !allowed.Contains(p, StringComparer.Ordinal))
            .ToList();

        Assert.True(offenders.Count == 0, "Markdown files not allowed: " + string.Join(", ", offenders));
    }
}
