# Hướng dẫn triển khai NovaStore lên Hosting thực tế

Dự án **NovaStore** (ASP.NET Core MVC `.NET 10`) đã được cấu hình sẵn `ForwardedHeadersOptions`, biến môi trường `PORT`, endpoint health check `/health`, tự động migrate/seed qua `Database:AutoMigrateAndSeed` và `Dockerfile` multi-stage.

---

## 1. Tài khoản mặc định sau khi Seed
- **Admin:** `admin` / `Admin@123` (truy cập `/Admin`)
- **Customer:** `customer` / `Customer@123`

> **Lưu ý bảo mật:** Hãy đổi mật khẩu tài khoản Admin ngay sau khi triển khai lên môi trường Internet công cộng.

---

## 2. Chạy thử cục bộ bằng Docker Compose
```bash
cp .env.example .env
# Sửa SA_PASSWORD nếu cần
docker compose up --build
```
- Website: `http://localhost:8080`
- Health Check: `http://localhost:8080/health`
- Sitemap: `http://localhost:8080/sitemap.xml`
- Robots: `http://localhost:8080/robots.txt`

---

## 3. Triển khai lên MonsterASP.NET (Hosting .NET + SQL Server miễn phí)
1. Tạo tài khoản tại **MonsterASP.NET**, tạo 1 website mới hỗ trợ **.NET 10**.
2. Trong mục **Databases**, tạo 1 cơ sở dữ liệu **SQL Server** và copy `Connection String`.
3. Publish project `NovaStore.Web`:
   ```bash
   dotnet publish NovaStore.Web/NovaStore.Web.csproj -c Release -o ./publish
   ```
4. Upload toàn bộ thư mục `./publish` qua FTP / Web Deploy lên host.
5. Trong mục **Environment Variables / Web.config AppSettings** trên MonsterASP.NET, khai báo:
   - `ConnectionStrings__DefaultConnection` = chuỗi kết nối SQL Server của MonsterASP.NET
   - `Database__AutoMigrateAndSeed` = `true` (lần chạy đầu để tự tạo bảng & dữ liệu mẫu; sau đó có thể đổi thành `false`)
   - `SiteSettings__BaseUrl` = `https://ten-mien-cua-ban.runasp.net`
   - Các khóa Sandbox VNPAY / PayPal / Stripe / MailChimp / SMTP / LiveChat (xem bảng mục 5).
6. Mở trang web trên trình duyệt HTTPS để xác nhận app tự migrate và hiển thị sản phẩm.

---

## 4. Triển khai lên Render.com / Railway (Docker) hoặc Azure App Service
### Render.com / Railway (Miễn phí 100% với PostgreSQL / Supabase — dữ liệu bền vững)
1. Đẩy mã nguồn lên GitHub (`.gitignore` đã chặn `.env` và `appsettings.Production.json`).
2. Tạo **Web Service** mới -> chọn runtime **Docker** (dùng `Dockerfile` ở thư mục gốc).
3. Khuyên dùng **PostgreSQL (Supabase Free)** để **không mất dữ liệu khi redeploy** (mặc định code vẫn dùng `SqlServer` khi không set `Database__Provider`):
   - `ASPNETCORE_ENVIRONMENT` = `Production`
   - `Database__Provider` = `PostgreSQL`
   - `ConnectionStrings__DefaultConnection` = URI **Session Pooler** của Supabase (`postgresql://postgres.<project-ref>:<password>@aws-0-<region>.pooler.supabase.com:5432/postgres?sslmode=require` — tương thích IPv4 trên Render Free; không dùng Direct Connection)
   - `Database__AutoMigrateAndSeed` = `true`
   - *(Tùy chọn thử nhanh cục bộ/ephemeral: đặt `Database__Provider=Sqlite` và `ConnectionStrings__DefaultConnection=Data Source=/app/data/novastore.db`.)*
4. Render tự truyền biến `PORT`, `Dockerfile` đã tự bind `0.0.0.0:${PORT}`.
5. Đặt Health Check Path = `/health`.

> **Lưu ý về ổ đĩa ephemeral trên Render Free:** Nếu dùng SQLite trong container (`/app/data/novastore.db`), tệp DB sẽ bị reset mỗi lần redeploy. Dùng **PostgreSQL (Supabase)** hoặc SQL Server cloud để lưu dữ liệu bền vững vĩnh viễn.
>
> **Lưu ý về gửi Email trên Render Free:** Render Free chặn kết nối SMTP đi ra ở các port `25`, `465` và `587`, vì vậy trên Render Free hãy dùng **Brevo HTTP API** (`Brevo__ApiKey` — miễn phí 300 email/ngày, gửi qua HTTPS port `443`) hoặc **MailChimp API** thay cho Gmail SMTP.

