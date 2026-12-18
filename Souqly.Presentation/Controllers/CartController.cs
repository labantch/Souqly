using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Cart;
using Souqly.Business.DTOs.Products;
using Souqly.Business.Interfaces.Services.Cart___Orders;
using Souqly.Business.Interfaces.Services.Catalog;
using Souqly.Domain.Enums;
using Souqly.Presentation.Services;
using Souqly.Presentation.ViewModels.Cart;

namespace Souqly.Presentation.Controllers;

[Route("cart")]
public class CartController(ICartService cartService, IProductService productService) : Controller
{
    private bool IsAuthenticated => User.Identity?.IsAuthenticated == true;

    [HttpGet]
    public async Task<IActionResult> Index()
    {
        if (!IsAuthenticated)
            return View(await BuildGuestCartAsync());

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
        if (!IsAuthenticated)
        {
            var guest = await BuildGuestCartAsync();
            return Ok(new
            {
                count = guest.Items.Sum(i => i.Quantity),
                total = guest.TotalPrice,
                items = guest.Items.Select(i => new
                {
                    productId = i.ProductId,
                    productName = i.ProductName,
                    productImage = i.ProductImage,
                    quantity = i.Quantity,
                    unitPrice = i.UnitPrice,
                    subtotal = i.Subtotal
                })
            });
        }

        var userId = GetUserId();
        var cartDto = await cartService.GetCartAsync(userId);
        return Ok(new
        {
            count = cartDto.Items.Sum(i => i.Quantity),
            total = cartDto.TotalPrice,
            items = cartDto.Items
        });
    }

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

        // Anonymous shoppers keep their basket in a cookie; it is merged on sign-in.
        if (!IsAuthenticated)
        {
            try
            {
                var product = await GetAvailableProductAsync(model.ProductId);
                GuestCart.Add(Request, Response, model.ProductId, model.Quantity, product.Stock);
            }
            catch (Exception ex)
            {
                if (IsAjaxRequest())
                    return BadRequest(new { success = false, message = ex.Message });

                TempData["ErrorMessage"] = ex.Message;
                return RedirectBackOrCart();
            }

            if (IsAjaxRequest())
                return Ok(new { success = true, message = "Item added to cart" });

            TempData["SuccessMessage"] = "Item added to your basket.";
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

        if (!IsAuthenticated)
        {
            try
            {
                var product = await GetAvailableProductAsync(model.ProductId);
                GuestCart.Update(Request, Response, model.ProductId, model.Quantity, product.Stock);
            }
            catch (Exception ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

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

        if (!IsAuthenticated)
        {
            GuestCart.Remove(Request, Response, model.ProductId);
            TempData["SuccessMessage"] = "Item removed from basket.";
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

    [HttpPost("clear")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ClearCart()
    {
        if (!IsAuthenticated)
        {
            GuestCart.Clear(Request, Response);
            TempData["SuccessMessage"] = "Basket cleared.";
            return RedirectToAction(nameof(Index));
        }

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

    private async Task<CartViewModel> BuildGuestCartAsync()
    {
        var items = new List<CartItemViewModel>();

        foreach (var line in GuestCart.Read(Request))
        {
            var product = await productService.GetByIdAsync(line.ProductId);
            if (product == null || product.Status != ProductStatus.Approved || product.IsHidden || product.Stock <= 0)
                continue;

            var quantity = Math.Min(line.Quantity, product.Stock);
            items.Add(new CartItemViewModel
            {
                ProductId = product.Id,
                ProductName = product.NameEn ?? product.NameAr ?? $"Product #{product.Id}",
                ProductImage = product.ImagePaths.FirstOrDefault(),
                UnitPrice = product.Price,
                Quantity = quantity,
                Subtotal = product.Price * quantity,
                StorefrontId = product.StorefrontId,
                PrepDays = product.PrepDays,
                AvailableStock = product.Stock
            });
        }

        return new CartViewModel { Items = items, TotalPrice = items.Sum(i => i.Subtotal) };
    }

    private async Task<ProductDto> GetAvailableProductAsync(int productId)
    {
        var product = await productService.GetByIdAsync(productId);

        if (product == null || product.IsHidden || product.Status != ProductStatus.Approved)
            throw new InvalidOperationException("This product is not available for purchase.");

        if (product.Stock <= 0)
            throw new InvalidOperationException("This product is out of stock.");

        return product;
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
