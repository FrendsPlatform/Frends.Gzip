using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Frends.Gzip.Compress.Definitions;

/// <summary>
/// Additional parameters.
/// </summary>
public class Options
{
    /// <summary>
    /// Create a tar archive from the source path before compressing it with gzip. Supports files and directories.
    /// Ignored when InputType is Bytes. Directory archives include the source directory as their root folder.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(false)]
    public bool Tarball { get; set; }

    /// <summary>
    /// Delete the source file or directory after a successful operation. Ignored when InputType is Bytes.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(false)]
    public bool DeleteSource { get; set; }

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
