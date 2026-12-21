using NovaStore.Application.DTOs;
using NovaStore.Application.ViewModels;
using NovaStore.Domain.Entities;

namespace NovaStore.Application.Interfaces;

public interface ICategoryService
{
    Task<List<Category>> GetAllAsync(CancellationToken ct = default);
    Task<Category?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<List<Supplier>> GetAllSuppliersAsync(CancellationToken ct = default);
}

public interface IProductService
{
    Task<HomeViewModel> GetHomeDataAsync(CancellationToken ct = default);
    Task<ProductListViewModel> GetCatalogAsync(string? categorySlug, string? query, string? sortBy, int page = 1, int pageSize = 12, decimal? minPrice = null, decimal? maxPrice = null, CancellationToken ct = default);
    Task<Product?> GetByIdAsync(int id, bool includeInactive = false, CancellationToken ct = default);
    Task<ProductDetailViewModel?> GetDetailBySlugAsync(string slug, string shareUrl, string baseUrl, CancellationToken ct = default);
    Task<List<Product>> GetAllForAdminAsync(string? query = null, CancellationToken ct = default);
    Task<List<Product>> GetActiveForSitemapAsync(CancellationToken ct = default);
    Task<OperationResult<Product>> CreateAsync(ProductFormViewModel model, CancellationToken ct = default);
    Task<OperationResult<Product>> UpdateAsync(ProductFormViewModel model, CancellationToken ct = default);
    Task<OperationResult> ToggleActiveAsync(int id, CancellationToken ct = default);
}

public interface IAuthService
{
    Task<OperationResult<AppUser>> AuthenticateAsync(string usernameOrEmail, string password, CancellationToken ct = default);
    Task<OperationResult<AppUser>> RegisterAsync(RegisterViewModel model, CancellationToken ct = default);
    Task<AppUser?> GetByIdAsync(int userId, CancellationToken ct = default);
    Task<OperationResult<AppUser>> UpdateProfileAsync(int userId, ProfileViewModel model, string? newAvatarUrl = null, CancellationToken ct = default);
}
