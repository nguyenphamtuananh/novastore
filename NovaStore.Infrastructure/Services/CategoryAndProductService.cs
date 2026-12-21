using Microsoft.EntityFrameworkCore;
using NovaStore.Application.DTOs;
using NovaStore.Application.Helpers;
using NovaStore.Application.Interfaces;
using NovaStore.Application.Validators;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Entities;
using NovaStore.Infrastructure.Persistence;

namespace NovaStore.Infrastructure.Services;

public class CategoryService(NovaStoreDbContext db) : ICategoryService
{
    public Task<List<Category>> GetAllAsync(CancellationToken ct = default)
    {
        return db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);
    }

    public Task<Category?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        return db.Categories
            .AsNoTracking()
            .FirstOrDefaultAsync(c => c.Slug == slug, ct);
    }

    public Task<List<Supplier>> GetAllSuppliersAsync(CancellationToken ct = default)
    {
        return db.Suppliers
            .AsNoTracking()
            .OrderBy(s => s.CompanyName)
            .ToListAsync(ct);
    }
}

public class ProductService(NovaStoreDbContext db) : IProductService
{
    public async Task<HomeViewModel> GetHomeDataAsync(CancellationToken ct = default)
    {
        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        var categoryCounts = await db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        var activeQuery = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => p.IsActive);

        var featured = await activeQuery
            .OrderByDescending(p => p.ViewCount)
            .Take(8)
            .ToListAsync(ct);

        var discounted = await activeQuery
            .Where(p => p.DiscountPercent > 0)
            .OrderByDescending(p => p.DiscountPercent)
            .Take(4)
            .ToListAsync(ct);

        var newest = await activeQuery
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(4)
            .ToListAsync(ct);

        var explore = await activeQuery
            .OrderByDescending(p => p.ViewCount)
            .ToListAsync(ct);

