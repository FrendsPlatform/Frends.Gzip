namespace Frends.Gzip.Decompress.Definitions;

/// <summary>
/// Type of the data the task works on.
/// </summary>
public enum InputType
{
    /// <summary>
    /// Source and target are file paths.
    /// </summary>
    File,

    /// <summary>
    /// Source and target are byte arrays held in memory.
    /// </summary>
    Bytes,
}
