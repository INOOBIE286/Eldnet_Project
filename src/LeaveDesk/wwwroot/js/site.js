document.addEventListener("submit", (event) => {
    const message = event.target.dataset.confirm;
    if (message && !window.confirm(message)) event.preventDefault();
});

const passwordInput = document.querySelector('.login-form input[autocomplete="current-password"][type="password"]');
if (passwordInput) {
    const control = document.createElement("div");
    control.className = "password-control";

    const toggle = document.createElement("button");
    toggle.type = "button";
    toggle.className = "password-toggle";
    toggle.textContent = "Show password";
    toggle.setAttribute("aria-controls", passwordInput.id);

    toggle.addEventListener("click", () => {
        const reveal = passwordInput.type === "password";
        passwordInput.type = reveal ? "text" : "password";
        toggle.textContent = reveal ? "Hide password" : "Show password";
    });

    passwordInput.before(control);
    control.append(passwordInput, toggle);
}

