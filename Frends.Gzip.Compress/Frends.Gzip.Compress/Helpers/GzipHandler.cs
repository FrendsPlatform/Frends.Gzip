using System.IO.Compression;
using Frends.Gzip.Compress.Definitions;

namespace Frends.Gzip.Compress.Helpers;

internal static class GzipHandler
{
    internal static async Task<byte[]> CompressBytes(byte[] source, CancellationToken cancellationToken)
    {
        using var output = new MemoryStream();
        await using (var gzip = new GZipStream(output, CompressionLevel.Optimal, true))
        {
            await gzip.WriteAsync(source, cancellationToken);
        }

        return output.ToArray();
    }

    /// <summary>
    /// Compresses the source file and returns the path of the created file.
    /// </summary>
    internal static async Task<string> CompressFile(Input input, Options options, CancellationToken cancellationToken)
    {
        var source = Path.GetFullPath(input.SourceFile);
        if (!File.Exists(source))
            throw new FileNotFoundException($"Source file not found: {source}", source);

        var target = Path.GetFullPath(string.IsNullOrWhiteSpace(input.TargetFile) ? source + ".gz" : input.TargetFile);

        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Target file must differ from the source file.");

        var directory = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        if (File.Exists(target))
        {
            switch (options.IfTargetFileExists)
            {
                case FileExistsAction.Throw:
                    throw new IOException($"Target file already exists: {target}");
                case FileExistsAction.Rename:
                    target = GetUniquePath(target);
                    break;
            }
        }

        // Written to a temporary file first so a failure never leaves a partial or clobbered target.
        var temp = Path.Combine(directory ?? string.Empty, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var sourceStream = new FileStream(
                             source,
                             FileMode.Open,
                             FileAccess.Read,
                             FileShare.Read,
                             81920,
                             true))
            await using (var tempStream = new FileStream(
                             temp,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             81920,
                             true))
            await using (var gzip = new GZipStream(tempStream, CompressionLevel.Optimal))
            {
                await sourceStream.CopyToAsync(gzip, cancellationToken);
            }

            File.Move(temp, target, options.IfTargetFileExists == FileExistsAction.Overwrite);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }

        if (options.DeleteSourceFile) File.Delete(source);

        return target;
    }

    // Number is inserted before all extensions, e.g. report.csv.gz -> report(1).csv.gz
    private static string GetUniquePath(string path)
    {
        var directory = Path.GetDirectoryName(path) ?? string.Empty;
        var fileName = Path.GetFileName(path);
        var dot = fileName.IndexOf('.', 1);
        var baseName = dot < 0 ? fileName : fileName[..dot];
        var extensions = dot < 0 ? string.Empty : fileName[dot..];

        for (var i = 1; i < int.MaxValue; i++)
        {
            var candidate = Path.Combine(directory, $"{baseName}({i}){extensions}");
            if (!File.Exists(candidate)) return candidate;
        }

        throw new Exception("Could not find unique path");
    }
}
