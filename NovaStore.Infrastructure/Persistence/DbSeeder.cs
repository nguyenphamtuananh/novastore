using System.Text;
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

        // Upsert 6 Categories
        var categorySeeds = new List<Category>
        {
            new()
            {
                Name = "Laptop",
                Slug = "laptop",
                Description = "Laptop văn phòng siêu nhẹ, ultrabook OLED, laptop lập trình, đồ họa và gaming chính hãng bảo hành đầy đủ.",
                ImageUrl = "/images/products/laptop-asus-zenbook-14-oled.jpg",
                DisplayOrder = 1
            },
            new()
            {
                Name = "Bàn phím cơ",
                Slug = "ban-phim-co",
                Description = "Bàn phím cơ không dây custom, hot-swap, magnetic HE và gaming mượt mà cho làm việc lẫn thi đấu.",
                ImageUrl = "/images/products/ban-phim-co-keychron-q1-pro.jpg",
                DisplayOrder = 2
            },
            new()
            {
                Name = "Chuột Gaming",
                Slug = "chuot-gaming",
                Description = "Chuột gaming siêu nhẹ, cảm biến chính xác cao và chuột công thái học văn phòng bảo vệ cổ tay.",
                ImageUrl = "/images/products/chuot-gaming-logitech-g-pro-x-superlight-2.jpg",
                DisplayOrder = 3
            },
            new()
            {
                Name = "Tai nghe",
                Slug = "tai-nghe",
                Description = "Tai nghe chống ồn chủ động ANC, true wireless cao cấp và headset gaming âm thanh vòm sống động.",
                ImageUrl = "/images/products/tai-nghe-sony-wh-1000xm5.jpg",
                DisplayOrder = 4
            },
            new()
            {
                Name = "Màn hình",
                Slug = "man-hinh",
                Description = "Màn hình máy tính 2K, 4K IPS Black chuẩn màu đồ họa và màn hình gaming OLED tần số quét cao.",
                ImageUrl = "/images/products/man-hinh-lg-ultragear-27gr95qe.jpg",
                DisplayOrder = 5
            },
            new()
            {
                Name = "Phụ kiện Công nghệ",
                Slug = "phu-kien-cong-nghe",
                Description = "SSD di động tốc độ cao, củ sạc nhanh GaN, hub chuyển đổi USB-C đa cổng và webcam 4K chuyên nghiệp.",
                ImageUrl = "/images/products/ssd-di-dong-samsung-t7-shield-2tb.jpg",
                DisplayOrder = 6
            }
        };

        var existingCategories = await db.Categories.ToListAsync();
        foreach (var seed in categorySeeds)
        {
            var match = existingCategories.FirstOrDefault(c => c.Slug == seed.Slug);
            if (match is null)
            {
                db.Categories.Add(seed);
            }
            else
            {
                match.Name = seed.Name;
                match.Description = seed.Description;
                match.ImageUrl = seed.ImageUrl;
                match.DisplayOrder = seed.DisplayOrder;
            }
        }
        await db.SaveChangesAsync();

        // Upsert 6 Suppliers
        var supplierSeeds = new List<Supplier>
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
            },
            new()
            {
                CompanyName = "Apple & Dell Authorized VN",
                LogoUrl = DomainConstants.PlaceholderImageUrl,
                Email = "enterprise@appledell.vn",
                Phone = "18006680",
                Address = "65 Lê Lợi, Phường Bến Nghé, Quận 1, TP. Hồ Chí Minh"
            },
            new()
            {
                CompanyName = "Anker & Samsung Official VN",
                LogoUrl = DomainConstants.PlaceholderImageUrl,
                Email = "care@ankersamsung.vn",
                Phone = "18005888",
                Address = "Tầng 8, Bitexco Financial Tower, Quận 1, TP. Hồ Chí Minh"
            }
        };

        var existingSuppliers = await db.Suppliers.ToListAsync();
        foreach (var seed in supplierSeeds)
        {
            if (!existingSuppliers.Any(s => s.CompanyName == seed.CompanyName))
            {
                db.Suppliers.Add(seed);
            }
        }
        await db.SaveChangesAsync();

        var catMap = await db.Categories.ToDictionaryAsync(c => c.Slug, c => c.Id);
        var supMap = await db.Suppliers.ToDictionaryAsync(s => s.CompanyName, s => s.Id);

        int asusId = supMap["ASUS Việt Nam"];
        int logitechId = supMap["Logitech G Official"];
        int keychronId = supMap["Keychron Vietnam"];
        int lgSonyId = supMap["LG & Sony Vietnam"];
        int appleDellId = supMap["Apple & Dell Authorized VN"];
        int ankerSamsungId = supMap["Anker & Samsung Official VN"];

        var productSeeds = new List<Product>
        {
            // === LAPTOP (6) ===
            CreateProduct("ASUS Zenbook 14 OLED UX3405", "laptop-asus-zenbook-14-oled", catMap["laptop"], asusId,
                "1 Máy (Bảo hành 24T)", 28990000m, 10, 18,
                "Ultrabook nhôm nguyên khối mỏng nhẹ 1.2kg trang bị Intel Core Ultra 5, RAM 16GB LPDDR5X và màn hình OLED 3K 120Hz chuẩn màu DCI-P3.",
                BuildRichDescription(
                    "ASUS Zenbook 14 OLED UX3405 là mẫu laptop văn phòng và lập trình cao cấp kết hợp giữa thiết kế siêu mỏng nhẹ 14.9mm với thời lượng pin bền bỉ cả ngày. Màn hình Lumina OLED 3K mang lại độ tương phản sâu và màu sắc chân thực cho công việc sáng tạo lẫn giải trí.",
                    [
                        "Khung nhôm CNC cao cấp chỉ 1.2kg, dễ dàng mang theo đi học và công tác.",
                        "Bộ xử lý Intel Core Ultra 5 tích hợp NPU tăng tốc tác vụ AI hiện đại.",
                        "Màn hình 14 inch 3K OLED 120Hz, độ phủ màu 100% DCI-P3 chống mỏi mắt.",
                        "Pin dung lượng lớn 75Wh hỗ trợ sạc nhanh USB-C Power Delivery."
                    ],
                    [("CPU", "Intel Core Ultra 5 125H (14 nhân, 18 luồng)"), ("RAM", "16GB LPDDR5X 7467MHz"), ("Lưu trữ", "512GB SSD M.2 NVMe PCIe 4.0"), ("Màn hình", "14\" 3K (2880x1800) OLED 120Hz, 600 nits"), ("Trọng lượng", "1.2 kg • Pin 75Wh"), ("Cổng kết nối", "2x Thunderbolt 4, HDMI 2.1, USB-A 3.2, Audio 3.5mm")],
                    "Máy ASUS Zenbook 14 OLED, sạc nhanh Type-C 65W, túi chống sốc chính hãng, sách hướng dẫn. Bảo hành 24 tháng tại trung tâm ASUS toàn quốc."),
                "ASUS Zenbook 14 OLED UX3405 chính hãng | NovaStore", 420),

            CreateProduct("ASUS ROG Zephyrus G14 2025", "laptop-asus-rog-zephyrus-g14", catMap["laptop"], asusId,
                "1 Máy (Bảo hành 24T)", 46990000m, 8, 9,
                "Laptop gaming mỏng nhẹ hàng đầu với AMD Ryzen 9, card RTX 4060 8GB, RAM 32GB và màn hình ROG Nebula OLED 120Hz siêu sắc nét.",
                BuildRichDescription(
                    "ROG Zephyrus G14 tái định nghĩa dòng laptop gaming di động khi gói gọn hiệu năng RTX 4060 mạnh mẽ trong bộ khung nhôm phay CNC tinh tế nặng chỉ 1.5kg. Hệ thống tản nhiệt buồng hơi kết hợp quạt Arc Flow giữ máy mát và êm ái khi render hay chiến game AAA.",
                    [
                        "Thân máy nhôm nguyên khối tối giản kèm dải đèn Slash Lighting độc đáo.",
                        "Card rời NVIDIA GeForce RTX 4060 8GB cân mượt game AAA và dựng phim 4K.",
                        "Màn hình ROG Nebula OLED 120Hz, thời gian phản hồi 0.2ms, hỗ trợ G-Sync.",
                        "Hệ thống 6 loa Dolby Atmos cho âm thanh giải trí sống động như rạp."
                    ],
                    [("CPU", "AMD Ryzen 9 8945HS (8 nhân, 16 luồng)"), ("GPU", "NVIDIA GeForce RTX 4060 8GB GDDR6"), ("RAM", "32GB LPDDR5X"), ("Lưu trữ", "1TB SSD NVMe PCIe 4.0"), ("Màn hình", "14\" 3K OLED 120Hz, 100% DCI-P3"), ("Trọng lượng", "1.5 kg • Wi-Fi 6E")],
                    "Máy ROG Zephyrus G14, adapter sạc 180W, tài liệu hướng dẫn. Bảo hành chính hãng 24 tháng toàn quốc."),
                "Laptop gaming ASUS ROG Zephyrus G14 | NovaStore", 510),

            CreateProduct("ASUS Vivobook Pro 15 OLED", "laptop-asus-vivobook-pro-15", catMap["laptop"], asusId,
                "1 Máy (Bảo hành 24T)", 24490000m, 12, 22,
                "Laptop sáng tạo nội dung cân bằng giữa giá và hiệu năng với RTX 3050, chip Core i5 dòng H, RAM 16GB DDR5 và màn hình OLED FHD+.",
                BuildRichDescription(
                    "Vivobook Pro 15 OLED là lựa chọn đáng giá cho sinh viên thiết kế, dựng video và lập trình viên cần màn hình lớn chuẩn màu kèm card đồ họa rời. Tản nhiệt IceCool Plus giữ hiệu suất ổn định khi chạy Photoshop, Premiere Pro hoặc giả lập Android.",
                    [
                        "Tấm nền OLED 15.6 inch hiển thị màu đen tuyệt đối, đạt chuẩn Pantone Validated.",
                        "Hiệu năng mạnh mẽ từ Intel Core i5 dòng H kết hợp GPU rời RTX 3050.",
                        "Hỗ trợ đầy đủ phím số riêng (Numpad) và bàn di chuột lớn nhạy mượt.",
                        "Cảm biến vân tay tích hợp nút nguồn và nắp che webcam bảo mật."
                    ],
                    [("CPU", "Intel Core i5-13500H"), ("GPU", "NVIDIA GeForce RTX 3050 4GB GDDR6"), ("RAM", "16GB DDR5"), ("Lưu trữ", "512GB SSD NVMe PCIe 4.0"), ("Màn hình", "15.6\" FHD OLED 100% DCI-P3"), ("Trọng lượng", "1.8 kg • Pin 70Wh")],
                    "Máy ASUS Vivobook Pro 15 OLED, củ sạc 120W, tài liệu bảo hành. Bảo hành chính hãng 24 tháng."),
                "ASUS Vivobook Pro 15 OLED giá tốt | NovaStore", 315),

            CreateProduct("ASUS ExpertBook B9 OLED", "laptop-asus-expertbook-b9", catMap["laptop"], asusId,
                "1 Máy (Bảo hành 36T)", 39500000m, 5, 7,
                "Laptop doanh nhân siêu nhẹ dưới 1kg chế tác từ hợp kim magie-lithium bền chuẩn quân đội Mỹ, RAM 32GB và bảo mật cấp doanh nghiệp.",
                BuildRichDescription(
                    "ExpertBook B9 OLED được thiết kế cho lãnh đạo, tư vấn viên và kỹ sư thường xuyên di chuyển. Trọng lượng chỉ 990g giúp bạn làm việc linh hoạt suốt ngày dài mà không mang nặng balo, đồng thời đảm bảo an toàn dữ liệu với chuẩn bảo mật TPM 2.0.",
                    [
                        "Vật liệu magie-lithium nhẹ 990g nhưng vượt qua bài kiểm tra độ bền MIL-STD 810H.",
                        "RAM 32GB và SSD 1TB xử lý mượt mọi báo cáo, bảng tính và máy ảo.",
                        "Đăng nhập nhanh với hồng ngoại IR Windows Hello và cảm biến tiệm cận.",
                        "Gói bảo hành chính hãng 36 tháng tận nơi ưu tiên doanh nghiệp."
                    ],
                    [("CPU", "Intel Core Ultra 7 155U"), ("RAM", "32GB LPDDR5X"), ("Lưu trữ", "1TB SSD NVMe PCIe 4.0"), ("Màn hình", "14\" 2.8K OLED tỷ lệ 16:10"), ("Trọng lượng", "0.99 kg • Pin 63Wh"), ("Bảo mật", "TPM 2.0, Vân tay, IR Camera, Nắp che")],
                    "Máy ASUS ExpertBook B9, sạc nhanh 65W, cáp mạng Micro HDMI to RJ45, bao da. Bảo hành 36 tháng chính hãng."),
                "Laptop doanh nhân ASUS ExpertBook B9 | NovaStore", 180),

            CreateProduct("MacBook Air M3 15 inch", "laptop-macbook-air-m3-15", catMap["laptop"], appleDellId,
                "1 Máy (Bảo hành 12T)", 32990000m, 7, 14,
                "Ultrabook siêu mỏng chỉ 11.5mm không quạt êm tuyệt đối với chip Apple M3 8 nhân, màn hình Liquid Retina 15.3 inch và pin 18 giờ.",
                BuildRichDescription(
                    "MacBook Air M3 15 inch kết hợp không gian hiển thị rộng rãi với khả năng di động đỉnh cao. Thiết kế không quạt tản nhiệt hoạt động hoàn toàn im lặng, đáp ứng mượt mà lập trình Xcode, chỉnh ảnh Lightroom, biên tập video và làm việc văn phòng đa nhiệm.",
                    [
                        "Chip Apple M3 sản xuất tiến trình 3nm tiết kiệm điện, hiệu năng AI vượt trội.",
                        "Pin ấn tượng lên đến 18 giờ xem phim liên tục không cần mang sạc.",
                        "Màn hình Liquid Retina 15.3 inch độ sáng 500 nits hỗ trợ 1 tỷ màu.",
                        "Hệ thống 6 loa âm thanh không gian Spatial Audio và sạc nam châm MagSafe 3."
                    ],
                    [("CPU / GPU", "Apple M3 (8-core CPU, 10-core GPU)"), ("RAM", "16GB Unified Memory"), ("Lưu trữ", "512GB SSD"), ("Màn hình", "15.3\" Liquid Retina (2880x1864), 500 nits"), ("Trọng lượng", "1.51 kg • Mỏng 11.5mm"), ("Kết nối", "MagSafe 3, 2x Thunderbolt/USB 4, Wi-Fi 6E")],
                    "MacBook Air M3 15 inch, bộ sạc đôi USB-C 35W, cáp MagSafe 3 đồng màu. Bảo hành chính hãng Apple Việt Nam 12 tháng."),
                "MacBook Air M3 15 inch chính hãng | NovaStore", 690),

            CreateProduct("Dell XPS 13 9340 OLED", "laptop-dell-xps-13-9340", catMap["laptop"], appleDellId,
                "1 Máy (Bảo hành 24T)", 41990000m, 9, 10,
                "Flagship ultrabook viền siêu mỏng InfinityEdge với thân nhôm CNC, dãy phím cảm ứng tinh giản, Intel Core Ultra 7 và màn 3K OLED.",
                BuildRichDescription(
                    "Dell XPS 13 9340 là biểu tượng thiết kế laptop cao cấp với mặt kính Gorilla Glass 3 liền mạch và bàn di chuột ẩn đầy tương lai. Nhỏ gọn tương đương khổ giấy A4, chiếc máy này mang đến hiệu năng mượt mà và chất lượng hiển thị xuất sắc ở mọi nơi.",
                    [
                        "Thiết kế tương lai với chiếu nghỉ tay kính mờ và hàng phím chức năng LED cảm ứng.",
                        "Màn hình cảm ứng 13.4 inch 3K OLED InfinityEdge gần như không viền.",
                        "Hiệu năng Intel Core Ultra 7 mạnh mẽ tối ưu cho văn phòng và AI cục bộ.",
                        "Trọng lượng chỉ 1.17kg cực kỳ gọn gàng khi bỏ vào túi xách."
                    ],
                    [("CPU", "Intel Core Ultra 7 155H"), ("RAM", "16GB LPDDR5X"), ("Lưu trữ", "1TB SSD PCIe 4.0"), ("Màn hình", "13.4\" 3K OLED Touch, 100% DCI-P3"), ("Trọng lượng", "1.17 kg • Pin 55Wh"), ("Cổng kết nối", "2x Thunderbolt 4 (USB-C)")],
                    "Máy Dell XPS 13 9340, củ sạc Type-C 60W, tài liệu hướng dẫn. Bảo hành chính hãng Dell Premium Support 24 tháng."),
                "Dell XPS 13 9340 OLED cao cấp | NovaStore", 460),

            // === BÀN PHÍM CƠ (5) ===
            CreateProduct("Bàn phím cơ Keychron Q1 Pro", "ban-phim-co-keychron-q1-pro", catMap["ban-phim-co"], keychronId,
                "1 Bộ (Layout 75%)", 4590000m, 10, 25,
                "Bàn phím cơ khung nhôm CNC nguyên khối cấu trúc gasket-mount, núm xoay kim loại, Bluetooth 5.1 và hỗ trợ remap sâu qua QMK/VIA.",
                BuildRichDescription(
                    "Keychron Q1 Pro được cộng đồng lập trình viên và người chơi phím cơ custom đánh giá cao nhờ cảm giác gõ êm ái, âm thanh chắc đầm và độ hoàn thiện khung nhôm CNC vượt tầm giá. Kết nối Bluetooth 5.1 giúp bàn làm việc gọn gàng không dây.",
                    [
                        "Khung nhôm 6063 phay CNC nặng đầm tay kèm cấu trúc double gasket-mount.",
                        "Núm xoay CNC lập trình linh hoạt âm lượng, zoom timeline hoặc scroll.",
                        "Keycap PBT Double-shot profile KSA chống bóng dầu bền bỉ nhiều năm.",
                        "Hỗ trợ Hot-swap 5 pin thay switch dễ dàng không cần hàn thiếc."
                    ],
                    [("Layout", "75% (81 phím + núm xoay CNC)"), ("Chất liệu khung", "Nhôm CNC 6063 nguyên khối"), ("Kết nối", "Bluetooth 5.1 (3 thiết bị) & USB-C"), ("Switch", "Keychron K Pro (Hot-swap 5 pin)"), ("Pin", "4000mAh"), ("Tương thích", "macOS / Windows / Linux (QMK/VIA)")],
                    "Bàn phím Keychron Q1 Pro, cáp xoắn USB-C, dụng cụ nhổ keycap/switch, keycap phụ Windows & macOS. Bảo hành 12 tháng."),
                "Bàn phím cơ không dây Keychron Q1 Pro | NovaStore", 390),

            CreateProduct("Bàn phím cơ Keychron K8 Pro", "ban-phim-co-keychron-k8-pro", catMap["ban-phim-co"], keychronId,
                "1 Bộ (Layout TKL)", 2490000m, 15, 34,
                "Bàn phím cơ TKL không dây tối ưu cho macOS và Windows với lớp foam tiêu âm dày, keycap PBT và mạch hot-swap 5 pin tiện lợi.",
                BuildRichDescription(
                    "Keychron K8 Pro là bước nâng cấp toàn diện với foam silicone tiêu âm đáy, stab cân sẵn tại nhà máy và khả năng tùy biến phím bằng QMK/VIA. Layout TKL (87 phím) giữ nguyên cụm phím chức năng F1-F12 nhưng tiết kiệm diện tích để rê chuột thoải mái.",
                    [
                        "Hỗ trợ chuyển đổi tức thì giữa layout macOS và Windows bằng công tắc gạt.",
                        "Foam tiêu âm Poron và silicone đáy giảm vang, tạo âm gõ gọn và êm.",
                        "Đèn nền RGB hướng Nam (South-facing) không bị cấn keycap profile Cherry.",
                        "Pin lớn 4000mAh dùng nhiều tuần không lo sạc liên tục."
                    ],
                    [("Layout", "TKL 80% (87 phím)"), ("Kết nối", "Bluetooth 5.1 & USB Type-C"), ("Keycap", "OSA Profile Double-shot PBT"), ("Hot-swap", "Có (hỗ trợ 3-pin & 5-pin)"), ("LED", "RGB South-facing"), ("Pin", "4000mAh")],
                    "Bàn phím Keychron K8 Pro, cáp USB-C bện dù, keycap thay thế Win/Mac, keycap & switch puller. Bảo hành 12 tháng."),
                "Bàn phím cơ Keychron K8 Pro TKL | NovaStore", 445),

            CreateProduct("Bàn phím cơ Logitech G Pro X TKL", "ban-phim-co-logitech-g-pro-x-tkl", catMap["ban-phim-co"], logitechId,
                "1 Bộ (Lightspeed)", 4190000m, 7, 16,
                "Bàn phím cơ không dây LIGHTSPEED thiết kế cùng tuyển thủ eSports với độ trễ siêu thấp, keycap PBT và hộp đựng chống sốc di động.",
                BuildRichDescription(
                    "Logitech G Pro X TKL đáp ứng khắt khe tiêu chuẩn thi đấu FPS/MOBA chuyên nghiệp. Công nghệ không dây LIGHTSPEED đảm bảo tốc độ phản hồi nhanh như cắm dây, đi kèm cụm phím media chuyên dụng và con lăn âm lượng mượt mà.",
                    [
                        "Kết nối không dây LIGHTSPEED 2.4GHz ổn định ở tần số phản hồi cao.",
                        "Thiết kế Tenkeyless nhỏ gọn tối ưu góc đặt chuột khi chơi game.",
                        "Keycap Dual-shot PBT siêu bền không phai chữ khi sử dụng cường độ cao.",
                        "Tặng kèm hộp cứng du lịch cao cấp mang theo thi đấu hoặc đi làm."
                    ],
                    [("Layout", "Tenkeyless (TKL)"), ("Kết nối", "LIGHTSPEED 2.4GHz, Bluetooth, USB-C"), ("Keycap", "Dual-shot PBT xuyên LED"), ("Đèn nền", "LIGHTSYNC RGB từng phím"), ("Phím chức năng", "Game Mode, Media & Con lăn âm lượng"), ("Thời lượng pin", "Lên đến 50 giờ")],
                    "Bàn phím G Pro X TKL, receiver USB LIGHTSPEED, cáp sạc USB-C, hộp đựng cứng. Bảo hành chính hãng 24 tháng."),
                "Bàn phím cơ Logitech G Pro X TKL | NovaStore", 275),

            CreateProduct("Bàn phím cơ từ tính Keychron K2 HE", "ban-phim-co-keychron-k2-he", catMap["ban-phim-co"], keychronId,
                "1 Bộ (Magnetic HE)", 3490000m, 8, 20,
                "Bàn phím cơ Hall-Effect thế hệ mới với ốp gỗ óc chó sang trọng, tùy chỉnh điểm nhận phím 0.2–3.8mm và tính năng Rapid Trigger.",
                BuildRichDescription(
                    "Keychron K2 HE kết hợp hoàn hảo vẻ đẹp nội thất từ hai thanh ốp gỗ óc chó tự nhiên với công nghệ switch từ tính Hall-Effect siêu nhanh. Bạn có thể tùy chỉnh điểm kích hoạt từng phím theo ý muốn cho cả gõ văn bản lẫn thi đấu Valorant/CS2.",
                    [
                        "Switch từ tính Gateron Double-Rail Magnetic mượt mà không tiếp điểm cơ.",
                        "Hỗ trợ Rapid Trigger và Analog Mode điều chỉnh lực nhấn từ 0.2mm đến 3.8mm.",
                        "Ốp cạnh gỗ óc chó tự nhiên kết hợp khung nhôm đen lịch lãm.",
                        "Đa chế độ kết nối 2.4GHz 1000Hz, Bluetooth 5.2 và có dây Type-C."
                    ],
                    [("Layout", "75% (84 phím)"), ("Công nghệ switch", "Magnetic Hall-Effect (Hot-swap)"), ("Tính năng game", "Rapid Trigger, Dynamic Keystrokes"), ("Kết nối", "2.4GHz (1000Hz), Bluetooth 5.2, USB-C"), ("Chất liệu", "Nhôm + Ốp gỗ óc chó tự nhiên"), ("Pin", "4000mAh")],
                    "Bàn phím Keychron K2 HE, dongle 2.4GHz, cáp Type-C, dụng cụ tháo keycap. Bảo hành 12 tháng."),
                "Bàn phím cơ từ tính Keychron K2 HE | NovaStore", 360),

            CreateProduct("Bàn phím cơ ASUS ROG Azoth", "ban-phim-co-asus-rog-azoth", catMap["ban-phim-co"], asusId,
                "1 Bộ (OLED Custom)", 5990000m, 11, 11,
                "Bàn phím cơ gaming custom 75% tích hợp màn hình OLED 2 inch, 3 lớp tiêu âm Poron, bộ kit lube switch đi kèm và kết nối SpeedNova.",
                BuildRichDescription(
                    "ASUS ROG Azoth mang trải nghiệm phím cơ custom đắt tiền đến tay game thủ. Nổi bật với màn hình OLED hiển thị pin, hiệu ứng hệ thống và cần gạt 3 chiều điều chỉnh nhanh, đi kèm sẵn bộ dụng cụ lube switch Krytox chuyên nghiệp trong hộp.",
                    [
                        "Màn hình OLED 2 inch sắc nét hiển thị thông số CPU, pin, chế độ kết nối.",
                        "Cấu trúc silicone gasket-mount cùng 3 lớp foam giảm ồn và rung.",
                        "Tặng kèm bộ lube switch đầy đủ: Krytox GPL-205g0, cọ lube, opener, giá đỡ.",
                        "Pin ấn tượng lên tới 2.000+ giờ (khi tắt LED và OLED)."
                    ],
                    [("Layout", "75% (81 phím + OLED 2\")"), ("Switch", "ROG NX (Hot-swap, pre-lubed)"), ("Kết nối", "SpeedNova 2.4GHz, Bluetooth 5.1, USB-C"), ("Keycap", "ROG PBT Double-shot"), ("Đệm tiêu âm", "3 lớp (Silicone + 2x Poron)"), ("Bảo hành", "24 tháng chính hãng")],
                    "Bàn phím ROG Azoth, dongle không dây, bộ kit lube switch chuyên dụng, cáp paracord. Bảo hành 24 tháng."),
                "Bàn phím cơ ASUS ROG Azoth OLED | NovaStore", 415),

            // === CHUỘT GAMING & VĂN PHÒNG (5) ===
            CreateProduct("Chuột Gaming Logitech G Pro X Superlight 2", "chuot-gaming-logitech-g-pro-x-superlight-2", catMap["chuot-gaming"], logitechId,
                "1 Chiếc (Không dây)", 3490000m, 10, 30,
                "Chuột gaming không dây siêu nhẹ chỉ 60g với cảm biến HERO 2 32.000 DPI, switch quang lai LIGHTFORCE và polling rate 4000Hz.",
                BuildRichDescription(
                    "Logitech G Pro X Superlight 2 tiếp tục là chuẩn mực vàng của dòng chuột thi đấu FPS toàn cầu. Hình dáng đối xứng thân thiện phù hợp nhiều kiểu cầm tay, trọng lượng 60g giúp vẩy tâm chính xác và giảm mỏi cổ tay khi luyện tập hàng giờ.",
                    [
                        "Trọng lượng siêu nhẹ chỉ 60g không cần khoan lỗ tổ ong.",
                        "Cảm biến HERO 2 tracking chính xác đến 32.000 DPI và 500+ IPS.",
                        "Switch quang cơ lai LIGHTFORCE phản hồi tức thì, triệt tiêu lỗi double-click.",
                        "Cổng sạc USB-C hiện đại cùng pin bền bỉ đến 95 giờ liên tục."
                    ],
                    [("Trọng lượng", "60 gram"), ("Cảm biến", "HERO 2 (100 – 32.000 DPI)"), ("Switch", "LIGHTFORCE Hybrid Optical-Mechanical"), ("Polling Rate", "Lên đến 4000Hz (LIGHTSPEED)"), ("Thời lượng pin", "~95 giờ"), ("Cổng sạc", "USB-C (hỗ trợ POWERPLAY)")],
                    "Chuột Superlight 2, receiver LIGHTSPEED, cáp sạc/dữ liệu USB-C, grip tape chính hãng, nắp PTFE. Bảo hành 24 tháng."),
                "Chuột Logitech G Pro X Superlight 2 | NovaStore", 640),

            CreateProduct("Chuột công thái học Logitech MX Master 3S", "chuot-logitech-mx-master-3s", catMap["chuot-gaming"], logitechId,
                "1 Chiếc (Silent Click)", 2490000m, 14, 28,
                "Chuột không dây số 1 cho dân văn phòng và sáng tạo nội dung với nút bấm siêu êm giảm 90% tiếng ồn, con lăn MagSpeed và cảm biến 8K DPI.",
                BuildRichDescription(
                    "MX Master 3S nâng tầm năng suất làm việc mỗi ngày nhờ thiết kế ôm sát lòng bàn tay, con lăn điện từ cuộn 1.000 dòng mỗi giây và bánh xe cuộn ngang tiện lợi khi chỉnh Excel hoặc Premiere Pro. Hoạt động mượt ngay cả trên mặt kính trong suốt.",
                    [
                        "Switch Silent Click giảm 90% tiếng lách cách khi họp hay làm việc đêm.",
                        "Cảm biến Darkfield 8.000 DPI bắt điểm chính xác cả trên mặt kính.",
                        "Logitech Flow chuyển nhanh con trỏ và copy file giữa 3 máy tính.",
                        "Pin sạc USB-C dùng đến 70 ngày, sạc 1 phút dùng ngay 3 giờ."
                    ],
                    [("Cảm biến", "Darkfield 8.000 DPI (dùng trên kính)"), ("Con lăn", "MagSpeed điện từ + Con lăn ngang"), ("Kết nối", "Bluetooth & Logi Bolt USB (3 thiết bị)"), ("Nút bấm", "7 nút lập trình qua Logi Options+"), ("Thời lượng pin", "70 ngày"), ("Trọng lượng", "141 gram")],
                    "Chuột MX Master 3S, đầu thu USB Logi Bolt, cáp sạc USB-C. Bảo hành chính hãng 12 tháng."),
                "Chuột không dây Logitech MX Master 3S | NovaStore", 520),

            CreateProduct("Chuột Gaming Logitech G502 X Plus", "chuot-gaming-logitech-g502-x-plus", catMap["chuot-gaming"], logitechId,
                "1 Chiếc (RGB LIGHTSYNC)", 3190000m, 12, 19,
                "Biểu tượng G502 nâng cấp switch quang cơ LIGHTFORCE, 13 nút lập trình macro tiện dụng và dải LED RGB 8 vùng rực rỡ.",
                BuildRichDescription(
                    "Logitech G502 X Plus là lựa chọn đa năng tuyệt vời cho cả game thủ lẫn người dùng làm việc cần nhiều phím tắt. Nút DPI Shift có thể tháo rời xoay ngược hoặc thay bằng nắp phẳng phù hợp kích thước ngón tay cái của từng người.",
                    [
                        "13 nút điều khiển lập trình macro qua phần mềm Logitech G HUB.",
                        "Dải LED LIGHTSYNC RGB 8 vùng tự thích ứng tiết kiệm pin khi dừng rê.",
                        "Con lăn chế độ kép: cuộn từng nấc chính xác hoặc cuộn vô cực siêu nhanh.",
                        "Hỗ trợ sạc không dây liên tục qua lót chuột POWERPLAY."
                    ],
                    [("Trọng lượng", "106 gram"), ("Cảm biến", "HERO 25K (25.600 DPI)"), ("Switch", "LIGHTFORCE Hybrid"), ("Số nút", "13 nút lập trình"), ("Kết nối", "LIGHTSPEED 2.4GHz / USB-C"), ("Pin", "130 giờ (tắt RGB) / 37 giờ (bật RGB)")],
                    "Chuột G502 X Plus, receiver LIGHTSPEED, cáp USB-C, nắp DPI Shift. Bảo hành 24 tháng."),
                "Chuột Logitech G502 X Plus RGB | NovaStore", 295),

            CreateProduct("Chuột Gaming ASUS ROG Harpe Ace Aim Lab", "chuot-gaming-asus-rog-harpe-ace", catMap["chuot-gaming"], asusId,
                "1 Chiếc (54g Siêu nhẹ)", 2890000m, 13, 17,
                "Chuột không dây eSports siêu nhẹ 54g hợp tác phát triển cùng Aim Lab với cảm biến ROG AimPoint 36.000 DPI và vỏ nylon sinh học.",
                BuildRichDescription(
                    "ROG Harpe Ace Aim Lab Edition được tinh chỉnh hình dáng dựa trên hàng nghìn dữ liệu luyện ngắm của tuyển thủ FPS. Trọng lượng chỉ 54g cùng công nghệ không dây ROG SpeedNova mang lại khả năng kiểm soát tâm bắn sắc bén.",
                    [
                        "Trọng lượng siêu nhẹ 54g cho phản xạ flick chuột nhanh chóng.",
                        "Cảm biến quang học ROG AimPoint 36.000 DPI độ lệch dưới 1%.",
                        "Hỗ trợ tính năng Aim Lab Settings Optimizer cá nhân hóa DPI & LOD.",
                        "Kết nối 3 chế độ: SpeedNova 2.4GHz, Bluetooth và dây ROG Paracord."
                    ],
                    [("Trọng lượng", "54 gram"), ("Cảm biến", "ROG AimPoint 36.000 DPI"), ("Switch", "ROG Micro Switch (70 triệu lần nhấn)"), ("Kết nối", "2.4GHz SpeedNova, Bluetooth, USB-C"), ("Feet chuột", "100% PTFE nguyên chất"), ("Pin", "Lên đến 90 giờ")],
                    "Chuột ROG Harpe Ace, dongle 2.4GHz, bộ grip tape dán tay, cáp paracord, feet dự phòng. Bảo hành 24 tháng."),
                "Chuột gaming ASUS ROG Harpe Ace 54g | NovaStore", 260),

            CreateProduct("Chuột công thái học Logitech Lift Vertical", "chuot-logitech-lift-vertical", catMap["chuot-gaming"], logitechId,
                "1 Chiếc (Dáng đứng 57°)", 1690000m, 10, 32,
                "Chuột không dây dáng đứng 57° tối ưu cho bàn tay nhỏ đến vừa, giảm áp lực cổ tay và cẳng tay suốt 8 giờ làm việc văn phòng.",
                BuildRichDescription(
                    "Nếu bạn thường xuyên mỏi cổ tay khi dùng chuột ngang truyền thống, Logitech Lift Vertical là giải pháp hoàn hảo. Thiết kế góc nghiêng 57 độ đưa bàn tay về tư thế bắt tay tự nhiên, giúp thư giãn cơ cẳng tay rõ rệt.",
                    [
                        "Góc cầm đứng 57° được chứng nhận công thái học giúp giảm căng cơ.",
                        "Bề mặt phủ cao su mềm có vân chống trượt ôm tay thoải mái.",
                        "Nút bấm Silent siêu êm kết hợp con lăn SmartWheel thông minh.",
                        "Dùng 1 viên pin AA với thời lượng lên tới 24 tháng."
                    ],
                    [("Thiết kế", "Chuột đứng công thái học 57°"), ("Cảm biến", "400 – 4.000 DPI"), ("Kết nối", "Bluetooth Low Energy & Logi Bolt"), ("Đa thiết bị", "Easy-Switch tối đa 3 thiết bị"), ("Pin", "1 pin AA (~24 tháng)"), ("Trọng lượng", "125 gram")],
                    "Chuột Logitech Lift Vertical, đầu thu Logi Bolt USB, pin AA lắp sẵn, sách hướng dẫn. Bảo hành 12 tháng."),
                "Chuột đứng công thái học Logitech Lift | NovaStore", 310),

            // === TAI NGHE (5) ===
            CreateProduct("Tai nghe Sony WH-1000XM5", "tai-nghe-sony-wh-1000xm5", catMap["tai-nghe"], lgSonyId,
                "1 Chiếc (Bảo hành 12T)", 7490000m, 16, 20,
                "Tai nghe chụp tai chống ồn chủ động hàng đầu thế giới với 2 chip xử lý V1 & QN1, 8 micro, âm thanh Hi-Res LDAC và pin 30 giờ.",
                BuildRichDescription(
                    "Sony WH-1000XM5 mang đến không gian yên tĩnh tách biệt hoàn toàn giữa văn phòng ồn ào hay chuyến bay dài. Đệm tai da tổng hợp mềm mịn và headband mảnh nhẹ giúp đeo liên tục nhiều giờ vẫn thoải mái không cấn tai.",
                    [
                        "Chống ồn chủ động vượt trội với 8 micro và bộ đôi chip V1 + QN1.",
                        "Chất âm chi tiết chuẩn Hi-Res Audio Wireless qua codec LDAC và DSEE Extreme.",
                        "Công nghệ thu âm giọng nói Precise Voice Pickup họp online cực rõ.",
                        "Sạc nhanh USB-PD 3 phút cho ngay 3 giờ nghe nhạc liên tục."
                    ],
                    [("Kiểu dáng", "Over-ear không dây"), ("Chống ồn", "ANC kép (8 micro, chip V1 & QN1)"), ("Driver", "30mm sợi carbon"), ("Codec hỗ trợ", "SBC, AAC, LDAC"), ("Thời lượng pin", "30 giờ (bật ANC) / 40 giờ (tắt ANC)"), ("Trọng lượng", "250 gram")],
                    "Tai nghe WH-1000XM5, hộp đựng cứng, cáp sạc USB-C, cáp âm thanh 3.5mm. Bảo hành chính hãng Sony 12 tháng."),
                "Tai nghe chống ồn Sony WH-1000XM5 | NovaStore", 580),

            CreateProduct("Tai nghe Sony WF-1000XM5", "tai-nghe-sony-wf-1000xm5", catMap["tai-nghe"], lgSonyId,
                "1 Bộ (True Wireless)", 5990000m, 15, 24,
                "Tai nghe true wireless flagship nhỏ hơn 25% đời trước với driver Dynamic X 8.4mm, chống ồn AI đỉnh cao và kháng nước IPX4.",
                BuildRichDescription(
                    "Sony WF-1000XM5 nâng cấp toàn diện từ kích thước nhỏ gọn vừa vặn khuôn tai người châu Á đến chất lượng âm thanh phòng thu. Tích hợp cảm biến dẫn truyền xương giúp giọng nói khi đàm thoại ngoài phố vẫn rõ ràng.",
                    [
                        "Driver Dynamic X 8.4mm cho dải trầm sâu lắng và giọng hát tự nhiên.",
                        "Thiết kế thu gọn 25% kèm 4 cỡ nút tai mút hoạt tính cách âm thụ động tốt.",
                        "Kết nối đa điểm Multipoint chuyển mượt giữa laptop và điện thoại.",
                        "Hộp sạc nhỏ gọn hỗ trợ sạc nhanh và sạc không dây chuẩn Qi."
                    ],
                    [("Kiểu dáng", "In-ear True Wireless"), ("Driver", "8.4mm Dynamic Driver X"), ("Chống ồn", "ANC chip V2 + QN2e"), ("Thời lượng pin", "8 giờ tai + 16 giờ hộp sạc"), ("Kháng nước", "IPX4"), ("Kết nối", "Bluetooth 5.3 (Multipoint, LDAC)")],
                    "Tai nghe WF-1000XM5, hộp sạc không dây, cáp USB-C, 4 cặp nút tai SS/S/M/L. Bảo hành 12 tháng."),
                "Tai nghe Sony WF-1000XM5 chính hãng | NovaStore", 410),

            CreateProduct("Tai nghe Gaming Logitech G Pro X 2", "tai-nghe-gaming-logitech-g-pro-x-2", catMap["tai-nghe"], logitechId,
                "1 Bộ (LIGHTSPEED)", 5490000m, 9, 14,
                "Headset gaming không dây màng loa Graphene 50mm cho định vị bước chân chuẩn xác, micro Blue VO!CE và pin bền 50 giờ.",
                BuildRichDescription(
                    "Logitech G Pro X 2 Lightspeed là vũ khí âm thanh của hàng loạt đội tuyển eSports chuyên nghiệp. Màng loa Graphene siêu cứng giảm méo tiếng giúp bạn nghe rõ hướng di chuyển của đối thủ trong không gian DTS Headphone:X 2.0.",
                    [
                        "Màng loa Graphene 50mm độc quyền tái tạo âm thanh sắc nét, chi tiết.",
                        "Khung nhôm và thép bền chắc, đệm tai memory foam đi kèm cả bản vải thoáng khí.",
                        "Micro rời lọc nhiễu giọng nói chuyên nghiệp nhờ công nghệ Blue VO!CE.",
                        "Đa dạng kết nối: LIGHTSPEED 2.4GHz, Bluetooth và dây 3.5mm."
                    ],
                    [("Driver", "50mm Graphene"), ("Âm thanh vòm", "DTS Headphone:X 2.0"), ("Micro", "Cardioid 6mm tháo rời (Blue VO!CE)"), ("Kết nối", "LIGHTSPEED 2.4GHz, Bluetooth, 3.5mm"), ("Thời lượng pin", "Lên đến 50 giờ"), ("Trọng lượng", "345 gram")],
                    "Tai nghe G Pro X 2, micro rời, dongle LIGHTSPEED, cặp đệm tai vải dự phòng, túi đựng. Bảo hành 24 tháng."),
                "Tai nghe Logitech G Pro X 2 Lightspeed | NovaStore", 335),

            CreateProduct("Tai nghe Apple AirPods Pro 2 (USB-C)", "tai-nghe-apple-airpods-pro-2", catMap["tai-nghe"], appleDellId,
                "1 Bộ (MagSafe USB-C)", 6190000m, 12, 26,
                "Tai nghe true wireless đỉnh cao cho hệ sinh thái Apple với chip H2, chống ồn gấp đôi, âm thanh thích ứng và hộp sạc USB-C IP54.",
                BuildRichDescription(
                    "AirPods Pro 2 phiên bản cổng USB-C mang lại sự liền mạch tuyệt vời cho người dùng iPhone, iPad và MacBook. Tính năng Âm thanh thích ứng (Adaptive Audio) tự động điều chỉnh mức chống ồn dựa trên môi trường xung quanh bạn.",
                    [
                        "Chip Apple H2 khử ồn chủ động mạnh gấp đôi thế hệ đầu tiên.",
                        "Chế độ Xuyên âm tự nhiên & Nhận biết cuộc hội thoại tự động giảm âm lượng.",
                        "Hộp sạc MagSafe cổng USB-C tích hợp loa định vị và móc dây treo tiện dụng.",
                        "Chuẩn kháng bụi và nước IP54 cho cả tai nghe lẫn hộp sạc."
                    ],
                    [("Chip xử lý", "Apple H2 (tai nghe) + U1 (hộp sạc)"), ("Chống ồn", "Active Noise Cancellation + Adaptive Audio"), ("Thời lượng pin", "6 giờ nghe + 24 giờ hộp sạc"), ("Cổng sạc", "USB-C, MagSafe & Apple Watch charger"), ("Kháng nước bụi", "IP54"), ("Tương thích", "Tối ưu cho iPhone / iPad / Mac")],
                    "AirPods Pro 2, hộp sạc MagSafe USB-C, cáp USB-C bện dù, 4 bộ nút silicone XS/S/M/L. Bảo hành Apple 12 tháng."),
                "Apple AirPods Pro 2 USB-C chính hãng | NovaStore", 720),

            CreateProduct("Tai nghe Gaming Sony INZONE H9", "tai-nghe-sony-inzone-h9", catMap["tai-nghe"], lgSonyId,
                "1 Bộ (ANC Gaming)", 5690000m, 14, 12,
                "Headset gaming không dây chống ồn chủ động thiết kế đồng bộ PlayStation 5 & PC, âm thanh không gian 360 và kết nối kép tiện lợi.",
                BuildRichDescription(
                    "Sony INZONE H9 đưa công nghệ chống ồn trứ danh dòng WH-1000X vào thế giới gaming. Đệm da mềm kiểu áp lực thấp cho phép bạn chiến game suốt đêm mà không bị nóng hay ép chặt vành tai.",
                    [
                        "Chống ồn chủ động Dual Noise Sensor loại bỏ hoàn toàn tiếng quạt PC.",
                        "Âm thanh 360 Spatial Sound cho Gaming định vị chính xác từng tiếng bước chân.",
                        "Kết nối đồng thời không dây 2.4GHz độ trễ thấp và Bluetooth điện thoại.",
                        "Micro gập lên tự động tắt tiếng (flip-to-mute) cực kỳ tiện lợi."
                    ],
                    [("Driver", "40mm Neodymium"), ("Chống ồn", "Dual Noise Sensor ANC"), ("Kết nối", "2.4GHz USB Receiver + Bluetooth"), ("Micro", "Boom mic gập tự mute"), ("Thời lượng pin", "32 giờ (tắt ANC)"), ("Tương thích", "PC Windows & PlayStation 5")],
                    "Tai nghe Sony INZONE H9, USB transceiver 2.4GHz, cáp sạc USB-C, sách hướng dẫn. Bảo hành Sony 12 tháng."),
                "Tai nghe gaming Sony INZONE H9 ANC | NovaStore", 290),

            // === MÀN HÌNH (5) ===
            CreateProduct("Màn hình LG UltraGear 27GR95QE OLED", "man-hinh-lg-ultragear-27gr95qe", catMap["man-hinh"], lgSonyId,
                "1 Chiếc (27 inch 2K)", 18990000m, 11, 8,
                "Màn hình gaming OLED 27 inch 2K QHD tần số quét 240Hz, phản hồi 0.03ms GtG, độ tương phản 1.500.000:1 và tương thích G-Sync.",
                BuildRichDescription(
                    "LG UltraGear 27GR95QE mở ra kỷ nguyên hiển thị OLED siêu tốc cho game thủ chuyên nghiệp. Từng điểm ảnh tự phát sáng mang lại màu đen sâu tuyệt đối và triệt tiêu hoàn toàn hiện tượng bóng mờ trong các pha giao tranh tốc độ cao.",
                    [
                        "Tần số quét 240Hz kèm tốc độ phản hồi tức thì 0.03ms GtG.",
                        "Độ phủ màu 98.5% DCI-P3, chuẩn HDR10 sống động và lớp phủ chống chói.",
                        "Tương thích NVIDIA G-Sync Compatible và AMD FreeSync Premium.",
                        "Chân đế công thái học nâng hạ, xoay dọc linh hoạt và remote điều khiển."
                    ],
                    [("Kích thước / Tấm nền", "26.5 inch OLED chống chói"), ("Độ phân giải", "QHD (2560 x 1440)"), ("Tần số quét", "240Hz • 0.03ms GtG"), ("Màu sắc", "98.5% DCI-P3, 10-bit"), ("Cổng kết nối", "2x HDMI 2.1, 1x DisplayPort 1.4, USB Hub"), ("Bảo hành", "24 tháng chính hãng LG")],
                    "Màn hình LG 27GR95QE, chân đế gaming, nguồn rời, cáp HDMI & DisplayPort, điều khiển từ xa. Bảo hành 24 tháng."),
                "Màn hình LG UltraGear 27 inch OLED 240Hz | NovaStore", 360),

            CreateProduct("Màn hình LG UltraFine 27UP850K 4K", "man-hinh-lg-ultrafine-27up850k", catMap["man-hinh"], lgSonyId,
                "1 Chiếc (27 inch 4K)", 10990000m, 13, 15,
                "Màn hình 4K IPS chuẩn màu 95% DCI-P3, tích hợp cổng USB-C sạc ngược 90W tiện lợi chỉ với 1 dây cho MacBook và laptop Windows.",
                BuildRichDescription(
                    "LG UltraFine 27UP850K là màn hình quốc dân cho designer, editor và lập trình viên. Cổng USB-C Power Delivery 90W vừa xuất hình ảnh 4K 60Hz vừa sạc đầy laptop cùng lúc, giải phóng bàn làm việc khỏi mớ dây cáp rối rắm.",
                    [
                        "Độ phân giải 4K UHD sắc nét với tấm nền IPS góc nhìn rộng 178°.",
                        "Chuẩn màu 95% DCI-P3 và DisplayHDR 400 hiệu chỉnh sẵn tại nhà máy.",
                        "Cổng USB-C xuất hình + dữ liệu + sạc nhanh 90W chỉ với một sợi cáp.",
                        "Tích hợp sẵn loa kép 5W MaxxAudio và chân đế xoay dọc tiện lập trình."
                    ],
                    [("Kích thước / Tấm nền", "27 inch IPS"), ("Độ phân giải", "4K UHD (3840 x 2160) • 60Hz"), ("Độ phủ màu", "95% DCI-P3, DisplayHDR 400"), ("Cổng kết nối", "USB-C (PD 90W), 2x HDMI, DP 1.4, USB-A"), ("Loa tích hợp", "2x 5W Waves MaxxAudio"), ("Chân đế", "Nâng hạ, nghiêng, xoay dọc 90°")],
                    "Màn hình LG 27UP850K, chân đế công thái học, cáp USB-C, HDMI, DisplayPort, nguồn. Bảo hành 24 tháng."),
                "Màn hình đồ họa LG UltraFine 27 inch 4K | NovaStore", 490),

            CreateProduct("Màn hình Sony INZONE M9 4K 144Hz", "man-hinh-sony-inzone-m9", catMap["man-hinh"], lgSonyId,
                "1 Chiếc (27 inch 4K)", 19490000m, 6, 5,
                "Màn hình gaming 4K IPS 144Hz đèn nền Full Array Local Dimming, DisplayHDR 600 tối ưu hoàn hảo cho cả PC cấu hình cao lẫn PS5.",
                BuildRichDescription(
                    "Sony INZONE M9 sở hữu thiết kế chân đế 3 chân gọn gàng lấy cảm hứng từ PlayStation 5, giúp bạn dễ dàng đặt bàn phím và lót chuột cỡ lớn ngay sát màn hình. Đèn nền Full Array Local Dimming nâng cao độ sáng HDR ấn tượng.",
                    [
                        "Hình ảnh 4K siêu nét mượt mà ở 144Hz, phản hồi 1ms GtG.",
                        "Full Array Local Dimming kết hợp DisplayHDR 600 cho vùng tối sâu rõ.",
                        "Tự động bật Auto HDR Tone Mapping và Auto Genre Picture Mode với PS5.",
                        "Tích hợp Auto KVM Switch chuyển bàn phím/chuột giữa 2 máy tính nhanh chóng."
                    ],
                    [("Kích thước / Tấm nền", "27 inch IPS, Full Array Local Dimming"), ("Độ phân giải", "4K (3840 x 2160)"), ("Tần số quét", "144Hz • 1ms GtG"), ("HDR", "DisplayHDR 600, 95% DCI-P3"), ("Cổng kết nối", "2x HDMI 2.1, DP 1.4, USB-C, USB Hub"), ("Tương thích", "G-Sync, VRR, PlayStation 5")],
                    "Màn hình Sony INZONE M9, chân đế 3 chân, bộ nguồn, cáp DP & USB. Bảo hành chính hãng 24 tháng."),
                "Màn hình Sony INZONE M9 4K 144Hz | NovaStore", 265),

            CreateProduct("Màn hình Dell UltraSharp U2723QE 4K", "man-hinh-dell-ultrasharp-u2723qe", catMap["man-hinh"], appleDellId,
                "1 Chiếc (IPS Black 4K)", 14290000m, 8, 12,
                "Màn hình chuyên nghiệp 27 inch 4K đầu tiên dùng tấm nền IPS Black độ tương phản 2000:1, hub USB-C 90W và cổng mạng LAN RJ45.",
                BuildRichDescription(
                    "Dell UltraSharp U2723QE là chuẩn mực màn hình làm việc văn phòng cao cấp và chỉnh sửa ảnh/video chuyên sâu. Tấm nền IPS Black cho độ tương phản cao gấp đôi IPS thông thường, kết hợp trọn bộ hub kết nối biến màn hình thành dock làm việc thực thụ.",
                    [
                        "Tấm nền IPS Black tiên tiến đạt tỷ lệ tương phản 2000:1 và 98% DCI-P3.",
                        "Chức năng ComfortView Plus giảm ánh sáng xanh mà không làm sai màu.",
                        "Tích hợp sẵn cổng LAN RJ45 và USB-C sạc ngược 90W siêu gọn gàng.",
                        "Cho phép nối tiếp 2 màn hình 4K qua DisplayPort Daisy Chain."
                    ],
                    [("Kích thước / Tấm nền", "27 inch IPS Black"), ("Độ phân giải", "4K UHD (3840 x 2160) • 60Hz"), ("Tương phản", "2000:1 • 98% DCI-P3, 100% sRGB"), ("Cổng kết nối", "USB-C (PD 90W), RJ45 LAN, HDMI, DP, 5x USB-A"), ("Công thái học", "Nâng hạ, xoay ngang, xoay dọc 90°"), ("Bảo hành", "36 tháng Dell đổi mới điểm sáng")],
                    "Màn hình Dell U2723QE, chân đế bạc, cáp nguồn, cáp USB-C to C, cáp DP, báo cáo cân màu. Bảo hành 36 tháng."),
                "Màn hình Dell UltraSharp U2723QE 4K | NovaStore", 540),

            CreateProduct("Màn hình ASUS ROG Swift OLED PG32UCDM", "man-hinh-asus-rog-swift-pg32ucdm", catMap["man-hinh"], asusId,
                "1 Chiếc (32 inch 4K OLED)", 34990000m, 5, 4,
                "Siêu phẩm màn hình gaming QD-OLED 32 inch 4K 240Hz, phản hồi 0.03ms, tản nhiệt graphene thụ động và Dolby Vision HDR rực rỡ.",
                BuildRichDescription(
                    "ASUS ROG Swift OLED PG32UCDM hội tụ những công nghệ hiển thị tân tiến nhất hiện nay: độ nét 4K rộng rãi 32 inch, tần số quét 240Hz siêu mượt cùng độ chuẩn màu QD-OLED ấn tượng cho cả chơi game AAA lẫn hậu kỳ phim.",
                    [
                        "Tấm nền QD-OLED thế hệ 3 siêu nét, phủ 99% DCI-P3 chuẩn màu 10-bit.",
                        "Độ trễ 0.03ms GtG cùng tản nhiệt tùy chỉnh & tấm graphene không gây ồn.",
                        "Hỗ trợ Dolby Vision, HDR10 và độ sáng đỉnh 1000 nits.",
                        "Tích hợp Smart KVM và cổng USB-C PD 90W đa năng."
                    ],
                    [("Kích thước / Tấm nền", "31.5 inch QD-OLED"), ("Độ phân giải", "4K UHD (3840 x 2160)"), ("Tần số quét", "240Hz • 0.03ms GtG"), ("HDR & Màu sắc", "99% DCI-P3, Dolby Vision, True Black 400"), ("Cổng kết nối", "2x HDMI 2.1, DP 1.4, USB-C (PD 90W)"), ("Bảo hành", "36 tháng (gồm chống burn-in)")],
                    "Màn hình ROG PG32UCDM, chân đế ROG, cáp HDMI 2.1, DP, USB-C, ngàm VESA. Bảo hành 36 tháng."),
                "Màn hình ASUS ROG Swift OLED 4K 240Hz | NovaStore", 310),

            // === PHỤ KIỆN CÔNG NGHỆ (4) ===
            CreateProduct("Ổ cứng SSD di động Samsung T7 Shield 2TB", "ssd-di-dong-samsung-t7-shield-2tb", catMap["phu-kien-cong-nghe"], ankerSamsungId,
                "1 Chiếc (USB 3.2 Gen 2)", 4290000m, 12, 27,
                "SSD gắn ngoài siêu bền đạt chuẩn chống nước bụi IP65, chống rơi 3m và tốc độ đọc ghi lên tới 1.050 MB/s cho dựng phim 4K trực tiếp.",
                BuildRichDescription(
                    "Samsung T7 Shield 2TB được sinh ra cho nhiếp ảnh gia, editor và người dùng cần sao lưu dữ liệu quan trọng mọi lúc mọi nơi. Lớp vỏ cao su đàn hồi vừa chống sốc vừa tản nhiệt dễ chịu khi truyền tải hàng trăm GB liên tục.",
                    [
                        "Tốc độ đọc 1.050 MB/s và ghi 1.000 MB/s qua giao thức USB 3.2 Gen 2.",
                        "Đạt chuẩn kháng nước, chống bụi IP65 và chịu rơi từ độ cao 3 mét.",
                        "Kích thước nhỏ gọn bỏ túi áo, tương thích Windows, macOS, Android & iPhone 15/16 Pro.",
                        "Mã hóa phần cứng AES 256-bit bảo vệ an toàn dữ liệu nhạy cảm."
                    ],
                    [("Dung lượng", "2TB NVMe"), ("Tốc độ truyền", "Đọc 1.050 MB/s / Ghi 1.000 MB/s"), ("Giao tiếp", "USB 3.2 Gen 2 (10Gbps, USB-C)"), ("Độ bền", "Chống nước bụi IP65, chống rơi 3m"), ("Bảo mật", "Mật khẩu AES 256-bit"), ("Kích thước", "88 x 59 x 13 mm • 98 gram")],
                    "SSD Samsung T7 Shield 2TB, cáp USB-C to C, cáp USB-C to A, tài liệu hướng dẫn. Bảo hành chính hãng 36 tháng."),
                "SSD di động Samsung T7 Shield 2TB | NovaStore", 395),

            CreateProduct("Củ sạc nhanh Anker Prime 100W GaN", "sac-nhanh-anker-prime-100w-gan", catMap["phu-kien-cong-nghe"], ankerSamsungId,
                "1 Chiếc (3 cổng GaN)", 1690000m, 15, 40,
                "Sạc nhanh GaN nhỏ gọn hơn 43% củ sạc truyền thống với 2 cổng USB-C + 1 USB-A công suất tổng 100W, đủ sạc cùng lúc MacBook, điện thoại và tai nghe.",
                BuildRichDescription(
                    "Anker Prime 100W GaN giúp bạn chỉ cần mang đúng một củ sạc duy nhất cho mọi chuyến đi công tác hay quán cà phê. Công nghệ ActiveShield 2.0 kiểm tra nhiệt độ 3 triệu lần mỗi ngày bảo vệ pin thiết bị luôn an toàn.",
                    [
                        "Công suất tối đa 100W sạc nhanh MacBook Pro, iPad và smartphone cùng lúc.",
                        "Chân cắm gập gọn, kích thước siêu nhỏ nhẹ dễ dàng bỏ túi quần.",
                        "Trang bị công nghệ GaN thế hệ mới mát mẻ và tiết kiệm điện năng.",
                        "Hệ thống an toàn ActiveShield 2.0 giám sát nhiệt độ liên tục 24/7."
                    ],
                    [("Công suất tối đa", "100W (PowerIQ 4.0)"), ("Số cổng sạc", "2x USB-C + 1x USB-A"), ("Công nghệ", "GaNPrime & ActiveShield 2.0"), ("Thiết kế", "Chân cắm gập gọn du lịch"), ("Trọng lượng", "168 gram"), ("Bảo hành", "18 tháng 1 đổi 1")],
                    "Củ sạc Anker Prime 100W GaN, sách hướng dẫn an toàn. Bảo hành chính hãng Anker 18 tháng."),
                "Củ sạc nhanh Anker Prime 100W GaN | NovaStore", 430),

            CreateProduct("Hub chuyển đổi Anker 565 11-in-1 USB-C", "hub-chuyen-doi-anker-565-11-in-1", catMap["phu-kien-cong-nghe"], ankerSamsungId,
                "1 Chiếc (11 cổng)", 1990000m, 10, 35,
                "Dock chuyển đổi nhôm nguyên khối 11 trong 1 gồm HDMI 4K 60Hz, DisplayPort, LAN 1Gbps, sạc xuyên 100W, khe thẻ SD/microSD và 4 cổng USB.",
                BuildRichDescription(
                    "Anker 565 11-in-1 biến chiếc ultrabook chỉ có 2 cổng Type-C thành trạm làm việc chuyên nghiệp chỉ qua 1 đầu cắm. Vỏ nhôm anod màu xám không gian sang trọng giúp tản nhiệt tốt và ăn khớp tuyệt đối với MacBook hay laptop Windows cao cấp.",
                    [
                        "Hỗ trợ xuất đồng thời 2 màn hình qua cổng HDMI 4K & DisplayPort.",
                        "Cổng USB-C Power Delivery nhận sạc vào 100W (pass-through 85W cho laptop).",
                        "Tích hợp cổng mạng Ethernet 1Gbps ổn định và khe đọc thẻ SD/microSD nhanh.",
                        "Đầy đủ USB-A 10Gbps tốc độ cao truyền file nặng mượt mà."
                    ],
                    [("Số cổng mở rộng", "11 cổng trong 1"), ("Xuất hình", "1x HDMI (4K@60Hz) + 1x DisplayPort"), ("Dữ liệu", "1x USB-C 10Gbps, 1x USB-A 10Gbps, 2x USB 2.0"), ("Mạng & Thẻ", "RJ45 1Gbps, Khe SD & microSD"), ("Sạc pass-through", "USB-C PD tối đa 85W"), ("Chất liệu", "Nhôm CNC xám không gian")],
                    "Hub Anker 565 11-in-1 USB-C, tài liệu hướng dẫn. Bảo hành chính hãng 18 tháng 1 đổi 1."),
                "Hub chuyển đổi Anker 565 11-in-1 USB-C | NovaStore", 305),

            CreateProduct("Webcam Logitech Brio 4K Pro", "webcam-logitech-brio-4k-pro", catMap["phu-kien-cong-nghe"], logitechId,
                "1 Chiếc (4K HDR)", 3890000m, 11, 18,
                "Webcam chuyên nghiệp độ phân giải 4K Ultra HD, RightLight 3 HDR tự cân sáng, góc quay tùy chỉnh 65°/78°/90° và mở khóa Windows Hello.",
                BuildRichDescription(
                    "Logitech Brio 4K Pro mang lại hình ảnh sắc nét vượt xa webcam tích hợp trên laptop khi họp trực tuyến, giảng dạy online hoặc livestream chuyên nghiệp. Công nghệ hồng ngoại tích hợp giúp mở khóa Windows Hello tức thì chỉ bằng ánh nhìn.",
                    [
                        "Cảm biến 4K Ultra HD sắc nét, zoom kỹ thuật số 5x giữ rõ chi tiết.",
                        "RightLight 3 kèm HDR tự động cân bằng sáng khi ngồi ngược nắng hay phòng tối.",
                        "Micro kép khử ồn đa hướng thu giọng nói trong trẻo ở khoảng cách 1m.",
                        "Nắp che ống kính rời đảm bảo quyền riêng tư tuyệt đối khi không họp."
                    ],
                    [("Độ phân giải", "4K@30fps / 1080p@60fps / 720p@90fps"), ("Góc nhìn (FOV)", "Tùy chỉnh 65° / 78° / 90°"), ("Xử lý ảnh", "RightLight 3 + HDR, lấy nét tự động"), ("Bảo mật", "Cảm biến IR Windows Hello + Nắp che"), ("Micro", "Micro kép lọc ồn đa hướng"), ("Kết nối", "USB-C (kèm cáp USB-A)")],
                    "Webcam Logitech Brio 4K, kẹp gắn màn hình, nắp che bảo mật, cáp USB 3.0, túi vải. Bảo hành 12 tháng."),
                "Webcam Logitech Brio 4K Pro chính hãng | NovaStore", 270)
        };

        var existingProducts = await db.Products.ToListAsync();
        var addedCount = 0;
        var updatedCount = 0;

        foreach (var seed in productSeeds)
        {
            var match = existingProducts.FirstOrDefault(p => p.Slug == seed.Slug);
            if (match is null)
            {
                db.Products.Add(seed);
                addedCount++;
            }
            else
            {
                match.Name = seed.Name;
                match.CategoryId = seed.CategoryId;
                match.SupplierId = seed.SupplierId;
                match.UnitDescription = seed.UnitDescription;
                match.Price = seed.Price;
                match.DiscountPercent = seed.DiscountPercent;
                match.StockQuantity = seed.StockQuantity;
                match.ImageUrl = seed.ImageUrl;
                match.ShortDescription = seed.ShortDescription;
                match.Description = seed.Description;
                match.MetaTitle = seed.MetaTitle;
                match.MetaDescription = seed.MetaDescription;
                updatedCount++;
            }
        }
        await db.SaveChangesAsync();
        logger.LogInformation("Products synced: {Added} added, {Updated} updated (total catalog: {Total}).", addedCount, updatedCount, productSeeds.Count);

        if (!await db.Coupons.AnyAsync())
        {
            db.Coupons.AddRange(
                new Coupon
                {
                    Code = "WELCOME100K",
                    Description = "Giảm 100.000đ cho đơn từ 500.000đ",
                    IsPercentage = false,
                    DiscountValue = 100_000m,
                    MinOrderAmount = 500_000m,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Coupon
                {
                    Code = "NOVA5",
                    Description = "Giảm 5% tối đa 500.000đ cho đơn từ 1.000.000đ",
                    IsPercentage = true,
                    DiscountValue = 5m,
                    MaxDiscountAmount = 500_000m,
                    MinOrderAmount = 1_000_000m,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Coupon
                {
                    Code = "NOVA200K",
                    Description = "Giảm 200.000đ cho đơn từ 3.000.000đ",
                    IsPercentage = false,
                    DiscountValue = 200_000m,
                    MinOrderAmount = 3_000_000m,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                },
                new Coupon
                {
                    Code = "VIP10",
                    Description = "Giảm 10% tối đa 1.500.000đ cho đơn từ 10.000.000đ",
                    IsPercentage = true,
                    DiscountValue = 10m,
                    MaxDiscountAmount = 1_500_000m,
                    MinOrderAmount = 10_000_000m,
                    IsActive = true,
                    CreatedAt = DateTime.UtcNow
                });
            await db.SaveChangesAsync();
            logger.LogInformation("Seeded 4 default order coupons.");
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

    private static string BuildRichDescription(
        string overview,
        string[] highlights,
        (string Label, string Value)[] specs,
        string boxAndWarranty)
    {
        var sb = new StringBuilder();
        sb.Append("<h3 class=\"h5 fw-bold text-dark mb-2\">Tổng quan sản phẩm</h3>");
        sb.Append($"<p class=\"text-secondary mb-4\">{overview}</p>");

        sb.Append("<h3 class=\"h5 fw-bold text-dark mb-2\">Điểm nổi bật</h3>");
        sb.Append("<ul class=\"mb-4 ps-3\">");
        foreach (var item in highlights)
        {
            sb.Append($"<li class=\"mb-2 text-secondary\">{item}</li>");
        }
        sb.Append("</ul>");

        sb.Append("<h3 class=\"h5 fw-bold text-dark mb-2\">Bảng thông số kỹ thuật</h3>");
        sb.Append("<div class=\"table-responsive mb-4\"><table class=\"table table-sm table-striped table-bordered align-middle ns-spec-table mb-0\"><tbody>");
        foreach (var (label, value) in specs)
        {
            sb.Append($"<tr><th class=\"bg-light text-dark fw-semibold\" style=\"width: 34%;\">{label}</th><td>{value}</td></tr>");
        }
        sb.Append("</tbody></table></div>");

        sb.Append("<h3 class=\"h5 fw-bold text-dark mb-2\">Bộ sản phẩm &amp; Bảo hành</h3>");
        sb.Append($"<p class=\"text-secondary mb-0\">{boxAndWarranty}</p>");

        return sb.ToString();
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
            ImageUrl = $"/images/products/{slug}.jpg",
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
