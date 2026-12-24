namespace Maestra.Policy.Tests;

public class RepoFilesTests
{
    [Fact]
    public void Lists_the_policy_files()
    {
        Assert.Contains("AGENTS.md", RepoFiles.Paths);
        Assert.Contains("tests/Maestra.Policy.Tests/RepoFiles.cs", RepoFiles.Paths);
    }
}
