using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Frends.Gzip.Compress.Attributes;

namespace Frends.Gzip.Compress.Definitions;

/// <summary>
/// Essential parameters.
/// </summary>
public class Input
{
    /// <summary>
    /// Defines whether the task works on files or on bytes in memory.
    /// </summary>
    /// <example>File</example>
    [DefaultValue(InputType.File)]
    public InputType InputType { get; set; } = InputType.File;

    /// <summary>
    /// Full path of the source file or directory. Directories can only be compressed when Options.Tarball is enabled.
    /// </summary>
    /// <example>C:\data\report.csv</example>
    [UIHint(nameof(InputType), "", InputType.File)]
    [RequiredIf(nameof(InputType), InputType.File)]
    [DisplayFormat(DataFormatString = "Text")]
    [DefaultValue("")]
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>
    /// Source data. Note that the whole content is held in memory, so use File mode for large data.
    /// </summary>
    /// <example>#result[ReadFile].Data</example>
    [UIHint(nameof(InputType), "", InputType.Bytes)]
    [RequiredIf(nameof(InputType), InputType.Bytes, AllowEmptyCollection = true)]
    [DisplayFormat(DataFormatString = "Expression")]
    public byte[] SourceBytes { get; set; } = [];

    /// <summary>
    /// Full path of the target file. When empty, the source path with the .gz extension appended is used, or .tar.gz when Options.Tarball is enabled.
    /// </summary>
    /// <example>C:\data\output\report.csv.tar.gz</example>
    [UIHint(nameof(InputType), "", InputType.File)]
    [DisplayFormat(DataFormatString = "Text")]
    [DefaultValue("")]
    public string TargetPath { get; set; } = string.Empty;
}
