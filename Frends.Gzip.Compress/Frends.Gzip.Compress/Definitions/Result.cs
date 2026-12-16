namespace Frends.Gzip.Compress.Definitions;

/// <summary>
/// Result of the task.
/// </summary>
public class Result
{
    /// <summary>
    /// Indicates whether the operation succeeded.
    /// </summary>
    /// <example>true</example>
    public bool Success { get; set; }

    /// <summary>
    /// Path of the created file. Set only when InputType is File.
    /// </summary>
    /// <example>C:\data\report.csv.gz</example>
    public string Path { get; set; }

    /// <summary>
    /// Resulting data. Set only when InputType is Bytes.
    /// </summary>
    /// <example>new byte[] { 31, 139, 8, 0 }</example>
    public byte[] Data { get; set; }

    /// <summary>
    /// Error details. Null when the operation succeeded.
    /// </summary>
    /// <example>{ Message = "Source file not found.", AdditionalInfo = null }</example>
    public Error Error { get; set; }
}
