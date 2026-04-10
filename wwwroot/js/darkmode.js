/**
 * darkmode.js — CCS SIT-IN SYSTEM
 * Handles dark/light mode toggle with localStorage persistence.
 * Include this script in every layout file (_LayoutAdmin, _LayoutStudent).
 */

(function () {
    const STORAGE_KEY = 'ccs-theme';
    const DARK        = 'dark';
    const LIGHT       = 'light';

    // ── Apply theme instantly (before paint) to prevent flash ──
    function applyTheme(theme) {
        document.documentElement.setAttribute('data-theme', theme);
    }

    // ── Read saved preference, default to light ──
    function getSavedTheme() {
        try {
            return localStorage.getItem(STORAGE_KEY) || LIGHT;
        } catch {
            return LIGHT;
        }
    }

    // ── Save preference ──
    function saveTheme(theme) {
        try {
            localStorage.setItem(STORAGE_KEY, theme);
        } catch { /* private browsing */ }
    }

    // ── Update all toggle button icons on the page ──
    function updateIcons(theme) {
        document.querySelectorAll('.dm-toggle .dm-icon').forEach(icon => {
            icon.textContent = theme === DARK ? 'light_mode' : 'dark_mode';
        });
        document.querySelectorAll('.dm-toggle').forEach(btn => {
            btn.setAttribute('aria-label',
                theme === DARK ? 'Switch to light mode' : 'Switch to dark mode');
        });
    }

    // ── Toggle ──
    function toggleTheme() {
        const current = document.documentElement.getAttribute('data-theme') || LIGHT;
        const next    = current === DARK ? LIGHT : DARK;

        // Briefly disable transitions to prevent jarring flash on toggle
        document.documentElement.classList.add('no-transition');
        applyTheme(next);
        saveTheme(next);
        updateIcons(next);

        // Re-enable transitions after one frame
        requestAnimationFrame(() => {
            requestAnimationFrame(() => {
                document.documentElement.classList.remove('no-transition');
            });
        });
    }

    // ── Init: apply saved theme immediately ──
    const saved = getSavedTheme();
    applyTheme(saved);

    // ── Wire up buttons after DOM is ready ──
    document.addEventListener('DOMContentLoaded', () => {
        updateIcons(saved);

        document.querySelectorAll('.dm-toggle').forEach(btn => {
            btn.addEventListener('click', toggleTheme);
        });
    });

    // Expose for inline use if needed
    window.toggleDarkMode = toggleTheme;
})();
