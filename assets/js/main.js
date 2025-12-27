// Main JS - Theme, Utilities & Data layer

// --- Theme Logic ---
function initTheme() {
    const toggleBtn = document.getElementById('themeToggle');
    const icon = toggleBtn ? toggleBtn.querySelector('i') : null;

    // 1. Load saved theme
    const savedTheme = localStorage.getItem('theme') || 'light';
    document.documentElement.setAttribute('data-theme', savedTheme);

    // 2. Update icon if button exists
    if (icon) {
        if (savedTheme === 'dark') {
            icon.classList.remove('fa-moon');
            icon.classList.add('fa-sun');
        } else {
            icon.classList.remove('fa-sun');
            icon.classList.add('fa-moon');
        }
    }

    // 3. Attach click listener if not already attached (and button exists)
    if (toggleBtn) {
        toggleBtn.onclick = () => {
            const currentTheme = document.documentElement.getAttribute('data-theme');
            const newTheme = currentTheme === 'dark' ? 'light' : 'dark';

            document.documentElement.setAttribute('data-theme', newTheme);
            localStorage.setItem('theme', newTheme);

            // Update Icon
            const icon = toggleBtn.querySelector('i');
            if (newTheme === 'dark') {
                icon.classList.remove('fa-moon');
                icon.classList.add('fa-sun');
            } else {
                icon.classList.remove('fa-sun');
                icon.classList.add('fa-moon');
            }
        };
    }
}

// Run immediately to avoid flash, then run again on load to catch button
initTheme();
document.addEventListener('DOMContentLoaded', initTheme);


// --- Toast Notification Logic ---
function showToast(message, type = 'info') {
    let container = document.querySelector('.glass-toast-container');
    if (!container) {
        container = document.createElement('div');
        container.className = 'glass-toast-container';
        document.body.appendChild(container);
    }

    const toast = document.createElement('div');
    toast.className = 'glass-toast';

    let iconClass = 'fa-circle-info';
    let color = 'var(--primary)';

    if (type === 'success') { iconClass = 'fa-check-circle'; color = '#10b981'; }
    if (type === 'error') { iconClass = 'fa-circle-exclamation'; color = '#ef4444'; }

    toast.innerHTML = `
        <i class="fa-solid ${iconClass}" style="color: ${color}; font-size: 1.2rem;"></i>
        <div style="flex:1;">
            <div style="font-weight: 600; font-size: 0.95rem;">${type === 'error' ? 'Error' : type === 'success' ? 'Success' : 'Notice'}</div>
            <div style="font-size: 0.85rem; opacity: 0.9;">${message}</div>
        </div>
    `;

    container.appendChild(toast);

    // Fade out and remove
    setTimeout(() => {
        toast.style.animation = 'fadeOut 0.3s ease forwards';
        setTimeout(() => toast.remove(), 300);
    }, 3000);
}

// Optional: Override alert
window.alert = function (msg) { showToast(msg); };


// --- Event Database (prop for Dashboard & Create Event) ---
const EventDB = {
    key: 'pasla_events_v1',

    defaults: [
        {
            id: 1700000000001,
            title: "Neon Nights Festival",
            date: "2025-08-15T20:00",
            venue: "Istanbul Park",
            price: 450,
            category: "Music",
            verified: true
        },
        {
            id: 1700000000002,
            title: "Rock Concert Ankara",
            date: "2025-12-10T20:00",
            venue: "Ankara Arena",
            price: 150,
            category: "Music",
            verified: true
        },
        {
            id: 1700000000003,
            title: "Tech Summit 2026",
            date: "2026-03-01T09:00",
            venue: "TEDU Main Hall",
            price: 200,
            category: "Business",
            verified: true
        }
    ],

    init() {
        if (!localStorage.getItem(this.key)) {
            localStorage.setItem(this.key, JSON.stringify(this.defaults));
        }
    },

    getAll() {
        this.init(); // Ensure data exists
        let data = [];
        try {
            data = JSON.parse(localStorage.getItem(this.key));
        } catch (e) {
            console.error("DB Error", e);
            data = this.defaults;
        }
        return data; // Return all events
    },

    add(event) {
        this.init();
        const events = this.getAll();

        // Add ID if missing
        if (!event.id) event.id = Date.now();

        // Add to beginning of array
        events.unshift(event);

        localStorage.setItem(this.key, JSON.stringify(events));
        return event;
    }
};