        return new HomeViewModel
        {
            Categories = categories,
            CategoryProductCounts = categoryCounts,
            FeaturedProducts = featured,
            DiscountedProducts = discounted,
            NewestProducts = newest,
            ExploreProducts = explore
        };
    }

    public async Task<ProductListViewModel> GetCatalogAsync(
        string? categorySlug,
        string? query,
        string? sortBy,
        int page = 1,
        int pageSize = 12,
        decimal? minPrice = null,
        decimal? maxPrice = null,
        CancellationToken ct = default)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 48);

        var categories = await db.Categories
            .AsNoTracking()
            .OrderBy(c => c.DisplayOrder)
            .ThenBy(c => c.Name)
            .ToListAsync(ct);

        var categoryCounts = await db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .GroupBy(p => p.CategoryId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Key, x => x.Count, ct);

        Category? currentCategory = null;
        var productsQuery = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => p.IsActive);

        if (!string.IsNullOrWhiteSpace(categorySlug))
        {
            currentCategory = categories.FirstOrDefault(c =>
                string.Equals(c.Slug, categorySlug, StringComparison.OrdinalIgnoreCase));
            if (currentCategory is not null)
            {
                productsQuery = productsQuery.Where(p => p.CategoryId == currentCategory.Id);
            }
            else
            {
                productsQuery = productsQuery.Where(p => false);
            }
        }

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            productsQuery = productsQuery.Where(p =>
                p.Name.Contains(term) ||
                (p.ShortDescription != null && p.ShortDescription.Contains(term)) ||
                p.Supplier.CompanyName.Contains(term));
        }

        if (minPrice.HasValue && minPrice.Value > 0)
        {
            var minVal = (double)minPrice.Value;
            productsQuery = productsQuery.Where(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m) >= minVal);
        }

        if (maxPrice.HasValue && maxPrice.Value > 0)
        {
            var maxVal = (double)maxPrice.Value;
            productsQuery = productsQuery.Where(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m) <= maxVal);
        }

        productsQuery = sortBy switch
        {
            "price_asc" => productsQuery.OrderBy(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m)),
            "price_desc" => productsQuery.OrderByDescending(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m)),
            "popular" => productsQuery.OrderByDescending(p => p.ViewCount),
            "discount" => productsQuery.OrderByDescending(p => p.DiscountPercent),
            _ => productsQuery.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
        };

        var totalItems = await productsQuery.CountAsync(ct);
        var totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
        page = Math.Min(page, totalPages);

        var products = await productsQuery
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new ProductListViewModel
        {
            Products = products,
            Categories = categories,
            CategoryProductCounts = categoryCounts,
            CurrentCategory = currentCategory,
            SearchQuery = query,
            SortBy = sortBy,
            MinPrice = minPrice,
            MaxPrice = maxPrice,
            CurrentPage = page,
            TotalPages = totalPages,
            TotalItems = totalItems
        };
    }

    public Task<Product?> GetByIdAsync(int id, bool includeInactive = false, CancellationToken ct = default)
    {
        var query = db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .Where(p => p.Id == id);

        if (!includeInactive)
            query = query.Where(p => p.IsActive);

        return query.FirstOrDefaultAsync(ct);
    }

    public async Task<ProductDetailViewModel?> GetDetailBySlugAsync(
        string slug,
        string shareUrl,
        string baseUrl,
        CancellationToken ct = default)
    {
        var product = await db.Products
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .FirstOrDefaultAsync(p => p.Slug == slug && p.IsActive, ct);

        if (product is null)
            return null;

        product.ViewCount += 1;
        await db.SaveChangesAsync(ct);

        var related = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Where(p => p.IsActive && p.CategoryId == product.CategoryId && p.Id != product.Id)
            .OrderByDescending(p => p.ViewCount)
            .Take(4)
            .ToListAsync(ct);

        var absoluteImage = SeoHelper.ToAbsoluteUrl(
            baseUrl,
            string.IsNullOrWhiteSpace(product.ImageUrl) ? DomainConstants.PlaceholderImageUrl : product.ImageUrl);

        return new ProductDetailViewModel
        {
            Product = product,
            RelatedProducts = related,
            ShareUrl = shareUrl,
            AbsoluteImageUrl = absoluteImage
        };
    }

    public Task<List<Product>> GetAllForAdminAsync(string? query = null, CancellationToken ct = default)
    {
        var q = db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query))
        {
            var term = query.Trim();
            q = q.Where(p => p.Name.Contains(term) || p.Slug.Contains(term));
        }

        return q.OrderByDescending(p => p.Id).ToListAsync(ct);
    }

    public Task<List<Product>> GetActiveForSitemapAsync(CancellationToken ct = default)
    {
        return db.Products
            .AsNoTracking()
            .Where(p => p.IsActive)
            .OrderBy(p => p.Id)
            .ToListAsync(ct);
    }

    public async Task<OperationResult<Product>> CreateAsync(
        ProductFormViewModel model,
        CancellationToken ct = default)
    {
        var validation = ProductValidator.Validate(model);
        if (!validation.IsSuccess)
            return OperationResult<Product>.Fail(validation.ErrorMessage!);

        var baseSlug = SlugHelper.Generate(string.IsNullOrWhiteSpace(model.Slug) ? model.Name : model.Slug);
        var slug = await EnsureUniqueSlugAsync(baseSlug, null, ct);

        var product = new Product
        {
            Name = model.Name.Trim(),
            Slug = slug,
            CategoryId = model.CategoryId,
            SupplierId = model.SupplierId,
            UnitDescription = model.UnitDescription?.Trim(),
            Price = model.Price,
            DiscountPercent = model.DiscountPercent,
            StockQuantity = model.StockQuantity,
            ImageUrl = string.IsNullOrWhiteSpace(model.ImageUrl) ? DomainConstants.PlaceholderImageUrl : model.ImageUrl,
            ShortDescription = model.ShortDescription?.Trim(),
            Description = model.Description,
            MetaTitle = BuildProductMetaTitle(model.MetaTitle, model.Name),
            MetaDescription = SeoHelper.BuildMetaDescription(model.MetaDescription, model.ShortDescription, model.Name),
            IsActive = model.IsActive,
            CreatedAt = DateTime.UtcNow
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);
        return OperationResult<Product>.Ok(product, "Thêm sản phẩm mới thành công.");
    }

    public async Task<OperationResult<Product>> UpdateAsync(
        ProductFormViewModel model,
        CancellationToken ct = default)
    {
        var validation = ProductValidator.Validate(model);
        if (!validation.IsSuccess)
            return OperationResult<Product>.Fail(validation.ErrorMessage!);

        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == model.Id, ct);
        if (product is null)
            return OperationResult<Product>.Fail("Không tìm thấy sản phẩm.");

        var baseSlug = SlugHelper.Generate(string.IsNullOrWhiteSpace(model.Slug) ? model.Name : model.Slug);
        product.Slug = await EnsureUniqueSlugAsync(baseSlug, product.Id, ct);
        product.Name = model.Name.Trim();
        product.CategoryId = model.CategoryId;
        product.SupplierId = model.SupplierId;
        product.UnitDescription = model.UnitDescription?.Trim();
        product.Price = model.Price;
        product.DiscountPercent = model.DiscountPercent;
        product.StockQuantity = model.StockQuantity;
        if (!string.IsNullOrWhiteSpace(model.ImageUrl))
            product.ImageUrl = model.ImageUrl;
        product.ShortDescription = model.ShortDescription?.Trim();
        product.Description = model.Description;
        product.MetaTitle = BuildProductMetaTitle(model.MetaTitle, model.Name);
        product.MetaDescription = SeoHelper.BuildMetaDescription(model.MetaDescription, model.ShortDescription, model.Name);
        product.IsActive = model.IsActive;

        await db.SaveChangesAsync(ct);
        return OperationResult<Product>.Ok(product, "Cập nhật sản phẩm thành công.");
    }

    public async Task<OperationResult> ToggleActiveAsync(int id, CancellationToken ct = default)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == id, ct);
        if (product is null)
            return OperationResult.Fail("Không tìm thấy sản phẩm.");

        product.IsActive = !product.IsActive;
        await db.SaveChangesAsync(ct);
        return OperationResult.Ok(product.IsActive ? "Đã bật hiển thị sản phẩm." : "Đã ẩn sản phẩm.");
    }

    private async Task<string> EnsureUniqueSlugAsync(string baseSlug, int? excludeId, CancellationToken ct)
    {
        var candidate = string.IsNullOrWhiteSpace(baseSlug) ? $"san-pham-{Guid.NewGuid():N}"[..16] : baseSlug;
        var suffix = 1;
        while (await db.Products.AnyAsync(p => p.Slug == candidate && p.Id != excludeId, ct))
        {
            suffix++;
            candidate = $"{baseSlug}-{suffix}";
        }
        return candidate;
    }

    private static string BuildProductMetaTitle(string? metaTitle, string productName)
    {
        var built = SeoHelper.BuildTitle(string.IsNullOrWhiteSpace(metaTitle) ? productName : metaTitle);
        return built.Length > 70 ? built[..70] : built;
    }
}
