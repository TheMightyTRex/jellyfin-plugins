using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Xunit;

namespace Jellyfin.Plugin.PlaybackEndingActions.Tests;

/// <summary>The words people read follow the design system (CONTENT-DESIGN.md): no banned words, no em dashes, no contractions.</summary>
public class WordingTests
{
    private static readonly Regex Banned = new(
        @"\b(see|sees|seen|seeing|look|looks|looked|looking|click|clicks|enable|enabled|disable|disabled|"
        + @"turn (it )?(on|off)|turned (on|off)|switched (on|off)|toggle|typed|above|below|please|just|simply|easy|"
        + @"easily|advanced|drive|drives)\b|\btype (a|an|the|one|your|here|it in)\b|\b(on|off) by default\b",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static readonly Regex Contraction = new(@"\b\w+(n't|'re|'ve|'ll|'d|'m)\b", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private static string Wording(string name) => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "wording", name));

    private static IEnumerable<string> PageTexts()
    {
        var html = Regex.Replace(Wording("configPage.html"), "<style.*?</style>", string.Empty, RegexOptions.Singleline);
        var scripts = Regex.Matches(html, "<script[^>]*>(.*?)</script>", RegexOptions.Singleline).Select(m => m.Groups[1].Value).ToList();
        html = Regex.Replace(html, "<script.*?</script>", string.Empty, RegexOptions.Singleline);
        foreach (Match m in Regex.Matches(html, "\\b(?:aria-label|title|alt|placeholder)=\"([^\"]*)\""))
        {
            yield return m.Groups[1].Value;
        }

        foreach (var line in Regex.Replace(html, "<[^>]+>", "\n").Split('\n'))
        {
            yield return line;
        }

        foreach (var script in scripts)
        {
            foreach (Match m in Regex.Matches(Regex.Replace(script, @"^\s*//.*$", string.Empty, RegexOptions.Multiline), @"'((?:[^'\\\n]|\\.)*)'"))
            {
                if (m.Groups[1].Value.Contains(' ', StringComparison.Ordinal))
                {
                    yield return m.Groups[1].Value;
                }
            }
        }
    }

    [Fact]
    public void ThePageHasNoBannedWords() => Assert.Empty(PageTexts().Where(t => Banned.IsMatch(t)).Select(t => t.Trim()));

    [Fact]
    public void ThePageHasNoContractionsOrEmDashes()
    {
        Assert.Empty(PageTexts().Where(t => Contraction.IsMatch(t.Replace("'s ", " ", StringComparison.Ordinal))).Select(t => t.Trim()));
        Assert.DoesNotContain("\u2014", Wording("configPage.html"));
    }

    [Theory]
    [InlineData("README.md")]
    [InlineData("CHANGELOG.md")]
    public void TheDocumentsHaveNoBannedWordsOrEmDashes(string name)
    {
        var text = Wording(name);
        Assert.DoesNotContain("\u2014", text);
        Assert.Empty(text.Split('\n').Where(l => Banned.IsMatch(l)).Select(l => l.Trim()));
    }

    [Fact]
    public void EveryFieldOnThePageHasALabel()
    {
        var html = Wording("configPage.html");
        foreach (Match m in Regex.Matches(html, "<(?:input|textarea|select)[^>]*\\bid=\"(\\w+)\""))
        {
            var id = m.Groups[1].Value;
            Assert.True(html.Contains($"for=\"{id}\"", StringComparison.Ordinal) || Regex.IsMatch(html, $"<label>\\s*<input[^>]*id=\"{id}\""), $"{id} has no label");
        }
    }

    [Fact]
    public void ResultsAreAnnouncedAndTheTableHasACaption()
    {
        var html = Wording("configPage.html");
        Assert.Contains("role=\"status\" aria-live=\"polite\"", html, StringComparison.Ordinal);
        Assert.Contains("<caption", html, StringComparison.Ordinal);
        Assert.Contains("scope=\"col\"", html, StringComparison.Ordinal);
    }
}
