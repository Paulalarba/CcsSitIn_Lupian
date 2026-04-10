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

// Add smooth scroll behavior
document.addEventListener('DOMContentLoaded', function () {
    const cardContents = document.querySelectorAll('.card-content');

    cardContents.forEach(content => {
        // Check if content is scrollable
        content.addEventListener('scroll', function () {
            const isScrollable = content.scrollHeight > content.clientHeight;
            const hasScrolled = content.scrollTop > 0;
            const atBottom = content.scrollTop + content.clientHeight >= content.scrollHeight - 10;

            if (isScrollable && !atBottom) {
                // Content is scrollable and not at bottom
                console.log('Scrolling content...');
            }
        });
    });

    // Smooth scroll for any internal links
    document.querySelectorAll('a[href^="#"]').forEach(anchor => {
        anchor.addEventListener('click', function (e) {
            e.preventDefault();
            const target = document.querySelector(this.getAttribute('href'));
            if (target) {
                target.scrollIntoView({ behavior: 'smooth' });
            }
        });
    });
});