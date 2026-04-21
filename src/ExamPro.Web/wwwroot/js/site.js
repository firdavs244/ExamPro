// Theme toggle
(function () {
    const root = document.documentElement;
    const stored = localStorage.getItem('ep-theme') || 'dark';
    root.setAttribute('data-theme', stored);
    const btn = document.getElementById('themeToggle');
    if (btn) btn.addEventListener('click', () => {
        const next = root.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
        root.setAttribute('data-theme', next);
        localStorage.setItem('ep-theme', next);
    });
})();

// Toast helper
window.epToast = function (msg, type = 'info') {
    const c = document.getElementById('toast-container');
    if (!c) return;
    const t = document.createElement('div');
    t.className = 'ep-toast ' + type;
    t.innerHTML = msg;
    c.appendChild(t);
    setTimeout(() => { t.style.opacity = '0'; setTimeout(() => t.remove(), 300); }, 4000);
};

// Counter animation (data-counter="123")
document.querySelectorAll('[data-counter]').forEach(el => {
    const target = +el.dataset.counter;
    let cur = 0; const step = Math.max(1, Math.ceil(target / 60));
    const t = setInterval(() => { cur += step; if (cur >= target) { cur = target; clearInterval(t); } el.textContent = cur.toLocaleString(); }, 25);
});
