namespace Maestro.Policy.Tests;

public class RepoFilesTests
{
    [Fact]
    public void Lists_the_policy_files()
    {
        Assert.Contains("AGENTS.md", RepoFiles.Paths);
        Assert.Contains("tests/Maestro.Policy.Tests/RepoFiles.cs", RepoFiles.Paths);
    }
}
