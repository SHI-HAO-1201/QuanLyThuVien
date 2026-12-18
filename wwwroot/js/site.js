/**
 * Hệ thống Quản lý Thư viện - Đại học Sài Gòn (SGU)
 * JavaScript hỗ trợ tương tác giao diện: Tiện lợi - Hiệu quả - Đúng đắn - Tiến hóa - Tương thích
 */

(function () {
    'use strict';

    // Dọn dẹp triệt để chế độ tương phản cũ khỏi bộ nhớ trình duyệt
    try {
        localStorage.removeItem('sgu-theme');
        document.documentElement.classList.remove('theme-high-contrast');
    } catch (e) {}

    // KHỞI TẠO CÁC TÍNH NĂNG KHI DOM SẴN SÀNG
    document.addEventListener('DOMContentLoaded', function () {
        initMobileDrawer();
        initPasswordToggles();
        initAutoToasts();
        initTableFilter();
        initQuickDemoLogin();
        initClipboardButtons();
        initStockCalculation();
        initKeyboardShortcuts();
        initReaderCategoryFilter();
    });

    // Choosing a new category clears other search filters that could hide its results.
    function initReaderCategoryFilter() {
        const form = document.querySelector('#filters');
        if (!form) return;

        form.querySelectorAll('input[name="category"]').forEach(radio => {
            radio.addEventListener('change', function () {
                const query = form.querySelector('input[name="q"]');
                const fromYear = form.querySelector('input[name="fromYear"]');
                const toYear = form.querySelector('input[name="toYear"]');
                const available = form.querySelector('input[name="availableOnly"]');
                const language = form.querySelector('select[name="language"]');
                const sort = form.querySelector('input[name="sort"]');

                if (query) query.value = '';
                if (fromYear) fromYear.value = '';
                if (toYear) toYear.value = '';
                if (available) available.checked = false;
                if (language) language.value = '';
                if (sort) sort.value = 'relevance';
                form.submit();
            });
        });
    }

    // MOBILE DRAWER / SIDEBAR CHO THIẾT BỊ DI ĐỘNG (Chỉ hoạt động khi ở màn hình nhỏ)
    function initMobileDrawer() {
        const toggleBtns = document.querySelectorAll('.sgu-mobile-toggle, .admin-mobile-toggle');
        const overlay = document.createElement('div');
        overlay.className = 'sgu-drawer-overlay';
        document.body.appendChild(overlay);

        const closeBtns = document.querySelectorAll('.drawer-close');
        closeBtns.forEach(btn => {
            btn.addEventListener('click', function () {
                document.body.classList.remove('sgu-drawer-open');
            });
        });

        toggleBtns.forEach(btn => {
            btn.addEventListener('click', function (e) {
                e.stopPropagation();
                document.body.classList.toggle('sgu-drawer-open');
            });
        });

        overlay.addEventListener('click', function () {
            document.body.classList.remove('sgu-drawer-open');
        });

        // Đóng drawer khi nhấn ESC
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && document.body.classList.contains('sgu-drawer-open')) {
                document.body.classList.remove('sgu-drawer-open');
            }
        });
    }

    // HIỆN / ẨN MẬT KHẨU
    function initPasswordToggles() {
        const toggles = document.querySelectorAll('.toggle-password-btn');
        toggles.forEach(btn => {
            btn.addEventListener('click', function () {
                const targetId = this.getAttribute('data-target');
                const input = targetId ? document.getElementById(targetId) : this.closest('.password-wrap')?.querySelector('input');
                if (!input) return;

                if (input.type === 'password') {
                    input.type = 'text';
                    this.setAttribute('aria-label', 'Ẩn mật khẩu');
                    this.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M17.94 17.94A10.07 10.07 0 0 1 12 20c-7 0-11-8-11-8a18.45 18.45 0 0 1 5.06-5.94M9.9 4.24A9.12 9.12 0 0 1 12 4c7 0 11 8 11 8a18.5 18.5 0 0 1-2.16 3.19m-6.72-1.07a3 3 0 1 1-4.24-4.24"></path><line x1="1" y1="1" x2="23" y2="23"></line></svg>';
                } else {
                    input.type = 'password';
                    this.setAttribute('aria-label', 'Hiện mật khẩu');
                    this.innerHTML = '<svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2"><path d="M1 12s4-8 11-8 11 8 11 8-4 8-11 8-11-8-11-8z"></path><circle cx="12" cy="12" r="3"></circle></svg>';
                }
            });
        });
    }

    // TOAST NOTIFICATION TỰ ĐỘNG
    function initAutoToasts() {
        const alerts = document.querySelectorAll('.admin-alert, .profile-alert, .auto-toast');
        if (alerts.length === 0) return;

        let toastContainer = document.querySelector('.sgu-toast-container');
        if (!toastContainer) {
            toastContainer = document.createElement('div');
            toastContainer.className = 'sgu-toast-container';
            document.body.appendChild(toastContainer);
        }

        alerts.forEach(alert => {
            const isSuccess = alert.classList.contains('success');
            const isError = alert.classList.contains('error') || alert.classList.contains('danger');
            const text = alert.textContent.trim().replace(/^[✓!]\s*/, '');

            const toast = document.createElement('div');
            toast.className = `sgu-toast ${isSuccess ? 'toast-success' : isError ? 'toast-error' : 'toast-info'}`;
            toast.innerHTML = `
                <div class="toast-icon">${isSuccess ? '✓' : isError ? '!' : 'ℹ'}</div>
                <div class="toast-body">${text}</div>
                <button type="button" class="toast-close" aria-label="Đóng">×</button>
            `;

            toastContainer.appendChild(toast);

            toast.querySelector('.toast-close').addEventListener('click', () => {
                toast.classList.add('toast-fadeout');
                setTimeout(() => toast.remove(), 300);
            });

            // Tự động đóng sau 4 giây
            setTimeout(() => {
                if (toast.parentElement) {
                    toast.classList.add('toast-fadeout');
                    setTimeout(() => toast.remove(), 300);
                }
            }, 4000);
        });
    }

    // BẢNG TÌM KIẾM NHANH TẠI CLIENT
    function initTableFilter() {
        const filterInputs = document.querySelectorAll('.data-table-filter');
        filterInputs.forEach(input => {
            const targetTableSelector = input.getAttribute('data-table') || '.admin-table';
            const table = document.querySelector(targetTableSelector);
            if (!table) return;

            input.addEventListener('input', function () {
                const query = this.value.toLowerCase().trim();
                const rows = table.querySelectorAll('tbody tr');
                let matchCount = 0;

                rows.forEach(row => {
                    const text = row.textContent.toLowerCase();
                    if (text.includes(query)) {
                        row.style.display = '';
                        matchCount++;
                    } else {
                        row.style.display = 'none';
                    }
                });

                const countBadge = document.querySelector(input.getAttribute('data-count-badge'));
                if (countBadge) {
                    countBadge.textContent = matchCount + ' kết quả';
                }
            });
        });
    }

    // ĐĂNG NHẬP NHANH TÀI KHOẢN DEMO
    function initQuickDemoLogin() {
        const demoChips = document.querySelectorAll('.demo-account-chip');
        if (demoChips.length === 0) return;

        demoChips.forEach(chip => {
            chip.addEventListener('click', function () {
                const u = this.getAttribute('data-u');
                const p = this.getAttribute('data-p');
                const usernameInput = document.querySelector('input[name="Username"]');
                const passwordInput = document.querySelector('input[name="Password"]');

                if (usernameInput && passwordInput) {
                    usernameInput.value = u;
                    passwordInput.value = p;
                    usernameInput.focus();
                    showToast(`Đã điền tài khoản: ${u}`, 'info');
                }
            });
        });
    }

    // NÚT SAO CHÉP MÃ NHANH VÀO CLIPBOARD
    function initClipboardButtons() {
        const copyBtns = document.querySelectorAll('.btn-copy-code');
        copyBtns.forEach(btn => {
            btn.addEventListener('click', function (e) {
                e.preventDefault();
                e.stopPropagation();
                const text = this.getAttribute('data-copy') || this.textContent.trim();
                navigator.clipboard.writeText(text).then(() => {
                    const originalTitle = this.getAttribute('title') || 'Sao chép';
                    this.setAttribute('title', 'Đã sao chép!');
                    this.classList.add('copied');
                    showToast(`Đã sao chép: ${text}`, 'success');
                    setTimeout(() => {
                        this.setAttribute('title', originalTitle);
                        this.classList.remove('copied');
                    }, 2000);
                }).catch(err => {
                    console.error('Không thể sao chép: ', err);
                });
            });
        });
    }

    // TÍNH TOÁN TỔNG TIỀN NHẬP KHO TỰ ĐỘNG
    function initStockCalculation() {
        const stockForm = document.getElementById('stock-form');
        if (!stockForm) return;

        function recalc() {
            let total = 0;
            const rows = stockForm.querySelectorAll('.stock-input-row');
            rows.forEach(row => {
                const qtyInput = row.querySelector('input[name$=".Quantity"]');
                const priceInput = row.querySelector('input[name$=".UnitPrice"]');
                const qty = parseInt(qtyInput?.value || '0', 10);
                const price = parseFloat(priceInput?.value || '0');
                if (!isNaN(qty) && !isNaN(price)) {
                    total += qty * price;
                }
            });

            let display = document.getElementById('stock-total-display');
            if (display) {
                display.innerHTML = `<span>Tổng giá trị nhập dự kiến:</span> <b>${total.toLocaleString('vi-VN')} đ</b>`;
            }
        }

        stockForm.addEventListener('input', function (e) {
            if (e.target.name && (e.target.name.endsWith('.Quantity') || e.target.name.endsWith('.UnitPrice'))) {
                recalc();
            }
        });

        recalc();
    }

    // PHÍM TẮT BÀN PHÍM
    function initKeyboardShortcuts() {
        document.addEventListener('keydown', function (e) {
            if (e.key === '/' && !['INPUT', 'TEXTAREA', 'SELECT'].includes(document.activeElement.tagName)) {
                const searchInput = document.querySelector('input[name="q"], input[type="search"], .catalog-search input');
                if (searchInput) {
                    e.preventDefault();
                    searchInput.focus();
                    searchInput.select();
                }
            }
        });
    }

    // Hiển thị Toast thông báo
    function showToast(message, type = 'info') {
        let container = document.querySelector('.sgu-toast-container');
        if (!container) {
            container = document.createElement('div');
            container.className = 'sgu-toast-container';
            document.body.appendChild(container);
        }

        const toast = document.createElement('div');
        toast.className = `sgu-toast toast-${type}`;
        toast.innerHTML = `
            <div class="toast-icon">${type === 'success' ? '✓' : type === 'error' ? '!' : 'ℹ'}</div>
            <div class="toast-body">${message}</div>
            <button type="button" class="toast-close" aria-label="Đóng">×</button>
        `;

        container.appendChild(toast);

        toast.querySelector('.toast-close').addEventListener('click', () => {
            toast.classList.add('toast-fadeout');
            setTimeout(() => toast.remove(), 300);
        });

        setTimeout(() => {
            if (toast.parentElement) {
                toast.classList.add('toast-fadeout');
                setTimeout(() => toast.remove(), 300);
            }
        }, 4000);
    }

    window.SGULibrary = {
        showToast: showToast
    };
})();
