// Load real announcements from DB via AJAX
fetch('/Student/GetAnnouncements')
    .then(res => res.json())
    .then(data => {
        const list = document.getElementById('announcementsList');
        if (!data || data.length === 0) {
            list.innerHTML = `
        <div class="announcement-item">
        <p class="announcement-date">No announcements yet.</p>
        </div>`;
            return;
        }
        list.innerHTML = data.map(a => `
        <div class="announcement-item">
        <p class="announcement-date">${a.postedBy} · ${a.createdAt}</p>
        <p class="announcement-text">${a.content}</p>
        </div>`).join('');
    })
    .catch(() => {
        document.getElementById('announcementsList').innerHTML = `
        <div class="announcement-item">
        <p class="announcement-date text-danger">Failed to load announcements.</p>
        </div>`;
    });