using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Frends.Gzip.Decompress.Definitions;
using ICSharpCode.SharpZipLib.GZip;
using NUnit.Framework;

namespace Frends.Gzip.Decompress.Tests;

[TestFixture]
internal class FunctionalTests : TestBase
{
    [Test]
    public async Task File_ShouldDecompressToDefaultTarget()
    {
        var source = WriteGzip("report.csv.gz", "a,b,c\n1,2,3\n");

        var result = await Gzip.Decompress(FileInput(source), new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(Path.Combine(TestDir, "report.csv")));
        Assert.That(result.Data, Is.Null);
        Assert.That(result.Error, Is.Null);
        Assert.That(await File.ReadAllTextAsync(result.Path), Is.EqualTo("a,b,c\n1,2,3\n"));
        Assert.That(File.Exists(source), Is.True);
    }

    [Test]
    public async Task File_ShouldDecompressLargeContentToCustomTarget()
    {
        var content = string.Concat(Enumerable.Repeat("lorem ipsum dolor sit amet\n", 200_000));
        var source = WriteGzip("big.gz", content);
        var target = Path.Combine(TestDir, "nested", "dir", "out.txt");

        var result = await Gzip.Decompress(FileInput(source, target), new Options(), CancellationToken.None);

        Assert.That(result.Path, Is.EqualTo(target));
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo(content));
    }

    [Test]
    public async Task File_DeleteSource_ShouldRemoveSourceFile()
    {
        var source = WriteGzip("report.csv.gz", "data");

        var result = await Gzip.Decompress(
            FileInput(source),
            new Options { DeleteSource = true },
            CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(File.Exists(source), Is.False);
        Assert.That(File.Exists(result.Path), Is.True);
    }

    [Test]
    public async Task File_IfTargetFileExists_ShouldThrowOverwriteOrRename()
    {
        var source = WriteGzip("report.csv.gz", "new");
        var target = Path.Combine(TestDir, "report.csv");
        await File.WriteAllTextAsync(target, "old");

        var failed = await Gzip.Decompress(
            FileInput(source),
            new Options { ThrowErrorOnFailure = false },
            CancellationToken.None);
        Assert.That(failed.Success, Is.False);
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo("old"));

        var renamed = await Gzip.Decompress(
            FileInput(source),
            new Options { IfTargetFileExists = FileExistsAction.Rename },
            CancellationToken.None);
        Assert.That(renamed.Path, Is.EqualTo(Path.Combine(TestDir, "report(1).csv")));
        Assert.That(await File.ReadAllTextAsync(renamed.Path), Is.EqualTo("new"));
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo("old"));

        var overwritten = await Gzip.Decompress(
            FileInput(source),
            new Options { IfTargetFileExists = FileExistsAction.Overwrite },
            CancellationToken.None);
        Assert.That(overwritten.Path, Is.EqualTo(target));
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo("new"));
        Assert.That(Directory.GetFiles(TestDir, ".*.tmp"), Is.Empty);
    }

    [Test]
    public async Task File_InvalidPaths_ShouldThrow()
    {
        var notGzip = Path.Combine(TestDir, "plain.txt");
        await File.WriteAllTextAsync(notGzip, "plain");
        var corrupt = Path.Combine(TestDir, "corrupt.gz");
        await File.WriteAllTextAsync(corrupt, "not gzip data");

        await Assert.ThrowsAsync<FileNotFoundException>(async () => await Gzip.Decompress(
            FileInput(Path.Combine(TestDir, "missing.gz")),
            new Options(),
            CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await Gzip.Decompress(
            FileInput(notGzip),
            new Options(),
            CancellationToken.None));
        await Assert.ThrowsAsync<ArgumentException>(async () => await Gzip.Decompress(
            FileInput(corrupt, corrupt),
            new Options(),
            CancellationToken.None));
        await Assert.ThrowsAsync<GZipException>(async () => await Gzip.Decompress(
            FileInput(corrupt, Path.Combine(TestDir, "out.txt")),
            new Options(),
            CancellationToken.None));
        Assert.That(File.Exists(Path.Combine(TestDir, "out.txt")), Is.False);
        Assert.That(Directory.GetFiles(TestDir, ".*.tmp"), Is.Empty);
    }

    [Test]
    public async Task File_Tarball_ShouldExtractDirectoryStructure()
    {
        var source = Path.Combine(TestDir, "input.tar.gz");
        WriteTarGz(source, ("input/", null), ("input/nested/data.txt", "directory data"));

        var result = await Gzip.Decompress(FileInput(source), new Options { Tarball = true }, CancellationToken.None);

        Assert.That(result.Path, Is.EqualTo(Path.Combine(TestDir, "input")));
        Assert.That(
            await File.ReadAllTextAsync(Path.Combine(result.Path, "input", "nested", "data.txt")),
            Is.EqualTo("directory data"));
    }

    [Test]
    public async Task File_Tarball_ShouldExtractTwoFilesToTargetDirectory()
    {
        var source = Path.Combine(TestDir, "dir.tar.gz");
        WriteTarGz(source, ("file1.txt", "first"), ("file2.txt", "second"));

        var result = await Gzip.Decompress(FileInput(source), new Options { Tarball = true }, CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(Path.Combine(TestDir, "dir")));
        Assert.That(
            Directory.GetFileSystemEntries(result.Path).Select(Path.GetFileName)
                .OrderBy(n => n, StringComparer.InvariantCulture),
            Is.EqualTo(["file1.txt", "file2.txt"]));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(result.Path, "file1.txt")), Is.EqualTo("first"));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(result.Path, "file2.txt")), Is.EqualTo("second"));
    }

    [Test]
    public async Task File_TarGzWithoutTarball_ShouldProduceTarFile()
    {
        var source = Path.Combine(TestDir, "dir.tar.gz");
        WriteTarGz(source, ("file1.txt", "first"), ("file2.txt", "second"));

        var result = await Gzip.Decompress(FileInput(source), new Options(), CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.EqualTo(Path.Combine(TestDir, "dir.tar")));
        Assert.That(File.Exists(result.Path), Is.True);
        await using var reader = new TarReader(File.OpenRead(result.Path));
        var names = new List<string>();
        while (await reader.GetNextEntryAsync() is { } entry)
            names.Add(entry.Name);
        Assert.That(names, Is.EqualTo(["file1.txt", "file2.txt"]));
    }

    [Test]
    public async Task File_Tarball_IfTargetExists_ShouldThrowRenameOrOverwrite()
    {
        var source = Path.Combine(TestDir, "archive.tar.gz");
        WriteTarGz(source, ("report.csv", "new"));
        var target = Path.Combine(TestDir, "archive");
        Directory.CreateDirectory(target);
        await File.WriteAllTextAsync(Path.Combine(target, "keep.txt"), "keep");
        await File.WriteAllTextAsync(Path.Combine(target, "report.csv"), "old");

        await Assert.ThrowsAsync<IOException>(async () => await Gzip.Decompress(
            FileInput(source),
            new Options { Tarball = true },
            CancellationToken.None));

        var renamed = await Gzip.Decompress(
            FileInput(source),
            new Options
            {
                Tarball = true,
                IfTargetFileExists = FileExistsAction.Rename,
            },
            CancellationToken.None);
        Assert.That(renamed.Path, Is.EqualTo(Path.Combine(TestDir, "archive(1)")));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(renamed.Path, "report.csv")), Is.EqualTo("new"));

        var overwritten = await Gzip.Decompress(
            FileInput(source),
            new Options
            {
                Tarball = true,
                IfTargetFileExists = FileExistsAction.Overwrite,
            },
            CancellationToken.None);
        Assert.That(overwritten.Path, Is.EqualTo(target));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(target, "report.csv")), Is.EqualTo("new"));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(target, "keep.txt")), Is.EqualTo("keep"));
    }

    [Test]
    public async Task File_Tarball_TargetWithTrailingSeparator_ShouldUseDirectoryTarget()
    {
        var source = Path.Combine(TestDir, "archive.tar.gz");
        WriteTarGz(source, ("a.txt", "data"));
        var target = Path.Combine(TestDir, "new-target") + Path.DirectorySeparatorChar;

        var result = await Gzip.Decompress(
            FileInput(source, target),
            new Options { Tarball = true },
            CancellationToken.None);

        Assert.That(result.Path, Is.EqualTo(Path.Combine(TestDir, "new-target")));
        Assert.That(await File.ReadAllTextAsync(Path.Combine(result.Path, "a.txt")), Is.EqualTo("data"));
    }

    [Test]
    public async Task File_Tarball_WithSymbolicLink_ShouldFailBeforeExtraction()
    {
        var source = Path.Combine(TestDir, "linked.tar.gz");
        await using (var file = File.Create(source))
        await using (var gzip = new GZipStream(file, CompressionLevel.Optimal))
        await using (var writer = new TarWriter(gzip))
        {
            await writer.WriteEntryAsync(new PaxTarEntry(TarEntryType.SymbolicLink, "first") { LinkName = "second" });
            await writer.WriteEntryAsync(
                new PaxTarEntry(TarEntryType.SymbolicLink, "second") { LinkName = "../outside" });
        }

        var target = Path.Combine(TestDir, "target");
        var result = await Gzip.Decompress(
            FileInput(source, target),
            new Options
            {
                Tarball = true,
                ThrowErrorOnFailure = false,
            },
            CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(Directory.Exists(target), Is.False);
    }

    [Test]
    public async Task File_Tarball_OverwriteWithExistingSymbolicLink_ShouldFailBeforeMerge()
    {
        var source = Path.Combine(TestDir, "archive.tar.gz");
        WriteTarGz(source, ("linked/escape.txt", "outside"));
        var target = Path.Combine(TestDir, "target");
        var outside = Path.Combine(TestDir, "outside");
        Directory.CreateDirectory(target);
        Directory.CreateDirectory(outside);
        var link = Path.Combine(target, "linked");
        try
        {
            Directory.CreateSymbolicLink(link, outside);
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException or PlatformNotSupportedException)
        {
            Assert.Ignore($"Creating a directory symbolic link is not supported: {ex.Message}");
        }

        var result = await Gzip.Decompress(
            FileInput(source, target),
            new Options
            {
                Tarball = true,
                IfTargetFileExists = FileExistsAction.Overwrite,
                ThrowErrorOnFailure = false,
            },
            CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(File.Exists(Path.Combine(outside, "escape.txt")), Is.False);
    }

    [Test]
    public async Task File_Tarball_NotATar_ShouldFailAndCleanUp()
    {
        var source = Path.Combine(TestDir, "plain.gz");
        await File.WriteAllBytesAsync(source, Compress(Encoding.UTF8.GetBytes(new string('x', 2000))));

        var result = await Gzip.Decompress(
            FileInput(source, Path.Combine(TestDir, "out")),
            new Options
            {
                Tarball = true,
                ThrowErrorOnFailure = false,
            },
            CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(result.Error.Message, Does.Contain("does not contain a tar archive"));
        Assert.That(Directory.Exists(Path.Combine(TestDir, "out")), Is.False);
        Assert.That(Directory.GetFileSystemEntries(TestDir), Has.Length.EqualTo(1));
    }

    [Test]
    public async Task File_Tarball_DeleteSource_ShouldRemoveSourceFile()
    {
        var source = Path.Combine(TestDir, "archive.tgz");
        WriteTarGz(source, ("a.txt", "a"));

        await Gzip.Decompress(
            FileInput(source),
            new Options
            {
                Tarball = true,
                DeleteSource = true,
            },
            CancellationToken.None);

        Assert.That(File.Exists(source), Is.False);
        Assert.That(File.Exists(Path.Combine(TestDir, "archive", "a.txt")), Is.True);
    }

    [Test]
    public async Task Bytes_TruncatedInput_ShouldFail()
    {
        var compressed = Compress(Encoding.UTF8.GetBytes(string.Concat(Enumerable.Repeat("hello gzip\n", 5000))));

        foreach (var cut in new[] { 1, 8, compressed.Length / 2 })
        {
            var input = new Input
            {
                InputType = InputType.Bytes,
                SourceBytes = compressed[..^cut],
            };

            var result = await Gzip.Decompress(
                input,
                new Options { ThrowErrorOnFailure = false },
                CancellationToken.None);

            Assert.That(result.Success, Is.False, $"Cut of {cut} bytes should fail");
            Assert.That(result.Data, Is.Null);
        }
    }

    [Test]
    public async Task Bytes_ConcatenatedMembers_ShouldDecompressAll()
    {
        var input = new Input
        {
            InputType = InputType.Bytes,
            SourceBytes = [.. Compress("first,"u8.ToArray()), .. Compress("second"u8.ToArray())],
        };

        var result = await Gzip.Decompress(input, new Options(), CancellationToken.None);

        Assert.That(Encoding.UTF8.GetString(result.Data), Is.EqualTo("first,second"));
    }

    [Test]
    public async Task File_TruncatedInput_ShouldKeepExistingTargetAndSource()
    {
        var source = WriteGzip("report.csv.gz", string.Concat(Enumerable.Repeat("a,b,c\n", 100_000)));
        var bytes = await File.ReadAllBytesAsync(source);
        await File.WriteAllBytesAsync(source, bytes[..^8]);
        var target = Path.Combine(TestDir, "report.csv");
        await File.WriteAllTextAsync(target, "old");

        var result = await Gzip.Decompress(
            FileInput(source),
            new Options
            {
                IfTargetFileExists = FileExistsAction.Overwrite,
                DeleteSource = true,
                ThrowErrorOnFailure = false,
            },
            CancellationToken.None);

        Assert.That(result.Success, Is.False);
        Assert.That(await File.ReadAllTextAsync(target), Is.EqualTo("old"));
        Assert.That(File.Exists(source), Is.True);
        Assert.That(Directory.GetFiles(TestDir, ".*.tmp"), Is.Empty);
    }

    [Test]
    public async Task File_Tarball_TruncatedInput_ShouldKeepExistingTargetAndSource()
    {
        var source = Path.Combine(TestDir, "archive.tar.gz");
        WriteTarGz(source, ("report.csv", "new"));
        var bytes = await File.ReadAllBytesAsync(source);
        var target = Path.Combine(TestDir, "archive");
        Directory.CreateDirectory(target);
        await File.WriteAllTextAsync(Path.Combine(target, "report.csv"), "old");

        // Cutting only the gzip trailer leaves a complete tar archive, which must still be rejected.
        foreach (var cut in new[] { 8, bytes.Length / 2 })
        {
            await File.WriteAllBytesAsync(source, bytes[..^cut]);

            var result = await Gzip.Decompress(
                FileInput(source),
                new Options
                {
                    Tarball = true,
                    IfTargetFileExists = FileExistsAction.Overwrite,
                    DeleteSource = true,
                    ThrowErrorOnFailure = false,
                },
                CancellationToken.None);

            Assert.That(result.Success, Is.False, $"Cut of {cut} bytes should fail");
            Assert.That(await File.ReadAllTextAsync(Path.Combine(target, "report.csv")), Is.EqualTo("old"));
            Assert.That(File.Exists(source), Is.True);
            Assert.That(Directory.GetFileSystemEntries(TestDir, ".*.tmp"), Is.Empty);
        }
    }

    [Test]
    public async Task Bytes_ShouldDecompressInMemory()
    {
        var input = new Input
        {
            InputType = InputType.Bytes,
            SourceBytes = Compress([.. "hello gzip"u8]),
        };

        var result = await Gzip.Decompress(input, new Options { Tarball = true }, CancellationToken.None);

        Assert.That(result.Success, Is.True);
        Assert.That(result.Path, Is.Null);
        Assert.That(Encoding.UTF8.GetString(result.Data), Is.EqualTo("hello gzip"));
    }
}
