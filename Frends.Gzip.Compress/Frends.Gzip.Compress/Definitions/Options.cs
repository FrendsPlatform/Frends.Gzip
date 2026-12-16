using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Frends.Gzip.Compress.Definitions;

/// <summary>
/// Additional parameters.
/// </summary>
public class Options
{
    /// <summary>
    /// What should happen if a file with the same name already exists in the target location.
    /// Ignored when InputType is Bytes.
    /// * Throw - Throw an error and do not create the target file
    /// * Overwrite - Overwrite the target file
    /// * Rename - Append a number to the file name, for example report(1).csv.gz
    /// </summary>
    /// <example>Overwrite</example>
    [DefaultValue(FileExistsAction.Throw)]
    public FileExistsAction IfTargetFileExists { get; set; } = FileExistsAction.Throw;

    /// <summary>
    /// Delete the source file after a successful operation. Ignored when InputType is Bytes.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(false)]
    public bool DeleteSourceFile { get; set; }

    /// <summary>
    /// Whether to throw an error on failure.
    /// </summary>
    /// <example>true</example>
    [DefaultValue(true)]
    public bool ThrowErrorOnFailure { get; set; } = true;

    /// <summary>
    /// Overrides the error message on failure.
    /// </summary>
    /// <example>Gzip operation failed.</example>
    [DefaultValue("")]
    [DisplayFormat(DataFormatString = "Text")]
    public string ErrorMessageOnFailure { get; set; } = string.Empty;
}
