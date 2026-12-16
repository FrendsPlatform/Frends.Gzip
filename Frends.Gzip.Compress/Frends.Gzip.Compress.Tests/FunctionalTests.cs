using System.IO.Compression;
using System.Text;
using Frends.Gzip.Compress.Definitions;
using NUnit.Framework;

namespace Frends.Gzip.Compress.Tests;

[TestFixture]
internal class FunctionalTests : TestBase
{
    [Test]
    public async Task File_ShouldCompressToDefaultTarget()
    {
        var source = WriteSource("report.csv", "a,b,c\n1,2,3\n");

        var result = await Gzip.Compress(FileInput(source), new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(source + ".gz"));
        Assert.That(result.Data, Is.Null);
        Assert.That(result.Error, Is.Null);
        Assert.That(Decompress(await File.ReadAllBytesAsync(result.Path)), Is.EqualTo("a,b,c\n1,2,3\n"));
        Assert.That(File.Exists(source), Is.True);
    }

    [Test]
    public async Task File_ShouldCompressLargeContentToCustomTarget()
    {
        var content = string.Concat(Enumerable.Repeat("lorem ipsum dolor sit amet\n", 200_000));
        var source = WriteSource("big.txt", content);
        var target = Path.Combine(TestDir, "nested", "dir", "out.gz");

        var result = await Gzip.Compress(FileInput(source, target), new Options(), CancellationToken.None);

        Assert.That(result.Path, Is.EqualTo(target));
        Assert.That(new FileInfo(target).Length, Is.LessThan(new FileInfo(source).Length));
        Assert.That(Decompress(await File.ReadAllBytesAsync(target)), Is.EqualTo(content));
    }

    [Test]
    public async Task File_ShouldDeleteSourceWhenRequested()
    {
        var source = WriteSource("delete.txt", "data");

        var result = await Gzip.Compress(
            FileInput(source),
            new Options { DeleteSourceFile = true },
            CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(File.Exists(source), Is.False);
        Assert.That(File.Exists(result.Path), Is.True);
    }

    [Test]
    public async Task File_ExistingTarget_ThrowShouldFailAndKeepTarget()
    {
        var source = WriteSource("exists.txt", "new");
        var target = WriteSource("exists.txt.gz", "old");
        var options = new Options { IfTargetFileExists = FileExistsAction.Throw };

        var ex = await Assert.ThrowsAsync<IOException>(() => Gzip.Compress(
            FileInput(source),
            options,
            CancellationToken.None));

        Assert.That(ex, Is.Not.Null);
        Assert.That(ex.Message, Does.Contain("already exists"));
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo("old"));
        Assert.That(Directory.GetFiles(TestDir, "*.tmp", SearchOption.AllDirectories), Is.Empty);
    }

    [Test]
    public async Task File_ExistingTarget_OverwriteShouldReplaceTarget()
    {
        var source = WriteSource("over.txt", "new content");
        var target = WriteSource("over.txt.gz", "old");
        var options = new Options { IfTargetFileExists = FileExistsAction.Overwrite };

        var result = await Gzip.Compress(FileInput(source), options, CancellationToken.None);

        Assert.That(result.Path, Is.EqualTo(target));
        Assert.That(Decompress(await File.ReadAllBytesAsync(target)), Is.EqualTo("new content"));
    }

    [Test]
    public async Task File_ExistingTarget_RenameShouldAppendNumberBeforeExtensions()
    {
        var source = WriteSource("report.csv", "x");
        WriteSource("report.csv.gz", "old");
        var options = new Options { IfTargetFileExists = FileExistsAction.Rename };

        var first = await Gzip.Compress(FileInput(source), options, CancellationToken.None);
        var second = await Gzip.Compress(FileInput(source), options, CancellationToken.None);

        Assert.That(Path.GetFileName(first.Path), Is.EqualTo("report(1).csv.gz"));
        Assert.That(Path.GetFileName(second.Path), Is.EqualTo("report(2).csv.gz"));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(TestDir, "report.csv.gz")), Is.EqualTo("old"));
        Assert.That(Decompress(await File.ReadAllBytesAsync(second.Path)), Is.EqualTo("x"));
    }

    [Test]
    public void File_TargetEqualToSource_ShouldThrowAndKeepSource()
    {
        var source = WriteSource("same.txt", "keep");

        Assert.ThrowsAsync<ArgumentException>(() => Gzip.Compress(
            FileInput(source, source),
            new Options(),
            CancellationToken.None));
        Assert.That(File.ReadAllText(source), Is.EqualTo("keep"));
    }

    [Test]
    public async Task Bytes_ShouldCompressInMemory()
    {
        var bytes = "hello gzip hello gzip hello gzip"u8.ToArray();
        var input = new Input
        {
            InputType = InputType.Bytes,
            SourceBytes = bytes,
        };

        var result = await Gzip.Compress(input, new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.Null);
        Assert.That(result.Data[0], Is.EqualTo(0x1f));
        Assert.That(result.Data[1], Is.EqualTo(0x8b));
        Assert.That(Decompress(result.Data), Is.EqualTo("hello gzip hello gzip hello gzip"));
    }

    private static string Decompress(byte[] data)
    {
        using var gzip = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
        using var reader = new StreamReader(gzip, Encoding.UTF8);
        return reader.ReadToEnd();
    }
}
