using System.ComponentModel;
using Frends.Gzip.Decompress.Definitions;
using Frends.Gzip.Decompress.Helpers;

namespace Frends.Gzip.Decompress;

/// <summary>
/// Task Class for Gzip operations.
/// </summary>
public static class Gzip
{
    /// <summary>
    /// Frends task to decompress files, directories, or bytes in gzip format.
    /// [Documentation](https://tasks.frends.com/tasks/frends-tasks/Frends-Gzip-Decompress)
    /// </summary>
    /// <param name="input">Essential parameters.</param>
    /// <param name="options">Additional parameters.</param>
    /// <param name="cancellationToken">A cancellation token provided by Frends Platform.</param>
    /// <returns>object { bool Success, string Path, byte[] Data, object Error { string Message, Exception AdditionalInfo } }</returns>
    public static async Task<Result> Decompress(
        [PropertyTab] Input input,
        [PropertyTab] Options options,
        CancellationToken cancellationToken)
    {
        try
        {
            ValidationHandler.Run(input, options);
            cancellationToken.ThrowIfCancellationRequested();

            return input.InputType switch
            {
                InputType.File => new Result
                {
                    Success = true,
                    Path = await GzipHandler.DecompressFile(input, options, cancellationToken),
                },
                InputType.Bytes => new Result
                {
                    Success = true,
                    Data = await GzipHandler.DecompressBytes(input.SourceBytes, cancellationToken),
                },
                _ => throw new NotSupportedException($"Input type {input.InputType} is not supported."),
            };
        }
        catch (Exception ex)
        {
            return ex.Handle(options);
        }
    }
}
