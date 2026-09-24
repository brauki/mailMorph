using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using mailMorph.Models;

namespace mailMorph.Services;

public interface IEmailConversionService
{
    Task<ConversionResult> ConvertFileAsync(
        FileInfo file,
        TargetFormat targetFormat,
        string targetFilePath,
        CancellationToken cancellationToken = default);

    Task<ConversionResult> SimulateFileAsync(
        FileInfo file,
        TargetFormat targetFormat,
        CancellationToken cancellationToken = default);
}
