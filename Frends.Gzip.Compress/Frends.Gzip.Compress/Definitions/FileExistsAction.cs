namespace Frends.Gzip.Compress.Definitions;

/// <summary>
/// Action to be executed when the target file already exists.
/// </summary>
public enum FileExistsAction
{
    /// <summary>
    /// Throw an error and do not create the target file.
    /// </summary>
    Throw,

    /// <summary>
    /// Overwrite the target file.
    /// </summary>
    Overwrite,

    /// <summary>
    /// Rename the new file by appending a number in parentheses before the extension, for example report(1).csv.gz.
    /// </summary>
    Rename,
}
