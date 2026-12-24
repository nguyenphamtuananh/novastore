using System.Globalization;
using System.Text;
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

        int totalItems;
        int totalPages;
        List<Product> products;

        if (!string.IsNullOrWhiteSpace(query))
        {
            var tokens = NormalizeForSearch(query)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
            var normalizedQuery = string.Join(' ', tokens);

            var candidates = await productsQuery.ToListAsync(ct);
            List<Product> matched;

            if (tokens.Length == 0)
            {
                matched = candidates;
            }
            else
            {
                var exactCategory = currentCategory is null
                    ? categories.FirstOrDefault(c =>
                        string.Equals(NormalizeForSearch(c.Name), normalizedQuery, StringComparison.Ordinal) ||
                        string.Equals(NormalizeForSearch(c.Slug.Replace('-', ' ')), normalizedQuery, StringComparison.Ordinal))
                    : null;

                if (exactCategory is not null)
                {
                    matched = candidates
                        .Where(p => p.CategoryId == exactCategory.Id)
                        .ToList();
                }
                else
                {
                    // Tier 1: match product identity (name, category, slug) so category/product queries
                    // like "màn hình" do not pull in laptops that only mention "màn hình" in specs.
                    matched = candidates
                        .Where(p =>
                        {
                            var primaryHaystack = NormalizeForSearch($"{p.Name} {p.Category.Name} {p.Slug.Replace('-', ' ')}");
                            return tokens.All(t => primaryHaystack.Contains(t, StringComparison.Ordinal));
                        })
                        .ToList();

                    // Tier 2: fall back to description & supplier so spec searches ("rtx 4060", "chống ồn", "240hz") still work.
                    if (matched.Count == 0)
                    {
                        matched = candidates
                            .Where(p =>
                            {
                                var extendedHaystack = NormalizeForSearch(
                                    $"{p.Name} {p.Category.Name} {p.Slug.Replace('-', ' ')} {p.ShortDescription} {p.Supplier.CompanyName}");
                                return tokens.All(t => extendedHaystack.Contains(t, StringComparison.Ordinal));
                            })
                            .ToList();
                    }
                }
            }

            matched = sortBy switch
            {
                "price_asc" => matched.OrderBy(p => p.FinalPrice).ToList(),
                "price_desc" => matched.OrderByDescending(p => p.FinalPrice).ToList(),
                "popular" => matched.OrderByDescending(p => p.ViewCount).ToList(),
                "discount" => matched.OrderByDescending(p => p.DiscountPercent).ToList(),
                _ => matched.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id).ToList()
            };

            totalItems = matched.Count;
            totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
            page = Math.Min(page, totalPages);
            products = matched.Skip((page - 1) * pageSize).Take(pageSize).ToList();
        }
        else
        {
            productsQuery = sortBy switch
            {
                "price_asc" => productsQuery.OrderBy(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m)),
                "price_desc" => productsQuery.OrderByDescending(p => (double)(p.Price * (100 - p.DiscountPercent) / 100m)),
                "popular" => productsQuery.OrderByDescending(p => p.ViewCount),
                "discount" => productsQuery.OrderByDescending(p => p.DiscountPercent),
                _ => productsQuery.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id)
            };

            totalItems = await productsQuery.CountAsync(ct);
            totalPages = Math.Max(1, (int)Math.Ceiling(totalItems / (double)pageSize));
            page = Math.Min(page, totalPages);

            products = await productsQuery
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(ct);
        }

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

    public async Task<List<Product>> GetAllForAdminAsync(string? query = null, CancellationToken ct = default)
    {
        var list = await db.Products
            .AsNoTracking()
            .Include(p => p.Category)
            .Include(p => p.Supplier)
            .OrderByDescending(p => p.Id)
            .ToListAsync(ct);

        if (!string.IsNullOrWhiteSpace(query))
        {
            var tokens = NormalizeForSearch(query)
                .Split(' ', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            list = list
                .Where(p =>
                {
                    var haystack = NormalizeForSearch($"{p.Name} {p.Slug} {p.Category.Name} {p.Supplier.CompanyName}");
                    return tokens.All(t => haystack.Contains(t, StringComparison.Ordinal));
                })
                .ToList();
        }

        return list;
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
            Description = HtmlSanitizerHelper.Sanitize(model.Description),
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
        product.Description = HtmlSanitizerHelper.Sanitize(model.Description);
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

    private static string NormalizeForSearch(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
            return string.Empty;

        var decomposed = input.Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (var ch in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(ch);
            if (category == UnicodeCategory.NonSpacingMark)
                continue;

            sb.Append(ch switch
            {
                'đ' or 'Đ' => 'd',
                _ => ch
            });
        }

        return sb.ToString().Normalize(NormalizationForm.FormC).ToLowerInvariant();
    }
}
