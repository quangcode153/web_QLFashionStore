(function () {
  // Tránh nhúng 2 lần
  if (document.getElementById('qf-chat-widget-root')) return;

  // Xác định URL của Backend API & Chatbot AI server (đồng bộ từ appsettings.json)
  let backendUrl = '';
  let chatbotUrl = window.QF_CHATBOT_URL || '';
  try {
    const xhr = new XMLHttpRequest();
    xhr.open('GET', 'appsettings.json', false);
    xhr.send();
    if (xhr.status === 200) {
      const cfg = JSON.parse(xhr.responseText);
      if (cfg.BackendUrl) {
        backendUrl = cfg.BackendUrl.replace(/\/+$/, '');
      }
      if (!chatbotUrl && cfg.ChatbotUrl) {
        chatbotUrl = cfg.ChatbotUrl.replace(/\/+$/, '');
      }
    }
  } catch (e) {}
  if (!backendUrl) backendUrl = 'http://localhost:5000';
  if (!chatbotUrl) chatbotUrl = backendUrl;

  // Tự động nhúng widget.css nếu chưa có
  if (!document.getElementById('qf-widget-style')) {
    const link = document.createElement('link');
    link.id = 'qf-widget-style';
    link.rel = 'stylesheet';
    link.href = 'widget.css?v=20261128_links';
    document.head.appendChild(link);
  }

  // Tạo phần tử Root
  const root = document.createElement('div');
  root.id = 'qf-chat-widget-root';
  document.body.appendChild(root);

  // Template HTML Widget (Thiết kế tối giản sang trọng, không emoji icon, không **)
  root.innerHTML = `
    <!-- Cửa sổ Chat -->
    <div class="qf-chat-window" id="qfChatWindow">
      <div class="qf-chat-header">
        <div class="qf-header-brand">
          <div class="qf-header-avatar">QF</div>
          <div class="qf-header-info">
            <h3>Stylist AI Tư Vấn <span class="qf-online-dot"></span></h3>
            <p>Hỗ trợ chọn size và kiểm tra tồn kho</p>
          </div>
        </div>
        <button class="qf-header-close-btn" id="qfCloseBtn" title="Thu nhỏ">✕</button>
      </div>

      <!-- Thẻ thông tin sản phẩm đang mở (Hiển thị khi khách ở trang chi tiết sản phẩm) -->
      <div class="qf-product-context-bar" id="qfProductContextBar" style="display: none;">
        <div class="qf-product-context-thumb">
          <img id="qfContextImg" src="/images/no-image.svg" alt="Sản phẩm" />
        </div>
        <div class="qf-product-context-details">
          <div class="qf-product-context-title" id="qfContextTitle">Sản phẩm đang xem</div>
          <div class="qf-product-context-meta">
            <span class="qf-context-price" id="qfContextPrice"></span>
            <span class="qf-context-variant" id="qfContextVariant">Chưa chọn màu/size</span>
          </div>
        </div>
        <button class="qf-context-close-btn" id="qfContextCloseBtn" title="Ẩn thẻ sản phẩm">✕</button>
      </div>

      <div class="qf-chat-body" id="qfChatBody">
        <div class="qf-msg-row bot">
          <div class="qf-msg-avatar">AI</div>
          <div class="qf-msg-bubble">
            Chào bạn. Mình là Stylist AI của QF NOIR.<br><br>
            Bạn cao và nặng bao nhiêu kg? Mình sẽ giúp bạn tìm size vừa vặn nhất, hoặc bạn có thể hỏi mình về màu sắc và số lượng còn hàng trong kho của bất kỳ mẫu nào nhé.
            
            <div class="qf-quick-actions">
              <button class="qf-quick-btn" onclick="window.qfSendQuick('Mình cao 1m72 nặng 65kg nên mặc size gì?')">Tư vấn chọn size</button>
              <button class="qf-quick-btn" onclick="window.qfSendQuick('Set Đồ Bộ Thể Thao Nam Mùa Hè QF còn màu gì và size nào?')">Màu và tồn kho Set Thể Thao</button>
              <button class="qf-quick-btn" onclick="window.qfSendQuick('Shop hiện có mã giảm giá voucher nào không?')">Mã giảm giá hôm nay</button>
            </div>
          </div>
        </div>
      </div>

      <div class="qf-chat-footer">
        <input 
          type="text" 
          id="qfInputField" 
          class="qf-input-field" 
          placeholder="Nhập chiều cao, cân nặng hoặc câu hỏi..." 
          autocomplete="off"
        />
        <button id="qfSendBtn" class="qf-send-btn" title="Gửi tin">
          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round">
            <line x1="22" y1="2" x2="11" y2="13"></line>
            <polygon points="22 2 15 22 11 13 2 9 22 2"></polygon>
          </svg>
        </button>
      </div>
    </div>

    <!-- Nút kích hoạt nổi (Thay thế / nâng cấp cho nút Hỗ trợ chọn size) -->
    <div class="qf-launcher-btn" id="qfLauncherBtn" title="Mở Stylist AI tư vấn size & tồn kho">
      <div class="qf-launcher-icon">
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
          <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"></path>
        </svg>
      </div>
      <div class="qf-launcher-text">
        <span class="qf-launcher-title">Hỗ trợ chọn size</span>
        <span class="qf-launcher-sub">Stylist AI tư vấn</span>
      </div>
    </div>
  `;

  // DOM Elements
  const launcherBtn = document.getElementById('qfLauncherBtn');
  const chatWindow = document.getElementById('qfChatWindow');
  const closeBtn = document.getElementById('qfCloseBtn');
  const chatBody = document.getElementById('qfChatBody');
  const inputField = document.getElementById('qfInputField');
  const sendBtn = document.getElementById('qfSendBtn');
  const contextBar = document.getElementById('qfProductContextBar');
  const contextCloseBtn = document.getElementById('qfContextCloseBtn');

  let history = [];
  let currentProductContext = null;
  let productCatalogCache = [];
  let productCatalogLoaded = false;
  let productCatalogPromise = null;

  async function ensureProductCatalog() {
    if (productCatalogLoaded) return productCatalogCache;
    if (productCatalogPromise) return productCatalogPromise;

    productCatalogPromise = (async () => {
      try {
        const controller = new AbortController();
        const timer = setTimeout(() => controller.abort(), 3000);
        const res = await fetch(`${backendUrl}/api/products?pageNumber=1&pageSize=200`, {
          headers: { 'ngrok-skip-browser-warning': 'true' },
          signal: controller.signal
        });
        clearTimeout(timer);
        if (res.ok) {
          const json = await res.json();
          const items = json?.data?.items || json?.items || [];
          productCatalogCache = items
            .map((p) => ({
              id: Number(p.maSanPham ?? p.id ?? 0),
              name: String(p.tenSanPham ?? p.name ?? '').trim()
            }))
            .filter((p) => p.id > 0 && p.name.length >= 3);
          productCatalogLoaded = true;
        }
      } catch (e) {
        // Không chặn luồng chat nếu không tải được danh sách sản phẩm
      } finally {
        productCatalogPromise = null;
      }
      return productCatalogCache;
    })();

    return productCatalogPromise;
  }

  // Render thẻ thông tin sản phẩm đang mở
  function renderProductContext() {
    if (!contextBar) return;
    if (!currentProductContext || !currentProductContext.name) {
      contextBar.style.display = 'none';
      return;
    }

    const img = document.getElementById('qfContextImg');
    const title = document.getElementById('qfContextTitle');
    const price = document.getElementById('qfContextPrice');
    const variant = document.getElementById('qfContextVariant');

    if (img) img.src = currentProductContext.imageUrl || '/images/no-image.svg';
    if (title) title.textContent = currentProductContext.name;
    if (price) {
      price.textContent = currentProductContext.price
        ? `${Number(currentProductContext.price).toLocaleString('vi-VN')}₫`
        : '';
    }

    if (variant) {
      if (currentProductContext.color || currentProductContext.size) {
        const vText = [currentProductContext.color, currentProductContext.size].filter(Boolean).join(' / ');
        const stockText = currentProductContext.stock > 0 ? `Còn ${currentProductContext.stock}` : 'Tạm hết hàng';
        variant.textContent = `${vText} (${stockText})`;
      } else {
        variant.textContent = 'Chưa chọn màu/size';
      }
    }

    contextBar.style.display = 'flex';
    updateContextQuickActions();
  }

  function updateContextQuickActions() {
    if (!chatBody || !currentProductContext || !currentProductContext.name) return;
    const quickContainer = chatBody.querySelector('.qf-quick-actions');
    if (!quickContainer) return;

    const pName = currentProductContext.name;
    const variantDesc = currentProductContext.color && currentProductContext.size
      ? `màu ${currentProductContext.color} size ${currentProductContext.size}`
      : 'mẫu này';

    quickContainer.innerHTML = `
      <button class="qf-quick-btn" onclick="window.qfSendQuick('Tư vấn chọn size cho ${pName} theo chiều cao và cân nặng')">Tư vấn chọn size</button>
      <button class="qf-quick-btn" onclick="window.qfSendQuick('${pName} ${variantDesc} còn hàng trong kho không?')">Kiểm tra tồn kho</button>
      <button class="qf-quick-btn" onclick="window.qfSendQuick('Chất liệu ${pName} mặc có mát và bền không?')">Hỏi về chất liệu</button>
      <button class="qf-quick-btn" onclick="window.qfSendQuick('Gợi ý cách phối đồ đẹp nhất với ${pName}')">Gợi ý cách phối đồ</button>
    `;
  }

  if (contextCloseBtn && contextBar) {
    contextCloseBtn.addEventListener('click', () => {
      contextBar.style.display = 'none';
    });
  }

  // Toggle Mở/Đóng cửa sổ chat
  function toggleChat() {
    chatWindow.classList.toggle('open');
    if (chatWindow.classList.contains('open')) {
      inputField.focus();
    }
  }

  function openChat() {
    chatWindow.classList.add('open');
    inputField.focus();
    ensureProductCatalog();
  }

  function closeChat() {
    chatWindow.classList.remove('open');
  }

  launcherBtn.addEventListener('click', toggleChat);
  closeBtn.addEventListener('click', closeChat);

  function escapeHtml(str) {
    return str
      .replace(/&/g, '&amp;')
      .replace(/</g, '&lt;')
      .replace(/>/g, '&gt;')
      .replace(/"/g, '&quot;')
      .replace(/'/g, '&#39;');
  }

  function escapeRegex(str) {
    return str.replace(/[.*+?^${}()|[\]\\]/g, '\\$&');
  }

  function getMergedProductList() {
    const map = new Map();
    for (const p of productCatalogCache) {
      if (p && p.id > 0 && p.name) map.set(p.id, p);
    }
    if (currentProductContext && currentProductContext.id && currentProductContext.name) {
      const ctxId = Number(currentProductContext.id);
      const ctxName = String(currentProductContext.name).trim();
      if (ctxId > 0 && ctxName.length >= 3) {
        map.set(ctxId, { id: ctxId, name: ctxName });
      }
    }
    return Array.from(map.values()).sort((a, b) => b.name.length - a.name.length);
  }

  function linkifyProducts(escapedText) {
    let html = escapedText;

    // 1. Hỗ trợ định dạng Markdown link nếu AI trả về [Tên sản phẩm](/product/123)
    html = html.replace(/\[([^\]]+)\]\((\/products?\/\d+)\)/g, (_, label, path) => {
      return `<a href="${path}" class="qf-product-link" title="Xem chi tiết ${label}">${label}</a>`;
    });

    // 2. Tự động gắn link cho tên sản phẩm thật có trong catalog
    const products = getMergedProductList();
    for (const p of products) {
      const escapedName = escapeHtml(p.name);
      let regex;
      try {
        regex = new RegExp(`(?<![\\p{L}\\p{N}])(${escapeRegex(escapedName)})(?![\\p{L}\\p{N}])`, 'giu');
      } catch (e) {
        regex = new RegExp(`(${escapeRegex(escapedName)})`, 'gi');
      }

      // Chỉ thay thế ở các đoạn text nằm ngoài thẻ <a>...</a>
      const parts = html.split(/(<a\b[^>]*>.*?<\/a>)/gi);
      for (let i = 0; i < parts.length; i++) {
        if (i % 2 === 0 && parts[i]) {
          parts[i] = parts[i].replace(
            regex,
            `<a href="/product/${p.id}" class="qf-product-link" data-product-id="${p.id}" title="Xem chi tiết ${escapedName}">$1</a>`
          );
        }
      }
      html = parts.join('');
    }

    return html;
  }

  // Bộ lọc làm sạch văn bản: Loại bỏ toàn bộ dấu ** và toàn bộ biểu tượng icon / emoji
  function sanitizeCleanText(raw, enableProductLinks) {
    if (!raw) return '';
    // 1. Xóa toàn bộ dấu **
    let s = raw.replace(/\*\*/g, '');
    // 2. Xóa toàn bộ icon emoji Unicode
    s = s.replace(/[\u{1F300}-\u{1FAFF}\u{1F000}-\u{1F02F}\u{1F0A0}-\u{1F0FF}\u{1F100}-\u{1F64F}\u{1F680}-\u{1F6FF}\u{2600}-\u{26FF}\u{2700}-\u{27BF}\u{FE00}-\u{FE0F}\u{1F900}-\u{1F9FF}✦✨👋😊👔📏🎨🏷️📦]/gu, '');
    // 3. Chuẩn hóa khoảng trống thừa ở đầu dòng
    s = s.replace(/^[ \t]+/gm, '');
    // 4. Escape HTML an toàn
    s = escapeHtml(s);
    // 5. Gắn link sản phẩm thật cho tin nhắn từ Bot
    if (enableProductLinks) {
      s = linkifyProducts(s);
    }
    return s.replace(/\n/g, '<br>');
  }

  // Thêm tin nhắn vào giao diện
  function appendMessage(role, text, toolsUsed) {
    const row = document.createElement('div');
    row.className = `qf-msg-row ${role}`;

    const avatar = document.createElement('div');
    avatar.className = 'qf-msg-avatar';
    avatar.textContent = role === 'user' ? 'Tôi' : 'AI';

    const bubble = document.createElement('div');
    bubble.className = 'qf-msg-bubble';
    bubble.innerHTML = sanitizeCleanText(text, role === 'bot');

    row.appendChild(avatar);
    row.appendChild(bubble);
    chatBody.appendChild(row);
    chatBody.scrollTop = chatBody.scrollHeight;
  }

  // Hiển thị trạng thái đang soạn tin (typing)
  function showTyping() {
    const row = document.createElement('div');
    row.className = 'qf-msg-row bot';
    row.id = 'qfTypingRow';

    const avatar = document.createElement('div');
    avatar.className = 'qf-msg-avatar';
    avatar.textContent = 'AI';

    const bubble = document.createElement('div');
    bubble.className = 'qf-msg-bubble';
    bubble.innerHTML = '<span class="qf-typing"><span></span><span></span><span></span></span>';

    row.appendChild(avatar);
    row.appendChild(bubble);
    chatBody.appendChild(row);
    chatBody.scrollTop = chatBody.scrollHeight;
  }

  function removeTyping() {
    const typing = document.getElementById('qfTypingRow');
    if (typing) typing.remove();
  }

  // Gửi tin nhắn
  async function sendMessage(text) {
    const msg = (text || inputField.value).trim();
    if (!msg) return;

    appendMessage('user', msg);
    inputField.value = '';
    sendBtn.disabled = true;

    showTyping();

    try {
      const [res] = await Promise.all([
        fetch(`${chatbotUrl}/api/chat`, {
          method: 'POST',
          headers: { 
            'Content-Type': 'application/json',
            'ngrok-skip-browser-warning': 'true'
          },
          body: JSON.stringify({
            message: msg,
            history: history,
            productContext: currentProductContext
          })
        }),
        ensureProductCatalog()
      ]);

      const data = await res.json();
      removeTyping();

      if (data.error) {
        appendMessage('bot', `Lỗi: ${data.details || data.error}`);
      } else {
        appendMessage('bot', data.reply, data.toolsUsed);
        history.push({ role: 'user', content: msg });
        history.push({ role: 'assistant', content: data.reply });
      }
    } catch (err) {
      removeTyping();
      appendMessage('bot', `Lỗi kết nối tới Stylist AI: ${err.message}`);
    } finally {
      sendBtn.disabled = false;
      inputField.focus();
    }
  }

  sendBtn.addEventListener('click', () => sendMessage());
  inputField.addEventListener('keydown', (e) => {
    if (e.key === 'Enter') sendMessage();
  });

  // Expose hàm bấm chip gợi ý nhanh toàn cục
  window.qfSendQuick = function (promptText) {
    sendMessage(promptText);
  };

  // Expose các hàm thiết lập ngữ cảnh sản phẩm toàn cục cho Blazor C#
  window.qfSetProductContext = function (ctx) {
    currentProductContext = ctx;
    renderProductContext();
  };

  window.qfClearProductContext = function () {
    currentProductContext = null;
    renderProductContext();
  };

  // Expose các hàm điều khiển toàn cục cho Blazor C# gọi qua JSRuntime
  window.qfOpenChat = function (initialPrompt, autoSend) {
    root.style.display = '';
    openChat();
    renderProductContext();
    if (initialPrompt && typeof initialPrompt === 'string' && initialPrompt.trim() !== '') {
      if (autoSend === true) {
        sendMessage(initialPrompt);
      } else {
        inputField.value = initialPrompt;
        inputField.focus();
        if (typeof inputField.setSelectionRange === 'function') {
          const len = inputField.value.length;
          inputField.setSelectionRange(len, len);
        }
      }
    }
  };

  window.qfToggleChat = function () {
    toggleChat();
  };

  window.qfCloseChat = function () {
    closeChat();
  };

  // ============================================================
  // QUẢN LÝ HIỂN THỊ TRÊN CÁC TRANG KHÁCH HÀNG (TRÁNH CỔNG NỘI BỘ ADMIN / KHO / POS)
  // ============================================================
  function isInternalPortal() {
    const pathname = window.location.pathname.toLowerCase();
    return pathname.startsWith('/admin') ||
           pathname.startsWith('/warehouse') ||
           pathname.startsWith('/kho') ||
           pathname.startsWith('/pos') ||
           pathname.startsWith('/coordinator') ||
           pathname.startsWith('/support') ||
           pathname.startsWith('/staff');
  }

  function isCustomerPage() {
    const pathname = window.location.pathname.toLowerCase().replace(/\/+$/, '') || '/';
    // 1. Cho phép trên trang chủ, danh mục sản phẩm, chi tiết sản phẩm
    if (pathname === '/' || pathname === '/catalog' || pathname === '/index.html') return true;
    if (pathname.startsWith('/product')) return true; // Chi tiết sản phẩm (/product/123)
    if (pathname.startsWith('/cart') || pathname.startsWith('/stores') || pathname.startsWith('/vip') || pathname.startsWith('/policy')) return true;

    // 2. Ẩn trên các cổng nghiệp vụ nội bộ
    return !isInternalPortal();
  }

  function updateVisibilityByRoute() {
    // Nếu cửa sổ chat đang mở do người dùng hoặc do nút "Stylist AI tư vấn" kích hoạt thì tuyệt đối giữ hiển thị
    if (chatWindow && chatWindow.classList.contains('open')) {
      if (root.style.display === 'none') {
        root.style.display = '';
      }
      return;
    }

    if (isCustomerPage()) {
      if (root.style.display === 'none') {
        root.style.display = '';
      }
    } else {
      if (root.style.display !== 'none') {
        root.style.display = 'none';
        closeChat();
      }
    }
  }

  // Kiểm tra ngay khi tải widget
  updateVisibilityByRoute();

  // Bắt các sự kiện chuyển trang trong SPA (Blazor NavigationManager)
  window.addEventListener('popstate', updateVisibilityByRoute);

  const _origPushState = history.pushState;
  history.pushState = function () {
    const res = _origPushState.apply(this, arguments);
    setTimeout(updateVisibilityByRoute, 50);
    return res;
  };

  const _origReplaceState = history.replaceState;
  history.replaceState = function () {
    const res = _origReplaceState.apply(this, arguments);
    setTimeout(updateVisibilityByRoute, 50);
    return res;
  };

  // Vòng lặp đồng bộ định kỳ chống lệch trạng thái trong Blazor SPA
  setInterval(updateVisibilityByRoute, 300);
})();

