document.addEventListener('DOMContentLoaded', function () {
    const sidebar = document.getElementById('appSidebar');
    const backdrop = document.getElementById('sidebarBackdrop');
    const toggle = document.getElementById('sidebarToggle');
    const collapseBtn = document.getElementById('sidebarCollapseBtn');
    const themeToggleBtn = document.getElementById('themeToggleBtn');

    // 1. Mobile Sidebar Drawer
    function closeSidebar() {
        sidebar?.classList.remove('show');
        backdrop?.classList.remove('show');
    }

    toggle?.addEventListener('click', function () {
        sidebar?.classList.toggle('show');
        backdrop?.classList.toggle('show');
    });
    backdrop?.addEventListener('click', closeSidebar);

    // 2. Desktop Collapsible Sidebar
    collapseBtn?.addEventListener('click', function () {
        const isCollapsed = document.documentElement.classList.toggle('sidebar-is-collapsed');
        try {
            localStorage.setItem('sims-sidebar-collapsed', isCollapsed ? '1' : '0');
        } catch (e) { /* ignore */ }
    });

    // 3. Dark / Light Theme Switcher
    function setTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
        try {
            localStorage.setItem('sims-theme', theme);
        } catch (e) { /* ignore */ }
        window.dispatchEvent(new CustomEvent('sims:themechange', { detail: { theme: theme } }));
    }

    themeToggleBtn?.addEventListener('click', function () {
        const current = document.documentElement.getAttribute('data-theme') || 'light';
        setTheme(current === 'dark' ? 'light' : 'dark');
    });

    // 4. Highlight Active Sidebar & Quick-Nav Links
    try {
        const path = window.location.pathname.toLowerCase();
        const navSelectors = ['.side-link', '.qnav-pill'];
        navSelectors.forEach(function (sel) {
            const links = document.querySelectorAll(sel);
            let bestMatch = null;
            let bestLen = -1;
            links.forEach(function (link) {
                link.classList.remove('active');
                const href = (link.getAttribute('href') || '').toLowerCase();
                if (!href) return;
                if (href === '/' && (path === '/' || path === '/home' || path === '/home/index')) {
                    if (bestLen < 1) { bestMatch = link; bestLen = 1; }
                } else if (href !== '/' && (path === href || path.startsWith(href + '/'))) {
                    if (href.length > bestLen) { bestMatch = link; bestLen = href.length; }
                }
            });
            bestMatch?.classList.add('active');
        });
    } catch (e) { /* ignore */ }

    // 5. Command Palette (Ctrl + K)
    const cmdBackdrop = document.getElementById('cmdPaletteBackdrop');
    const cmdInput = document.getElementById('cmdPaletteInput');
    const cmdResults = document.getElementById('cmdPaletteResults');
    const openCmdBtn = document.getElementById('openCmdPaletteBtn');
    const mobileCmdBtn = document.getElementById('mobileCmdBtn');
    const cmdCloseBtn = document.getElementById('cmdCloseBtn');
    let cmdItems = [];
    let activeCmdIndex = 0;

    function buildCommandItems() {
        const list = [];
        document.querySelectorAll('.sidebar .side-link').forEach(function (link) {
            const title = link.dataset.cmdItem || link.textContent.trim();
            const icon = link.dataset.cmdIcon || 'fa-arrow-right';
            const href = link.getAttribute('href');
            if (href) {
                list.push({
                    group: 'Điều hướng trang',
                    title: title,
                    icon: icon,
                    hint: href,
                    action: function () { window.location.href = href; }
                });
            }
        });

        const tableInput = document.querySelector('[data-filter-table]');
        if (tableInput) {
            list.push({
                group: 'Thao tác nhanh',
                title: 'Tìm kiếm & Lọc trong bảng hiện tại',
                icon: 'fa-filter',
                hint: 'Focus ô tìm kiếm',
                action: function () {
                    closeCommandPalette();
                    tableInput.focus();
                    tableInput.select?.();
                }
            });
        }

        list.push({
            group: 'Thao tác nhanh',
            title: 'Chuyển đổi giao diện Sáng / Tối (Dark Mode)',
            icon: 'fa-circle-half-stroke',
            hint: 'Theme',
            action: function () {
                closeCommandPalette();
                themeToggleBtn?.click();
            }
        });

        list.push({
            group: 'Thao tác nhanh',
            title: 'In trang hoặc xuất PDF hiện tại',
            icon: 'fa-print',
            hint: 'Ctrl + P',
            action: function () {
                closeCommandPalette();
                window.print();
            }
        });

        return list;
    }

    function renderCommandResults(query) {
        if (!cmdResults) return;
        const q = (query || '').trim().toLowerCase();
        const filtered = cmdItems.filter(function (item) {
            return !q || item.title.toLowerCase().includes(q) || (item.hint && item.hint.toLowerCase().includes(q));
        });

        activeCmdIndex = 0;
        cmdResults.innerHTML = '';

        if (filtered.length === 0) {
            cmdResults.innerHTML = '<div class="text-center text-muted py-4">Không tìm thấy chức năng phù hợp.</div>';
            cmdResults._filtered = [];
            return;
        }

        let currentGroup = '';
        filtered.forEach(function (item, idx) {
            if (item.group !== currentGroup) {
                currentGroup = item.group;
                const grp = document.createElement('div');
                grp.className = 'cmd-group-title';
                grp.textContent = currentGroup;
                cmdResults.appendChild(grp);
            }
            const row = document.createElement('div');
            row.className = 'cmd-item' + (idx === 0 ? ' active' : '');
            row.dataset.index = idx;
            row.innerHTML =
                '<div class="cmd-item-left">' +
                    '<span class="cmd-item-icon"><i class="fa-solid ' + item.icon + '"></i></span>' +
                    '<span>' + item.title + '</span>' +
                '</div>' +
                '<span class="cmd-item-hint">' + (item.hint || '') + '</span>';
            row.addEventListener('click', function () {
                item.action();
            });
            cmdResults.appendChild(row);
        });
        cmdResults._filtered = filtered;
    }

    function openCommandPalette() {
        if (!cmdBackdrop) return;
        cmdItems = buildCommandItems();
        cmdBackdrop.classList.add('show');
        cmdBackdrop.setAttribute('aria-hidden', 'false');
        if (cmdInput) {
            cmdInput.value = '';
            renderCommandResults('');
            setTimeout(function () { cmdInput.focus(); }, 40);
        }
    }

    function closeCommandPalette() {
        if (!cmdBackdrop) return;
        cmdBackdrop.classList.remove('show');
        cmdBackdrop.setAttribute('aria-hidden', 'true');
    }

    openCmdBtn?.addEventListener('click', openCommandPalette);
    mobileCmdBtn?.addEventListener('click', openCommandPalette);
    cmdCloseBtn?.addEventListener('click', closeCommandPalette);
    cmdBackdrop?.addEventListener('click', function (e) {
        if (e.target === cmdBackdrop) closeCommandPalette();
    });

    cmdInput?.addEventListener('input', function () {
        renderCommandResults(this.value);
    });

    document.addEventListener('keydown', function (e) {
        if ((e.ctrlKey || e.metaKey) && e.key.toLowerCase() === 'k') {
            e.preventDefault();
            if (cmdBackdrop?.classList.contains('show')) {
                closeCommandPalette();
            } else {
                openCommandPalette();
            }
            return;
        }

        if (cmdBackdrop?.classList.contains('show')) {
            const rows = cmdResults ? Array.from(cmdResults.querySelectorAll('.cmd-item')) : [];
            const filtered = cmdResults?._filtered || [];
            if (e.key === 'Escape') {
                e.preventDefault();
                closeCommandPalette();
            } else if (e.key === 'ArrowDown' && rows.length > 0) {
                e.preventDefault();
                activeCmdIndex = (activeCmdIndex + 1) % rows.length;
                rows.forEach(function (r, i) { r.classList.toggle('active', i === activeCmdIndex); });
                rows[activeCmdIndex].scrollIntoView({ block: 'nearest' });
            } else if (e.key === 'ArrowUp' && rows.length > 0) {
                e.preventDefault();
                activeCmdIndex = (activeCmdIndex - 1 + rows.length) % rows.length;
                rows.forEach(function (r, i) { r.classList.toggle('active', i === activeCmdIndex); });
                rows[activeCmdIndex].scrollIntoView({ block: 'nearest' });
            } else if (e.key === 'Enter' && filtered[activeCmdIndex]) {
                e.preventDefault();
                filtered[activeCmdIndex].action();
            }
        }
    });

    // 6. Animated Counters
    document.querySelectorAll('[data-count]').forEach(function (el) {
        const target = parseFloat(el.dataset.count || '0');
        if (isNaN(target)) return;
        const dur = 950;
        const start = performance.now();
        function tick(now) {
            const p = Math.min(1, (now - start) / dur);
            const eased = 1 - Math.pow(1 - p, 3);
            const val = target * eased;
            el.textContent = Number.isInteger(target) ? Math.round(val).toLocaleString('vi-VN') : val.toFixed(2);
            if (p < 1) requestAnimationFrame(tick);
        }
        requestAnimationFrame(tick);
    });

    // 7. Animate Progress Bars on Load
    document.querySelectorAll('.progress-thin span').forEach(function (bar) {
        const w = bar.style.width;
        if (!w) return;
        bar.style.width = '0%';
        requestAnimationFrame(function () {
            requestAnimationFrame(function () { bar.style.width = w; });
        });
    });

    // 8. Global Topbar Search -> Syncs with Page Table Filter or Opens Command Palette on Enter
    const globalSearch = document.getElementById('globalSearch');
    globalSearch?.addEventListener('input', function (e) {
        const term = e.target.value;
        const first = document.querySelector('[data-filter-table]');
        if (first) {
            first.value = term;
            first.dispatchEvent(new Event('input', { bubbles: true }));
        }
    });
    globalSearch?.addEventListener('keydown', function (e) {
        if (e.key === 'Enter' && !document.querySelector('[data-filter-table]')) {
            e.preventDefault();
            openCommandPalette();
            if (cmdInput) {
                cmdInput.value = this.value;
                renderCommandResults(this.value);
            }
        }
    });

    // 9. Client-side Table Filter (Search Box + Select Dropdown)
    function applyTableFilters(tableSelector) {
        const table = document.querySelector(tableSelector);
        if (!table) return;
        const rows = Array.from(table.querySelectorAll('tbody tr'));
        const searchInput = document.querySelector('[data-filter-table="' + tableSelector + '"]');
        const selectInput = document.querySelector('[data-filter-select="' + tableSelector + '"]');
        const countEl = (searchInput || selectInput)?.closest('.filter-bar')?.querySelector('.result-count');
        if (countEl && countEl.dataset.base === undefined) {
            countEl.dataset.base = countEl.textContent;
        }

        const term = (searchInput?.value || '').trim().toLowerCase();
        const deptVal = selectInput?.value || '';
        let visible = 0;

        rows.forEach(function (row) {
            const matchText = !term || row.textContent.toLowerCase().includes(term);
            const matchDept = !deptVal || row.dataset.department === deptVal;
            const show = matchText && matchDept;
            row.style.display = show ? '' : 'none';
            if (show) visible++;
        });

        if (countEl) {
            countEl.textContent = (term || deptVal) ? (visible + ' / ' + rows.length + ' kết quả') : countEl.dataset.base;
        }
    }

    document.querySelectorAll('[data-filter-table]').forEach(function (input) {
        const sel = input.dataset.filterTable;
        input.addEventListener('input', function () { applyTableFilters(sel); });
    });

    document.querySelectorAll('[data-filter-select]').forEach(function (select) {
        const sel = select.dataset.filterSelect;
        select.addEventListener('change', function () { applyTableFilters(sel); });
    });

    // 10. Custom Glass Confirmation Modal for all [data-confirm] forms
    const confirmBackdrop = document.getElementById('confirmModalBackdrop');
    const confirmMessage = document.getElementById('confirmModalMessage');
    const confirmCancel = document.getElementById('confirmModalCancel');
    const confirmAccept = document.getElementById('confirmModalAccept');
    let pendingConfirmForm = null;

    function closeConfirmModal() {
        confirmBackdrop?.classList.remove('show');
        confirmBackdrop?.setAttribute('aria-hidden', 'true');
        pendingConfirmForm = null;
    }

    document.querySelectorAll('form[data-confirm]').forEach(function (form) {
        form.addEventListener('submit', function (event) {
            if (form.dataset.confirmed === '1') return;
            event.preventDefault();
            if (!confirmBackdrop) {
                if (window.confirm(form.dataset.confirm)) {
                    form.dataset.confirmed = '1';
                    form.submit();
                }
                return;
            }
            pendingConfirmForm = form;
            if (confirmMessage) {
                confirmMessage.textContent = form.dataset.confirm || 'Bạn có chắc chắn muốn thực hiện thao tác này?';
            }
            confirmBackdrop.classList.add('show');
            confirmBackdrop.setAttribute('aria-hidden', 'false');
        });
    });

    confirmCancel?.addEventListener('click', closeConfirmModal);
    confirmBackdrop?.addEventListener('click', function (e) {
        if (e.target === confirmBackdrop) closeConfirmModal();
    });
    confirmAccept?.addEventListener('click', function () {
        if (pendingConfirmForm) {
            pendingConfirmForm.dataset.confirmed = '1';
            pendingConfirmForm.submit();
        }
        closeConfirmModal();
    });
});
