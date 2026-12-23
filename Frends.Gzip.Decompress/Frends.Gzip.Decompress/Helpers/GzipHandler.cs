using System.Formats.Tar;
using System.IO.Compression;
using System.Text;
using Frends.Gzip.Decompress.Definitions;

namespace Frends.Gzip.Decompress.Helpers;

internal static class GzipHandler
{
    internal static async Task<byte[]> DecompressBytes(byte[] source, CancellationToken cancellationToken)
    {
        using var input = new MemoryStream(source);
        await using var gzip = new GZipStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        await gzip.CopyToAsync(output, cancellationToken);
        return output.ToArray();
    }

    /// <summary>
    /// Decompresses the source file and returns the path of the created file, or directory when extracting a tarball.
    /// </summary>
    internal static async Task<string> DecompressFile(Input input, Options options, CancellationToken cancellationToken)
    {
        var source = Path.GetFullPath(input.SourcePath);
        if (!File.Exists(source))
            throw new FileNotFoundException($"Source file not found: {source}", source);

        var target = Path.GetFullPath(
            string.IsNullOrWhiteSpace(input.TargetPath)
                ? GetDefaultTarget(source, options.Tarball)
                : input.TargetPath);

        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Target path must differ from the source path.");

        var directory = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        var targetExists = File.Exists(target) || Directory.Exists(target);
        if (targetExists)
        {
            switch (options.IfTargetFileExists)
            {
                case FileExistsAction.Throw:
                    throw new IOException($"Target already exists: {target}");
                case FileExistsAction.Rename:
                    target = GetUniquePath(target);
                    targetExists = false;
                    break;
            }
        }

        if (options.Tarball)
        {
            await ExtractTarball(source, target, targetExists, directory, cancellationToken);
        }
        else
        {
            await DecompressToFile(
                source,
                target,
                options.IfTargetFileExists == FileExistsAction.Overwrite,
                directory,
                cancellationToken);
        }

        if (options.DeleteSource) File.Delete(source);

        return target;
    }

    private static async Task DecompressToFile(
        string source,
        string target,
        bool overwrite,
        string directory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(target))
            throw new ArgumentException("Target path cannot be null or empty", nameof(target));

        if (Directory.Exists(target))
            throw new IOException($"Target path is a directory: {target}");

        // Written to a temporary file first so a failure never leaves a partial or clobbered target.
        var temp = Path.Combine(directory ?? string.Empty, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await using (var sourceStream = OpenSource(source))
            await using (var gzip = new GZipStream(sourceStream, CompressionMode.Decompress))
            await using (var tempStream = new FileStream(
                             temp,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             81920,
                             true))
            {
                await gzip.CopyToAsync(tempStream, cancellationToken);
            }

            File.Move(temp, target, overwrite);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }
    }

    private static async Task ExtractTarball(
        string source,
        string target,
        bool targetExists,
        string directory,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(target))
            throw new ArgumentException("Target path cannot be null or empty", nameof(target));
        if (File.Exists(target))
            throw new IOException($"Target path is a file: {target}");

        await EnsureIsTarball(source, cancellationToken);

        // Overwrite into an existing directory merges the archive into it.
        if (targetExists)
        {
            await ExtractTo(source, target, true, cancellationToken);
            return;
        }

        // Extracted to a temporary directory first so a failure never leaves a partial target.
        var temp = Path.Combine(directory ?? string.Empty, $".{Guid.NewGuid():N}.tmp");
        try
        {
            await ExtractTo(source, temp, false, cancellationToken);
            Directory.Move(temp, target);
        }
        catch
        {
            if (Directory.Exists(temp)) Directory.Delete(temp, true);
            throw;
        }
    }

    private static async Task EnsureIsTarball(string source, CancellationToken cancellationToken)
    {
        const int blockSize = 512;
        var header = new byte[blockSize];
        int read;
        try
        {
            await using var sourceStream = OpenSource(source);
            await using var gzip = new GZipStream(sourceStream, CompressionMode.Decompress);
            read = await gzip.ReadAtLeastAsync(header, blockSize, false, cancellationToken);
        }
        catch (InvalidDataException ex)
        {
            throw new InvalidDataException($"Source file is not a valid gzip file: {source}", ex);
        }

        if (read == blockSize && (header.All(b => b == 0) || HasValidTarChecksum(header))) return;

        throw new InvalidDataException(
            $"Source file does not contain a tar archive: {source}. Disable Options.Tarball to decompress it as a regular file.");
    }

    // The header checksum is the sum of all header bytes, with the checksum field itself counted as spaces.
    private static bool HasValidTarChecksum(byte[] header)
    {
        const int checksumOffset = 148;
        const int checksumLength = 8;
        var field = Encoding.ASCII.GetString(header, checksumOffset, checksumLength).Trim('\0', ' ');
        if (field.Length == 0 || field.Any(c => c < '0' || c > '7')) return false;

        var expected = Convert.ToInt32(field, 8);
        var actual = header
            .Select((t, i) => (int)(i is >= checksumOffset and < checksumOffset + checksumLength ? ' ' : t)).Sum();

        return actual == expected;
    }

    // TarFile guards against entries that would be extracted outside the destination directory.
    private static async Task ExtractTo(
        string source,
        string destination,
        bool overwrite,
        CancellationToken cancellationToken)
    {
        await using var sourceStream = OpenSource(source);
        await using var gzip = new GZipStream(sourceStream, CompressionMode.Decompress);
        Directory.CreateDirectory(destination);
        await TarFile.ExtractToDirectoryAsync(gzip, destination, overwrite, cancellationToken);
    }

    private static FileStream OpenSource(string source) => new(
        source,
        FileMode.Open,
        FileAccess.Read,
        FileShare.Read,
        81920,
        true);

    private static string GetDefaultTarget(string source, bool tarball)
    {
        var extensions = tarball ? new[] { ".tar.gz", ".tgz", ".gz" } : new[] { ".gz" };
        foreach (var extension in extensions)
        {
            if (source.Length > extension.Length && source.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                return source[..^extension.Length];
        }

        throw new ArgumentException(
            "Target path must be provided when the source file does not have the .gz extension.");
    }

    // Number is inserted before all extensions, e.g. report.csv -> report(1).csv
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
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
        }

        throw new Exception("Could not find unique path");
    }
}
