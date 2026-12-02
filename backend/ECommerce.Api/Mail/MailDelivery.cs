using ECommerce.Persistence.Contexts;
using ECommerce.Persistence.Services;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using MimeKit;

namespace ECommerce.Api.Mail;

public sealed class MailQueue(ECommerceDbContext db, IDataProtectionProvider protection)
{
    internal const string Purpose = "ECommerce.MailBody.v1";

    public void Add(string recipient, string subject, string body, DateTime? expiresAt = null)
    {
        db.MailQueue.Add(new QueuedMail {
            Id = Guid.NewGuid(), Recipient = recipient, Subject = subject, NextAttemptAt = DateTime.UtcNow,
            ExpiresAt = expiresAt, ProtectedBody = protection.CreateProtector(Purpose).Protect(body)
        });
    }
}

internal sealed class MailDelivery(IServiceScopeFactory scopes, IConfiguration config,
    IDataProtectionProvider protection, ILogger<MailDelivery> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(config["Smtp:Host"])) return;
        while (!ct.IsCancellationRequested)
        {
            try
            {
                while (await SendNextAsync(ct)) { }
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                logger.LogWarning("SMTP kuyruğu okunamadı. {FailureType}", exception.GetType().Name);
            }
            await Task.Delay(TimeSpan.FromSeconds(3), ct);
        }
    }

    private async Task<bool> SendNextAsync(CancellationToken ct)
    {
        await using var scope = scopes.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ECommerceDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var now = DateTime.UtcNow;
        var rows = await db.MailQueue.FromSqlInterpolated($"""
            SELECT * FROM mail_queue WHERE "NextAttemptAt" <= {now} AND "Attempts" < 8
            ORDER BY "NextAttemptAt" LIMIT 1 FOR UPDATE SKIP LOCKED
            """).ToListAsync(ct);
        if (rows.Count == 0) return false;
        var mail = rows[0];
        if (mail.ExpiresAt <= now)
        {
            db.MailQueue.Remove(mail);
        }
        else
        {
            try
            {
                await SendAsync(mail, ct);
                db.MailQueue.Remove(mail);
                logger.LogInformation("SMTP ile e-posta gönderildi. {MailId}", mail.Id);
            }
            catch (Exception exception) when (!ct.IsCancellationRequested)
            {
                mail.Attempts++;
                mail.NextAttemptAt = now.AddSeconds(Math.Min(3600, 15 * Math.Pow(2, mail.Attempts - 1)));
                logger.LogWarning("SMTP gönderilemedi. {MailId} {Attempt} {FailureType}",
                    mail.Id, mail.Attempts, exception.GetType().Name);
                if (mail.Attempts == 8 && mail.ExpiresAt.HasValue) db.MailQueue.Remove(mail);
            }
        }
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return true;
    }

    private async Task SendAsync(QueuedMail mail, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        var message = new MimeMessage();
        message.From.Add(MailboxAddress.Parse(config["Smtp:From"] ?? "ecommerce@example.test"));
        message.To.Add(MailboxAddress.Parse(mail.Recipient));
        message.Subject = mail.Subject;
        message.MessageId = $"{mail.Id:N}@ecommerce.local";
        message.Body = new TextPart("plain") {
            Text = protection.CreateProtector(MailQueue.Purpose).Unprotect(mail.ProtectedBody)
        };

        using var client = new SmtpClient();
        await client.ConnectAsync(config["Smtp:Host"]!, config.GetValue<int>("Smtp:Port", 587),
            config.GetValue("Smtp:Security", SecureSocketOptions.StartTls), timeout.Token);
        if (!string.IsNullOrWhiteSpace(config["Smtp:Username"]))
            await client.AuthenticateAsync(config["Smtp:Username"]!, config["Smtp:Password"] ?? "", timeout.Token);
        await client.SendAsync(message, timeout.Token);
    }
}
