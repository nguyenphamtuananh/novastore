namespace NovaStore.Application.Helpers;

public sealed record BuiltInEmailTemplate(
    string Key,
    string Label,
    string Subtitle,
    string IconClass,
    string? IconStyle,
    string Title,
    string Subject,
    string PreviewText,
    string HtmlContent);

public static class EmailTemplateCatalog
{
    public static IReadOnlyList<BuiltInEmailTemplate> Templates { get; } =
    [
        new(
            Key: "welcome",
            Label: "Chào mừng thành viên mới",
            Subtitle: "Welcome • Giới thiệu cửa hàng",
            IconClass: "bi bi-stars text-primary",
            IconStyle: null,
            Title: "Chào mừng thành viên mới NovaStore",
            Subject: "Chào mừng bạn đến với NovaStore — Khám phá 30+ thiết bị công nghệ chính hãng",
            PreviewText: "",
            HtmlContent: """
                <div style="max-width:600px;margin:0 auto;font-family:'Segoe UI',Arial,sans-serif;background:#ffffff;border:1px solid #e2e8f0;border-radius:14px;overflow:hidden;color:#0f172a;">
                  <div style="background:linear-gradient(135deg,#0f172a,#2563eb);padding:24px 24px 20px;text-align:center;color:#ffffff;">
                    <h2 style="margin:0 0 6px;font-size:22px;">Chào mừng bạn đến với NovaStore!</h2>
                    <p style="margin:0;font-size:14px;color:#dbeafe;">Cảm ơn bạn đã đăng ký nhận bản tin công nghệ chính hãng.</p>
                  </div>
                  <img src="/images/hero-banner.jpg" alt="NovaStore - Thiết bị công nghệ chính hãng" style="display:block;width:100%;height:190px;object-fit:cover;border:0;" />
                  <div style="padding:24px;line-height:1.65;font-size:14px;">
                    <p style="margin-top:0;">Xin chào,</p>
                    <p>Từ hôm nay, bạn sẽ là một trong những người đầu tiên nhận được thông báo về <strong>Flash Sale cuối tuần</strong>, sản phẩm công nghệ mới về và các mẹo nâng cấp góc làm việc từ <strong>NovaStore</strong>.</p>
                    <ul style="padding-left:18px;color:#334155;margin-bottom:20px;">
                      <li>100% hàng chính hãng từ ASUS, Apple, Dell, Sony, Logitech, Keychron, Anker.</li>
                      <li>Miễn phí giao hàng toàn quốc &amp; đổi mới 15 ngày nếu lỗi nhà sản xuất.</li>
                      <li>Thanh toán linh hoạt: COD, VNPAY, PayPal &amp; Stripe bảo mật SSL.</li>
                    </ul>
                    <div style="font-size:13px;font-weight:700;color:#0f172a;margin:0 0 10px;text-transform:uppercase;letter-spacing:0.4px;">Sản phẩm nổi bật</div>
                    <table width="100%" cellpadding="0" cellspacing="0" style="border-collapse:separate;border-spacing:10px 0;margin:0 -10px 20px;">
                      <tr>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/laptop-asus-zenbook-14-oled" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/laptop-asus-zenbook-14-oled.jpg" alt="ASUS Zenbook 14 OLED UX3405" style="display:block;width:100%;height:120px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;font-size:13px;line-height:1.35;margin-bottom:4px;">ASUS Zenbook 14 OLED UX3405</div>
                            <div style="color:#dc2626;font-weight:800;font-size:14px;">26.091.000đ</div>
                          </a>
                        </td>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/tai-nghe-sony-wh-1000xm5" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/tai-nghe-sony-wh-1000xm5.jpg" alt="Tai nghe Sony WH-1000XM5" style="display:block;width:100%;height:120px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;font-size:13px;line-height:1.35;margin-bottom:4px;">Tai nghe Sony WH-1000XM5</div>
                            <div style="color:#dc2626;font-weight:800;font-size:14px;">6.291.600đ</div>
                          </a>
                        </td>
                      </tr>
                    </table>
                    <div style="text-align:center;margin:8px 0 4px;">
                      <a href="/san-pham" style="display:inline-block;background:#2563eb;color:#ffffff;text-decoration:none;font-weight:700;padding:12px 26px;border-radius:999px;">Khám phá cửa hàng ngay &rarr;</a>
                    </div>
                  </div>
                  <div style="background:#f8fafc;padding:14px 24px;text-align:center;font-size:12px;color:#64748b;border-top:1px solid #e2e8f0;">
                    NovaStore &bull; 227 Nguyễn Văn Cừ, Q.5, TP.HCM &bull; Hotline: 1900 6868
                  </div>
                </div>
                """),
        new(
            Key: "flash-sale",
            Label: "Flash Sale cuối tuần (-16%)",
            Subtitle: "Sony XM5, Keychron K8 Pro, MX 3S",
            IconClass: "bi bi-lightning-charge-fill text-danger",
            IconStyle: null,
            Title: "Flash Sale cuối tuần giảm đến 16%",
            Subject: "[DEAL HOT] Sony WH-1000XM5 giảm 16% & Keychron K8 Pro giảm 15% tại NovaStore",
            PreviewText: "",
            HtmlContent: """
                <div style="max-width:600px;margin:0 auto;font-family:'Segoe UI',Arial,sans-serif;background:#ffffff;border:1px solid #fecdd3;border-radius:14px;overflow:hidden;color:#0f172a;">
                  <div style="background:linear-gradient(135deg,#0f172a,#be123c);padding:24px;text-align:center;color:#ffffff;">
                    <span style="display:inline-block;background:#ffffff;color:#be123c;font-weight:800;font-size:11px;padding:4px 12px;border-radius:999px;margin-bottom:8px;">FLASH SALE CUỐI TUẦN</span>
                    <h2 style="margin:0;font-size:22px;">Giảm Sâu Đến 16% — Số Lượng Có Hạn</h2>
                  </div>
                  <div style="padding:22px 24px;font-size:14px;line-height:1.55;">
                    <p style="margin-top:0;">Đừng bỏ lỡ 3 sản phẩm đang có mức giá tốt nhất tuần này tại <strong>NovaStore</strong>:</p>
                    <table width="100%" cellpadding="0" cellspacing="0" style="border-collapse:collapse;margin-bottom:20px;">
                      <tr style="border-bottom:1px solid #e2e8f0;">
                        <td width="92" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/tai-nghe-sony-wh-1000xm5">
                            <img src="/images/products/tai-nghe-sony-wh-1000xm5.jpg" alt="Tai nghe Sony WH-1000XM5" width="80" height="80" style="display:block;width:80px;height:80px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 12px;">
                          <span style="display:inline-block;background:#fee2e2;color:#dc2626;font-weight:700;font-size:10px;padding:2px 8px;border-radius:999px;margin-bottom:4px;">GIẢM 16%</span><br />
                          <a href="/san-pham/tai-nghe-sony-wh-1000xm5" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:14px;">Tai nghe Sony WH-1000XM5</a><br />
                          <span style="font-size:12px;color:#64748b;">Chống ồn ANC 8 micro &bull; Pin 30h</span>
                        </td>
                        <td align="right" valign="middle" style="padding:12px 0;white-space:nowrap;">
                          <span style="color:#dc2626;font-weight:800;font-size:15px;">6.291.600đ</span><br />
                          <span style="font-size:12px;color:#94a3b8;text-decoration:line-through;">7.490.000đ</span>
                        </td>
                      </tr>
                      <tr style="border-bottom:1px solid #e2e8f0;">
                        <td width="92" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/ban-phim-co-keychron-k8-pro">
                            <img src="/images/products/ban-phim-co-keychron-k8-pro.jpg" alt="Bàn phím cơ Keychron K8 Pro" width="80" height="80" style="display:block;width:80px;height:80px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 12px;">
                          <span style="display:inline-block;background:#fee2e2;color:#dc2626;font-weight:700;font-size:10px;padding:2px 8px;border-radius:999px;margin-bottom:4px;">GIẢM 15%</span><br />
                          <a href="/san-pham/ban-phim-co-keychron-k8-pro" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:14px;">Bàn phím cơ Keychron K8 Pro</a><br />
                          <span style="font-size:12px;color:#64748b;">TKL không dây &bull; Hot-swap 5 pin</span>
                        </td>
                        <td align="right" valign="middle" style="padding:12px 0;white-space:nowrap;">
                          <span style="color:#dc2626;font-weight:800;font-size:15px;">2.116.500đ</span><br />
                          <span style="font-size:12px;color:#94a3b8;text-decoration:line-through;">2.490.000đ</span>
                        </td>
                      </tr>
                      <tr>
                        <td width="92" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/chuot-logitech-mx-master-3s">
                            <img src="/images/products/chuot-logitech-mx-master-3s.jpg" alt="Chuột Logitech MX Master 3S" width="80" height="80" style="display:block;width:80px;height:80px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 12px;">
                          <span style="display:inline-block;background:#fee2e2;color:#dc2626;font-weight:700;font-size:10px;padding:2px 8px;border-radius:999px;margin-bottom:4px;">GIẢM 14%</span><br />
                          <a href="/san-pham/chuot-logitech-mx-master-3s" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:14px;">Chuột Logitech MX Master 3S</a><br />
                          <span style="font-size:12px;color:#64748b;">Silent Click &bull; 8.000 DPI dùng trên kính</span>
                        </td>
                        <td align="right" valign="middle" style="padding:12px 0;white-space:nowrap;">
                          <span style="color:#dc2626;font-weight:800;font-size:15px;">2.141.400đ</span><br />
                          <span style="font-size:12px;color:#94a3b8;text-decoration:line-through;">2.490.000đ</span>
                        </td>
                      </tr>
                    </table>
                    <div style="text-align:center;">
                      <a href="/san-pham?sort=discount" style="display:inline-block;background:#e11d48;color:#ffffff;text-decoration:none;font-weight:700;padding:12px 28px;border-radius:999px;">Săn Deal Ngay &rarr;</a>
                    </div>
                  </div>
                </div>
                """),
        new(
            Key: "new-arrivals",
            Label: "Hàng mới về (Phụ kiện)",
            Subtitle: "Webcam 4K, Hub Anker, SSD T7",
            IconClass: "bi bi-box-seam text-dark",
            IconStyle: null,
            Title: "Bộ sưu tập phụ kiện công nghệ mới về",
            Subject: "Hàng mới về tại NovaStore: Sạc Anker GaN 100W, SSD Samsung T7 2TB & Webcam 4K",
            PreviewText: "",
            HtmlContent: """
                <div style="max-width:600px;margin:0 auto;font-family:'Segoe UI',Arial,sans-serif;background:#ffffff;border:1px solid #e2e8f0;border-radius:14px;overflow:hidden;color:#0f172a;">
                  <div style="background:#0f172a;padding:24px;color:#ffffff;">
                    <span style="display:inline-block;background:#2563eb;color:#ffffff;font-size:11px;font-weight:700;padding:3px 10px;border-radius:999px;margin-bottom:8px;">MỚI RA MẮT</span>
                    <h2 style="margin:0 0 4px;font-size:21px;">Hàng mới về — Gọn nhẹ cho mọi chuyến đi</h2>
                    <p style="margin:0;font-size:13px;color:#cbd5e1;">Trọn bộ phụ kiện làm việc từ xa chính hãng vừa cập bến NovaStore.</p>
                  </div>
                  <div style="padding:20px 24px 24px;font-size:13px;line-height:1.5;">
                    <table width="100%" cellpadding="0" cellspacing="0" style="border-collapse:separate;border-spacing:10px;margin:-10px -10px 14px;">
                      <tr>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/webcam-logitech-brio-4k-pro" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/webcam-logitech-brio-4k-pro.jpg" alt="Webcam Logitech Brio 4K Pro" style="display:block;width:100%;height:125px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;color:#2563eb;margin-bottom:3px;">Webcam Logitech Brio 4K Pro</div>
                          </a>
                          <div style="color:#475569;font-size:12px;">Hình ảnh HDR sắc nét cho họp online &amp; stream.</div>
                        </td>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/hub-chuyen-doi-anker-565-11-in-1" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/hub-chuyen-doi-anker-565-11-in-1.jpg" alt="Hub Anker 565 11-in-1 USB-C" style="display:block;width:100%;height:125px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;color:#2563eb;margin-bottom:3px;">Hub Anker 565 11-in-1 USB-C</div>
                          </a>
                          <div style="color:#475569;font-size:12px;">Mở rộng HDMI 4K, LAN, SD &amp; sạc PD 100W.</div>
                        </td>
                      </tr>
                      <tr>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/sac-nhanh-anker-prime-100w-gan" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/sac-nhanh-anker-prime-100w-gan.jpg" alt="Củ sạc nhanh Anker Prime 100W GaN" style="display:block;width:100%;height:125px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;color:#2563eb;margin-bottom:3px;">Củ sạc Anker Prime 100W GaN</div>
                          </a>
                          <div style="color:#475569;font-size:12px;">Sạc cùng lúc laptop &amp; điện thoại siêu gọn.</div>
                        </td>
                        <td width="50%" valign="top" style="border:1px solid #e2e8f0;border-radius:10px;padding:10px;background:#f8fafc;">
                          <a href="/san-pham/ssd-di-dong-samsung-t7-shield-2tb" style="text-decoration:none;color:#0f172a;">
                            <img src="/images/products/ssd-di-dong-samsung-t7-shield-2tb.jpg" alt="SSD di động Samsung T7 Shield 2TB" style="display:block;width:100%;height:125px;object-fit:cover;border-radius:8px;margin-bottom:8px;border:0;" />
                            <div style="font-weight:700;color:#2563eb;margin-bottom:3px;">SSD Samsung T7 Shield 2TB</div>
                          </a>
                          <div style="color:#475569;font-size:12px;">Chuẩn chống sốc IP65, tốc độ 1.050MB/s.</div>
                        </td>
                      </tr>
                    </table>
                    <div style="text-align:center;margin-top:8px;">
                      <a href="/danh-muc/phu-kien-cong-nghe" style="display:inline-block;background:#0f172a;color:#ffffff;text-decoration:none;font-weight:700;padding:11px 26px;border-radius:999px;">Xem danh mục Phụ kiện &rarr;</a>
                    </div>
                  </div>
                </div>
                """),
        new(
            Key: "it-combo",
            Label: "Combo Góc làm việc IT",
            Subtitle: "Gợi ý 3 thiết bị gọn nhẹ, đỡ mỏi tay",
            IconClass: "bi bi-laptop",
            IconStyle: "color: #4f46e5;",
            Title: "Gợi ý combo góc làm việc cho lập trình viên",
            Subject: "3 thiết bị giúp góc làm việc gọn gàng & đỡ mỏi tay suốt 8 tiếng",
            PreviewText: "",
            HtmlContent: """
                <div style="max-width:600px;margin:0 auto;font-family:'Segoe UI',Arial,sans-serif;background:#ffffff;border:1px solid #e2e8f0;border-radius:14px;overflow:hidden;color:#0f172a;">
                  <div style="background:linear-gradient(135deg,#1e3a8a,#4f46e5);padding:24px;color:#ffffff;">
                    <h2 style="margin:0 0 6px;font-size:21px;">Gợi ý Combo Góc Làm Việc Chuẩn IT</h2>
                    <p style="margin:0;font-size:13px;color:#e0e7ff;">Mỏng nhẹ &bull; Gõ êm &bull; Bảo vệ cổ tay mỗi ngày</p>
                  </div>
                  <div style="padding:22px 24px;font-size:14px;line-height:1.55;">
                    <p style="margin-top:0;">Nếu bạn đang muốn tối ưu bàn làm việc gọn gàng không dây, đây là bộ 3 được khách hàng NovaStore chọn nhiều nhất:</p>
                    <table width="100%" cellpadding="0" cellspacing="0" style="border-collapse:collapse;margin-bottom:20px;">
                      <tr style="border-bottom:1px solid #e2e8f0;">
                        <td width="102" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/laptop-asus-zenbook-14-oled">
                            <img src="/images/products/laptop-asus-zenbook-14-oled.jpg" alt="ASUS Zenbook 14 OLED UX3405" width="88" height="88" style="display:block;width:88px;height:88px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 0 12px 10px;">
                          <div style="font-size:11px;font-weight:700;color:#4f46e5;margin-bottom:3px;">01 &bull; LAPTOP MỎNG NHẸ</div>
                          <a href="/san-pham/laptop-asus-zenbook-14-oled" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:15px;">ASUS Zenbook 14 OLED UX3405</a>
                          <div style="font-size:12px;color:#475569;margin-top:3px;">Siêu nhẹ 1.2kg, màn hình 3K 120Hz rực rỡ, chip Intel Core Ultra 5.</div>
                        </td>
                      </tr>
                      <tr style="border-bottom:1px solid #e2e8f0;">
                        <td width="102" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/ban-phim-co-keychron-q1-pro">
                            <img src="/images/products/ban-phim-co-keychron-q1-pro.jpg" alt="Keychron Q1 Pro" width="88" height="88" style="display:block;width:88px;height:88px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 0 12px 10px;">
                          <div style="font-size:11px;font-weight:700;color:#4f46e5;margin-bottom:3px;">02 &bull; BÀN PHÍM NHÔM CNC</div>
                          <a href="/san-pham/ban-phim-co-keychron-q1-pro" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:15px;">Keychron Q1 Pro</a>
                          <div style="font-size:12px;color:#475569;margin-top:3px;">Khung nhôm nguyên khối, kết nối 3 thiết bị, hỗ trợ cả macOS &amp; Windows.</div>
                        </td>
                      </tr>
                      <tr>
                        <td width="102" valign="middle" style="padding:12px 0;">
                          <a href="/san-pham/chuot-logitech-lift-vertical">
                            <img src="/images/products/chuot-logitech-lift-vertical.jpg" alt="Logitech Lift Vertical" width="88" height="88" style="display:block;width:88px;height:88px;object-fit:cover;border:1px solid #e2e8f0;border-radius:10px;" />
                          </a>
                        </td>
                        <td valign="middle" style="padding:12px 0 12px 10px;">
                          <div style="font-size:11px;font-weight:700;color:#4f46e5;margin-bottom:3px;">03 &bull; CÔNG THÁI HỌC 57&deg;</div>
                          <a href="/san-pham/chuot-logitech-lift-vertical" style="color:#0f172a;text-decoration:none;font-weight:700;font-size:15px;">Logitech Lift Vertical</a>
                          <div style="font-size:12px;color:#475569;margin-top:3px;">Thiết kế cầm dọc tự nhiên giúp giảm căng cổ tay suốt 8 tiếng làm việc.</div>
                        </td>
                      </tr>
                    </table>
                    <div style="text-align:center;">
                      <a href="/san-pham" style="display:inline-block;background:#2563eb;color:#ffffff;text-decoration:none;font-weight:700;padding:11px 26px;border-radius:999px;">Xem chi tiết tại NovaStore</a>
                    </div>
                  </div>
                </div>
                """)
    ];
}
