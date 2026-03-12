document.addEventListener("DOMContentLoaded", () => {

    // =========================
    // FORM VALIDATION
    // =========================
    const form = document.getElementById("registerForm");

    if (form) {
        const fields = {
            IdNumber: { el: document.getElementById("IdNumber"), msg: "ID Number is required." },
            FirstName: { el: document.getElementById("FirstName"), msg: "First Name is required." },
            LastName: { el: document.getElementById("LastName"), msg: "Last Name is required." },
            Email: { el: document.getElementById("Email"), msg: "A valid email address is required." },
            Course: { el: document.getElementById("Course"), msg: "Please select a course." },
            YearLevel: { el: document.getElementById("YearLevel"), msg: "Please select a year level." },
            Address: { el: document.getElementById("Address"), msg: "Home Address is required." },
            Password: { el: document.getElementById("Password"), msg: "Password is required (min. 6 characters)." },
            RepeatPassword: { el: document.getElementById("RepeatPassword"), msg: "Passwords do not match." },
        };

        // Helper: show error on a field
        function showError(fieldEl, message) {
            fieldEl.classList.add("is-invalid");
            fieldEl.classList.remove("is-valid");
            // Find or create the client-side error span
            let span = fieldEl.parentElement.querySelector(".client-error");
            if (!span) {
                span = document.createElement("span");
                span.classList.add("client-error", "text-danger", "small", "mt-1", "d-block");
                fieldEl.parentElement.appendChild(span);
            }
            span.textContent = message;
        }

        // Helper: clear error on a field
        function clearError(fieldEl) {
            fieldEl.classList.remove("is-invalid");
            fieldEl.classList.add("is-valid");
            const span = fieldEl.parentElement.querySelector(".client-error");
            if (span) span.textContent = "";
        }

        // Real-time validation on blur (when user leaves a field)
        Object.values(fields).forEach(({ el, msg }) => {
            if (!el) return;
            el.addEventListener("blur", () => {
                if (!el.value.trim()) {
                    showError(el, msg);
                } else {
                    clearError(el);
                }
            });
            // Clear error as user types
            el.addEventListener("input", () => {
                if (el.value.trim()) clearError(el);
            });
        });

        // Email format check on blur
        if (fields.Email.el) {
            fields.Email.el.addEventListener("blur", () => {
                const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
                if (!fields.Email.el.value.trim()) {
                    showError(fields.Email.el, "Email address is required.");
                } else if (!emailRegex.test(fields.Email.el.value)) {
                    showError(fields.Email.el, "Please enter a valid email address.");
                } else {
                    clearError(fields.Email.el);
                }
            });
        }

        // Password match check on repeat password blur
        if (fields.RepeatPassword.el) {
            fields.RepeatPassword.el.addEventListener("blur", () => {
                if (fields.Password.el.value !== fields.RepeatPassword.el.value) {
                    showError(fields.RepeatPassword.el, "Passwords do not match.");
                } else if (fields.RepeatPassword.el.value.trim()) {
                    clearError(fields.RepeatPassword.el);
                }
            });
        }

        // On submit — validate ALL fields at once
        form.addEventListener("submit", function (event) {
            let isValid = true;

            // Check all required fields
            Object.entries(fields).forEach(([key, { el, msg }]) => {
                if (!el) return;
                if (!el.value.trim()) {
                    showError(el, msg);
                    isValid = false;
                }
            });

            // Check email format
            const emailRegex = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
            if (fields.Email.el && fields.Email.el.value.trim() &&
                !emailRegex.test(fields.Email.el.value)) {
                showError(fields.Email.el, "Please enter a valid email address.");
                isValid = false;
            }

            // Check password length
            if (fields.Password.el && fields.Password.el.value.length > 0 &&
                fields.Password.el.value.length < 6) {
                showError(fields.Password.el, "Password must be at least 6 characters.");
                isValid = false;
            }

            // Check password match
            if (fields.Password.el && fields.RepeatPassword.el &&
                fields.Password.el.value !== fields.RepeatPassword.el.value) {
                showError(fields.RepeatPassword.el, "Passwords do not match.");
                isValid = false;
            }

            if (!isValid) {
                event.preventDefault();
                event.stopPropagation();
                // Scroll to first error
                const firstError = form.querySelector(".is-invalid");
                if (firstError) firstError.scrollIntoView({ behavior: "smooth", block: "center" });
            }
        });
    }

    // =========================
    // PASSWORD VISIBILITY
    // =========================
    const registerToggles = document.querySelectorAll(".btn-toggle-visibility");
    registerToggles.forEach(toggle => {
        toggle.addEventListener("click", () => {
            const wrapper = toggle.closest(".password-wrapper") || toggle.parentElement;
            const input = wrapper?.querySelector("input");
            const icon = toggle.querySelector(".material-symbols-outlined");
            if (!input || !icon) return;
            const isPassword = input.type === "password";
            input.type = isPassword ? "text" : "password";
            icon.textContent = isPassword ? "visibility_off" : "visibility";
            toggle.setAttribute("aria-pressed", isPassword ? "true" : "false");
        });
    });

    // =========================
    // ID NUMBER — numbers only
    // =========================
    const idInput = document.getElementById("IdNumber");
    if (idInput) {
        idInput.addEventListener("keypress", (e) => {
            if (!/[0-9]/.test(e.key)) e.preventDefault();
        });
        idInput.addEventListener("paste", (e) => {
            const pasted = (e.clipboardData || window.clipboardData).getData("text");
            if (!/^\d+$/.test(pasted)) e.preventDefault();
        });
    }
});