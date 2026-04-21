// exam-timer.js
window.epExamTimer = (function () {
    let remaining = 0, intervalId = null, conn = null, sessionId = null, onExpire = null;

    function fmt(s) { const m = Math.floor(s / 60), r = s % 60; return String(m).padStart(2, '0') + ':' + String(r).padStart(2, '0'); }

    function update() {
        const el = document.getElementById('timer');
        if (!el) return;
        el.textContent = fmt(remaining);
        el.classList.toggle('warn', remaining <= 600);
        el.classList.toggle('danger', remaining <= 300);
        if (remaining <= 0) { stop(); if (onExpire) onExpire(); }
        remaining--;
    }

    async function syncWithServer() {
        try { if (conn && conn.state === 'Connected') await conn.invoke('SyncTimer', sessionId, remaining); } catch (e) { /* ignore */ }
    }

    function start(initialSeconds, _conn, _sessionId, expireCb) {
        remaining = Math.max(0, initialSeconds | 0);
        conn = _conn; sessionId = _sessionId; onExpire = expireCb;
        update(); intervalId = setInterval(update, 1000);
        setInterval(syncWithServer, 30000);
    }

    function stop() { if (intervalId) clearInterval(intervalId); intervalId = null; }

    return { start, stop };
})();
