using System.ComponentModel.DataAnnotations;
using NovaStore.Domain.Enums;

namespace NovaStore.Application.ViewModels;

public class ProductFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập tên sản phẩm.")]
    [StringLength(200, ErrorMessage = "Tên sản phẩm tối đa 200 ký tự.")]
    [Display(Name = "Tên sản phẩm")]
    public string Name { get; set; } = string.Empty;

    [StringLength(220, ErrorMessage = "Slug tối đa 220 ký tự.")]
    [Display(Name = "Slug URL (để trống để tự sinh)")]
    public string? Slug { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn danh mục.")]
    [Display(Name = "Danh mục")]
    public int CategoryId { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn nhà cung cấp.")]
    [Display(Name = "Nhà cung cấp")]
    public int SupplierId { get; set; }

    [StringLength(120)]
    [Display(Name = "Đơn vị / Quy cách")]
    public string? UnitDescription { get; set; }

    [Required(ErrorMessage = "Vui lòng nhập giá bán.")]
    [Range(1000, 500000000, ErrorMessage = "Giá bán từ 1.000 đến 500.000.000 VNĐ.")]
    [Display(Name = "Giá gốc (VNĐ)")]
    public decimal Price { get; set; }

    [Range(0, 90, ErrorMessage = "Giảm giá từ 0% đến 90%.")]
    [Display(Name = "Giảm giá (%)")]
    public int DiscountPercent { get; set; }

    [Range(0, 100000, ErrorMessage = "Tồn kho không hợp lệ.")]
    [Display(Name = "Số lượng tồn kho")]
    public int StockQuantity { get; set; }

    [Display(Name = "Ảnh sản phẩm hiện tại")]
    public string? ImageUrl { get; set; }

    [StringLength(300, ErrorMessage = "Mô tả ngắn tối đa 300 ký tự.")]
    [Display(Name = "Mô tả ngắn")]
    public string? ShortDescription { get; set; }

    [Display(Name = "Mô tả chi tiết")]
    public string? Description { get; set; }

    [StringLength(70, ErrorMessage = "Meta Title tối đa 70 ký tự.")]
    [Display(Name = "SEO Meta Title (35-65 ký tự)")]
    public string? MetaTitle { get; set; }

    [StringLength(160, ErrorMessage = "Meta Description tối đa 160 ký tự.")]
    [Display(Name = "SEO Meta Description (140-158 ký tự)")]
    public string? MetaDescription { get; set; }

    [Display(Name = "Hiển thị kinh doanh")]
    public bool IsActive { get; set; } = true;
}

public class CheckoutViewModel
{
    public bool UseAccountInfo { get; set; } = true;

    [Required(ErrorMessage = "Vui lòng nhập họ tên người nhận.")]
    [StringLength(120, ErrorMessage = "Họ tên tối đa 120 ký tự.")]
    [Display(Name = "Họ và tên người nhận")]
    public string ReceiverName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập số điện thoại.")]
    [RegularExpression(@"^(0|\+84)\d{8,10}$", ErrorMessage = "Số điện thoại Việt Nam không hợp lệ.")]
    [Display(Name = "Số điện thoại")]
    public string ReceiverPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Vui lòng nhập địa chỉ giao hàng.")]
    [StringLength(255, ErrorMessage = "Địa chỉ tối đa 255 ký tự.")]
    [Display(Name = "Địa chỉ giao hàng")]
    public string ShippingAddress { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Ghi chú tối đa 500 ký tự.")]
    [Display(Name = "Ghi chú đơn hàng")]
    public string? Note { get; set; }

    [Required(ErrorMessage = "Vui lòng chọn phương thức thanh toán.")]
    [Display(Name = "Phương thức thanh toán")]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cod;
}
