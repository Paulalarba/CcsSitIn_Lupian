document.addEventListener('DOMContentLoaded', () => {
    // Force remove any leftover search dropdowns from previous page sessions
    const ghostDropdown = document.querySelector('.suggestions-dropdown');
    if (ghostDropdown) {
        ghostDropdown.remove();
    }
});


function updateStats() {
    const total = document.getElementById('stat-total');
    const current = document.getElementById('stat-current');
    const sitin = document.getElementById('stat-sitin');
    if (!total || !current || !sitin) return;

    fetch('/Admin/GetStats')
        .then(res => res.json())
        .then(data => {
            total.textContent = data.totalStudents;
            current.textContent = data.currentlySitIn;
            sitin.textContent = data.totalSitIn;
        });
}

// NEW: Load the Active Sessions Table
function loadActiveSessions() {
    const tbody = document.querySelector('#activeSessionsBody');
    if (!tbody) return;

    fetch('/Admin/GetActiveSessions')
        .then(res => res.json())
        .then(data => {
            if (!data || data.length === 0) {
                tbody.innerHTML = `<tr><td colspan="5" class="text-center text-muted py-4">No active sit-in sessions.</td></tr>`;
                return;
            }

            tbody.innerHTML = data.map(s => `
                <tr>
                    <td>${s.idNumber}</td>
                    <td>${s.fullName}</td>
                    <td>${s.lab}</td>
                    <td>${s.timeIn}</td>
                    <td>
                        <form action="/Admin/TimeOut" method="post">
                            <input type="hidden" name="id" value="${s.id}" />
                            <button type="submit" class="btn-timeout" style="font-size:0.7rem;">Time Out</button>
                        </form>
                    </td>
                </tr>`).join('');
        });
}

// NEW: Dynamic Donut Chart (Simple implementation)
function loadAnalytics() {
    const legend = document.querySelector('.donut-legend');
    if (!legend) return;

    fetch('/Admin/GetAnalytics')
        .then(res => res.json())
        .then(data => {
            legend.innerHTML = data.map(item => `
                <div class="legend-item">
                    <span class="legend-dot" style="background:#bdf33c;"></span>
                    ${item.language} (${item.count})
                </div>
            `).join('');
        });
}

// NEW: Lab Occupancy and Seating logic
function fetchLabOccupancy() {
    const labSelect = document.getElementById('labSelect');
    const labLoading = document.getElementById('labLoading');
    if (!labSelect) return;

    const lab = labSelect.value;
    if (!lab) {
        if (typeof resetAllSeats === 'function') resetAllSeats();
        return;
    }

    if (labLoading) labLoading.classList.remove('d-none');
    const labDisplay = document.getElementById('labNameDisplay');
    if (labDisplay) labDisplay.textContent = lab.toUpperCase();

    fetch(`/Admin/GetLabOccupancy?labName=${encodeURIComponent(lab)}`)
        .then(response => response.json())
        .then(data => {
            if (typeof resetAllSeats === 'function') resetAllSeats();
            if (data && data.occupied) {
                data.occupied.forEach(item => {
                    let status = 'occupied';
                    if (item.type === 'Reservation') status = 'reserved';
                    else if (item.type === 'Disabled') status = 'Disabled';

                    if (typeof updateSeatStatus === 'function') {
                        updateSeatStatus(item.seatNumber, status, item.studentName);
                    }
                });
            }
        })
        .catch(err => console.error('Error fetching occupancy:', err))
        .finally(() => {
            if (labLoading) labLoading.classList.add('d-none');
        });
}

// Call these on load
document.addEventListener('DOMContentLoaded', () => {
    updateStats();
    loadActiveSessions();
    loadAnalytics();
    
    // Lab Occupancy
    const labSelect = document.getElementById('labSelect');
    if (labSelect) {
        labSelect.addEventListener('change', fetchLabOccupancy);
        if (labSelect.value) fetchLabOccupancy();
    }

    if (document.getElementById('stat-total')) setInterval(updateStats, 10000);
    if (document.querySelector('#activeSessionsBody')) setInterval(loadActiveSessions, 30000);
    // Periodically refresh lab occupancy if a lab is selected
    setInterval(() => {
        if (labSelect && labSelect.value) fetchLabOccupancy();
    }, 20000);
});
const searchInput = document.getElementById('searchInput');
const studentsBody = document.getElementById('studentsBody');
const studentCount = document.getElementById('studentCount');
let searchTimer;

if (searchInput && studentsBody && studentCount) {
    searchInput.addEventListener('input', function () {
        clearTimeout(searchTimer);
        searchTimer = setTimeout(() => {
            const query = this.value.trim();
            fetch(`/Admin/SearchStudents?search=${encodeURIComponent(query)}`)
                .then(res => res.json())
                .then(data => {
                    studentCount.textContent = data.length;
                    if (data.length === 0) {
                        studentsBody.innerHTML = `
                            <tr>
                                <td colspan="6" class="text-center text-muted py-4">
                                    No students found.
                                </td>
                            </tr>`;
                        return;
                    }

                    studentsBody.innerHTML = data.map((s, i) => `
                                <tr class="${i % 2 === 0 ? '' : 'row-alt'}">
                                    <td>
                                        ${s.profilePicture
                            ? `<img src="${s.profilePicture}"
                                                    alt="${s.fullName}"
                                                    class="student-table-avatar" />`
                            : `<div class="student-table-avatar-placeholder">
                                                   <span class="material-symbols-outlined"
                                                         style="font-size:1.1rem;color:#94a3b8;">person</span>
                                               </div>`
                        }
                                    </td>
                                    <td>${s.idNumber}</td>
                                    <td>${s.fullName}</td>
                                    <td>${s.yearLevel}</td>
                                    <td>${s.course}</td>
                                    <td>
                                        <span class="sessions-badge ${s.remainingSessions <= 5 ? 'sessions-low' : ''}">
                                            ${s.remainingSessions}
                                        </span>
                                    </td>
                                    <td>
                                        <div class="d-flex gap-2">
                                            <a href="/Admin/EditStudent/${s.id}" class="btn-table-edit">
                                                <span class="material-symbols-outlined"
                                                      style="font-size:0.9rem;">edit</span>
                                                Edit
                                            </a>
                                            <button class="btn-table-delete"
                                                    onclick="deleteStudent('${s.id}', '${s.fullName}')">
                                                <span class="material-symbols-outlined"
                                                      style="font-size:0.9rem;">delete</span>
                                                Delete
                                            </button>
                                        </div>
                                    </td>
                                </tr>`).join('');
                });
        }, 300);
    });
}

