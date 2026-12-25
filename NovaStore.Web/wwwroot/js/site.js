// NovaStore shared client interactions
document.addEventListener("DOMContentLoaded", () => {
  // AJAX Newsletter subscription (no page reload)
  const nlForm = document.getElementById("newsletterForm");
  if (nlForm) {
    nlForm.addEventListener("submit", async (e) => {
      e.preventDefault();
      const emailInput = nlForm.querySelector("input[name='email']");
      const nameInput = nlForm.querySelector("input[name='fullName']");
      const tokenInput = nlForm.querySelector("input[name='__RequestVerificationToken']");
      const msgBox = document.getElementById("newsletterMessage");
      const btn = nlForm.querySelector("button[type='submit']");

      if (!emailInput || !msgBox) return;
      msgBox.className = "small mt-2 text-light opacity-75";
      msgBox.textContent = "Đang đăng ký...";
      if (btn) btn.disabled = true;

      try {
        const res = await fetch("/newsletter/subscribe", {
          method: "POST",
          headers: {
            "Content-Type": "application/json",
            "RequestVerificationToken": tokenInput ? tokenInput.value : ""
          },
          body: JSON.stringify({
            email: emailInput.value.trim(),
            fullName: nameInput ? nameInput.value.trim() : ""
          })
        });
        const data = await res.json();
        if (res.ok && data.isSuccess) {
          msgBox.className = "small mt-2 text-white bg-success bg-opacity-75 rounded-pill px-3 py-1 d-inline-block fw-semibold";
          msgBox.textContent = data.message || "Đăng ký nhận tin thành công!";
          nlForm.reset();
        } else {
          msgBox.className = "small mt-2 text-white bg-danger bg-opacity-75 rounded-pill px-3 py-1 d-inline-block fw-semibold";
          msgBox.textContent = data.message || "Không thể đăng ký. Vui lòng kiểm tra lại email.";
        }
      } catch {
        msgBox.className = "small mt-2 text-warning fw-semibold";
        msgBox.textContent = "Lỗi kết nối máy chủ. Vui lòng thử lại sau.";
      } finally {
        if (btn) btn.disabled = false;
      }
    });
  }

  // Modern Quantity Stepper on Product Detail page
  document.querySelectorAll("[data-qty-stepper]").forEach((stepper) => {
    const input = stepper.querySelector("input[type='number']");
    const minus = stepper.querySelector("[data-qty-minus]");
    const plus = stepper.querySelector("[data-qty-plus]");
    if (!input) return;

    const min = parseInt(input.getAttribute("min") || "1", 10);
    const max = parseInt(input.getAttribute("max") || "999", 10);

    if (minus) {
      minus.addEventListener("click", () => {
        const val = parseInt(input.value || "1", 10);
        input.value = String(Math.max(min, val - 1));
      });
    }
    if (plus) {
      plus.addEventListener("click", () => {
        const val = parseInt(input.value || "1", 10);
        input.value = String(Math.min(max, val + 1));
      });
    }
  });

  // Interactive Category Tabs on Home Page
  const tabButtons = document.querySelectorAll("[data-explore-tab]");
  const productItems = document.querySelectorAll("[data-explore-item]");
  const moreLink = document.getElementById("exploreMoreLink");

  if (tabButtons.length > 0 && productItems.length > 0) {
    const applyFilter = (slug) => {
      let shown = 0;
      productItems.forEach((el) => {
        const cat = el.getAttribute("data-category");
        const match = slug === "all" || cat === slug;
        if (match && shown < 8) {
          el.classList.remove("d-none");
          shown++;
        } else {
          el.classList.add("d-none");
        }
      });

      if (moreLink) {
        moreLink.href = slug === "all" ? "/san-pham" : `/danh-muc/${slug}`;
      }
    };

    tabButtons.forEach((btn) => {
      btn.addEventListener("click", () => {
        tabButtons.forEach((b) => b.classList.remove("active"));
        btn.classList.add("active");
        applyFilter(btn.getAttribute("data-explore-tab") || "all");
      });
    });

    applyFilter("all");
  }

  // NovaBot automated 24/7 live chat assistant (works alongside Tawk.to / Zalo / Messenger)
  const demoToggle = document.getElementById("demoChatToggle");
  const demoBox = document.getElementById("demoChatBox");
  const demoClose = document.getElementById("demoChatClose");
  const demoForm = document.getElementById("demoChatForm");
  const demoMessages = document.getElementById("demoChatMessages");

  function getNovaBotReply(rawText) {
    const t = (rawText || "")
      .normalize("NFD")
      .replace(/[\u0300-\u036f]/g, "")
      .replace(/[đĐ]/g, "d")
      .toLowerCase();

    if (/giam|voucher|coupon|ma |uu dai|khuyen mai|sale/.test(t)) {
      return "NovaStore đang có các mã giảm giá đơn hàng: WELCOME100K (-100k đơn từ 500k), NOVA5 (-5% đơn từ 1tr), NOVA200K (-200k đơn từ 3tr), VIP10 (-10% đơn từ 10tr). Ngoài ra đơn từ 20 triệu tự động giảm 3% (AUTO3). Bạn nhập mã ngay tại /gio-hang nhé!";
    }
    if (/thanh toan|vnpay|paypal|stripe|cod|the|visa|mastercard/.test(t)) {
      return "NovaStore hỗ trợ 4 phương thức an toàn: COD (kiểm tra hàng trước khi trả), VNPAY Sandbox (QR/ATM HMAC-SHA512), PayPal REST v2 và Stripe Checkout (Visa/Mastercard). Mã giảm giá đơn hàng được đồng bộ tự động trên cả 4 cổng!";
    }
    if (/bao hanh|doi tra|loi|hoan|sua chua/.test(t)) {
      return "Tất cả sản phẩm cam kết 100% chính hãng, đổi mới miễn phí trong 15 ngày nếu lỗi kỹ thuật nhà sản xuất và bảo hành điện tử theo hãng từ 12–36 tháng.";
    }
    if (/giao hang|ship|van chuyen|bao lau/.test(t)) {
      return "NovaStore miễn phí giao hàng toàn quốc! Nội thành TP.HCM giao nhanh 2–4 giờ, các tỉnh thành khác 2–4 ngày làm việc.";
    }
    if (/laptop|macbook|zenbook|xps|vivobook|rog/.test(t)) {
      return "Mời bạn xem 6 mẫu laptop nổi bật (ASUS Zenbook OLED, MacBook Air M3 15\", Dell XPS 13, ROG Zephyrus G14...) tại mục /danh-muc/laptop nhé!";
    }
    if (/man hinh|monitor|4k|oled|240hz/.test(t)) {
      return "NovaStore có 5 mẫu màn hình 2K/4K chuẩn màu & gaming (LG UltraGear OLED 240Hz, Dell UltraSharp U2723QE, Sony INZONE M9...) tại /danh-muc/man-hinh.";
    }
    if (/ban phim|phim co|keychron|chuot|logitech|tai nghe|sony|airpods/.test(t)) {
      return "Bạn có thể khám phá bàn phím cơ tại /danh-muc/ban-phim-co, chuột gaming/công thái học tại /danh-muc/chuot-gaming và tai nghe ANC tại /danh-muc/tai-nghe.";
    }
    if (/lien he|dia chi|hotline|sdt|email|o dau|gio mo cua/.test(t)) {
      return "Địa chỉ: 227 Nguyễn Văn Cừ, P.4, Q.5, TP.HCM • Hotline: 1900 6868 • Email: contact@novastore.vn • Mở cửa 08:30–21:00 hằng ngày.";
    }
    return "Cảm ơn bạn đã nhắn tin! Mình là NovaBot (trả lời tự động). Bạn có thể hỏi về: Mã giảm giá, Thanh toán VNPAY/PayPal, Bảo hành, Giao hàng hoặc Laptop/Màn hình — hoặc nhắn nhân viên trực tiếp qua Tawk.to / trang /lien-he nhé.";
  }

  function appendChatBubble(text, isUser) {
    if (!demoMessages) return;
    const wrapper = document.createElement("div");
    wrapper.className = isUser ? "text-end mb-2" : "mb-2";
    const span = document.createElement("span");
    span.className = isUser
      ? "d-inline-block bg-primary text-white rounded-3 px-3 py-2 small text-start"
      : "d-inline-block bg-white border rounded-3 px-3 py-2 small text-dark shadow-sm text-start";
    span.textContent = text;
    wrapper.appendChild(span);
    demoMessages.appendChild(wrapper);
    demoMessages.scrollTop = demoMessages.scrollHeight;
  }

  function sendNovaBotMessage(text) {
    const trimmed = (text || "").trim();
    if (!trimmed) return;
    appendChatBubble(trimmed, true);
    window.setTimeout(() => {
      appendChatBubble(getNovaBotReply(trimmed), false);
    }, 220);
  }

  if (demoToggle && demoBox) {
    demoToggle.addEventListener("click", () => demoBox.classList.toggle("open"));
  }
  if (demoClose && demoBox) {
    demoClose.addEventListener("click", () => demoBox.classList.remove("open"));
  }
  document.querySelectorAll("[data-chat-quick]").forEach((btn) => {
    btn.addEventListener("click", () => {
      if (demoBox && !demoBox.classList.contains("open")) {
        demoBox.classList.add("open");
      }
      sendNovaBotMessage(btn.getAttribute("data-chat-quick") || "");
    });
  });
  if (demoForm && demoMessages) {
    demoForm.addEventListener("submit", (e) => {
      e.preventDefault();
      const input = demoForm.querySelector("input");
      if (!input || !input.value.trim()) return;
      sendNovaBotMessage(input.value);
      input.value = "";
    });
  }

  // Show/hide password toggle for auth forms
  document.querySelectorAll("[data-toggle-password]").forEach((btn) => {
    btn.addEventListener("click", () => {
      const targetId = btn.getAttribute("data-toggle-password");
      const input = targetId ? document.getElementById(targetId) : null;
      if (!input) return;
      const isHidden = input.type === "password";
      input.type = isHidden ? "text" : "password";
      const icon = btn.querySelector("i");
      if (icon) {
        icon.className = isHidden ? "bi bi-eye-slash" : "bi bi-eye";
      }
      btn.setAttribute("aria-label", isHidden ? "Ẩn mật khẩu" : "Hiện mật khẩu");
    });
  });

  // Back-to-top button
  const scrollTopBtn = document.getElementById("nsScrollTop");
  if (scrollTopBtn) {
    const toggleScrollBtn = () => {
      scrollTopBtn.classList.toggle("visible", window.scrollY > 320);
    };
    window.addEventListener("scroll", toggleScrollBtn, { passive: true });
    scrollTopBtn.addEventListener("click", () => {
      window.scrollTo({ top: 0, behavior: "smooth" });
    });
    toggleScrollBtn();
  }
});
