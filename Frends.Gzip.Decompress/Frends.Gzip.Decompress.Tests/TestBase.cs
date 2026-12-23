using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Frends.Gzip.Decompress.Definitions;
using NUnit.Framework;

namespace Frends.Gzip.Decompress.Tests;

internal abstract class TestBase
{
    protected string TestDir { get; private set; }

    [SetUp]
    public void CreateTestDir()
    {
        TestDir = Path.Combine(Path.GetTempPath(), "gzip-decompress-tests", Guid.NewGuid().ToString("N"));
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
        SourcePath = source,
        TargetPath = target,
    };

    protected static byte[] Compress(byte[] data)
    {
        using var output = new MemoryStream();
        using (var gzip = new GZipStream(output, CompressionLevel.Optimal, true))
            gzip.Write(data);
        return output.ToArray();
    }

    // Entries with null content are written as directories.
    protected static void WriteTarGz(string path, params (string Name, string Content)[] entries)
    {
        using var file = File.Create(path);
        using var gzip = new GZipStream(file, CompressionLevel.Optimal);
        using var writer = new TarWriter(gzip);
        foreach (var (name, content) in entries)
        {
            if (content == null)
            {
                writer.WriteEntry(new PaxTarEntry(TarEntryType.Directory, name.TrimEnd('/')));
                continue;
            }

            writer.WriteEntry(
                new PaxTarEntry(TarEntryType.RegularFile, name)
                {
                    DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)),
                });
        }
    }

    protected string WriteGzip(string name, string content)
    {
        var path = Path.Combine(TestDir, name);
        File.WriteAllBytes(path, Compress(Encoding.UTF8.GetBytes(content)));
        return path;
    }
}
