using System.ComponentModel;
using Frends.Gzip.Compress.Definitions;
using Frends.Gzip.Compress.Helpers;

namespace Frends.Gzip.Compress;

/// <summary>
/// Task Class for Gzip operations.
/// </summary>
public static class Gzip
{
    /// <summary>
    /// Frends task to compress files, directories, or bytes in gzip format.
    /// [Documentation](https://tasks.frends.com/tasks/frends-tasks/Frends-Gzip-Compress)
    /// </summary>
    /// <param name="input">Essential parameters.</param>
    /// <param name="options">Additional parameters.</param>
    /// <param name="cancellationToken">A cancellation token provided by Frends Platform.</param>
    /// <returns>object { bool Success, string Path, byte[] Data, object Error { string Message, Exception AdditionalInfo } }</returns>
    public static async Task<Result> Compress(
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
                    Path = await GzipHandler.CompressFile(input, options, cancellationToken),
                },
                InputType.Bytes => new Result
                {
                    Success = true,
                    Data = await GzipHandler.CompressBytes(input.SourceBytes, cancellationToken),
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
