using Microsoft.AspNetCore.Mvc;
using NovaStore.Application.Interfaces;
using NovaStore.Web.Services;

namespace NovaStore.Web.ViewComponents;

public class CartBadgeViewComponent(ISessionCartService cartService) : ViewComponent
{
    public IViewComponentResult Invoke()
    {
        var cart = cartService.GetCart();
        return View(cart.TotalQuantity);
    }
}

public class CategoryNavViewComponent(ICategoryService categoryService) : ViewComponent
{
    public async Task<IViewComponentResult> InvokeAsync()
    {
        var categories = await categoryService.GetAllAsync();
        return View(categories);
    }
}
