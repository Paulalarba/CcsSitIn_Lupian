// ── Toggle password visibility ──
function togglePw(inputId, iconId) {
    const input = document.getElementById(inputId);
    const icon = document.getElementById(iconId);
    const isPassword = input.type === 'password';
    input.type = isPassword ? 'text' : 'password';
    icon.textContent = isPassword ? 'visibility_off' : 'visibility';
}

// ── Password strength meter ──
const newPwInput = document.getElementById('newPassword');
const strengthFill = document.getElementById('pwStrengthFill');
const strengthLabel = document.getElementById('pwStrengthLabel');

newPwInput.addEventListener('input', () => {
    const val = newPwInput.value;
    let score = 0;
    if (val.length >= 6) score++;
    if (val.length >= 10) score++;
    if (/[A-Z]/.test(val)) score++;
    if (/[0-9]/.test(val)) score++;
    if (/[^A-Za-z0-9]/.test(val)) score++;

    const levels = [
        { pct: '0%', color: '#f1f5f9', label: '' },
        { pct: '25%', color: '#e11d48', label: 'Weak' },
        { pct: '50%', color: '#f97316', label: 'Fair' },
        { pct: '75%', color: '#eab308', label: 'Good' },
        { pct: '90%', color: '#22c55e', label: 'Strong' },
        { pct: '100%', color: '#16a34a', label: 'Very Strong' },
    ];

    const level = levels[score] || levels[0];
    strengthFill.style.width = val.length ? level.pct : '0%';
    strengthFill.style.background = level.color;
    strengthLabel.textContent = val.length ? level.label : '';
    strengthLabel.style.color = level.color;
});


// ── Profile Picture Upload Preview ──
(function () {
    const input = document.getElementById('profilePictureInput');
    const preview = document.getElementById('avatarPreview');
    const avatarIcon = document.getElementById('avatarIcon'); // may be null
    const label = document.querySelector('.profile-avatar-upload');
    const pill = document.getElementById('fileNamePill');
    const pillText = document.getElementById('fileNameText');

    if (!input) return;

    input.addEventListener('change', function () {
        const file = this.files[0];
        if (!file) return;

        // Validate client-side: type
        const allowed = ['image/jpeg', 'image/png', 'image/webp', 'image/gif'];
        if (!allowed.includes(file.type)) {
            alert('Please select a JPG, PNG, WEBP, or GIF image.');
            this.value = '';
            return;
        }

        // Validate client-side: size (2MB)
        if (file.size > 2 * 1024 * 1024) {
            alert('Image must be 2MB or smaller.');
            this.value = '';
            return;
        }

        // Show live preview
        const reader = new FileReader();
        reader.onload = function (e) {
            preview.src = e.target.result;
            preview.style.display = 'block';
            if (avatarIcon) avatarIcon.style.display = 'none';
        };
        reader.readAsDataURL(file);

        // Pulse animation + file name pill
        label.classList.remove('file-selected');
        void label.offsetWidth; // force reflow to restart animation
        label.classList.add('file-selected');

        pillText.textContent = file.name.length > 24
            ? file.name.substring(0, 22) + '…'
            : file.name;
        pill.classList.add('visible');
    });
})();