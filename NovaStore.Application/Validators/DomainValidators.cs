using NovaStore.Application.DTOs;
using NovaStore.Application.ViewModels;

namespace NovaStore.Application.Validators;

public static class CheckoutValidator
{
    public static OperationResult Validate(CheckoutViewModel model, CartSummaryDto cart)
    {
        if (cart.IsEmpty)
            return OperationResult.Fail("Giỏ hàng của bạn đang trống.");

        if (string.IsNullOrWhiteSpace(model.ReceiverName))
            return OperationResult.Fail("Vui lòng nhập họ tên người nhận.");

        if (string.IsNullOrWhiteSpace(model.ReceiverPhone))
            return OperationResult.Fail("Vui lòng nhập số điện thoại người nhận.");

        if (string.IsNullOrWhiteSpace(model.ShippingAddress))
            return OperationResult.Fail("Vui lòng nhập địa chỉ giao hàng.");

        return OperationResult.Ok();
    }
}

public static class ProductValidator
{
    public static OperationResult Validate(ProductFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Name))
            return OperationResult.Fail("Tên sản phẩm không được để trống.");

        if (model.Price < 1000)
            return OperationResult.Fail("Giá bán phải từ 1.000 VNĐ trở lên.");

        if (model.DiscountPercent is < 0 or > 90)
            return OperationResult.Fail("Phần trăm giảm giá phải từ 0 đến 90.");

        if (model.StockQuantity < 0)
            return OperationResult.Fail("Số lượng tồn kho không được âm.");

        return OperationResult.Ok();
    }
}

public static class EmailCampaignValidator
{
    public static OperationResult Validate(SendCampaignViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Title))
            return OperationResult.Fail("Vui lòng nhập tên chiến dịch.");

        if (string.IsNullOrWhiteSpace(model.Subject))
            return OperationResult.Fail("Vui lòng nhập tiêu đề email.");

        if (string.IsNullOrWhiteSpace(model.HtmlContent))
            return OperationResult.Fail("Vui lòng nhập nội dung HTML email.");

        return OperationResult.Ok();
    }
}
