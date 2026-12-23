using System.Formats.Tar;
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
    public async Task File_TarballOption_ShouldTarSourceFileBeforeGzipCompression()
    {
        var source = WriteSource("report.csv", "a,b,c");

        var result = await Gzip.Compress(
            FileInput(source),
            new Options { Tarball = true },
            CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(source + ".tar.gz"));
        using var archiveStream = new MemoryStream(DecompressBytes(await File.ReadAllBytesAsync(result.Path)));
        using var reader = new TarReader(archiveStream);
        var entry = reader.GetNextEntry();

        Assert.That(entry.Name, Is.EqualTo("report.csv"));
        using var contentReader = new StreamReader(entry.DataStream, Encoding.UTF8);
        Assert.That(contentReader.ReadToEnd(), Is.EqualTo("a,b,c"));
    }

    [Test]
    public async Task Directory_TarballOption_ShouldIncludeRootAndNestedFiles()
    {
        var source = Path.Combine(TestDir, "input");
        Directory.CreateDirectory(Path.Combine(source, "nested"));
        await File.WriteAllTextAsync(Path.Combine(source, "nested", "data.txt"), "directory data");
        await Assert.ThrowsAsync<ArgumentException>(async () => await Gzip.Compress(
            FileInput(source),
            new Options(),
            CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await Gzip.Compress(
            FileInput(source, Path.Combine(source, "archive.tar.gz")),
            new Options { Tarball = true },
            CancellationToken.None));

        var result = await Gzip.Compress(
            FileInput(source),
            new Options { Tarball = true },
            CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(source + ".tar.gz"));
        using var archiveStream = new MemoryStream(DecompressBytes(await File.ReadAllBytesAsync(result.Path)));
        using var reader = new TarReader(archiveStream);
        var entries = new List<TarEntry>();
        TarEntry entry;
        while ((entry = reader.GetNextEntry()) != null)
            entries.Add(entry);

        Assert.That(entries.Select(e => e.Name), Is.EquivalentTo(new[]
        {
            "input",
            "input/nested",
            "input/nested/data.txt",
        }));
        using var contentReader = new StreamReader(
            entries.Single(e => e.Name == "input/nested/data.txt").DataStream,
            Encoding.UTF8);
        Assert.That(contentReader.ReadToEnd(), Is.EqualTo("directory data"));
    }

    [Test]
    public async Task File_ShouldDeleteSourceWhenRequested()
    {
        var source = WriteSource("delete.txt", "data");

        var result = await Gzip.Compress(
            FileInput(source),
            new Options { DeleteSource = true },
            CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(File.Exists(source), Is.False);
        Assert.That(File.Exists(result.Path), Is.True);
    }

    [Test]
    public async Task File_ShouldCompressEmptyContent()
    {
        var source = WriteSource("empty.txt", string.Empty);

        var result = await Gzip.Compress(FileInput(source), new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        var compressed = await File.ReadAllBytesAsync(result.Path);
        Assert.That(compressed.Length, Is.GreaterThan(0));
        Assert.That(DecompressBytes(compressed), Is.Empty);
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
    public void File_TargetViaDirectoryLinkToSource_ShouldThrowAndKeepSource()
    {
        var sourceDirectory = Path.Combine(TestDir, "real");
        Directory.CreateDirectory(sourceDirectory);
        var source = WriteSource(Path.Combine("real", "same.txt"), "keep");
        var aliasDirectory = Path.Combine(TestDir, "alias");
        CreateDirectoryLinkOrIgnore(aliasDirectory, sourceDirectory);

        Assert.ThrowsAsync<ArgumentException>(() => Gzip.Compress(
            FileInput(source, Path.Combine(aliasDirectory, Path.GetFileName(source))),
            new Options
            {
                DeleteSource = true,
                IfTargetFileExists = FileExistsAction.Overwrite,
            },
            CancellationToken.None));

        Assert.That(File.ReadAllText(source), Is.EqualTo("keep"));
    }

    [Test]
    public void Directory_TarballTargetViaDirectoryLink_ShouldThrowAndKeepSource()
    {
        var source = Path.Combine(TestDir, "input");
        Directory.CreateDirectory(source);
        var sourceFile = Path.Combine(source, "data.txt");
        File.WriteAllText(sourceFile, "keep");
        var aliasDirectory = Path.Combine(TestDir, "alias");
        CreateDirectoryLinkOrIgnore(aliasDirectory, source);

        Assert.ThrowsAsync<ArgumentException>(() => Gzip.Compress(
            FileInput(source, Path.Combine(aliasDirectory, "archive.tar.gz")),
            new Options { Tarball = true, DeleteSource = true },
            CancellationToken.None));

        Assert.That(File.ReadAllText(sourceFile), Is.EqualTo("keep"));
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

    [Test]
    public async Task Bytes_ShouldCompressEmptyContent()
    {
        var input = new Input
        {
            InputType = InputType.Bytes,
            SourceBytes = [],
        };

        var result = await Gzip.Compress(input, new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Data.Length, Is.GreaterThan(0));
        Assert.That(DecompressBytes(result.Data), Is.Empty);
    }

    private static void CreateDirectoryLinkOrIgnore(string linkPath, string targetPath)
    {
        try
        {
            Directory.CreateSymbolicLink(linkPath, targetPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
        {
            Assert.Ignore($"Directory symbolic links are unavailable: {ex.Message}");
        }
    }

    private static string Decompress(byte[] data)
    {
        using var reader = new StreamReader(new MemoryStream(DecompressBytes(data)), Encoding.UTF8);
        return reader.ReadToEnd();
    }

    private static byte[] DecompressBytes(byte[] data)
    {
        using var gzip = new GZipStream(new MemoryStream(data), CompressionMode.Decompress);
        using var output = new MemoryStream();
        gzip.CopyTo(output);
        return output.ToArray();
    }
}
