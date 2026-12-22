using MailKit;
using System.Threading.Channels;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;

namespace Task5Users.Services;

// NOTE: settings come from the "Email" section of the secrets
public class EmailSettings
{
    public string Host { get; set; } = "";
    public int Port { get; set; } = 587;
    public string User { get; set; } = "";
    public string Password { get; set; } = "";
    public string From { get; set; } = "";
}

public record EmailMessage(string To, string Subject, string Body);

// IMPORTANT: a queue in memory; the request only puts a message here and returns at once
public class EmailQueue
{
    private readonly Channel<EmailMessage> channel = Channel.CreateUnbounded<EmailMessage>();
    public ChannelReader<EmailMessage> Reader => channel.Reader;
    public void Enqueue(EmailMessage message) => channel.Writer.TryWrite(message);
}

// NOTA BENE: this background service sends e-mails one by one, outside of any web request
public class EmailSenderService(EmailQueue queue, IOptions<EmailSettings> options,
    ILogger<EmailSenderService> log) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        await foreach (var message in queue.Reader.ReadAllAsync(stoppingToken))
        {
            try
            {
                await SendAsync(message, stoppingToken);
            }
            catch (Exception ex)
            {
                // NOTE: a failed e-mail must never stop the service or break registration
                log.LogError(ex, "Could not send e-mail to {To}", message.To);
            }
        }
    }

    private async Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        var s = options.Value;
        var mime = new MimeMessage();
        mime.From.Add(MailboxAddress.Parse(s.From));
        mime.To.Add(MailboxAddress.Parse(message.To));
        mime.Subject = message.Subject;
        mime.Body = new TextPart("plain") { Text = message.Body };

        using var client = new SmtpClient();
        await client.ConnectAsync(s.Host, s.Port, SecureSocketOptions.StartTls, ct);
        await client.AuthenticateAsync(s.User, s.Password, ct);
        await client.SendAsync(mime, ct);
        await client.DisconnectAsync(true, ct);
    }
}
