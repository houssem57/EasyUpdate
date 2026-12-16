using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace EasyUpdate.Services
{
    // Sends the password reset link. Uses the same "Smtp" settings as EasyUpdate.UpdateService.
    public class PasswordResetMailer(IConfiguration config, ILogger<PasswordResetMailer> logger)
    {
        // Sends without making the caller wait: a slower response for addresses that
        // have an account would reveal which ones do. Failures only go to the log.
        public void SendInBackground(string toAddress, string? name, string link)
        {
            _ = Task.Run(async () =>
            {
                try
                {
                    await SendAsync(toAddress, name, link);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "The password reset email could not be sent. Check the Smtp settings.");
                }
            });
        }

        private async Task SendAsync(string toAddress, string? name, string link)
        {
            var message = new MimeMessage();
            message.From.Add(MailboxAddress.Parse(config["Smtp:From"]));
            message.To.Add(MailboxAddress.Parse(toAddress));
            message.Subject = "[EasyUpdate] Reset your password";
            message.Body = new TextPart("plain")
            {
                Text = $"""
                    Hello {name},

                    Open this link to choose a new password for EasyUpdate:

                    {link}

                    The link works once and expires after 1 hour.

                    If you didn't ask for this, ignore this email. Your password stays the same.
                    """
            };

            // StartTls unless configured otherwise, e.g. SslOnConnect for port 465
            var security = config.GetValue("Smtp:Security", SecureSocketOptions.StartTls);

            using var client = new SmtpClient();
            await client.ConnectAsync(config["Smtp:Host"], config.GetValue("Smtp:Port", 587), security);

            var user = config["Smtp:User"];
            if (!string.IsNullOrWhiteSpace(user))
                await client.AuthenticateAsync(user, config["Smtp:Password"]);

            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }
    }
}
