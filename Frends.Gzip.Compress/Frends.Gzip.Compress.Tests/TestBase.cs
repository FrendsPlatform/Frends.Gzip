using Frends.Gzip.Compress.Definitions;
using NUnit.Framework;

namespace Frends.Gzip.Compress.Tests;

internal abstract class TestBase
{
    protected string TestDir { get; private set; }

    [SetUp]
    public void CreateTestDir()
    {
        TestDir = Path.Combine(Path.GetTempPath(), "gzip-compress-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(TestDir);
    }

    [TearDown]
    public void DeleteTestDir()
    {
        if (Directory.Exists(TestDir)) Directory.Delete(TestDir, true);
    }

    protected static Input FileInput(string source, string target = null) => new()
    {
        InputType = InputType.File,
        SourceFile = source,
        TargetFile = target,
    };

    protected string WriteSource(string name, string content)
    {
        var path = Path.Combine(TestDir, name);
        File.WriteAllText(path, content);
        return path;
    }
}
