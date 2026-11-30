// SLib - Vanilla JavaScript Utilities
// Designed for accessibility, micro-interactions, and search filtering

document.addEventListener('DOMContentLoaded', () => {
    // 1. Toast Notification Auto-Dismiss
    const toasts = document.querySelectorAll('.academic-toast');
    toasts.forEach(toast => {
        setTimeout(() => {
            toast.style.transition = 'all 0.3s ease';
            toast.style.opacity = '0';
            toast.style.transform = 'translateX(100%)';
            setTimeout(() => toast.remove(), 300);
        }, 4000);
    });

    // 2. Real-time Client-Side Table Filter
    const searchInputs = document.querySelectorAll('[data-table-search]');
    searchInputs.forEach(input => {
        const tableId = input.getAttribute('data-table-search');
        const targetTable = document.getElementById(tableId);
        if (!targetTable) return;

        const rows = targetTable.querySelectorAll('tbody tr');
        const counter = document.getElementById(tableId + '-count');

        input.addEventListener('input', (e) => {
            const query = e.target.value.toLowerCase().trim();
            let visibleCount = 0;

            rows.forEach(row => {
                const text = row.innerText.toLowerCase();
                if (text.includes(query)) {
                    row.style.display = '';
                    visibleCount++;
                } else {
                    row.style.display = 'none';
                }
            });

            if (counter) {
                counter.innerText = visibleCount;
            }
        });
    });

    // 3. Tự động nhảy vào ô input đầu tiên ở phần THÊM MỚI (Create)
    function autoFocusCreateInput(container = document) {
        const currentPath = window.location.pathname.toLowerCase();
        
        // Tuyệt đối không can thiệp nếu đang ở trang Chỉnh sửa (Edit)
        if (currentPath.includes('/edit')) {
            return;
        }

        // Tìm form Thêm mới (URL chứa /create hoặc form action chứa Create/create)
        let createForm = null;
        if (currentPath.includes('/create')) {
            createForm = container.querySelector('form');
        } else {
            createForm = container.querySelector('form[action*="Create" i], form[action*="create"]');
        }

        if (!createForm) return;

        // Tìm ô input, textarea hoặc select đầu tiên có thể nhập liệu trong form Thêm mới
        const firstField = createForm.querySelector(
            'input:not([type="hidden"]):not([type="button"]):not([type="submit"]):not([type="reset"]):not([type="checkbox"]):not([type="radio"]):not([disabled]):not([readonly]), ' +
            'textarea:not([disabled]):not([readonly]), ' +
            'select:not([disabled]):not([readonly])'
        );

        if (firstField) {
            firstField.focus();
        }
    }

    // Tự động focus ngay khi trang Thêm mới vừa tải xong
    setTimeout(() => {
        autoFocusCreateInput();
    }, 60);

    // Hỗ trợ tự động focus nếu mở Modal thêm mới
    document.addEventListener('shown.bs.modal', (e) => {
        const modalForm = e.target.querySelector('form');
        if (modalForm) {
            const formAction = (modalForm.getAttribute('action') || '').toLowerCase();
            const modalId = (e.target.id || '').toLowerCase();
            if (formAction.includes('create') || modalId.includes('create') || modalId.includes('add')) {
                autoFocusCreateInput(e.target);
            }
        }
    });
});
