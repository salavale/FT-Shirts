const API_URL = "http://127.0.0.1:5000";

const usernameEl = document.getElementById("usernameText");
const badgeEl = document.getElementById("memberBadge");
const formEl = document.getElementById("credentialsForm");
const feedbackEl = document.getElementById("feedback");

function getCookie(name) {
    const prefix = name + "=";
    const parts = document.cookie.split(";");
    for (const raw of parts) {
        const part = raw.trim();
        if (part.startsWith(prefix)) {
            return decodeURIComponent(part.slice(prefix.length));
        }
    }
    return "";
}

function showFeedback(message, isError) {
    feedbackEl.textContent = message;
    feedbackEl.className = isError
        ? "alert alert-danger mt-3 mb-0"
        : "alert alert-success mt-3 mb-0";
}

async function loadProfile() {
    const res = await fetch(`${API_URL}/api/user/profile`, { credentials: "include" });

    if (res.status === 401) {
        window.location.href = "/user/UserLogin.html";
        return;
    }

    if (!res.ok) {
        usernameEl.textContent = "Unavailable";
        badgeEl.textContent = "Unknown";
        badgeEl.className = "badge bg-secondary";
        showFeedback("Could not load profile information.", true);
        return;
    }

    const profile = await res.json();
    usernameEl.textContent = profile.username;
    badgeEl.textContent = profile.isMember ? "Member" : "Standard user";
    badgeEl.className = profile.isMember ? "badge bg-primary" : "badge bg-secondary";
}

formEl.addEventListener("submit", async (event) => {
    event.preventDefault();

    const currentUsername = getCookie("UserLogged") || usernameEl.textContent.trim();
    const currentPassword = document.getElementById("currentPassword").value;
    const newPassword = document.getElementById("newPassword").value;

    if (!currentUsername) {
        showFeedback("You must be logged in to update credentials.", true);
        return;
    }

    if (!newPassword) {
        showFeedback("Please enter a new password.", true);
        return;
    }

    const payload = {
        currentUsername,
        currentPassword,
        newPassword
    };

    const res = await fetch(`${API_URL}/api/user/changeCredentials`, {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        credentials: "include",
        body: JSON.stringify(payload)
    });

    if (res.ok) {
        document.getElementById("currentPassword").value = "";
        document.getElementById("newPassword").value = "";
        showFeedback("Password updated.", false);
        await loadProfile();
        return;
    }

    let message = "Could not update password.";
    try {
        const data = await res.json();
        if (data?.message) message = data.message;
    } catch {
        // Sin cuerpo JSON
    }
    showFeedback(message, true);
});

loadProfile();