// Initialize DB immediately
EventDB.init();


// --- User Database (Mock Users) ---
const UserDB = {
    key: 'pasla_users_v1',
    defaults: [
        { id: 101, name: "Eylul Akpinar", email: "test@pasla.com", password: "password123", role: "user" },
        { id: 102, name: "Admin User", email: "admin@pasla.com", password: "admin", role: "admin" },
        { id: 103, name: "Concert Org", email: "org@pasla.com", password: "org", role: "organizer" }
    ],
    init() {
        if (!localStorage.getItem(this.key)) {
            localStorage.setItem(this.key, JSON.stringify(this.defaults));
        }
    },
    getAll() {
        this.init();
        return JSON.parse(localStorage.getItem(this.key));
    },
    login(email, password) {
        const users = this.getAll();
        return users.find(u => u.email === email && u.password === password);
    },
    add(user) {
        this.init();
        const users = this.getAll();
        // Simple ID generation
        if (!user.id) user.id = Date.now();
        users.push(user);
        localStorage.setItem(this.key, JSON.stringify(users));
        return user;
    }
};
UserDB.init();


// --- Ticket Database (Mock Tickets) ---
const TicketDB = {
    key: 'pasla_tickets_v1',
    defaults: [
        // Tickets for Eylul (User 101)
        {
            id: 't1',
            userId: 101,
            eventId: 1700000000001,
            title: "Neon Nights Festival",
            date: "2025-08-15T20:00",
            venue: "Istanbul Park",
            price: 450,
            code: "NEON-77X",
            status: "Active"
        },
        {
            id: 't2',
            userId: 101,
            eventId: 1700000000002,
            title: "Rock Concert Ankara",
            date: "2025-12-10T20:00",
            venue: "Ankara Arena",
            price: 150,
            code: "ROCK-01AB",
            status: "Sold"
        },
        // Tickets for Admin/Other (User 102)
        {
            id: 't3',
            userId: 102,
            eventId: 1700000000003,
            title: "Tech Summit 2026",
            date: "2026-03-01T09:00",
            venue: "TEDU Main Hall",
            price: 200,
            code: "TECH-99Z",
            status: "Active"
        }
    ],
    init() {
        if (!localStorage.getItem(this.key)) {
            localStorage.setItem(this.key, JSON.stringify(this.defaults));
        }
    },
    getByUserId(userId) {
        this.init();
        const all = JSON.parse(localStorage.getItem(this.key));
        return all.filter(t => t.userId === userId);
    },
    add(ticket) {
        this.init();
        const all = JSON.parse(localStorage.getItem(this.key));
        all.push(ticket);
        localStorage.setItem(this.key, JSON.stringify(all));
    }
};
TicketDB.init();


// --- Auth Helper ---
const Auth = {
    key: 'pasla_current_user',
    login(email, password) {
        const user = UserDB.login(email, password);
        if (user) {
            // Store simpler session info
            const sessionData = {
                id: user.id,
                name: user.name,
                email: user.email,
                role: user.role,
                loginTime: Date.now()
            };
            localStorage.setItem(this.key, JSON.stringify(sessionData));
            return true;
        }
        return false;
    },
    logout() {
        localStorage.removeItem(this.key);
        window.location.href = 'index.html';
    },
    getCurrentUser() {
        const json = localStorage.getItem(this.key);
        return json ? JSON.parse(json) : null;
    },
    requireLogin() {
        if (!this.getCurrentUser()) {
            window.location.href = 'login.html';
        }
    }
};
