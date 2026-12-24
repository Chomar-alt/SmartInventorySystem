using Microsoft.AspNetCore.Mvc;
using SmartInventory.Domain.DTOs;
using SmartInventory.Domain.Services.Admin;

namespace SmartInventory.Web.Areas.Admin.Controllers;

public class ProductsController : AdminBaseController
{
    private readonly IAdminService _admin;
    public ProductsController(IAdminService admin) => _admin = admin;

    public async Task<IActionResult> Index(string? search, int? categoryId)
    {
        ViewBag.Search = search;
        ViewBag.CategoryId = categoryId;
        ViewBag.Categories = await _admin.GetCategoriesAsync(CurrentBusinessId);
        var products = await _admin.GetProductsAsync(CurrentBusinessId, search, categoryId);
        return View(products);
    }

    public async Task<IActionResult> Form(int? id)
    {
        ViewBag.Categories = await _admin.GetCategoriesAsync(CurrentBusinessId);
        ViewBag.Units = await _admin.GetUnitsAsync(CurrentBusinessId);
        ViewBag.Suppliers = await _admin.GetSuppliersAsync(CurrentBusinessId);
        var model = await _admin.GetProductFormAsync(CurrentBusinessId, id);
        return View(model);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Form(ProductFormDto dto)
    {
        var (ok, msg) = await _admin.SaveProductAsync(CurrentBusinessId, dto);
        if (ok)
        {
            TempData["Success"] = msg;
            return RedirectToAction("Index");
        }

        TempData["Error"] = msg;
        ViewBag.Categories = await _admin.GetCategoriesAsync(CurrentBusinessId);
        ViewBag.Units = await _admin.GetUnitsAsync(CurrentBusinessId);
        ViewBag.Suppliers = await _admin.GetSuppliersAsync(CurrentBusinessId);
        return View(dto);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Toggle(int id)
    {
        var (ok, msg) = await _admin.ToggleProductActiveAsync(CurrentBusinessId, id);
        TempData[ok ? "Success" : "Error"] = msg;
        return RedirectToAction("Index");
    }

    public async Task<IActionResult> PrintBarcodes()
    {
        var products = await _admin.GetProductsAsync(CurrentBusinessId, null, null);
        return View(products.Where(p => p.IsActive).ToList());
    }
}
