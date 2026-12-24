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

  // Fallback Demo Chat widget toggle (shown only when Tawk.to is unconfigured)
  const demoToggle = document.getElementById("demoChatToggle");
  const demoBox = document.getElementById("demoChatBox");
  const demoClose = document.getElementById("demoChatClose");
  const demoForm = document.getElementById("demoChatForm");
  const demoMessages = document.getElementById("demoChatMessages");

  if (demoToggle && demoBox) {
    demoToggle.addEventListener("click", () => demoBox.classList.toggle("open"));
  }
  if (demoClose && demoBox) {
    demoClose.addEventListener("click", () => demoBox.classList.remove("open"));
  }
  if (demoForm && demoMessages) {
    demoForm.addEventListener("submit", (e) => {
      e.preventDefault();
      const input = demoForm.querySelector("input");
      if (!input || !input.value.trim()) return;
      const text = input.value.trim();

      const userBubble = document.createElement("div");
      userBubble.className = "text-end mb-2";
      userBubble.innerHTML = `<span class="d-inline-block bg-primary text-white rounded-3 px-3 py-2 small"></span>`;
      userBubble.querySelector("span").textContent = text;
      demoMessages.appendChild(userBubble);

      const botBubble = document.createElement("div");
      botBubble.className = "mb-2";
      botBubble.innerHTML = `<span class="d-inline-block bg-light border rounded-3 px-3 py-2 small text-dark">Cảm ơn bạn! Đây là hộp chat demo dự phòng (chưa cấu hình Tawk.to). Bạn có thể liên hệ trang /lien-he để được tư vấn trực tiếp.</span>`;
      demoMessages.appendChild(botBubble);

      demoMessages.scrollTop = demoMessages.scrollHeight;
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
