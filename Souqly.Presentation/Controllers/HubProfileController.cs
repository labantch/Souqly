using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Controllers;

namespace Souqly.Presentation.Controllers;

[Authorize(Roles = AppRoles.HubStaff)]
[Route("hub/profile")]
public class HubProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    : ProfileControllerBase(users, signIn);
