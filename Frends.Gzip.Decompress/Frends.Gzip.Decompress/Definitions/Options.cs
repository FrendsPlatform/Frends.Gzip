using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace Frends.Gzip.Decompress.Definitions;

/// <summary>
/// Additional parameters.
/// </summary>
public class Options
{
    /// <summary>
    /// Treat the decompressed data as a tar archive and extract it into the target directory.
    /// Ignored when InputType is Bytes. Archives created by the Compress task contain the original directory as their root folder.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(false)]
    public bool Tarball { get; set; }

    /// <summary>
    /// Delete the source file after a successful operation. Ignored when InputType is Bytes.
    /// </summary>
    /// <example>false</example>
    [DefaultValue(false)]
    public bool DeleteSource { get; set; }

    /// <summary>
    /// What should happen if a file or directory with the same name already exists in the target location.
    /// Ignored when InputType is Bytes.
    /// * Throw - Throw an error and do not create the target
    /// * Overwrite - Overwrite the target file, or extract into the existing target directory overwriting files with the same name
    /// * Rename - Append a number to the target name, for example report(1).csv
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
