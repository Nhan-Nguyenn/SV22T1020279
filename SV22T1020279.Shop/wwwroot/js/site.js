// Toast notification
function showToast(message) {
    let toast = document.getElementById('toast');
    if (!toast) {
        toast = document.createElement('div');
        toast.id = 'toast';
        toast.className = 'toast';
        document.body.appendChild(toast);
    }
    toast.textContent = message;
    toast.classList.add('show');
    clearTimeout(toast._timer);
    toast._timer = setTimeout(() => toast.classList.remove('show'), 2500);
}

// Update cart badge
function updateCartBadge(count) {
    const badge = document.querySelector('.cart-badge');
    if (badge) badge.textContent = count;
}

// Tìm kiếm phân trang bằng AJAX (giống Admin)
function paginationSearch(event, form, page) {
    if (event) event.preventDefault();
    if (!form) return;

    const url = form.action;
    const method = (form.method || 'GET').toUpperCase();
    const targetId = form.dataset.target;

    const formData = new FormData(form);
    formData.append('page', page);

    let fetchUrl = url;
    if (method === 'GET') {
        const params = new URLSearchParams(formData).toString();
        fetchUrl = url + '?' + params;
    }

    const targetEl = targetId ? document.getElementById(targetId) : null;
    if (targetEl) {
        targetEl.innerHTML = '<div style="text-align:center;padding:40px;color:#888;">Đang tải...</div>';
    }

    fetch(fetchUrl, { method: method, body: method === 'GET' ? null : formData })
        .then(res => res.text())
        .then(html => { if (targetEl) targetEl.innerHTML = html; })
        .catch(() => { if (targetEl) targetEl.innerHTML = '<div style="color:#ea4335;padding:20px;">Không tải được dữ liệu</div>'; });
}

// Thêm sản phẩm vào giỏ hàng từ danh sách (dùng chung cho Index và Search partial)
function addToCart(productId, btn) {
    if (btn) btn.disabled = true;
    fetch('/Cart/AddToCart', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ productId: productId, quantity: 1 })
    })
    .then(r => r.json())
    .then(data => {
        if (data.success) {
            updateCartBadge(data.cartCount);
            showToast('✓ Đã thêm vào giỏ hàng');
        } else {
            showToast(data.message || 'Có lỗi xảy ra');
        }
        if (btn) btn.disabled = false;
    })
    .catch(() => {
        showToast('Có lỗi xảy ra. Vui lòng thử lại.');
        if (btn) btn.disabled = false;
    });
}
