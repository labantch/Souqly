using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Souqly.Presentation.Controllers;

[AllowAnonymous, IgnoreAntiforgeryToken]
public class ErrorController : Controller
{
    [Route("error/{code:int}")]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Show(int code)
    {
        Response.StatusCode = code is >= 400 and < 600 ? code : 500;
        return View(code == 404 ? "NotFound" : code == 403 ? "~/Views/Account/AccessDenied.cshtml" : "ServerError", code);
    }
}
