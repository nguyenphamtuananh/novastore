using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using NovaStore.Application.DTOs;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;

namespace NovaStore.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = DomainConstants.Roles.Admin)]
public class ProductsController(
    IProductService productService,
    ICategoryService categoryService,
    IFileStorageService fileStorage) : Controller
{
    public async Task<IActionResult> Index(string? q, CancellationToken ct)
    {
        var products = await productService.GetAllForAdminAsync(q, ct);
        ViewBag.Query = q;
        ViewData["Title"] = "Quản lý sản phẩm";
        return View(products);
    }

    [HttpGet]
    public async Task<IActionResult> Create(CancellationToken ct)
    {
        await PopulateDropdownsAsync(ct);
        ViewData["Title"] = "Thêm sản phẩm mới";
        return View("Form", new ProductFormViewModel { IsActive = true, StockQuantity = 10 });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(ProductFormViewModel model, IFormFile? imageFile, CancellationToken ct)
    {
        if (imageFile is { Length: > 0 })
        {
            await using var stream = imageFile.OpenReadStream();
            var upload = await fileStorage.SaveImageAsync(new FileUploadRequest
            {
                Content = stream,
                FileName = imageFile.FileName,
                Length = imageFile.Length,
                Folder = "products"
            }, ct);

            if (!upload.IsSuccess)
                ModelState.AddModelError(string.Empty, upload.ErrorMessage ?? "Tải ảnh thất bại.");
            else
                model.ImageUrl = upload.PublicUrl;
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(ct);
            ViewData["Title"] = "Thêm sản phẩm mới";
            return View("Form", model);
        }

        var result = await productService.CreateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Lỗi thêm sản phẩm.");
            await PopulateDropdownsAsync(ct);
            ViewData["Title"] = "Thêm sản phẩm mới";
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id, CancellationToken ct)
    {
        var product = await productService.GetByIdAsync(id, includeInactive: true, ct);
        if (product is null)
            return NotFound();

        var vm = new ProductFormViewModel
        {
            Id = product.Id,
            Name = product.Name,
            Slug = product.Slug,
            CategoryId = product.CategoryId,
            SupplierId = product.SupplierId,
            UnitDescription = product.UnitDescription,
            Price = product.Price,
            DiscountPercent = product.DiscountPercent,
            StockQuantity = product.StockQuantity,
            ImageUrl = product.ImageUrl,
            ShortDescription = product.ShortDescription,
            Description = product.Description,
            MetaTitle = product.MetaTitle,
            MetaDescription = product.MetaDescription,
            IsActive = product.IsActive
        };

        await PopulateDropdownsAsync(ct);
        ViewData["Title"] = "Chỉnh sửa sản phẩm";
        return View("Form", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(ProductFormViewModel model, IFormFile? imageFile, CancellationToken ct)
    {
        if (imageFile is { Length: > 0 })
        {
            await using var stream = imageFile.OpenReadStream();
            var upload = await fileStorage.SaveImageAsync(new FileUploadRequest
            {
                Content = stream,
                FileName = imageFile.FileName,
                Length = imageFile.Length,
                Folder = "products"
            }, ct);

            if (!upload.IsSuccess)
            {
                ModelState.AddModelError(string.Empty, upload.ErrorMessage ?? "Tải ảnh thất bại.");
            }
            else
            {
                fileStorage.DeleteIfLocalUpload(model.ImageUrl);
                model.ImageUrl = upload.PublicUrl;
            }
        }

        if (!ModelState.IsValid)
        {
            await PopulateDropdownsAsync(ct);
            ViewData["Title"] = "Chỉnh sửa sản phẩm";
            return View("Form", model);
        }

        var result = await productService.UpdateAsync(model, ct);
        if (!result.IsSuccess)
        {
            ModelState.AddModelError(string.Empty, result.ErrorMessage ?? "Lỗi cập nhật sản phẩm.");
            await PopulateDropdownsAsync(ct);
            ViewData["Title"] = "Chỉnh sửa sản phẩm";
            return View("Form", model);
        }

        TempData["Success"] = result.Message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id, CancellationToken ct)
    {
        var result = await productService.ToggleActiveAsync(id, ct);
        TempData[result.IsSuccess ? "Success" : "Error"] = result.IsSuccess ? result.Message : result.ErrorMessage;
        return RedirectToAction(nameof(Index));
    }

    private async Task PopulateDropdownsAsync(CancellationToken ct)
    {
        var categories = await categoryService.GetAllAsync(ct);
        var suppliers = await categoryService.GetAllSuppliersAsync(ct);
        ViewBag.Categories = new SelectList(categories, "Id", "Name");
        ViewBag.Suppliers = new SelectList(suppliers, "Id", "CompanyName");
    }
}
