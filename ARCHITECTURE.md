# Kiến trúc Dự án NovaStore

Tài liệu này mô tả kiến trúc tổng thể, tổ chức mã nguồn, mô hình dữ liệu, các luồng nghiệp vụ trọng tâm, pipeline bảo mật và mô hình triển khai thực tế của hệ thống thương mại điện tử **NovaStore**.

---

## 1. Tổng quan & Công nghệ sử dụng (Tech Stack)

**NovaStore** là website thương mại điện tử kinh doanh thiết bị & phụ kiện công nghệ (30 sản phẩm mẫu thuộc 6 danh mục), được xây dựng theo kiến trúc **Clean Architecture (4 tầng)** trên nền tảng **.NET 10**.

| Hạng mục | Công nghệ / Thư viện |
|---|---|
| Backend Framework | ASP.NET Core MVC (`.NET 10`, C#) |
| ORM & Đa cơ sở dữ liệu | Entity Framework Core `10.0.x` (`Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4`, `SqlServer 10.0.16`, `Sqlite 10.0.16`) |
| Cơ sở dữ liệu Production | **Supabase PostgreSQL** (`ap-southeast-1`, Session Pooler IPv4 cổng `5432`) |
| Giao diện (Frontend) | Razor Views (`.cshtml`), ViewComponents, Bootstrap 5, CSS/JS thuần |
| HTTP Client | Typed `HttpClient` qua `IHttpClientFactory` (timeout `30s` cho PayPal, Stripe, MailChimp, Brevo) |
| Email Marketing | **Brevo HTTP API v3** (HTTPS `443`), **MailChimp Marketing API v3**, **Gmail SMTP** (`MailKit 5.1.1`) |
| Cổng thanh toán | **COD**, **VNPAY 2.1.0** (`HMACSHA512`), **PayPal REST v2 Orders API**, **Stripe Checkout** |
| Bảo mật & Xác thực | Cookie Authentication, `IPasswordHasher<AppUser>`, Rate Limiting tích hợp sẵn, Anti-Forgery Token, `HtmlSanitizerHelper` |
| Đóng gói & Hosting | `Dockerfile` multi-stage (`non-root` user `novastore`), **Render** (`https://novastore.id.vn`) |

---

## 2. Kiến trúc phân tầng (Clean Architecture — 4 Layers)

Dự án tuân thủ nghiêm ngặt quy tắc **đảo ngược phụ thuộc (Dependency Inversion)**: các tầng nghiệp vụ không phụ thuộc vào tầng giao diện hay hạ tầng triển khai.

```mermaid
flowchart TB
    Web["NovaStore.Web (Presentation, Controllers, Views, Middleware)"]
    App["NovaStore.Application (Interfaces, DTOs, ViewModels, Options, Validators, Helpers)"]
    Infra["NovaStore.Infrastructure (EF Core, Repositories/DbContext, Services, External APIs)"]
    Domain["NovaStore.Domain (Entities, Enums, Constants)"]

    Web --> App
    Web --> Infra
    Infra --> App
    Infra --> Domain
    App --> Domain
```

### Chi tiết từng Project

#### 1) `NovaStore.Domain` — Tầng lõi nghiệp vụ (không phụ thuộc thư viện ngoài)
- **`Constants/DomainConstants.cs`**: Hằng số vai trò (`Admin`, `Customer`), đường dẫn ảnh mặc định.
- **`Enums/`**:
  - `OrderStatusCode`: `Pending`, `Confirmed`, `Shipping`, `Completed`, `Cancelled`.
  - `PaymentMethod`: `Cod`, `VnPay`, `PayPal`, `Stripe`.
  - `PaymentStatus`: `Unpaid`, `Paid`, `Failed`, `Refunded`.
  - `EmailChannel`: `MailChimp`, `Smtp`, `Brevo`.
- **`Entities/`**: 9 thực thể chính (`Category`, `Supplier`, `Product`, `AppUser`, `Order`, `OrderItem`, `Coupon`, `NewsletterSubscriber`, `EmailCampaign`). Trong đó `Product.FinalPrice` là thuộc tính tính toán động theo `Price` và `DiscountPercent` (giới hạn `0–90%`).

#### 2) `NovaStore.Application` — Tầng hợp đồng & logic ứng dụng
- **`Interfaces/`**:
  - `CoreServiceInterfaces.cs`: `ICategoryService`, `IProductService`, `IAuthService`.
  - `BusinessServiceInterfaces.cs`: `IOrderService`, `ICouponService`, `IVnPayService`, `IPayPalService`, `IStripeService`, `IEmailMarketingService`, `IFileStorageService`, `IAdminDashboardService`.
- **`Options/`**: Strongly-typed configuration bound từ `appsettings.json` / Environment Variables (`DatabaseOptions`, `SiteSettingsOptions`, `VnPayOptions`, `PayPalOptions`, `StripeOptions`, `MailChimpOptions`, `BrevoOptions`, `SmtpOptions`, `LiveChatOptions`).
- **`DTOs/` & `ViewModels/`**: `CartDtos`, `CommonDtos` (`OperationResult<T>`), `PaymentDtos`, `SeoMetadata`, `CatalogViewModels`, `AccountViewModels`, `CheckoutAndProductFormViewModels`, `AdminAndMarketingViewModels`.
- **`Validators/DomainValidators.cs`**: Validate dữ liệu đầu vào cho thanh toán (`CheckoutValidator`), sản phẩm (`ProductValidator`), chiến dịch email (`EmailCampaignValidator`).
- **`Helpers/`**: `SlugHelper` (tạo slug tiếng Việt chuẩn SEO), `SeoHelper` (meta title/description, URL tuyệt đối cho email & OG tags), `OrderDiscountHelper` (tính & xác thực mã giảm giá đơn hàng / ưu đãi bậc tự động `AUTO3`), `HtmlSanitizerHelper` (chống XSS cho mô tả sản phẩm), `FileStorageHelper` (kiểm tra định dạng & dung lượng file ảnh upload).

#### 3) `NovaStore.Infrastructure` — Tầng hạ tầng & tích hợp dịch vụ ngoài
- **`DependencyInjection.cs`**: Điểm tập trung đăng ký Options, `NovaStoreDbContext` (tự động nhận diện `PostgreSQL`/`Supabase`, `Sqlite`, hoặc `SqlServer`), các scoped service và typed `HttpClient`.
- **`Persistence/`**:
  - `NovaStoreDbContext.cs` & `Configurations/EntityConfigurations.cs`: Fluent API, chỉ mục duy nhất, check constraint và tương thích đa dialect SQL.
  - `DbSeeder.cs`: Seed tài khoản mặc định (`admin`, `customer`), 6 danh mục, 6 nhà cung cấp, 30 sản phẩm có mô tả HTML chi tiết, và 2 subscriber mẫu.
  - `Migrations/`: Lịch sử EF Core Migration dành cho SQL Server.
  - `DesignTimeDbContextFactory.cs`: Hỗ trợ chạy lệnh `dotnet ef` lúc thiết kế.
- **`Services/`**:
  - `CategoryAndProductService.cs`: Danh mục, trang chủ, catalog, tìm kiếm tiếng Việt 2 tầng, CRUD sản phẩm cho Admin.
  - `AuthService.cs`: Đăng ký/đăng nhập/cập nhật hồ sơ, băm mật khẩu, chuẩn hóa `DateOfBirth` về `DateTimeKind.Utc` cho PostgreSQL.
  - `OrderService.cs`: Tạo đơn hàng trong database transaction, trừ/hoàn tồn kho an toàn, cập nhật trạng thái thanh toán và đơn hàng.
  - `AdminDashboardService.cs`: Thống kê doanh thu, đơn hàng chờ xử lý, sản phẩm sắp hết hàng.
  - `VnPayService.cs`, `PayPalService.cs`, `StripeService.cs`: Tích hợp 3 cổng thanh toán trực tuyến.
  - `EmailMarketingService.cs`: Gửi chiến dịch email qua Brevo HTTP API, MailChimp API hoặc Gmail SMTP (`MailKit` IPv4 + nhúng ảnh nội tuyến CID).
  - `LocalFileStorageService.cs` & `SupabaseStorageFileStorageService.cs`: Lưu & xóa ảnh upload vĩnh viễn trên **Supabase Storage CDN** khi đã cấu hình (`SupabaseStorage__ProjectUrl` / `SupabaseStorage__ServiceRoleKey`), tự động fallback về `wwwroot/uploads/` khi chạy local.

#### 4) `NovaStore.Web` — Tầng trình diễn (ASP.NET Core MVC)
- **`Program.cs`**: Khởi tạo cấu hình `PORT`, logging có cấu trúc (JSON trên Production), tự khởi tạo schema/seed DB, middleware pipeline, routing.
- **`Middleware/GlobalExceptionMiddleware.cs`**: Bắt ngoại lệ toàn cục (trả JSON cho API, redirect `/Error/500` cho trang web kèm chặn vòng lặp redirect) và `DatabaseHealthCheck` cho endpoint `/health`.
- **`Controllers/`** (Storefront): `HomeController`, `ProductsController`, `CartController`, `CheckoutController`, `PaymentController`, `AccountController`, `NewsletterController`, `SeoController`.
- **`Areas/Admin/`** (Khu vực quản trị, yêu cầu `[Authorize(Roles = "Admin")]`): `DashboardController`, `ProductsController`, `OrdersController`, `CouponsController`, `MarketingController`.
- **`Services/SessionCartService.cs`**: Lưu giỏ hàng theo phiên người dùng bằng ASP.NET Core Session.
- **`ViewComponents/SharedViewComponents.cs`**: `CartBadge` (số lượng giỏ hàng trên navbar), `CategoryNav` (thanh danh mục).
- **`Helpers/WebRequestHelper.cs`**: Dựng `BaseUrl`, `SeoMetadata` (Open Graph, Canonical, JSON-LD) và lấy IP client thực sau reverse proxy (`X-Forwarded-For`).

---

## 3. Thiết kế Cơ sở dữ liệu & Hỗ trợ Đa Provider

### Sơ đồ quan hệ thực thể (ERD)

```mermaid
erDiagram
    Categories ||--o{ Products : "has"
    Suppliers ||--o{ Products : "supplies"
    AppUsers ||--o{ Orders : "places"
    AppUsers ||--o{ ChatMessages : "sends"
    Orders ||--o{ OrderItems : "contains"
    Products ||--o{ OrderItems : "referenced_in"

    Categories {
        int Id PK
        string Name
        string Slug UK
        string Description
        string ImageUrl
        int DisplayOrder
    }
    Suppliers {
        int Id PK
        string CompanyName
        string LogoUrl
        string Email
        string Phone
        string Address
    }
    Products {
        int Id PK
        string Name
        string Slug UK
        int CategoryId FK
        int SupplierId FK
        decimal Price
        int DiscountPercent
        int StockQuantity
        int ViewCount
        bool IsActive
        datetime CreatedAt
    }
    AppUsers {
        int Id PK
        string Username UK
        string Email UK
        string PasswordHash
        string FullName
        datetime DateOfBirth
        string Role
        bool IsActive
        datetime CreatedAt
    }
    Orders {
        int Id PK
        string OrderCode UK
        int UserId FK
        string PaymentMethod
        string PaymentStatus
        string OrderStatus
        string TransactionId
        decimal SubtotalAmount
        decimal DiscountAmount
        string CouponCode
        decimal TotalAmount
        datetime CreatedAt
    }
    OrderItems {
        int Id PK
        int OrderId FK
        int ProductId FK
        string ProductNameSnapshot
        decimal UnitPrice
        int Quantity
    }
    NewsletterSubscribers {
        int Id PK
        string Email UK
        string FullName
        datetime SubscribedAt
        bool IsSyncedToMailChimp
        string MailChimpStatus
    }
    EmailCampaigns {
        int Id PK
        string Title
        string Subject
        string HtmlContent
        string Channel
        int RecipientCount
        bool IsSuccess
        string StatusNote
        datetime SentAt
    }
    ChatMessages {
        int Id PK
        int UserId FK
        bool IsFromBot
        string Content
        datetime CreatedAt
    }
```

### Ràng buộc & Quy ước dữ liệu quan trọng
- **Kiểu tiền tệ:** `Price`, `UnitPrice`, `TotalAmount` dùng `decimal(18,2)` (`numeric(18,2)` trên PostgreSQL).
- **Ràng buộc nghiệp vụ:** Check constraint `CK_Products_DiscountPercent` đảm bảo `0 <= DiscountPercent <= 90`.
- **Lưu trữ Enum:** `Order.PaymentMethod`, `Order.PaymentStatus`, `Order.OrderStatus`, `EmailCampaign.Channel` đều lưu dạng `string` (`HasConversion<string>()`, tối đa 20 ký tự) nên thêm giá trị enum mới (như `EmailChannel.Brevo`) **không cần tạo migration**.
- **Chiến lược xóa:** `DeleteBehavior.Restrict` cho liên kết `Product`/`Category`/`Supplier`/`Order`/`User` nhằm bảo toàn lịch sử đơn hàng; `DeleteBehavior.Cascade` cho `Order` → `OrderItems`.

### Chiến lược Đa Database Provider (`Database__Provider`)
1. **`PostgreSQL` / `Supabase` (khuyên dùng trên Render Free):**
   - `DependencyInjection.cs` tự parse cả chuỗi kết nối kiểu Npgsql lẫn URI `postgresql://...`, tự bật `SslMode = Require` cho Supabase, thiết lập `KeepAlive = 30`, và tự tắt prepared statements (`NoResetOnClose = true`, `MaxAutoPrepare = 0`) nếu dùng Transaction Pooler (cổng `6543`).
   - `NovaStoreDbContext` tự chuyển `GETUTCDATE()` sang `CURRENT_TIMESTAMP` và đổi cú pháp check constraint sang dấu ngoặc kép `"DiscountPercent"`.
   - `Program.cs` kiểm tra trực tiếp sự tồn tại của bảng `public."AppUsers"` trước khi gọi `IRelationalDatabaseCreator.CreateTablesAsync()` (khắc phục việc Supabase có sẵn bảng hệ thống trong schema `auth`/`storage` khiến `EnsureCreatedAsync()` mặc định bỏ qua bước tạo bảng).
2. **`SqlServer` (mặc định khi chạy local / Docker Compose):** Dùng EF Core `Migrations/` qua `MigrateAsync()`.
3. **`Sqlite` (thử nghiệm nhanh cục bộ):** Dùng `EnsureCreatedAsync()` và tự tạo thư mục cha của tệp `.db`.

---

## 4. Các luồng nghiệp vụ trọng tâm

### 4.1. Tìm kiếm sản phẩm tiếng Việt 2 tầng
Trong `ProductService.GetCatalogAsync`:
1. Chuẩn hóa chuỗi tìm kiếm (`NormalizeForSearch`): tách dấu Unicode (`FormD`), loại bỏ dấu thanh, đổi `đ/Đ` → `d`, chuyển chữ thường và tách token theo khoảng trắng.
2. **Khớp chính xác danh mục:** Nếu toàn bộ từ khóa trùng tên hoặc slug một danh mục (ví dụ `màn hình`, `man hinh`, `laptop`, `tai nghe`), trả về đúng sản phẩm thuộc danh mục đó.
3. **Tầng 1 (ưu tiên độ chính xác):** Khớp tất cả token trên `Name`, `Category.Name` và `Slug` — ngăn việc tìm `"màn hình"` lại kéo theo laptop chỉ nhắc *"màn hình OLED"* trong mô tả thông số.
4. **Tầng 2 (fallback mở rộng):** Chỉ chạy khi tầng 1 trả về 0 kết quả; tìm thêm trên `ShortDescription` và `Supplier.CompanyName` để các truy vấn thông số kỹ thuật (`rtx 4060`, `240hz`, `chống ồn`...) vẫn có kết quả.

### 4.2. Thanh toán đa cổng & Bảo toàn tồn kho

```mermaid
sequenceDiagram
    actor User as Khách hàng
    participant Web as Checkout / PaymentController
    participant OrderSvc as OrderService
    participant DB as Supabase PostgreSQL
    participant Gateway as VNPAY / PayPal / Stripe

    User->>Web: Xác nhận đặt hàng
    Web->>OrderSvc: CreateOrderAsync (trong Transaction)
    OrderSvc->>DB: Kiểm tra tồn kho & trừ StockQuantity
    OrderSvc->>DB: Lưu Order (Pending/Unpaid) + OrderItems
    OrderSvc-->>Web: OrderCode + TotalAmount

    alt Thanh toán COD
        Web-->>User: Trang xác nhận đơn hàng
    else VNPAY / Stripe
        Web->>Gateway: Tạo URL thanh toán (ký HMAC-SHA512 / API Session)
        Gateway-->>User: Chuyển hướng sang cổng thanh toán
        Gateway-->>Web: Callback / Success URL
        Web->>Web: Xác thực chữ ký / Verify Session & đối chiếu số tiền
        alt Thành công
            Web->>OrderSvc: MarkPaymentSuccessAsync (Paid / Confirmed)
        else Thất bại / Hủy
            Web->>OrderSvc: MarkPaymentFailedAsync (Failed / Cancelled + hoàn tồn kho)
        end
    else PayPal REST v2
        Web->>Gateway: CreateOrder -> CaptureOrder (AJAX + AntiForgery)
        Web->>OrderSvc: CreateOrderAsync (Paid / Confirmed + chống trùng TransactionId)
    end
```

- **An toàn giao dịch:** Toàn bộ bước kiểm tra và trừ kho (cũng như hoàn kho khi thanh toán thất bại/hủy) đều chạy trong `BeginTransactionAsync()`.
- **Xác thực callback:**
  - **VNPAY:** So sánh chữ ký `HMACSHA512` bằng `CryptographicOperations.FixedTimeEquals` (chống timing attack) và đối chiếu lại `Amount` với `order.TotalAmount`.
  - **PayPal:** Chặn đơn hàng rỗng (`HTTP 400`), yêu cầu `[Authorize]` + `[ValidateAntiForgeryToken]` và chống ghi nhận trùng `TransactionId`.
  - **Stripe:** Xác minh lại trạng thái phiên thanh toán trực tiếp qua Stripe API ở endpoint `/payment/stripe/success`.

### 4.3. Email Marketing đa kênh (không tự ghi đè)
Trong `EmailMarketingService`, admin chọn trực tiếp 1 trong 3 kênh và hệ thống **không bao giờ âm thầm đổi kênh khác** nếu kênh đã chọn lỗi:
- **Brevo HTTP API v3 (`EmailChannel.Brevo`):** Gửi qua `https://api.brevo.com/v3/smtp/email` (HTTPS cổng `443`, miễn phí 300 email/ngày) — **tối ưu cho Render Free** nơi chặn outbound SMTP.
- **MailChimp Marketing API v3 (`EmailChannel.MailChimp`):** Đồng bộ subscriber qua `PUT /lists/{id}/members/{md5}` và gửi chiến dịch quy mô lớn qua REST API.
- **Gmail SMTP (`EmailChannel.Smtp`):** Dùng `MailKit` ưu tiên kết nối IPv4 (tự fallback cổng `587` ↔ `465`), tự nhúng ảnh sản phẩm nội tuyến (`cid:`) và báo lỗi rõ ràng nếu timeout do hosting chặn cổng SMTP.
- **Chống gửi rác địa chỉ demo:** Cả `Brevo` và `SMTP` đều tự lọc bỏ các email mẫu (`@example.com`, `.invalid`, `.test`, `.localhost`).
- **Trải nghiệm Admin:** 4 mẫu email HTML sẵn có (kèm ảnh sản phẩm thật) và modal xem trước sandbox (`<iframe sandbox="">`).

### 4.4. Live Chat đa kênh & Lưu lịch sử riêng theo từng tài khoản
- **NovaBot 24/7 (`ChatController` + `ChatService`):** Khi người dùng đã đăng nhập, tin nhắn và phản hồi tự động được lưu trong bảng `ChatMessages` (liên kết `UserId` với `AppUsers`, `ON DELETE CASCADE`) và tải lại qua `GET /chat/history` (kèm header `Cache-Control: no-store`). Người dùng khác hoặc khách vãng lai hoàn toàn không thể xem hoặc xóa lịch sử của nhau; tài khoản có thể tự xóa lịch sử riêng qua `POST /chat/clear`. Câu trả lời về mã giảm giá tự động lấy các mã đang hoạt động từ `ICouponService`.
- **Tawk.to Live Chat:** Khi đăng nhập, `_LiveChatPartial.cshtml` gán `Tawk_API.visitor` theo thông tin tài khoản hiện tại và theo dõi định danh tài khoản (`ns_tawk_uid`) cùng cờ đăng xuất (`ns_tawk_pending_logout`) để gọi `Tawk_API.logout()` khi đổi tài khoản hoặc đăng xuất, tránh lẫn lịch sử giữa các tài khoản trên cùng trình duyệt.

---

## 5. Request Pipeline, Bảo mật & SEO

Thứ tự middleware trong [Program.cs](NovaStore.Web/Program.cs):

1. `UseForwardedHeaders()` — đọc `X-Forwarded-For` và `X-Forwarded-Proto` từ reverse proxy của Render/IIS/Azure.
2. **Security Headers** — gắn `X-Content-Type-Options: nosniff`, `X-Frame-Options: SAMEORIGIN`, `Referrer-Policy: strict-origin-when-cross-origin`, `Permissions-Policy`.
3. `GlobalExceptionMiddleware` — log lỗi kèm `TraceId`, trả JSON cho endpoint API, redirect `/Error/500` cho web (có chặn vòng lặp nếu đường dẫn đã là `/Error`).
4. `UseHsts()` (Production) & `UseStatusCodePagesWithReExecute("/Error/{0}")`.
5. `UseRequestLocalization("vi-VN")` & `UseStaticFiles()` & `UseRouting()`.
6. `UseRateLimiter()` — giới hạn `10 req/phút` cho policy `"auth"`, `6 req/phút` cho policy `"newsletter"`.
7. `UseSession()` → `UseAuthentication()` (Cookie `HttpOnly`, `SameSite=Lax`, `SecurePolicy.Always` trên Production) → `UseAuthorization()`.
8. Endpoints: `/health` (`DatabaseHealthCheck`), Area route (`Admin`), Default MVC route & SEO routes (`/san-pham/{slug}`, `/danh-muc/{slug}`, 301 redirect `/Products/Detail/{id}`, `/robots.txt`, `/sitemap.xml`).

**Các lớp bảo vệ bổ sung:**
- Chống XSS trên nội dung mô tả sản phẩm qua `HtmlSanitizerHelper`.
- Chống CSRF bằng `[ValidateAntiForgeryToken]` trên mọi POST form và AJAX endpoint.
- Chống SQL Injection thông qua EF Core parameterized queries.
- Dữ liệu SEO tự động gồm canonical URL, Open Graph (`og:title`, `og:description`, `og:image`), và JSON-LD `schema.org/Product`.

---

## 6. Mô hình triển khai thực tế (Deployment Topology)

```mermaid
flowchart LR
    User["Người dùng / Admin"]
    Render["Render Web Service (Docker .NET 10, Free)"]
    Supa["Supabase PostgreSQL (ap-southeast-1, Pooler IPv4:5432)"]
    Email["Brevo & MailChimp (HTTPS 443)"]
    Pay["VNPAY / PayPal / Stripe (HTTPS 443)"]

    User -- "HTTPS (novastore.id.vn)" --> Render
    Render -- "SSL / Npgsql" --> Supa
    Render -- "REST API" --> Email
    Render -- "REST / Redirect" --> Pay
```

- **Lưu trữ bền vững:** Toàn bộ dữ liệu nghiệp vụ nằm trên **Supabase PostgreSQL**, và các file ảnh sản phẩm/avatar mới upload được lưu vĩnh viễn trên **Supabase Storage CDN** (`novastore-uploads` public bucket) thông qua `SupabaseStorageFileStorageService` — giữ nguyên khi Render redeploy (tự fallback về `/app/wwwroot/uploads` khi chưa cấu hình ở môi trường local).
- **Giảm giá theo đơn hàng (`Coupon` / `CouponService` / `OrderDiscountHelper`):** Lưu trữ và quản lý trực tiếp trong DB qua **`/Admin/Coupons`** (CRUD, bật/tắt, giới hạn lượt dùng, ngày hết hạn). Seed sẵn 4 mã mặc định (`WELCOME100K`, `NOVA5`, `NOVA200K`, `VIP10`) cùng ưu đãi bậc tự động `AUTO3` (`-3%` tối đa `1.000.000đ` cho đơn từ `20.000.000đ`). Giá trị giảm luôn được tính lại ở phía server trong `OrderService.CreateOrderAsync` (tự tăng `UsedCount` khi tạo đơn và hoàn lại khi hủy/thanh toán lỗi), lưu vết `SubtotalAmount` / `DiscountAmount` / `CouponCode` trên bảng `Orders`, và đồng bộ số tiền cuối cùng tới **COD**, **VNPAY**, **PayPal REST v2** và **Stripe Checkout** (tạo one-time coupon qua `/v1/coupons` kèm fallback dòng tổng hợp để luôn khớp chính xác `TotalAmount`).
- **Tích hợp Live Chat đa kênh:** Hỗ trợ **Tawk.to** (chat trực tiếp với nhân viên), **Trợ lý tự động NovaBot 24/7** (nút nổi riêng không đè lên Tawk.to, có chip gợi ý & trả lời tự động theo từ khóa tiếng Việt), cùng tùy chọn **Facebook Messenger** / **Zalo** cấu hình linh hoạt qua `LiveChatOptions` trong `_LiveChatPartial.cshtml`.
