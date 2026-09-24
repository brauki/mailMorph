using System;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using mailMorph.Models;
using MimeKit;
using MsgKit;
using MsgReader.Outlook;

namespace mailMorph.Services;

public class EmailConversionService : IEmailConversionService
{
    public System.Threading.Tasks.Task<ConversionResult> ConvertFileAsync(
        FileInfo file,
        TargetFormat targetFormat,
        string targetFilePath,
        CancellationToken cancellationToken = default)
    {
        return System.Threading.Tasks.Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var extension = file.Extension.ToLowerInvariant();

            if (extension == ".msg" && (targetFormat == TargetFormat.Auto || targetFormat == TargetFormat.EmlOnly))
            {
                return MsgToEml(file.FullName, targetFilePath, false, cancellationToken);
            }
            else if (extension == ".eml" && (targetFormat == TargetFormat.Auto || targetFormat == TargetFormat.MsgOnly))
            {
                return EmlToMsg(file.FullName, targetFilePath, false, cancellationToken);
            }

            return ConversionResult.Fail("Nicht unterstütztes Format oder nicht übereinstimmendes Zielformat.");
        }, cancellationToken);
    }

    public System.Threading.Tasks.Task<ConversionResult> SimulateFileAsync(
        FileInfo file,
        TargetFormat targetFormat,
        CancellationToken cancellationToken = default)
    {
        return System.Threading.Tasks.Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            var extension = file.Extension.ToLowerInvariant();

            if (extension == ".msg" && (targetFormat == TargetFormat.Auto || targetFormat == TargetFormat.EmlOnly))
            {
                return MsgToEml(file.FullName, string.Empty, true, cancellationToken);
            }
            else if (extension == ".eml" && (targetFormat == TargetFormat.Auto || targetFormat == TargetFormat.MsgOnly))
            {
                return EmlToMsg(file.FullName, string.Empty, true, cancellationToken);
            }

            return ConversionResult.Fail("Nicht unterstütztes Format oder nicht übereinstimmendes Zielformat.");
        }, cancellationToken);
    }

    private static ConversionResult MsgToEml(string msgPath, string targetPath, bool simulateOnly, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte[] fileBytes;
            using (var fileStream = new FileStream(msgPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                using var ms = new MemoryStream();
                fileStream.CopyTo(ms);
                fileBytes = ms.ToArray();
            }

            using var memStream = new MemoryStream(fileBytes);
            using var msg = new Storage.Message(memStream);
            var mime = new MimeMessage
            {
                Subject = msg.Subject ?? string.Empty,
                Date = msg.SentOn ?? DateTime.Now
            };

            // Importance / Priority
            try
            {
                var impStr = msg.Importance?.ToString()?.ToUpperInvariant() ?? string.Empty;
                if (impStr.Contains("LOW")) mime.Importance = MimeKit.MessageImportance.Low;
                else if (impStr.Contains("HIGH")) mime.Importance = MimeKit.MessageImportance.High;
                else mime.Importance = MimeKit.MessageImportance.Normal;
            }
            catch
            {
                mime.Importance = MimeKit.MessageImportance.Normal;
            }

            var bodyBuilder = new BodyBuilder();

            // Try to get HTML body first, then Text, with safe catch blocks
            try
            {
                bodyBuilder.HtmlBody = msg.BodyHtml ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"HTML body parsing failed: {ex.Message}");
                bodyBuilder.HtmlBody = string.Empty;
            }

            try
            {
                bodyBuilder.TextBody = msg.BodyText ?? string.Empty;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Text body parsing failed: {ex.Message}");
                bodyBuilder.TextBody = string.Empty;
            }

            // Fallback: If both are empty or failed, check for RTF body
            if (string.IsNullOrWhiteSpace(bodyBuilder.HtmlBody) && string.IsNullOrWhiteSpace(bodyBuilder.TextBody))
            {
                try
                {
                    if (msg.BodyRtf != null && msg.BodyRtf.Length > 0)
                    {
                        bodyBuilder.TextBody = "[RTF Body]";
                    }
                }
                catch
                {
                    // Ignore RTF errors
                }
            }

            // Sender
            try
            {
                if (!string.IsNullOrEmpty(msg.Sender?.Email))
                {
                    mime.From.Add(new MailboxAddress(msg.Sender.DisplayName ?? string.Empty, msg.Sender.Email));
                }
            }
            catch
            {
                // Fallback default
            }

            // Recipients
            try
            {
                if (msg.Recipients != null)
                {
                    foreach (var recipient in msg.Recipients)
                    {
                        if (!string.IsNullOrEmpty(recipient.Email))
                        {
                            var address = new MailboxAddress(recipient.DisplayName ?? string.Empty, recipient.Email);
                            if (recipient.Type == RecipientType.To) mime.To.Add(address);
                            else if (recipient.Type == RecipientType.Cc) mime.Cc.Add(address);
                            else if (recipient.Type == RecipientType.Bcc) mime.Bcc.Add(address);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Recipients extraction error: {ex.Message}");
            }

            // Attachments & Inline Resources with individual try/catch
            try
            {
                if (msg.Attachments != null)
                {
                    foreach (Storage.Attachment attachment in (System.Collections.IEnumerable)msg.Attachments)
                    {
                        cancellationToken.ThrowIfCancellationRequested();
                        try
                        {
                            if (attachment.Data != null && !string.IsNullOrEmpty(attachment.FileName))
                            {
                                if (attachment.IsInline && !string.IsNullOrEmpty(attachment.ContentId))
                                {
                                    var linkedResource = bodyBuilder.LinkedResources.Add(attachment.FileName, attachment.Data);
                                    linkedResource.ContentId = attachment.ContentId.Trim('<', '>');
                                }
                                else
                                {
                                    bodyBuilder.Attachments.Add(attachment.FileName, attachment.Data);
                                }
                            }
                        }
                        catch (Exception attEx)
                        {
                            System.Diagnostics.Debug.WriteLine($"Skipping problematic attachment: {attEx.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Attachments collection error: {ex.Message}");
            }

            mime.Body = bodyBuilder.ToMessageBody();

            cancellationToken.ThrowIfCancellationRequested();

            if (!simulateOnly)
            {
                var directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                using var outMs = new MemoryStream();
                mime.WriteTo(outMs);
                var outBytes = outMs.ToArray();

                WriteAllBytesWithRetry(targetPath, outBytes);
            }
            else
            {
                // In simulation mode, write to memory stream to test serialization without touching disk
                using var ms = new MemoryStream();
                mime.WriteTo(ms);
            }

            return ConversionResult.Ok();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ConversionResult.Fail($"MSG→EML Fehler: {ex.Message}");
        }
    }

    private static ConversionResult EmlToMsg(string emlPath, string targetPath, bool simulateOnly, CancellationToken cancellationToken)
    {
        try
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte[] fileBytes;
            using (var fileStream = new FileStream(emlPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            {
                using var ms = new MemoryStream();
                fileStream.CopyTo(ms);
                fileBytes = ms.ToArray();
            }

            using var memStream = new MemoryStream(fileBytes);
            var mime = MimeMessage.Load(memStream);

            var sender = new MsgKit.Sender(
                mime.From.Mailboxes.FirstOrDefault()?.Address ?? "sender@example.com",
                mime.From.Mailboxes.FirstOrDefault()?.Name ?? string.Empty);

            using var email = new MsgKit.Email(sender, mime.Subject ?? string.Empty);
            email.SentOn = mime.Date.DateTime;

            // Map Priority / Importance
            email.Importance = mime.Importance switch
            {
                MimeKit.MessageImportance.High => MsgKit.Enums.MessageImportance.IMPORTANCE_HIGH,
                MimeKit.MessageImportance.Low => MsgKit.Enums.MessageImportance.IMPORTANCE_LOW,
                _ => MsgKit.Enums.MessageImportance.IMPORTANCE_NORMAL
            };

            foreach (var to in mime.To.Mailboxes)
                email.Recipients.AddTo(to.Address, to.Name);

            foreach (var cc in mime.Cc.Mailboxes)
                email.Recipients.AddCc(cc.Address, cc.Name);

            email.BodyText = mime.TextBody;
            email.BodyHtml = mime.HtmlBody;

            // Attachments & Inline
            foreach (var attachment in mime.Attachments)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (attachment is MimePart part && !string.IsNullOrEmpty(part.FileName) && part.Content != null)
                {
                    var ms = new MemoryStream();
                    part.Content.DecodeTo(ms);
                    ms.Position = 0;
                    email.Attachments.Add(ms, part.FileName);
                }
            }

            // Linked resources (inline images etc.)
            foreach (var linked in mime.BodyParts.OfType<MimePart>().Where(p => p.IsAttachment == false && !string.IsNullOrEmpty(p.FileName)))
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (linked.Content != null)
                {
                    var ms = new MemoryStream();
                    linked.Content.DecodeTo(ms);
                    ms.Position = 0;
                    email.Attachments.Add(ms, linked.FileName);
                }
            }

            cancellationToken.ThrowIfCancellationRequested();

            if (!simulateOnly)
            {
                var directory = Path.GetDirectoryName(targetPath);
                if (!string.IsNullOrEmpty(directory) && !Directory.Exists(directory))
                {
                    Directory.CreateDirectory(directory);
                }

                // MsgKit.Email in MemoryStream serialisieren, damit MsgKit keine offenen Dateihandles hinterlässt
                using var outMs = new MemoryStream();
                email.Save(outMs);
                var outBytes = outMs.ToArray();

                // Anschließend atomar mit Retry in Zieldatei schreiben
                WriteAllBytesWithRetry(targetPath, outBytes);
            }
            else
            {
                // Test building/saving into a memory stream
                using var ms = new MemoryStream();
                email.Save(ms);
            }

            return ConversionResult.Ok();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            return ConversionResult.Fail($"EML→MSG Fehler: {ex.Message}");
        }
    }

    /// <summary>
    /// Schreibt Byte-Daten in eine Zieldatei mit automatischem Retry gegen temporäre Sperren (z. B. durch Indexer oder Defender).
    /// </summary>
    private static void WriteAllBytesWithRetry(string targetDestinationPath, byte[] data, int maxAttempts = 5, int delayMs = 60)
    {
        for (int attempt = 1; attempt <= maxAttempts; attempt++)
        {
            try
            {
                using var fs = new FileStream(targetDestinationPath, FileMode.Create, FileAccess.Write, FileShare.None);
                fs.Write(data, 0, data.Length);
                fs.Flush();
                return;
            }
            catch (IOException) when (attempt < maxAttempts)
            {
                Thread.Sleep(delayMs * attempt);
            }
        }
    }
}