### Azure App Service
1. Tạo Web App (.NET 10 Linux hoặc Container) + Azure SQL Database.
2. Vào **Configuration -> Application settings**, thêm `ConnectionStrings:DefaultConnection` (loại SQLAzure) và các khóa bên dưới.
3. Deploy bằng GitHub Actions hoặc `az webapp deploy`.

---

## 5. Danh sách Biến môi trường cần thiết

| Biến môi trường | Bắt buộc | Mô tả |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | Có | Chuỗi kết nối SQL Server |
| `Database__AutoMigrateAndSeed` | Có | `true` để tự migrate & seed khi khởi động |
| `SiteSettings__BaseUrl` | Khuyến nghị | URL HTTPS công khai (dùng cho canonical, `og:image`, email link) |
| `SiteSettings__FacebookAppId` | Tùy chọn | Facebook App ID (xuất thẻ `fb:app_id`) |
| `VnPay__TmnCode` / `VnPay__HashSecret` | Tùy chọn | Khóa Sandbox VNPAY (`ReturnUrl` tự sinh nếu để trống) |
| `PayPal__ClientId` / `PayPal__ClientSecret` | Tùy chọn | Khóa REST v2 Sandbox (`PayPal__Mode=Sandbox`) |
| `Stripe__PublishableKey` / `Stripe__SecretKey` | Tùy chọn | Khóa Stripe Test/Live |
| `MailChimp__ApiKey` / `MailChimp__ServerPrefix` / `MailChimp__AudienceId` | Tùy chọn | Khóa MailChimp API v3 |
| `Brevo__ApiKey` / `Brevo__FromEmail` / `Brevo__FromName` | Khuyến nghị (Render Free) | Khóa Brevo HTTP API v3 (`xkeysib-...`) gửi email qua HTTPS 443 |
| `SupabaseStorage__ProjectUrl` / `SupabaseStorage__ServiceRoleKey` / `SupabaseStorage__Bucket` | Khuyến nghị (Render Free) | Lưu ảnh upload sản phẩm & avatar vĩnh viễn trên Supabase Storage (tự fallback về ổ đĩa local nếu để trống) |
| `Smtp__Host` / `Smtp__Port` / `Smtp__Username` / `Smtp__Password` / `Smtp__FromEmail` | Tùy chọn | App Password Gmail SMTP (dùng cho Local/VPS; Render Free chặn port 465/587) |
| `LiveChat__TawkPropertyId` / `LiveChat__TawkWidgetId` | Tùy chọn | Tawk.to Live Chat |
| `LiveChat__FacebookPageId` | Tùy chọn | Facebook Page ID (số) để hiện nút Messenger |
| `LiveChat__ZaloOaId` / `LiveChat__ZaloPhone` | Tùy chọn | Zalo OA ID hoặc SĐT Zalo thật |

---

## 6. Kiểm tra SEOquake & Facebook Sharing Debugger (trên tên miền HTTPS)
1. **SEOquake (Chrome/Edge extension):**
   - Mở `/`, `/san-pham`, `/danh-muc/laptop`, `/san-pham/laptop-asus-zenbook-14-oled`.
   - Kiểm tra **DIAGNOSIS**:
     - `<title>` dài 35–65 ký tự.
     - `<meta name="description">` dài 140–158 ký tự, không chứa `()`.
     - Có `<link rel="canonical">`, favicon, đúng 1 thẻ `<h1>`, phân cấp `<h2>` -> `<h3>`, mọi `<img>` đều có `alt`.
     - Truy cập `/robots.txt` và `/sitemap.xml` đều trả HTTP 200.
     - Truy cập `/Products/Detail/1` kiểm tra Network tab trả về **301 Moved Permanently** sang `/san-pham/{slug}`.
2. **Facebook Sharing Debugger:**
   - Truy cập `https://developers.facebook.com/tools/debug/`.
   - Dán link HTTPS chi tiết sản phẩm `https://ten-mien-cua-ban/san-pham/laptop-asus-zenbook-14-oled` -> nhấn **Scrape Again**.
   - Xác nhận hiển thị đủ `og:title`, `og:description`, `og:url`, `og:image` (ảnh PNG `800x600` tải thành công).
3. **Structured Data (Schema.org):**
   - Dán link sản phẩm vào Google Rich Results Test để xác nhận JSON-LD `Product` hợp lệ.
