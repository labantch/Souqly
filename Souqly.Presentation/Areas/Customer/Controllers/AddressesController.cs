using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Souqly.Business.DTOs.Identity;
using Souqly.Business.Interfaces.Services.Identity;
using Souqly.Business.Services.Identity;
using Souqly.Presentation.Localization;
using Souqly.Presentation.ViewModels.Account;

namespace Souqly.Presentation.Areas.Customer.Controllers;

[Area("Customer")]
[Authorize]
[Route("customer/addresses")]
public class AddressesController(IAddressService addresses, IGovernorateService governorates) : Controller
{
    private const string IndexView = "~/Views/Areas/Customer/Views/Addresses/Index.cshtml";

    [HttpGet("")]
    public async Task<IActionResult> Index(int? edit)
    {
        var form = new AddressFormViewModel();
        if (edit is { } id)
        {
            var a = await addresses.GetAsync(User.UserId(), id);
            if (a is null) return NotFound();
            form = new AddressFormViewModel
            {
                Id = a.Id, GovernorateId = a.GovernorateId, City = a.City, Street = a.Street,
                Building = a.Building, Notes = a.Notes, Phone = a.Phone, IsDefault = a.IsDefault
            };
        }
        return await PageAsync(form);
    }

    [HttpPost("save"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Save([Bind(Prefix = "Form")] AddressFormViewModel form)
    {
        if (ModelState.IsValid)
        {
            try
            {
                await addresses.SaveAsync(User.UserId(), new AddressDto
                {
                    Id = form.Id, GovernorateId = form.GovernorateId, City = form.City, Street = form.Street,
                    Building = form.Building, Notes = form.Notes, Phone = form.Phone, IsDefault = form.IsDefault
                });
                TempData["Success"] = L.T("Address saved.", "تم حفظ العنوان.");
                return RedirectToAction(nameof(Index));
            }
            catch (IdentityRuleException ex) { ModelState.AddModelError(string.Empty, L.M(ex.Message)); }
            catch (KeyNotFoundException) { return NotFound(); }
        }
        return await PageAsync(form);
    }

    [HttpPost("{id:int}/default"), ValidateAntiForgeryToken]
    public async Task<IActionResult> SetDefault(int id)
    {
        try { await addresses.SetDefaultAsync(User.UserId(), id); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Index));
    }

    [HttpPost("{id:int}/delete"), ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        try { await addresses.DeleteAsync(User.UserId(), id); }
        catch (KeyNotFoundException) { return NotFound(); }
        return RedirectToAction(nameof(Index));
    }

    private async Task<IActionResult> PageAsync(AddressFormViewModel form) => View(IndexView, new AddressPageViewModel
    {
        Form = form,
        Addresses = await addresses.GetAllAsync(User.UserId()),
        Governorates = await governorates.GetActiveAsync()
    });
}
