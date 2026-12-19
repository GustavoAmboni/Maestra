using System.Text.RegularExpressions;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace Maestro.Policy.Tests;

public static class CommentScanner
{
    static readonly HashSet<string> ExemptExtensions = new(StringComparer.OrdinalIgnoreCase)
    {
        ".md", ".png", ".jpg", ".jpeg", ".gif", ".ico", ".woff", ".woff2",
    };

    static readonly HashSet<string> ExemptNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "LICENSE", "pnpm-lock.yaml", "yarn.lock",
    };

    static readonly Dictionary<string, Func<string, bool>> Scanners = new(StringComparer.OrdinalIgnoreCase)
    {
        [".cs"] = CSharpHasComment,
        [".ts"] = ScriptHasComment,
        [".tsx"] = ScriptHasComment,
        [".js"] = ScriptHasComment,
        [".jsx"] = ScriptHasComment,
        [".json"] = ScriptHasComment,
        [".css"] = StyleHasComment,
        [".html"] = MarkupHasComment,
        [".svelte"] = MarkupHasComment,
        [".vue"] = MarkupHasComment,
        [".csproj"] = XmlHasComment,
        [".slnx"] = XmlHasComment,
        [".props"] = XmlHasComment,
        [".xml"] = XmlHasComment,
        [".svg"] = XmlHasComment,
        [".yml"] = YamlHasComment,
        [".yaml"] = YamlHasComment,
        [".gitignore"] = HashLineHasComment,
        [".gitattributes"] = HashLineHasComment,
    };

    public static bool IsExempt(string path) =>
        ExemptNames.Contains(Path.GetFileName(path)) || ExemptExtensions.Contains(Path.GetExtension(path));

    public static bool IsSupported(string path) => Scanners.ContainsKey(Path.GetExtension(path));

    public static bool HasComment(string path, string content) =>
        Scanners[Path.GetExtension(path)](content.TrimStart('\uFEFF'));

    static bool CSharpHasComment(string content) =>
        CSharpSyntaxTree.ParseText(content).GetRoot().DescendantTrivia(descendIntoTrivia: true).Any(t =>
            t.IsKind(SyntaxKind.SingleLineCommentTrivia)
            || t.IsKind(SyntaxKind.MultiLineCommentTrivia)
            || t.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia)
            || t.IsKind(SyntaxKind.MultiLineDocumentationCommentTrivia)
            || ((t.IsKind(SyntaxKind.DisabledTextTrivia) || t.IsKind(SyntaxKind.PreprocessingMessageTrivia))
                && ScriptHasComment(t.ToString())));

    static bool ScriptHasComment(string content) => CStyleHasComment(content, lineComments: true);

    static bool StyleHasComment(string content) => CStyleHasComment(content, lineComments: false);

    static bool CStyleHasComment(string s, bool lineComments)
    {
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c == '/' && i + 1 < s.Length)
            {
                if (s[i + 1] == '*') return true;
                if (s[i + 1] == '/' && lineComments) return true;
            }
            else if (c == '"' || c == '\'' || (c == '`' && lineComments))
            {
                i = SkipString(s, i, c);
            }
        }
        return false;
    }

    static int SkipString(string s, int start, char quote)
    {
        var i = start + 1;
        while (i < s.Length)
        {
            if (s[i] == '\\') i += 2;
            else if (s[i] == quote) return i;
            else if (s[i] == '\n' && quote != '`') return i;
            else i++;
        }
        return s.Length;
    }

    static bool MarkupHasComment(string content)
    {
        if (content.Contains("<!--", StringComparison.Ordinal)) return true;
        foreach (Match m in Regex.Matches(content, @"<script\b[^>]*>(.*?)</script\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
            if (ScriptHasComment(m.Groups[1].Value)) return true;
        foreach (Match m in Regex.Matches(content, @"<style\b[^>]*>(.*?)</style\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase))
            if (StyleHasComment(m.Groups[1].Value)) return true;
        return false;
    }

    static bool XmlHasComment(string content) => content.Contains("<!--", StringComparison.Ordinal);

    static bool YamlHasComment(string content) =>
        content.Split('\n').Any(YamlLineHasComment);

    static bool YamlLineHasComment(string line)
    {
        char quote = '\0';
        for (var i = 0; i < line.Length; i++)
        {
            var c = line[i];
            var opensHere = i == 0 || char.IsWhiteSpace(line[i - 1]) || "[{,".Contains(line[i - 1]);
            if (quote != '\0')
            {
                if (c == '\\' && quote == '"') i++;
                else if (c == quote) quote = '\0';
            }
            else if ((c == '"' || c == '\'') && opensHere) quote = c;
            else if (c == '#' && opensHere) return true;
        }
        return false;
    }

    static bool HashLineHasComment(string content) =>
        content.Split('\n').Any(l => l.TrimStart().StartsWith('#'));
}
