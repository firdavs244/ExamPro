// exam-security.js — anti-cheat (server-authoritative violation counts)
window.epExamSecurity = (function () {
    let conn = null, sessionId = null, limit = 5, total = 0;
    let lastReportAt = 0;
    const cooldownMs = 1500; // debounce duplicate events (visibilitychange + blur)

    function paint() {
        const cnt = document.getElementById('warnCount');
        if (cnt) cnt.textContent = total + '/' + limit;
    }

    function showWarn(typeLabel, current, max) {
        const m = document.getElementById('warningModal'); if (!m) return;
        const t = document.getElementById('wmTitle');
        const msg = document.getElementById('wmMsg');
        if (t) t.textContent = `⚠️ ${typeLabel} (${current}/${max})`;
        if (msg) msg.textContent = current >= max
            ? 'Limit oshib ketdi. Test avtomatik yakunlanmoqda…'
            : `Diqqat! Yana ${max - current} ta buzilish — keyin test avtomatik tugatiladi.`;
        m.classList.add('show');
        clearTimeout(m._t);
        m._t = setTimeout(() => m.classList.remove('show'), 4000);
    }

    const labels = {
        TabSwitch: 'Tab almashtirish',
        FocusLoss: 'Oyna yoʻqolishi',
        FullscreenExit: 'Toʻliq ekrandan chiqish',
        FaceNotDetected: 'Yuz aniqlanmadi',
        MultipleFaces: 'Bir nechta yuz aniqlandi',
        CopyPaste: 'Nusxa olish/yopishtirish',
        RightClick: 'Oʻng tugma',
        KeyboardShortcut: 'Klaviatura yorligʻi',
        NetworkDisconnect: 'Tarmoq uzilishi'
    };

    async function report(type, details) {
        const now = Date.now();
        // Debounce duplicates: same kind within 1.5s collapses to single event
        if (now - lastReportAt < 700) return;
        lastReportAt = now;
        try {
            if (conn && conn.state === 'Connected') {
                const res = await conn.invoke('ReportViolation', sessionId, type, details || '');
                if (res && res.ok) {
                    total = res.total; limit = res.limit;
                    paint();
                    showWarn(labels[type] || type, total, limit);
                }
            } else {
                // fallback local count
                total++;
                paint();
                showWarn(labels[type] || type, total, limit);
            }
        } catch (e) { console.warn('report failed', e); }
    }

    async function enterFullscreen() {
        const el = document.documentElement;
        try {
            if (el.requestFullscreen) await el.requestFullscreen();
            else if (el.webkitRequestFullscreen) await el.webkitRequestFullscreen();
        } catch (e) { /* ignore */ }
    }

    function isFullscreen() { return !!(document.fullscreenElement || document.webkitFullscreenElement); }

    function setLimitInfo(info) {
        if (!info) return;
        if (typeof info.limit === 'number') limit = info.limit;
        if (typeof info.current === 'number') total = info.current;
        paint();
    }

    function init(_sessionId, _conn, _limit) {
        sessionId = _sessionId; conn = _conn; if (_limit) limit = _limit;
        paint();

        // Server pushes authoritative limit/current on join
        if (conn) conn.on('LimitInfo', setLimitInfo);

        // Tab switch detection — collapse visibilitychange + blur into a single event
        let lastVisAt = 0;
        document.addEventListener('visibilitychange', () => {
            if (document.hidden) { lastVisAt = Date.now(); report('TabSwitch', 'visibility:hidden'); }
        });
        window.addEventListener('blur', () => {
            // ignore if visibilitychange fired in last 1s
            if (Date.now() - lastVisAt < 1000) return;
            report('FocusLoss', 'window:blur');
        });

        document.addEventListener('fullscreenchange', () => {
            if (!isFullscreen()) {
                report('FullscreenExit', 'exited');
                setTimeout(enterFullscreen, 800);
            }
        });
        document.addEventListener('contextmenu', e => { e.preventDefault(); report('RightClick', ''); });
        document.addEventListener('copy', e => { e.preventDefault(); report('CopyPaste', 'copy'); });
        document.addEventListener('paste', e => { e.preventDefault(); report('CopyPaste', 'paste'); });
        document.addEventListener('cut', e => e.preventDefault());
        document.addEventListener('selectstart', e => e.preventDefault());
        document.addEventListener('keydown', e => {
            const k = (e.key || '').toLowerCase();
            if (k === 'f12') { e.preventDefault(); report('KeyboardShortcut', 'F12'); }
            if ((e.ctrlKey || e.metaKey) && ['c','v','x','a','p','s','u'].includes(k)) {
                e.preventDefault(); report('KeyboardShortcut', `Ctrl+${k}`);
            }
            if (e.altKey && k === 'tab') { e.preventDefault(); report('TabSwitch', 'Alt+Tab'); }
            if ((e.ctrlKey && e.shiftKey && (k === 'i' || k === 'j' || k === 'c'))) {
                e.preventDefault(); report('KeyboardShortcut', 'DevTools');
            }
        });

        // Trigger fullscreen on first user interaction
        const triggerOnce = () => { enterFullscreen(); document.removeEventListener('click', triggerOnce); };
        document.addEventListener('click', triggerOnce);
    }

    return { init, report, enterFullscreen, setLimitInfo };
})();
