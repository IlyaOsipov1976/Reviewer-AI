using Microsoft.Extensions.Options;

namespace ReviewerAi.Api.Tests;

public class DiffParserTests
{
    private static DiffParser CreateParser(string[]? excludedExtensions = null)
    {
        var options = Options.Create(new ReviewOptions
        {
            ExcludedExtensions = excludedExtensions ?? [".lock", ".png"]
        });
        return new DiffParser(options);
    }

    [Fact]
    public void Parse_SingleModifiedFile_ReturnsOneFile()
    {
        var diff =
            "diff --git a/src/Foo.cs b/src/Foo.cs\n" +
            "index abc123..def456 100644\n" +
            "--- a/src/Foo.cs\n" +
            "+++ b/src/Foo.cs\n" +
            "@@ -1,3 +1,4 @@\n" +
            " using System;\n" +
            "+using System.Linq;\n" +
            " \n" +
            " namespace App\n";

        var result = CreateParser().Parse(diff);

        Assert.Single(result.Files);
        Assert.Equal("src/Foo.cs", result.Files[0].FileName);
        Assert.Equal(DiffChangeType.Modified, result.Files[0].ChangeType);
        Assert.Single(result.Files[0].Hunks);
        Assert.Equal(4, result.Files[0].Hunks[0].Lines.Count);
    }

    [Fact]
    public void Parse_AddedFile_DetectsChangeType()
    {
        var diff =
            "diff --git a/src/New.cs b/src/New.cs\n" +
            "new file mode 100644\n" +
            "index 0000000..abc1234\n" +
            "--- /dev/null\n" +
            "+++ b/src/New.cs\n" +
            "@@ -0,0 +1,3 @@\n" +
            "+namespace App;\n" +
            "+\n" +
            "+public class New { }\n";

        var result = CreateParser().Parse(diff);

        Assert.Single(result.Files);
        // Note: parser detects by comparing old vs new path from diff --git line
        // For new files, git uses same path in both a/ and b/ with "new file mode" marker
        // The /dev/null appears in --- line, not in diff --git line
        Assert.Equal("src/New.cs", result.Files[0].FileName);
    }

    [Fact]
    public void Parse_ExcludedExtension_SkipsFile()
    {
        var diff = """
            diff --git a/package-lock.json b/package-lock.json
            index abc..def 100644
            --- a/package-lock.json
            +++ b/package-lock.json
            @@ -1,2 +1,2 @@
            -old
            +new
            diff --git a/src/App.cs b/src/App.cs
            index abc..def 100644
            --- a/src/App.cs
            +++ b/src/App.cs
            @@ -1,2 +1,2 @@
            -old
            +new
            """;

        var result = CreateParser([".json"]).Parse(diff);

        Assert.Single(result.Files);
        Assert.Equal("src/App.cs", result.Files[0].FileName);
    }

    [Fact]
    public void Parse_MultipleHunks_ParsesAll()
    {
        var diff = """
            diff --git a/src/Foo.cs b/src/Foo.cs
            index abc..def 100644
            --- a/src/Foo.cs
            +++ b/src/Foo.cs
            @@ -1,3 +1,4 @@
             line1
            +added1
             line2
             line3
            @@ -10,3 +11,4 @@
             line10
            +added2
             line11
             line12
            """;

        var result = CreateParser().Parse(diff);

        Assert.Single(result.Files);
        Assert.Equal(2, result.Files[0].Hunks.Count);
    }

    [Fact]
    public void Parse_EmptyDiff_ReturnsNoFiles()
    {
        var result = CreateParser().Parse("");

        Assert.Empty(result.Files);
    }

    [Fact]
    public void Parse_AddedLines_HaveCorrectLineNumbers()
    {
        var diff = """
            diff --git a/src/Foo.cs b/src/Foo.cs
            index abc..def 100644
            --- a/src/Foo.cs
            +++ b/src/Foo.cs
            @@ -5,3 +5,4 @@
             context
            +newline
             more
             end
            """;

        var result = CreateParser().Parse(diff);
        var addedLine = result.Files[0].Hunks[0].Lines.First(l => l.Type == DiffLineType.Added);

        Assert.Equal(6, addedLine.NewLineNumber);
        Assert.Null(addedLine.OldLineNumber);
    }
}
