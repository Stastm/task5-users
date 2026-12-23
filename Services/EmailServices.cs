using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Threading.Channels;
using Microsoft.Extensions.Options;

namespace Task5Users.Services;

// NOTE: settings come from the "Email" section of the configuration
public class EmailSettings
{
    public string ApiKey { get; set; } = "";
    public string ApiSecret { get; set; } = "";
    public string From { get; set; } = "";
    public string FromName { get; set; } = "User management";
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
    private static readonly HttpClient Http = new();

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

    // IMPORTANT: e-mail goes over HTTPS (Mailjet API), because free hosting blocks SMTP ports
    private async Task SendAsync(EmailMessage message, CancellationToken ct)
    {
        var s = options.Value;
        using var request = new HttpRequestMessage(HttpMethod.Post, "https://api.mailjet.com/v3.1/send");
        var credentials = Convert.ToBase64String(Encoding.UTF8.GetBytes($"{s.ApiKey}:{s.ApiSecret}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", credentials);
        request.Content = JsonContent.Create(new
        {
            Messages = new[]
            {
                new
                {
                    From = new { Email = s.From, Name = s.FromName },
                    To = new[] { new { Email = message.To } },
                    Subject = message.Subject,
                    TextPart = message.Body
                }
            }
        });

        using var response = await Http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            var details = await response.Content.ReadAsStringAsync(ct);
            throw new InvalidOperationException($"Mailjet answered {(int)response.StatusCode}: {details}");
        }
    }
}
