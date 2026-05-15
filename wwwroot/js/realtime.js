(function () {
    const refreshableAdminPaths = [
        '/admin/reservations',
        '/admin/sitin',
        '/admin/students',
        '/admin/studentdetails',
        '/admin/leaderboard',
        '/admin/announcements',
        '/admin/reports'
    ];

    const refreshableStudentPaths = [
        '/student',
        '/student/index',
        '/student/reservations',
        '/student/history',
        '/student/announcements'
    ];

    let reloadTimer;

    function currentPath() {
        return window.location.pathname.toLowerCase().replace(/\/+$/, '');
    }

    function scheduleReload(paths) {
        const path = currentPath();
        if (!paths.some(item => path === item || path.startsWith(item + '/'))) return;
        clearTimeout(reloadTimer);
        reloadTimer = setTimeout(() => window.location.reload(), 800);
    }

    async function refreshStudentNotifications() {
        const list = document.getElementById('notifList');
        const trigger = document.getElementById('notifDrop');
        if (!list || !trigger) return;

        try {
            const [notificationsRes, summaryRes] = await Promise.all([
                fetch('/Student/GetMyNotifications', { headers: { 'X-Requested-With': 'XMLHttpRequest' } }),
                fetch('/Student/Summary', { headers: { 'X-Requested-With': 'XMLHttpRequest' } })
            ]);

            if (notificationsRes.ok) {
                const notifications = await notificationsRes.json();
                if (!notifications || notifications.length === 0) {
                    list.innerHTML = '<div class="p-4 text-center text-muted small">No new notifications.</div>';
                } else {
                    list.innerHTML = notifications.map(item => `
                        <a href="#" class="list-group-item list-group-item-action p-3 border-0 border-bottom">
                            <div class="d-flex justify-content-between mb-1">
                                <span class="fw-bold" style="font-size:0.8rem">${item.title}</span>
                                <span class="text-muted" style="font-size:0.6rem">${item.createdAt}</span>
                            </div>
                            <div class="text-muted" style="font-size:0.75rem">${item.message}</div>
                        </a>
                    `).join('');
                }
            }

            if (summaryRes.ok) {
                const summary = await summaryRes.json();
                const points = document.getElementById('studentPointsValue');
                if (points) points.textContent = `${summary.rewardPoints} Pts`;

                let badge = document.getElementById('notifBadge');
                if (summary.unreadNotifications > 0) {
                    if (!badge) {
                        badge = document.createElement('span');
                        badge.className = 'notif-badge';
                        badge.id = 'notifBadge';
                        trigger.appendChild(badge);
                    }
                    badge.textContent = summary.unreadNotifications;
                } else if (badge) {
                    badge.remove();
                }
            }
        } catch {
            if (list) {
                list.innerHTML = '<div class="p-4 text-center text-muted small">Unable to load notifications.</div>';
            }
        }
    }

    window.refreshStudentNotifications = refreshStudentNotifications;
    document.addEventListener('DOMContentLoaded', refreshStudentNotifications);

    if (!window.signalR) {
        setInterval(() => {
            refreshStudentNotifications();
            window.dispatchEvent(new CustomEvent('ccs:admin-data-changed', {
                detail: { reason: 'poll-fallback', at: new Date().toISOString() }
            }));
        }, 30000);
        return;
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/live-updates')
        .withAutomaticReconnect()
        .build();

    connection.on('adminDataChanged', detail => {
        window.dispatchEvent(new CustomEvent('ccs:admin-data-changed', { detail }));
        scheduleReload(refreshableAdminPaths);
    });

    connection.on('studentDataChanged', detail => {
        window.dispatchEvent(new CustomEvent('ccs:student-data-changed', { detail }));
        refreshStudentNotifications();
        scheduleReload(refreshableStudentPaths);
    });

    connection.on('announcementChanged', detail => {
        window.dispatchEvent(new CustomEvent('ccs:announcement-changed', { detail }));
        scheduleReload(['/student/announcements', '/admin/announcements']);
    });

    connection.start().catch(() => {
        setTimeout(() => connection.start().catch(() => { }), 5000);
    });
})();