function deleteStudent(id, name) {
    if (!confirm(`Delete ${name}?`)) return;
    const form = document.createElement('form');
    form.method = 'POST';
    form.action = '/Admin/DeleteStudent';
    form.innerHTML = `
        <input type="hidden" name="id" value="${id}" />
        <input type="hidden" name="__RequestVerificationToken"
            value="${document.querySelector('input[name=__RequestVerificationToken]')?.value}" />`;
    document.body.appendChild(form);
    form.submit();
}

// ====================== EDIT STUDENT PROGRESS BAR ======================
const sessionsInput = document.getElementById('sessionsInput');
const barFill = document.getElementById('sessionsBarFill');
const barLabel = document.getElementById('sessionsBarLabel');

if (sessionsInput) {
    function updateBar(value) {
        const val = Math.min(Math.max(parseInt(value) || 0, 0), 30);
        const pct = (val / 30) * 100;
        barFill.style.width = pct + '%';
        barLabel.textContent = val + ' / 30';

        if (val <= 5) barFill.style.backgroundColor = '#e11d48';
        else if (val <= 15) barFill.style.backgroundColor = '#f97316';
        else barFill.style.backgroundColor = '#bdf33c';
    }

    updateBar(sessionsInput.value);
    sessionsInput.addEventListener('input', () => updateBar(sessionsInput.value));
}

// ====================== SIT-IN FORM LOGIC (UPDATED WITH NAME FIELD) ======================
const idInput = document.getElementById('idNumberInput');
const studentNameInput = document.getElementById('studentFullNameInput');   // ← NEW
const studentFound = document.getElementById('studentFoundCard');
const studentNotFound = document.getElementById('studentNotFound');
const studentNameDisp = document.getElementById('studentName');
const studentCourse = document.getElementById('studentCourse');
const sessionsBox = document.getElementById('sessionsBox');
const sessionsCount = document.getElementById('sessionsCount');
const submitBtn = document.getElementById('submitBtn');
const idSpinner = document.getElementById('idSpinner');

let lookupTimer;

function resetLookup() {
    studentFound.classList.remove('visible');
    studentNotFound.classList.remove('visible');
    sessionsCount.textContent = '— Sessions';
    sessionsBox.classList.remove('sessions-low');
    sessionsCount.classList.remove('low');
    submitBtn.disabled = true;

    // Clear the new name field when resetting
    if (studentNameInput) studentNameInput.value = '';
}

// 1. Move the lookup logic into a standalone function so it can be called from anywhere
async function performStudentLookup(id) {
    if (id.length < 4) {
        resetLookup();
        return;
    }

    document.getElementById('idSpinner').classList.add('visible');

    try {
        const res = await fetch(`/Admin/LookupStudent?idNumber=${encodeURIComponent(id)}`);
        const data = await res.json();
        document.getElementById('idSpinner').classList.remove('visible');

        if (data.found) {
            document.getElementById('studentName').textContent = data.fullName;
            document.getElementById('studentCourse').textContent = `${data.course} — Year ${data.yearLevel}`;
            document.getElementById('studentFullNameInput').value = data.fullName;
            document.getElementById('studentFoundCard').classList.add('visible');
            document.getElementById('studentNotFound').classList.remove('visible');

            const s = data.remainingSessions;
            document.getElementById('sessionsCount').textContent = `${s} Session${s !== 1 ? 's' : ''}`;

            if (s <= 5) {
                document.getElementById('sessionsBox').classList.add('sessions-low');
                document.getElementById('sessionsCount').classList.add('low');
            } else {
                document.getElementById('sessionsBox').classList.remove('sessions-low');
                document.getElementById('sessionsCount').classList.remove('low');
            }
            document.getElementById('submitBtn').disabled = s <= 0;
        } else {
            document.getElementById('studentNotFound').classList.add('visible');
            document.getElementById('studentFoundCard').classList.remove('visible');
            document.getElementById('submitBtn').disabled = true;
            if (document.getElementById('studentFullNameInput')) {
                document.getElementById('studentFullNameInput').value = '';
            }
        }
    } catch (e) {
        document.getElementById('idSpinner').classList.remove('visible');
    }
}

// 2. Update the Event Listener
if (idInput) {
    // Handle typing
    idInput.addEventListener('input', function () {
        clearTimeout(lookupTimer);
        lookupTimer = setTimeout(() => {
            performStudentLookup(this.value.trim());
        }, 400);
    });

    // NEW: Handle page load (if ID is already present)
    if (idInput.value.trim().length >= 4) {
        performStudentLookup(idInput.value.trim());
    }
}


// Optional: Clear everything on page load (in case of back/refresh)
window.addEventListener('load', () => {
    if (studentNameInput) studentNameInput.value = '';
});
