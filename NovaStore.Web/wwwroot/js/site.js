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
      msgBox.className = "small mt-2 text-info";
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
          msgBox.className = "small mt-2 text-success fw-semibold";
          msgBox.textContent = data.message || "Đăng ký nhận tin thành công!";
          nlForm.reset();
        } else {
          msgBox.className = "small mt-2 text-danger fw-semibold";
          msgBox.textContent = data.message || "Không thể đăng ký. Vui lòng kiểm tra lại email.";
        }
      } catch {
        msgBox.className = "small mt-2 text-danger";
        msgBox.textContent = "Lỗi kết nối máy chủ. Vui lòng thử lại sau.";
      } finally {
        if (btn) btn.disabled = false;
      }
    });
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
});
