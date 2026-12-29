using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using Frends.Gzip.Decompress.Attributes;

namespace Frends.Gzip.Decompress.Definitions;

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
    /// Full path of the gzip file to decompress.
    /// </summary>
    /// <example>C:\data\report.csv.gz</example>
    [UIHint(nameof(InputType), "", InputType.File)]
    [RequiredIf(nameof(InputType), InputType.File)]
    [DisplayFormat(DataFormatString = "Text")]
    [DefaultValue("")]
    public string SourcePath { get; set; } = string.Empty;

    /// <summary>
    /// Gzip compressed data. Note that the whole content is held in memory, so use File mode for large data.
    /// </summary>
    /// <example>#result[ReadFile].Data</example>
    [UIHint(nameof(InputType), "", InputType.Bytes)]
    [RequiredIf(nameof(InputType), InputType.Bytes)]
    [DisplayFormat(DataFormatString = "Expression")]
    public byte[] SourceBytes { get; set; } = [];

    /// <summary>
    /// Full path of the target file, or of the target directory when Options.Tarball is enabled.
    /// When empty, the source path without the .gz (or .tar.gz when Options.Tarball is enabled) extension is used.
    /// </summary>
    /// <example>C:\data\output\report.csv</example>
    [UIHint(nameof(InputType), "", InputType.File)]
    [DisplayFormat(DataFormatString = "Text")]
    [DefaultValue("")]
    public string TargetPath { get; set; } = string.Empty;
}
