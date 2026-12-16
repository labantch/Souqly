using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.Interfaces.Services.Platform;

namespace Souqly.Presentation.Controllers;

[Authorize]
[Route("notifications")]
public sealed class NotificationsController(INotificationService notifications) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken) =>
        Ok(await notifications.GetForUserAsync(GetUserId(), cancellationToken));

    [HttpPost("{id:long}/read")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRead(long id, CancellationToken cancellationToken)
    {
        await notifications.MarkAsReadAsync(GetUserId(), id, cancellationToken);
        return NoContent();
    }

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
