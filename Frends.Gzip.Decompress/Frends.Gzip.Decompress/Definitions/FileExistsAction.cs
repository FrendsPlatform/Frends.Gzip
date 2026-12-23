namespace Frends.Gzip.Decompress.Definitions;

/// <summary>
/// Action to be executed when the target file or directory already exists.
/// </summary>
public enum FileExistsAction
{
    /// <summary>
    /// Throw an error and do not create the target.
    /// </summary>
    Throw,

    /// <summary>
    /// Overwrite the target file. When extracting a tarball, the contents are extracted into the existing directory and files with the same name are overwritten.
    /// </summary>
    Overwrite,

    /// <summary>
    /// Rename the new target by appending a number in parentheses before the extension, for example report(1).csv.
    /// </summary>
    Rename,
}
