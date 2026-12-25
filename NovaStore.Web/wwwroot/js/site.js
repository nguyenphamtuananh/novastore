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

  // NovaBot automated 24/7 live chat assistant (persisted per logged-in account)
  const demoToggle = document.getElementById("demoChatToggle");
  const demoBox = document.getElementById("demoChatBox");
  const demoClose = document.getElementById("demoChatClose");
  const demoClearBtn = document.getElementById("demoChatClearBtn");
  const demoForm = document.getElementById("demoChatForm");
  const demoMessages = document.getElementById("demoChatMessages");
  const demoGreeting = document.getElementById("demoChatGreeting");
  const isChatAuthenticated = demoBox && demoBox.getAttribute("data-is-authenticated") === "true";
  let chatHistoryLoaded = false;
  let chatSending = false;

  function getChatAntiForgeryToken() {
    if (!demoForm) return "";
    const tokenInput = demoForm.querySelector("input[name='__RequestVerificationToken']");
    return tokenInput ? tokenInput.value : "";
  }

  function formatChatTime(isoString) {
    if (!isoString) return "";
    const d = new Date(isoString);
    if (Number.isNaN(d.getTime())) return "";
    return d.toLocaleTimeString("vi-VN", { hour: "2-digit", minute: "2-digit" });
  }

  function appendChatDivider(text) {
    if (!demoMessages) return;
    const div = document.createElement("div");
    div.className = "ns-chat-divider";
    div.textContent = text;
    demoMessages.appendChild(div);
  }

  function appendChatBubble(text, isUser, createdAtIso) {
    if (!demoMessages) return;
    const wrapper = document.createElement("div");
    wrapper.className = isUser ? "text-end mb-2" : "mb-2";

    const bubble = document.createElement("div");
    bubble.className = isUser
      ? "d-inline-block bg-primary text-white rounded-3 px-3 py-2 small text-start"
      : "d-inline-block bg-white border rounded-3 px-3 py-2 small text-dark shadow-sm text-start";
    bubble.style.maxWidth = "88%";
    bubble.style.wordBreak = "break-word";

    const textNode = document.createElement("div");
    textNode.textContent = text;
    bubble.appendChild(textNode);

    const timeLabel = formatChatTime(createdAtIso);
    if (timeLabel) {
      const timeEl = document.createElement("div");
      timeEl.className = isUser ? "ns-chat-time text-end text-white" : "ns-chat-time text-muted";
      timeEl.textContent = timeLabel;
      bubble.appendChild(timeEl);
    }

    wrapper.appendChild(bubble);
    demoMessages.appendChild(wrapper);
    demoMessages.scrollTop = demoMessages.scrollHeight;
  }

  function setChatInputDisabled(disabled) {
    if (!demoForm) return;
    const input = demoForm.querySelector("input[name='message']");
    const submitBtn = demoForm.querySelector("button[type='submit']");
    if (input) input.disabled = disabled;
    if (submitBtn) submitBtn.disabled = disabled;
  }

  async function loadChatHistory() {
    if (chatHistoryLoaded || !demoBox || !demoMessages || !isChatAuthenticated) return;
    chatHistoryLoaded = true;

    try {
      const res = await fetch("/chat/history", {
        method: "GET",
        credentials: "same-origin",
        cache: "no-store",
        headers: { "Accept": "application/json" }
      });
      if (!res.ok) return;
      const data = await res.json();
      if (data && data.isAuthenticated && Array.isArray(data.messages) && data.messages.length > 0) {
        appendChatDivider(`Lịch sử trò chuyện của ${data.username || "tài khoản"}`);
        data.messages.forEach((m) => {
          appendChatBubble(m.content || "", !m.isFromBot, m.createdAt);
        });
      }
    } catch {
      // Non-fatal: keep chat usable even if history fetch temporarily fails
    }
  }

  async function sendNovaBotMessage(text) {
    const trimmed = (text || "").trim();
    if (!trimmed || chatSending) return;

    chatSending = true;
    setChatInputDisabled(true);
    appendChatBubble(trimmed, true, new Date().toISOString());

    try {
      const res = await fetch("/chat/send", {
        method: "POST",
        credentials: "same-origin",
        headers: {
          "Content-Type": "application/json",
          "Accept": "application/json",
          "RequestVerificationToken": getChatAntiForgeryToken()
        },
        body: JSON.stringify({ message: trimmed })
      });

      let data = null;
      try {
        data = await res.json();
      } catch {
        data = null;
      }

      if (res.ok && data && data.isSuccess && data.botMessage) {
        appendChatBubble(data.botMessage.content || "", false, data.botMessage.createdAt);
      } else if (res.status === 429) {
        appendChatBubble("Bạn đang gửi tin nhắn quá nhanh. Vui lòng chờ vài giây rồi thử lại nhé.", false, new Date().toISOString());
      } else {
        appendChatBubble((data && data.message) || "Không thể gửi tin nhắn lúc này. Vui lòng tải lại trang và thử lại.", false, new Date().toISOString());
      }
    } catch {
      appendChatBubble("Lỗi kết nối máy chủ. Vui lòng thử lại sau.", false, new Date().toISOString());
    } finally {
      chatSending = false;
      setChatInputDisabled(false);
      if (demoForm) {
        const input = demoForm.querySelector("input[name='message']");
        if (input && demoBox && demoBox.classList.contains("open")) {
          input.focus();
        }
      }
    }
  }

  if (isChatAuthenticated) {
    loadChatHistory();
  }

  if (demoToggle && demoBox) {
    demoToggle.addEventListener("click", () => {
      demoBox.classList.toggle("open");
      if (demoBox.classList.contains("open") && demoMessages) {
        demoMessages.scrollTop = demoMessages.scrollHeight;
      }
    });
  }
  if (demoClose && demoBox) {
    demoClose.addEventListener("click", () => demoBox.classList.remove("open"));
  }
  if (demoClearBtn && demoMessages) {
    demoClearBtn.addEventListener("click", async () => {
      if (!window.confirm("Bạn muốn xóa toàn bộ lịch sử chat của tài khoản này?")) return;
      demoClearBtn.disabled = true;
      try {
        const res = await fetch("/chat/clear", {
          method: "POST",
          credentials: "same-origin",
          headers: {
            "Accept": "application/json",
            "RequestVerificationToken": getChatAntiForgeryToken()
          }
        });
        const data = await res.json();
        if (res.ok && data && data.isSuccess) {
          Array.from(demoMessages.children).forEach((child) => {
            if (child !== demoGreeting) {
              child.remove();
            }
          });
          appendChatDivider(data.message || "Đã xóa lịch sử trò chuyện của tài khoản.");
        } else {
          appendChatBubble((data && data.message) || "Không thể xóa lịch sử lúc này.", false, new Date().toISOString());
        }
      } catch {
        appendChatBubble("Lỗi kết nối khi xóa lịch sử chat.", false, new Date().toISOString());
      } finally {
        demoClearBtn.disabled = false;
      }
    });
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
      const input = demoForm.querySelector("input[name='message']");
      if (!input || !input.value.trim()) return;
      const msg = input.value;
      input.value = "";
      sendNovaBotMessage(msg);
    });
  }

  // Clear Tawk.to visitor session when logging out of NovaStore account
  document.querySelectorAll("form[action='/dang-xuat'], form[action*='/Account/Logout']").forEach((logoutForm) => {
    logoutForm.addEventListener("submit", () => {
      try {
        window.localStorage.setItem("ns_tawk_pending_logout", "1");
      } catch { }
      if (window.Tawk_API && typeof window.Tawk_API.logout === "function") {
        try {
          window.Tawk_API.logout();
        } catch { }
      }
    });
  });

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
