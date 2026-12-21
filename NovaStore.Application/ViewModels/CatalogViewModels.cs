using NovaStore.Domain.Entities;

namespace NovaStore.Application.ViewModels;

public class HomeViewModel
{
    public List<Category> Categories { get; set; } = [];
    public Dictionary<int, int> CategoryProductCounts { get; set; } = [];
    public List<Product> FeaturedProducts { get; set; } = [];
    public List<Product> DiscountedProducts { get; set; } = [];
    public List<Product> NewestProducts { get; set; } = [];
    public List<Product> ExploreProducts { get; set; } = [];
}

public class ProductListViewModel
{
    public List<Product> Products { get; set; } = [];
    public List<Category> Categories { get; set; } = [];
    public Dictionary<int, int> CategoryProductCounts { get; set; } = [];
    public Category? CurrentCategory { get; set; }
    public string? SearchQuery { get; set; }
    public string? SortBy { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public int CurrentPage { get; set; } = 1;
    public int TotalPages { get; set; } = 1;
    public int TotalItems { get; set; }
}

public class ProductDetailViewModel
{
    public required Product Product { get; set; }
    public List<Product> RelatedProducts { get; set; } = [];
    public string ShareUrl { get; set; } = string.Empty;
    public string AbsoluteImageUrl { get; set; } = string.Empty;
}
