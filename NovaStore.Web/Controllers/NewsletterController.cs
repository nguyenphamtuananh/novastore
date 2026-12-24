using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using NovaStore.Application.Interfaces;
using NovaStore.Application.ViewModels;

namespace NovaStore.Web.Controllers;

public class NewsletterController(IEmailMarketingService marketingService) : Controller
{
    [HttpPost("/newsletter/subscribe")]
    [ValidateAntiForgeryToken]
    [EnableRateLimiting("newsletter")]
    public async Task<IActionResult> Subscribe([FromBody] NewsletterSubscribeRequest request, CancellationToken ct)
    {
        if (!ModelState.IsValid)
        {
            var err = ModelState.Values
                .SelectMany(v => v.Errors)
                .Select(e => e.ErrorMessage)
                .FirstOrDefault() ?? "Địa chỉ email không hợp lệ.";
            return BadRequest(new NewsletterSubscribeResult { IsSuccess = false, Message = err });
        }

        var result = await marketingService.SubscribeAsync(request, ct);
        return Ok(result);
    }
}
