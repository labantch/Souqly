using System.Net;
using System.Net.Mail;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Souqly.DataAccess.Entities.Identity;

namespace Souqly.DataAccess.Services.Identity;

/// <summary>Blocks sign-in for suspended accounts.</summary>
public sealed class SouqlySignInManager(
    UserManager<ApplicationUser> users, IHttpContextAccessor accessor,
    IUserClaimsPrincipalFactory<ApplicationUser> factory, IOptions<IdentityOptions> options,
    ILogger<SignInManager<ApplicationUser>> logger, IAuthenticationSchemeProvider schemes,
    IUserConfirmation<ApplicationUser> confirmation)
    : SignInManager<ApplicationUser>(users, accessor, factory, options, logger, schemes, confirmation)
{
    public override async Task<bool> CanSignInAsync(ApplicationUser user) =>
        !user.IsSuspended && await base.CanSignInAsync(user);
}

public interface IAccountEmailSender
{
    bool IsConfigured { get; }
    Task SendAsync(string email, string subject, string body);
}

/// <summary>Uses SMTP when "Smtp:Host" is configured; otherwise there is no delivery.</summary>
public sealed class SmtpAccountEmailSender(IConfiguration configuration, ILogger<SmtpAccountEmailSender> logger) : IAccountEmailSender
{
    public bool IsConfigured => !string.IsNullOrWhiteSpace(configuration["Smtp:Host"]);

    public async Task SendAsync(string email, string subject, string body)
    {
        if (!IsConfigured)
        {
            logger.LogWarning("SMTP is not configured; account email to {Email} was not sent.", email);
            return;
        }
        try
        {
            using var client = new SmtpClient(configuration["Smtp:Host"], int.TryParse(configuration["Smtp:Port"], out var port) ? port : 587)
            {
                EnableSsl = true,
                Credentials = new NetworkCredential(configuration["Smtp:User"], configuration["Smtp:Password"])
            };
            using var message = new MailMessage(configuration["Smtp:From"] ?? configuration["Smtp:User"]!, email, subject, body);
            await client.SendMailAsync(message);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Account email failed for {Email}.", email);
        }
    }
}
