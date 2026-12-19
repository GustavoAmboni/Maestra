namespace Maestro.Policy.Tests;

public class CommentScannerTests
{
    [Theory]
    [InlineData("a.cs", "// x")]
    [InlineData("a.cs", "int a; /* x */")]
    [InlineData("a.cs", "/// <summary>x</summary>\nclass A {}")]
    [InlineData("a.cs", "/** x */\nclass A {}")]
    [InlineData("a.ts", "const a = 1; // x")]
    [InlineData("a.tsx", "const a = 1; /* x */")]
    [InlineData("a.js", "// x")]
    [InlineData("a.jsx", "/* x */")]
    [InlineData("a.json", "{ /* x */ \"a\": 1 }")]
    [InlineData("a.css", "a { color: red; /* x */ }")]
    [InlineData("a.html", "<p>x</p><!-- x -->")]
    [InlineData("a.svelte", "<script>let a = 1; // x</script>")]
    [InlineData("a.vue", "<style>a { color: red; /* x */ }</style>")]
    [InlineData("a.csproj", "<Project><!-- x --></Project>")]
    [InlineData("a.slnx", "<Solution><!-- x --></Solution>")]
    [InlineData("a.yml", "a: 1 # x")]
    [InlineData("a.yaml", "# x\na: 1")]
    [InlineData(".gitignore", "bin/\n# x")]
    [InlineData(".gitattributes", "  # x")]
    [InlineData("A.CS", "// x")]
    [InlineData("a.cs", "#if NEVER\n// hidden\n#endif")]
    [InlineData("a.cs", "#if NEVER\nint a; /* hidden */\n#endif")]
    [InlineData("a.cs", "#pragma warning disable CS0168 // reason\nclass A {}")]
    [InlineData("a.cs", "#region r // x\n#endregion")]
    public void Detects_comment(string path, string content)
    {
        Assert.True(CommentScanner.HasComment(path, content));
    }

    [Theory]
    [InlineData("a.cs", "var u = \"http://x\";")]
    [InlineData("a.cs", "#region r\nclass A {}\n#endregion")]
    [InlineData("a.cs", "var c = '/'; var s = \"/* x */\";")]
    [InlineData("a.cs", "#if NEVER\nint a;\n#endif")]
    [InlineData("a.cs", "#pragma warning disable CS0168\nclass A {}")]
    [InlineData("a.ts", "const u = `http://x`;")]
    [InlineData("a.ts", "const u = 'http://x'; const v = \"//x\";")]
    [InlineData("a.json", "{\"u\":\"http://x\"}")]
    [InlineData("a.css", "a { background: url(\"http://x/y.png\"); }")]
    [InlineData("a.html", "<a href=\"http://x\">y</a>")]
    [InlineData("a.svelte", "<a href=\"//cdn/x\">y</a>")]
    [InlineData("a.vue", "<template><a href=\"//cdn/x\">y</a></template>")]
    [InlineData("a.csproj", "<Project Sdk=\"Microsoft.NET.Sdk\"></Project>")]
    [InlineData("a.yml", "a: \"x # y\"")]
    [InlineData("a.yml", "a: 'x # y'")]
    [InlineData("a.yml", "a: x#y")]
    [InlineData(".gitignore", "bin/")]
    public void Ignores_non_comment(string path, string content)
    {
        Assert.False(CommentScanner.HasComment(path, content));
    }

    [Theory]
    [InlineData("a.cs")]
    [InlineData("a.ts")]
    [InlineData("a.tsx")]
    [InlineData("a.js")]
    [InlineData("a.jsx")]
    [InlineData("a.json")]
    [InlineData("a.css")]
    [InlineData("a.html")]
    [InlineData("a.svelte")]
    [InlineData("a.vue")]
    [InlineData("a.csproj")]
    [InlineData("a.slnx")]
    [InlineData("a.yml")]
    [InlineData("a.yaml")]
    [InlineData(".gitignore")]
    [InlineData(".gitattributes")]
    public void Empty_bom_and_crlf_content_has_no_comment(string path)
    {
        Assert.False(CommentScanner.HasComment(path, ""));
        Assert.False(CommentScanner.HasComment(path, "\uFEFF"));
        Assert.False(CommentScanner.HasComment(path, "\uFEFF\r\n\r\n"));
    }

    [Theory]
    [InlineData("a.cs", "\uFEFF// x")]
    [InlineData("a.ts", "const a = 1;\r\n// x\r\n")]
    [InlineData("a.yml", "a: 1\r\n# x\r\n")]
    [InlineData(".gitignore", "bin/\r\n# x\r\n")]
    public void Detects_comment_with_bom_and_crlf(string path, string content)
    {
        Assert.True(CommentScanner.HasComment(path, content));
    }

    [Theory]
    [InlineData("LICENSE", true)]
    [InlineData("README.md", true)]
    [InlineData("assets/logo.PNG", true)]
    [InlineData("assets/a.woff2", true)]
    [InlineData("pnpm-lock.yaml", true)]
    [InlineData("yarn.lock", true)]
    [InlineData("a.cs", false)]
    [InlineData("a.xyz", false)]
    public void Exempt_files(string path, bool expected)
    {
        Assert.Equal(expected, CommentScanner.IsExempt(path));
    }

    [Theory]
    [InlineData("a.cs", true)]
    [InlineData("a.TS", true)]
    [InlineData(".gitignore", true)]
    [InlineData("sub/.gitattributes", true)]
    [InlineData("a.xyz", false)]
    [InlineData("Dockerfile", false)]
    public void Supported_files(string path, bool expected)
    {
        Assert.Equal(expected, CommentScanner.IsSupported(path));
    }
}
