using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Cart;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Presentation.ViewModels.Cart;

namespace Souqly.Presentation.Controllers;

[Route("cart")]
public class CartController(ICartService cartService) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated != true)
            return View(new CartViewModel());

        var userId = GetUserId();
        var cartDto = await cartService.GetCartAsync(userId);

        var viewModel = new CartViewModel
        {
            Items = cartDto.Items.Select(item => new CartItemViewModel
            {
                CartItemId = item.CartItemId,
                ProductId = item.ProductId,
                ProductName = item.ProductName,
                ProductImage = item.ProductImage,
                UnitPrice = item.UnitPrice,
                Quantity = item.Quantity,
                Subtotal = item.Subtotal,
                StorefrontId = item.StorefrontId,
                StorefrontName = item.StorefrontName,
                PrepDays = item.PrepDays,
                AvailableStock = item.AvailableStock
            }).ToList(),
            TotalPrice = cartDto.TotalPrice
        };

        return View(viewModel);
    }

    [HttpGet("summary")]
    public async Task<IActionResult> Summary()
    {
        if (User.Identity?.IsAuthenticated != true)
            return Ok(new { count = 0, total = 0m, items = Array.Empty<object>() });

        var userId = GetUserId();
        var cartDto = await cartService.GetCartAsync(userId);
        return Ok(new
        {
            count = cartDto.Items.Sum(i => i.Quantity),
            total = cartDto.TotalPrice,
            items = cartDto.Items
        });
    }

    [Authorize]
    [HttpPost("add")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Add([FromForm] AddToCartViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var err = FirstModelError("Invalid product or quantity.");
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = err });

            TempData["ErrorMessage"] = err;
            return RedirectBackOrCart();
        }

        try
        {
            var userId = GetUserId();
            var dto = new AddToCartDto
            {
                ProductId = model.ProductId,
                Quantity = model.Quantity
            };
            await cartService.AddToCartAsync(userId, dto);

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Item added to cart" });

            TempData["SuccessMessage"] = "Item added to your basket.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return RedirectBackOrCart();
        }
    }

    [Authorize]
    [HttpPost("update")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateQuantity([FromForm] UpdateCartItemViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var err = FirstModelError("Invalid quantity.");
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = err });

            TempData["ErrorMessage"] = err;
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var userId = GetUserId();
            var dto = new UpdateCartItemDto
            {
                ProductId = model.ProductId,
                Quantity = model.Quantity
            };
            await cartService.UpdateQuantityAsync(userId, dto);

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Quantity updated" });

            TempData["SuccessMessage"] = "Basket quantity updated.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Authorize]
    [HttpPost("remove")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RemoveItem([FromForm] RemoveCartItemViewModel model)
    {
        if (!ModelState.IsValid)
        {
            var err = FirstModelError("Invalid product.");
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = err });

            TempData["ErrorMessage"] = err;
            return RedirectToAction(nameof(Index));
        }

        try
        {
            var userId = GetUserId();
            await cartService.RemoveFromCartAsync(userId, model.ProductId);

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Item removed from cart" });

            TempData["SuccessMessage"] = "Item removed from basket.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    [Authorize]
    [HttpPost("clear")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearCart()
    {
        try
        {
            var userId = GetUserId();
            await cartService.ClearCartAsync(userId);

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Cart cleared" });

            TempData["SuccessMessage"] = "Basket cleared.";
            return RedirectToAction(nameof(Index));
        }
        catch (Exception ex)
        {
            if (IsAjaxRequest())
                return BadRequest(new { success = false, message = ex.Message });

            TempData["ErrorMessage"] = ex.Message;
            return RedirectToAction(nameof(Index));
        }
    }

    private IActionResult RedirectBackOrCart()
    {
        var referer = Request.Headers.Referer.ToString();
        if (!string.IsNullOrWhiteSpace(referer) && Url.IsLocalUrl(referer))
            return LocalRedirect(referer);

        return RedirectToAction(nameof(Index));
    }

    private string FirstModelError(string fallback) =>
        ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage).FirstOrDefault(m => !string.IsNullOrWhiteSpace(m))
        ?? fallback;

    private bool IsAjaxRequest() =>
        string.Equals(Request.Headers.XRequestedWith, "XMLHttpRequest", StringComparison.OrdinalIgnoreCase) ||
        Request.Headers.Accept.ToString().Contains("application/json", StringComparison.OrdinalIgnoreCase);

    private Guid GetUserId()
    {
        var value = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(value, out var userId) ? userId : throw new UnauthorizedAccessException("Invalid user identity.");
    }
}
