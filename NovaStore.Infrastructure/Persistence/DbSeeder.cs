using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using NovaStore.Application.Helpers;
using NovaStore.Domain.Constants;
using NovaStore.Domain.Entities;

namespace NovaStore.Infrastructure.Persistence;

public static class DbSeeder
{
    public static async Task SeedAsync(
        NovaStoreDbContext db,
        IPasswordHasher<AppUser> passwordHasher,
        ILogger logger)
    {
        if (!await db.AppUsers.AnyAsync())
        {
            var admin = new AppUser
            {
                Username = "admin",
                FullName = "Quản trị viên NovaStore",
                Email = "admin@novastore.vn",
                Phone = "0901234567",
                Address = "227 Nguyễn Văn Cừ, Phường 4, Quận 5, TP. Hồ Chí Minh",
                Role = DomainConstants.Roles.Admin,
                AvatarUrl = DomainConstants.PlaceholderImageUrl,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            admin.PasswordHash = passwordHasher.HashPassword(admin, "Admin@123");

            var customer = new AppUser
            {
                Username = "customer",
                FullName = "Nguyễn Minh Anh",
                Email = "customer@novastore.vn",
                Phone = "0912345678",
                Address = "123 Lê Lợi, Phường Bến Thành, Quận 1, TP. Hồ Chí Minh",
                Role = DomainConstants.Roles.Customer,
                AvatarUrl = DomainConstants.PlaceholderImageUrl,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };
            customer.PasswordHash = passwordHasher.HashPassword(customer, "Customer@123");

            db.AppUsers.AddRange(admin, customer);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded default Admin and Customer users.");
        }

        if (!await db.Categories.AnyAsync())
        {
            var categories = new List<Category>
            {
                new()
                {
                    Name = "Laptop",
                    Slug = "laptop",
                    Description = "Laptop văn phòng, lập trình, đồ họa và gaming chính hãng bảo hành đầy đủ.",
                    ImageUrl = "/images/products/laptop-asus-zenbook-14-oled.png",
                    DisplayOrder = 1
                },
                new()
                {
                    Name = "Bàn phím cơ",
                    Slug = "ban-phim-co",
                    Description = "Bàn phím cơ không dây custom, hot-swap mượt mà cho làm việc và chơi game.",
                    ImageUrl = "/images/products/ban-phim-co-keychron-q1-pro.png",
                    DisplayOrder = 2
                },
                new()
                {
                    Name = "Chuột Gaming",
                    Slug = "chuot-gaming",
                    Description = "Chuột gaming siêu nhẹ, cảm biến chính xác cao và chuột công thái học văn phòng.",
                    ImageUrl = "/images/products/chuot-gaming-logitech-g-pro-x-superlight-2.png",
                    DisplayOrder = 3
                },
                new()
                {
                    Name = "Tai nghe",
                    Slug = "tai-nghe",
                    Description = "Tai nghe chống ồn chủ động ANC và headset gaming âm thanh vòm sống động.",
                    ImageUrl = "/images/products/tai-nghe-sony-wh-1000xm5.png",
                    DisplayOrder = 4
                },
                new()
                {
                    Name = "Màn hình",
                    Slug = "man-hinh",
                    Description = "Màn hình máy tính 2K, 4K chuẩn màu đồ họa và màn hình gaming tần số quét cao.",
                    ImageUrl = "/images/products/man-hinh-lg-ultragear-27gr95qe.png",
                    DisplayOrder = 5
                }
            };

            db.Categories.AddRange(categories);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded 5 product categories.");
        }

        if (!await db.Suppliers.AnyAsync())
        {
            var suppliers = new List<Supplier>
            {
                new()
                {
                    CompanyName = "ASUS Việt Nam",
                    LogoUrl = DomainConstants.PlaceholderImageUrl,
                    Email = "partner@asus.vn",
                    Phone = "18006588",
                    Address = "Tầng 12, Tòa nhà Viettel, Quận 10, TP. Hồ Chí Minh"
                },
                new()
                {
                    CompanyName = "Logitech G Official",
                    LogoUrl = DomainConstants.PlaceholderImageUrl,
                    Email = "support@logitech.vn",
                    Phone = "02838221100",
                    Address = "Tòa nhà Saigon Centre, Quận 1, TP. Hồ Chí Minh"
                },
                new()
                {
                    CompanyName = "Keychron Vietnam",
                    LogoUrl = DomainConstants.PlaceholderImageUrl,
                    Email = "hello@keychron.vn",
                    Phone = "02839304455",
                    Address = "45 Nguyễn Đình Chiểu, Quận 1, TP. Hồ Chí Minh"
                },
                new()
                {
                    CompanyName = "LG & Sony Vietnam",
                    LogoUrl = DomainConstants.PlaceholderImageUrl,
                    Email = "b2b@lgsony.vn",
                    Phone = "18001503",
                    Address = "102 Nguyễn Thị Minh Khai, Quận 3, TP. Hồ Chí Minh"
                }
            };

            db.Suppliers.AddRange(suppliers);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded 4 suppliers.");
        }

        if (!await db.Products.AnyAsync())
        {
            var catMap = await db.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);
            var supList = await db.Suppliers.OrderBy(s => s.Id).ToListAsync();
            var asusId = supList[0].Id;
            var logitechId = supList[1].Id;
            var keychronId = supList[2].Id;
            var lgSonyId = supList[3].Id;

            var products = new List<Product>
            {
                // Laptop (4)
                CreateProduct("ASUS Zenbook 14 OLED UX3405", "laptop-asus-zenbook-14-oled", catMap["laptop"], asusId,
                    "1 Máy (Bảo hành 24T)", 28990000m, 10, 18,
                    "Ultrabook mỏng nhẹ 1.2kg trang bị chip Intel Core Ultra 5, RAM 16GB LPDDR5X và màn hình OLED 3K 120Hz chuẩn màu.",
                    "<p>ASUS Zenbook 14 OLED UX3405 sở hữu khung nhôm nguyên khối cao cấp, độ dày chỉ 14.9mm phù hợp doanh nhân và sinh viên công nghệ thường xuyên di chuyển.</p><ul><li>CPU: Intel Core Ultra 5 125H</li><li>RAM: 16GB LPDDR5X, SSD: 512GB PCIe 4.0</li><li>Màn hình: 14 inch 3K OLED 120Hz, 100% DCI-P3</li><li>Pin: 75Wh dùng lên đến 15 giờ liên tục</li></ul>",
                    "ASUS Zenbook 14 OLED UX3405 chính hãng | NovaStore", 420),

                CreateProduct("ASUS ROG Zephyrus G14 2025", "laptop-asus-rog-zephyrus-g14", catMap["laptop"], asusId,
                    "1 Máy (Bảo hành 24T)", 46990000m, 8, 9,
                    "Laptop gaming gọn nhẹ hàng đầu với AMD Ryzen 9, RTX 4060 8GB và màn hình ROG Nebula OLED sắc nét.",
                    "<p>ROG Zephyrus G14 mang hiệu năng đồ họa và chơi game đỉnh cao trong thân máy nhôm CNC tối giản chỉ 1.5kg.</p><ul><li>CPU: AMD Ryzen 9 8945HS</li><li>GPU: NVIDIA GeForce RTX 4060 8GB GDDR6</li><li>RAM: 32GB LPDDR5X, SSD: 1TB NVMe</li><li>Màn hình: 14 inch 3K OLED 120Hz G-Sync</li></ul>",
                    "Laptop gaming ASUS ROG Zephyrus G14 | NovaStore", 510),

                CreateProduct("ASUS Vivobook Pro 15 OLED", "laptop-asus-vivobook-pro-15", catMap["laptop"], asusId,
                    "1 Máy (Bảo hành 24T)", 24490000m, 12, 22,
                    "Laptop sáng tạo nội dung cân bằng giữa giá và hiệu năng với RTX 3050, màn hình OLED FHD+ và tản nhiệt mát mẻ.",
                    "<p>Vivobook Pro 15 OLED đáp ứng mượt mà Photoshop, Premiere Pro và lập trình đa nhiệm hằng ngày.</p><ul><li>CPU: Intel Core i5-13500H</li><li>GPU: NVIDIA GeForce RTX 3050 4GB</li><li>RAM: 16GB DDR5, SSD: 512GB</li></ul>",
                    "ASUS Vivobook Pro 15 OLED giá tốt | NovaStore", 315),

                CreateProduct("ASUS ExpertBook B9 OLED", "laptop-asus-expertbook-b9", catMap["laptop"], asusId,
                    "1 Máy (Bảo hành 36T)", 39500000m, 5, 7,
                    "Laptop doanh nhân siêu nhẹ dưới 1kg đạt chuẩn độ bền quân đội Mỹ cùng bảo mật vân tay và hồng ngoại IR.",
                    "<p>Thiết kế từ hợp kim magie-lithium siêu bền, ExpertBook B9 tối ưu cho lãnh đạo và kỹ sư hay đi công tác.</p><ul><li>Trọng lượng: 990g siêu nhẹ</li><li>RAM: 32GB LPDDR5, SSD: 1TB PCIe 4.0</li><li>Bảo mật: TPM 2.0, Windows Hello, nắp che webcam</li></ul>",
                    "Laptop doanh nhân ASUS ExpertBook B9 | NovaStore", 180),

                // Bàn phím cơ (3)
                CreateProduct("Bàn phím cơ Keychron Q1 Pro", "ban-phim-co-keychron-q1-pro", catMap["ban-phim-co"], keychronId,
                    "1 Bộ (Layout 75%)", 4590000m, 10, 25,
                    "Bàn phím cơ khung nhôm CNC gasket-mount kết nối Bluetooth 5.1 và dây Type-C, hỗ trợ QMK/VIA tùy biến.",
                    "<p>Keychron Q1 Pro là lựa chọn hàng đầu cho dân lập trình và người yêu thích cảm giác gõ cơ học êm ái, đầm tay.</p><ul><li>Switch: Keychron K Pro Brown/Red (Hot-swap 5 pin)</li><li>Keycap: PBT Double-shot profile KSA</li><li>Pin: 4000mAh dùng nhiều tuần liên tục</li></ul>",
                    "Bàn phím cơ không dây Keychron Q1 Pro | NovaStore", 390),

                CreateProduct("Bàn phím cơ Keychron K8 Pro", "ban-phim-co-keychron-k8-pro", catMap["ban-phim-co"], keychronId,
                    "1 Bộ (Layout TKL)", 2490000m, 15, 34,
                    "Bàn phím cơ TKL không dây tối ưu cho macOS và Windows với lót foam tiêu âm và keycap PBT bền bỉ.",
                    "<p>Keychron K8 Pro kết hợp thiết kế gọn gàng chuẩn TKL cùng khả năng tùy biến phím qua VIA trực tiếp trên trình duyệt.</p><ul><li>Kết nối: Bluetooth 5.1 tối đa 3 thiết bị</li><li>Đèn nền: RGB hướng Nam chống chói</li><li>Hot-swap dễ dàng thay switch không cần hàn</li></ul>",
                    "Bàn phím cơ Keychron K8 Pro TKL | NovaStore", 445),

                CreateProduct("Bàn phím cơ Logitech G Pro X TKL", "ban-phim-co-logitech-g-pro-x-tkl", catMap["ban-phim-co"], logitechId,
                    "1 Bộ (Lightspeed)", 4190000m, 7, 16,
                    "Bàn phím cơ không dây LIGHTSPEED thiết kế cùng tuyển thủ eSports, độ trễ siêu thấp và hộp đựng du lịch.",
                    "<p>Logitech G Pro X TKL mang lại tốc độ phản hồi thi đấu chuyên nghiệp kèm kết nối Bluetooth và USB-C tiện lợi.</p><ul><li>Kết nối: LIGHTSPEED 2.4GHz, Bluetooth, USB-C</li><li>Keycap: Dual-shot PBT chống bóng</li><li>Có phím chuyển đổi chế độ game nhanh</li></ul>",
                    "Bàn phím cơ Logitech G Pro X TKL | NovaStore", 275),

                // Chuột Gaming (3)
                CreateProduct("Chuột Gaming Logitech G Pro X Superlight 2", "chuot-gaming-logitech-g-pro-x-superlight-2", catMap["chuot-gaming"], logitechId,
                    "1 Chiếc (Không dây)", 3490000m, 10, 30,
                    "Chuột gaming không dây siêu nhẹ chỉ 60g với cảm biến HERO 2 32.000 DPI và switch quang lai LIGHTFORCE.",
                    "<p>Superlight 2 được tin dùng rộng rãi trong giải đấu FPS nhờ trọng lượng nhẹ và độ ổn định polling rate 4000Hz.</p><ul><li>Trọng lượng: 60g</li><li>Cảm biến: HERO 2 lên đến 32.000 DPI</li><li>Pin: lên đến 95 giờ, sạc nhanh USB-C</li></ul>",
                    "Chuột Logitech G Pro X Superlight 2 | NovaStore", 640),

                CreateProduct("Chuột công thái học Logitech MX Master 3S", "chuot-logitech-mx-master-3s", catMap["chuot-gaming"], logitechId,
                    "1 Chiếc (Silent Click)", 2490000m, 14, 28,
                    "Chuột không dây cao cấp cho dân văn phòng và sáng tạo nội dung, con lăn MagSpeed siêu êm và cảm biến 8K DPI.",
                    "<p>MX Master 3S hoạt động chính xác trên mọi bề mặt kể cả kính, hỗ trợ chuyển nhanh giữa 3 máy tính bằng Logitech Flow.</p><ul><li>Nút bấm Silent giảm 90% tiếng ồn</li><li>Cảm biến Darkfield 8.000 DPI</li><li>Sạc USB-C dùng 70 ngày liên tục</li></ul>",
                    "Chuột không dây Logitech MX Master 3S | NovaStore", 520),

                CreateProduct("Chuột Gaming Logitech G502 X Plus", "chuot-gaming-logitech-g502-x-plus", catMap["chuot-gaming"], logitechId,
                    "1 Chiếc (RGB LIGHTSYNC)", 3190000m, 12, 19,
                    "Thiết kế huyền thoại nâng cấp switch quang cơ LIGHTFORCE, 13 nút lập trình và dải LED RGB 8 vùng rực rỡ.",
                    "<p>Logitech G502 X Plus phù hợp cả game thủ MOBA/FPS lẫn người dùng cần nhiều phím macro tăng năng suất.</p><ul><li>Cảm biến HERO 25K chính xác từng pixel</li><li>Con lăn kép vô cực / từng nấc</li><li>Tương thích sạc không dây POWERPLAY</li></ul>",
                    "Chuột Logitech G502 X Plus RGB | NovaStore", 295),

                // Tai nghe (3)
                CreateProduct("Tai nghe Sony WH-1000XM5", "tai-nghe-sony-wh-1000xm5", catMap["tai-nghe"], lgSonyId,
                    "1 Chiếc (Bảo hành 12T)", 7490000m, 16, 20,
                    "Tai nghe chụp tai chống ồn chủ động hàng đầu với 8 micro, chất âm Hi-Res Audio LDAC và pin bền 30 giờ.",
                    "<p>Sony WH-1000XM5 loại bỏ hiệu quả tiếng ồn môi trường khi làm việc, họp trực tuyến hay di chuyển đường dài.</p><ul><li>Chống ồn kép 2 bộ xử lý V1 & QN1</li><li>Hỗ trợ LDAC, DSEE Extreme</li><li>Sạc nhanh 3 phút nghe ngay 3 giờ</li></ul>",
                    "Tai nghe chống ồn Sony WH-1000XM5 | NovaStore", 580),

                CreateProduct("Tai nghe Sony WF-1000XM5", "tai-nghe-sony-wf-1000xm5", catMap["tai-nghe"], lgSonyId,
                    "1 Bộ (True Wireless)", 5990000m, 15, 24,
                    "Tai nghe true wireless nhỏ gọn nâng cấp driver Dynamic X 8.4mm, chống ồn sâu và đàm thoại AI rõ nét.",
                    "<p>WF-1000XM5 sở hữu thiết kế bóng bẩy vừa vặn tai người châu Á cùng khả năng kháng nước chuẩn IPX4.</p><ul><li>Thời lượng pin: 8 giờ + 16 giờ hộp sạc</li><li>Kết nối đa điểm Multipoint 2 thiết bị</li><li>Hỗ trợ sạc không dây chuẩn Qi</li></ul>",
                    "Tai nghe Sony WF-1000XM5 chính hãng | NovaStore", 410),

                CreateProduct("Tai nghe Gaming Logitech G Pro X 2", "tai-nghe-gaming-logitech-g-pro-x-2", catMap["tai-nghe"], logitechId,
                    "1 Bộ (LIGHTSPEED)", 5490000m, 9, 14,
                    "Headset gaming không dây màng loa Graphene 50mm cho định vị âm thanh chuẩn xác và micro Blue VO!CE chuyên nghiệp.",
                    "<p>G Pro X 2 Lightspeed kết hợp khung nhôm nhẹ bền bỉ cùng đệm tai memory foam thoáng khí đeo cả ngày không mỏi.</p><ul><li>Màng loa Graphene 50mm tái tạo chi tiết cao</li><li>Kết nối: LIGHTSPEED, Bluetooth và jack 3.5mm</li><li>Pin lên đến 50 giờ liên tục</li></ul>",
                    "Tai nghe Logitech G Pro X 2 Lightspeed | NovaStore", 335),

                // Màn hình (3)
                CreateProduct("Màn hình LG UltraGear 27GR95QE OLED", "man-hinh-lg-ultragear-27gr95qe", catMap["man-hinh"], lgSonyId,
                    "1 Chiếc (27 inch 2K)", 18990000m, 11, 8,
                    "Màn hình gaming OLED 27 inch 2K QHD tần số quét 240Hz, phản hồi 0.03ms GtG và tương thích G-Sync.",
                    "<p>Tấm nền OLED tự phát sáng của LG UltraGear mang đến độ tương phản vô cực, màu đen sâu tuyệt đối và chuyển động siêu mượt.</p><ul><li>Kích thước: 27 inch QHD (2560 x 1440)</li><li>Tần số quét: 240Hz, tốc độ phản hồi 0.03ms</li><li>Cổng kết nối: HDMI 2.1, DisplayPort 1.4</li></ul>",
                    "Màn hình LG UltraGear 27 inch OLED 240Hz | NovaStore", 360),

                CreateProduct("Màn hình LG UltraFine 27UP850K 4K", "man-hinh-lg-ultrafine-27up850k", catMap["man-hinh"], lgSonyId,
                    "1 Chiếc (27 inch 4K)", 10990000m, 13, 15,
                    "Màn hình 4K IPS chuẩn màu 95% DCI-P3, cổng USB-C sạc ngược 90W tiện lợi cho MacBook và laptop Windows.",
                    "<p>LG UltraFine 27UP850K tối ưu cho designer, editor và lập trình viên cần không gian hiển thị sắc nét và chỉ 1 dây cáp kết nối.</p><ul><li>Độ phân giải: 4K UHD (3840 x 2160) HDR400</li><li>Độ phủ màu: 95% DCI-P3</li><li>USB-C Power Delivery 90W, loa tích hợp</li></ul>",
                    "Màn hình đồ họa LG UltraFine 27 inch 4K | NovaStore", 490),

                CreateProduct("Màn hình Sony INZONE M9 4K 144Hz", "man-hinh-sony-inzone-m9", catMap["man-hinh"], lgSonyId,
                    "1 Chiếc (27 inch 4K)", 19490000m, 6, 5,
                    "Màn hình gaming 4K IPS 144Hz đèn nền Full Array Local Dimming tối ưu cho cả PC cấu hình cao và PlayStation 5.",
                    "<p>Sony INZONE M9 sở hữu thiết kế chân đế 3 chân gọn gàng tối ưu góc setup bàn phím chuột gaming.</p><ul><li>Độ phân giải: 4K 144Hz, DisplayHDR 600</li><li>Full Array Local Dimming cho độ sáng ấn tượng</li><li>Auto HDR Tone Mapping khi kết nối PS5</li></ul>",
                    "Màn hình Sony INZONE M9 4K 144Hz | NovaStore", 265)
            };

            db.Products.AddRange(products);
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded 16 tech products.");
        }

        if (!await db.NewsletterSubscribers.AnyAsync())
        {
            db.NewsletterSubscribers.AddRange(
                new NewsletterSubscriber
                {
                    Email = "minhanh@example.com",
                    FullName = "Nguyễn Minh Anh",
                    SubscribedAt = DateTime.UtcNow.AddDays(-5),
                    IsSyncedToMailChimp = false,
                    MailChimpStatus = "LocalOnly"
                },
                new NewsletterSubscriber
                {
                    Email = "quanghuy@example.com",
                    FullName = "Trần Quang Huy",
                    SubscribedAt = DateTime.UtcNow.AddDays(-2),
                    IsSyncedToMailChimp = false,
                    MailChimpStatus = "LocalOnly"
                });
            await db.SaveChangesAsync();
        }
    }

    private static Product CreateProduct(
        string name,
        string slug,
        int categoryId,
        int supplierId,
        string unitDescription,
        decimal price,
        int discountPercent,
        int stockQuantity,
        string shortDescription,
        string description,
        string metaTitle,
        int viewCount)
    {
        return new Product
        {
            Name = name,
            Slug = slug,
            CategoryId = categoryId,
            SupplierId = supplierId,
            UnitDescription = unitDescription,
            Price = price,
            DiscountPercent = discountPercent,
            StockQuantity = stockQuantity,
            ImageUrl = $"/images/products/{slug}.png",
            ShortDescription = shortDescription,
            Description = description,
            MetaTitle = metaTitle.Length > 70 ? metaTitle[..70] : metaTitle,
            MetaDescription = SeoHelper.BuildMetaDescription(shortDescription),
            ViewCount = viewCount,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };
    }
}
