using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using mailMorph.Models;
using mailMorph.Services;
using Xunit;

namespace mailMorph.Tests;

public class ConversionTests
{
    public ConversionTests()
    {
        Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);
    }

    [Fact]
    public async Task Simulate_ValidEml_ShouldSucceed()
    {
        var tempEml = Path.Combine(Path.GetTempPath(), $"{System.Guid.NewGuid()}.eml");
        var emlContent = @"From: sender@example.com
To: recipient@example.com
Subject: Test E-Mail
Date: Thu, 24 Sep 2026 12:00:00 +0200
MIME-Version: 1.0
Content-Type: text/plain; charset=utf-8

Hallo Welt! Dies ist ein automatisierter Test.";

        try
        {
            File.WriteAllText(tempEml, emlContent, Encoding.UTF8);

            var service = new EmailConversionService();
            var fileInfo = new FileInfo(tempEml);

            var simResult = await service.SimulateFileAsync(fileInfo, TargetFormat.MsgOnly, CancellationToken.None);

            Assert.True(simResult.Success, $"Simulation failed: {simResult.ErrorMessage}");
        }
        finally
        {
            if (File.Exists(tempEml)) File.Delete(tempEml);
        }
    }

    [Fact]
    public async Task Convert_EmlToMsg_ShouldCreateOutputFile()
    {
        var tempEml = Path.Combine(Path.GetTempPath(), $"{System.Guid.NewGuid()}.eml");
        var tempMsg = Path.Combine(Path.GetTempPath(), $"{System.Guid.NewGuid()}.msg");
        var emlContent = @"From: sender@example.com
To: recipient@example.com
Subject: Test Conversion
Date: Thu, 24 Sep 2026 12:00:00 +0200
MIME-Version: 1.0
Content-Type: text/plain; charset=utf-8

Konvertierungstest Inhalt.";

        try
        {
            File.WriteAllText(tempEml, emlContent, Encoding.UTF8);

            var service = new EmailConversionService();
            var fileInfo = new FileInfo(tempEml);

            var result = await service.ConvertFileAsync(fileInfo, TargetFormat.MsgOnly, tempMsg, CancellationToken.None);

            Assert.True(result.Success, $"Conversion failed: {result.ErrorMessage}");
            Assert.True(File.Exists(tempMsg), "MSG file was not created.");
        }
        finally
        {
            if (File.Exists(tempEml)) File.Delete(tempEml);
            if (File.Exists(tempMsg)) File.Delete(tempMsg);
        }
    }

    [Fact]
    public async Task Simulate_CorruptedFile_ShouldReportError()
    {
        var tempFile = Path.Combine(Path.GetTempPath(), $"{System.Guid.NewGuid()}.msg");

        try
        {
            File.WriteAllBytes(tempFile, [0x00, 0x01, 0x02, 0x03]); // Corrupt non-compound file

            var service = new EmailConversionService();
            var fileInfo = new FileInfo(tempFile);

            var simResult = await service.SimulateFileAsync(fileInfo, TargetFormat.EmlOnly, CancellationToken.None);

            Assert.False(simResult.Success, "Expected simulation to fail on corrupt file.");
            Assert.NotEmpty(simResult.ErrorMessage);
        }
        finally
        {
            if (File.Exists(tempFile)) File.Delete(tempFile);
        }
    }
}
