using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Souqly.DataAccess.Entities.Identity;
using Souqly.Domain.Constants;
using Souqly.Presentation.Controllers;

namespace Souqly.Presentation.Areas.Seller.Controllers;

[Area("Seller")]
[Authorize(Roles = AppRoles.Seller)]
[Route("seller/profile")]
public class ProfileController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn)
    : ProfileControllerBase(users, signIn);
