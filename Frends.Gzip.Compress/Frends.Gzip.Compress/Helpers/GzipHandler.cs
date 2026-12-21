using System.Formats.Tar;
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
    /// Compresses the source path and returns the path of the created file.
    /// </summary>
    internal static async Task<string> CompressFile(Input input, Options options, CancellationToken cancellationToken)
    {
        var source = Path.GetFullPath(input.SourcePath);
        var sourceIsFile = File.Exists(source);
        var sourceIsDirectory = Directory.Exists(source);
        if (!sourceIsFile && !sourceIsDirectory)
            throw new FileNotFoundException($"Source file or directory not found: {source}", source);
        if (sourceIsDirectory && !options.Tarball)
            throw new ArgumentException("Source path is a directory. Enable Tarball to compress directories.");

        var target = Path.GetFullPath(
            string.IsNullOrWhiteSpace(input.TargetPath)
                ? source + (options.Tarball ? ".tar.gz" : ".gz")
                : input.TargetPath);

        if (string.Equals(source, target, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException("Target path must differ from the source path.");

        if (sourceIsDirectory && IsSameOrChildPath(source, target))
            throw new ArgumentException("Target path cannot be inside the source directory when creating a tarball.");

        var directory = Path.GetDirectoryName(target);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        if (File.Exists(target) || Directory.Exists(target))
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
            await using (var tempStream = new FileStream(
                             temp,
                             FileMode.CreateNew,
                             FileAccess.Write,
                             FileShare.None,
                             81920,
                             true))
            await using (var gzip = new GZipStream(tempStream, CompressionLevel.Optimal))
            {
                if (options.Tarball)
                {
                    await WriteTarballAsync(source, sourceIsFile, gzip, cancellationToken);
                }
                else
                {
                    await using var sourceStream = new FileStream(
                        source,
                        FileMode.Open,
                        FileAccess.Read,
                        FileShare.Read,
                        81920,
                        true);
                    await sourceStream.CopyToAsync(gzip, cancellationToken);
                }
            }

            File.Move(temp, target, options.IfTargetFileExists == FileExistsAction.Overwrite);
        }
        catch
        {
            if (File.Exists(temp)) File.Delete(temp);
            throw;
        }

        if (options.DeleteSource)
        {
            if (sourceIsDirectory)
                Directory.Delete(source, true);
            else
                File.Delete(source);
        }

        return target;
    }

    private static async Task WriteTarballAsync(
        string source,
        bool sourceIsFile,
        Stream destination,
        CancellationToken cancellationToken)
    {
        using var tarWriter = new TarWriter(destination, true);

        if (sourceIsFile)
        {
            await WriteFileEntryAsync(tarWriter, source, Path.GetFileName(source), cancellationToken);
            return;
        }

        if ((File.GetAttributes(source) & FileAttributes.ReparsePoint) != 0)
            throw new IOException($"Symbolic links and reparse points are not supported in tarball sources: {source}");

        var rootName = Path.GetFileName(source.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        if (string.IsNullOrEmpty(rootName))
            throw new ArgumentException("A filesystem root cannot be used as a tarball source.");

        await WriteDirectoryEntryAsync(tarWriter, rootName, cancellationToken);

        var pendingDirectories = new Stack<string>();
        pendingDirectories.Push(source);
        while (pendingDirectories.Count > 0)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var currentDirectory = pendingDirectories.Pop();
            foreach (var path in Directory.EnumerateFileSystemEntries(currentDirectory)
                         .OrderBy(Path.GetFileName, StringComparer.Ordinal))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException($"Symbolic links and reparse points are not supported in tarball sources: {path}");

                var relativePath = Path.GetRelativePath(source, path)
                    .Replace(Path.DirectorySeparatorChar, '/')
                    .Replace(Path.AltDirectorySeparatorChar, '/');
                var entryName = $"{rootName}/{relativePath}";

                if (Directory.Exists(path))
                {
                    await WriteDirectoryEntryAsync(tarWriter, entryName, cancellationToken);
                    pendingDirectories.Push(path);
                }
                else
                {
                    await WriteFileEntryAsync(tarWriter, path, entryName, cancellationToken);
                }
            }
        }
    }

    private static async Task WriteDirectoryEntryAsync(
        TarWriter tarWriter,
        string entryName,
        CancellationToken cancellationToken)
    {
        var entry = new PaxTarEntry(TarEntryType.Directory, entryName);
        await tarWriter.WriteEntryAsync(entry, cancellationToken);
    }

    private static async Task WriteFileEntryAsync(
        TarWriter tarWriter,
        string path,
        string entryName,
        CancellationToken cancellationToken)
    {
        await using var dataStream = new FileStream(
            path,
            FileMode.Open,
            FileAccess.Read,
            FileShare.Read,
            81920,
            true);
        var entry = new PaxTarEntry(TarEntryType.RegularFile, entryName)
        {
            DataStream = dataStream,
        };
        await tarWriter.WriteEntryAsync(entry, cancellationToken);
    }

    private static bool IsSameOrChildPath(string directory, string path)
    {
        var relativePath = Path.GetRelativePath(directory, path);
        return relativePath == "." ||
               (!Path.IsPathRooted(relativePath) &&
                relativePath != ".." &&
                !relativePath.StartsWith($"..{Path.DirectorySeparatorChar}", StringComparison.Ordinal));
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
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
        }

        throw new Exception("Could not find unique path");
    }
}
