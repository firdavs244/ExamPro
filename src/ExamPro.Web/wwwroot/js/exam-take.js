// exam-take.js — orchestration with face identity verification
(function () {
    const data = window.epExamData;
    if (!data) return;
    const { sessionId, examId, timeRemaining, questions, existing, faceDescriptor, faceThreshold, maxViolations } = data;
    const stored = faceDescriptor ? (Array.isArray(faceDescriptor) ? faceDescriptor : null) : null;

    const state = {
        currentIdx: 0,
        answers: {},
        marked: new Set(),
        visited: new Set(),
        faceOk: true,
        consecutiveFaceFails: 0,
    };
    for (const [qId, val] of Object.entries(existing || {})) state.answers[qId] = val;

    let conn = null;

    async function init() {
        // SignalR
        conn = new signalR.HubConnectionBuilder().withUrl('/hubs/exam').withAutomaticReconnect().build();
        conn.on('ForceSubmit', reason => {
            Swal.fire({ icon: 'error', title: 'Test tugatildi', text: reason || 'Avtomatik yakunlandi.', allowOutsideClick: false, confirmButtonText: 'OK' })
                .then(() => submitExam(true));
        });
        try {
            await conn.start();
            await conn.invoke('JoinExamSession', sessionId);
        } catch (e) { console.error('SignalR error', e); }

        // Security (server-authoritative, max from server)
        window.epExamSecurity.init(sessionId, conn, maxViolations || 5);

        // Timer
        window.epExamTimer.start(timeRemaining, conn, sessionId, () => {
            Swal.fire({ icon: 'warning', title: 'Vaqt tugadi!', timer: 2000, showConfirmButton: false })
                .then(() => submitExam(true));
        });

        // Face monitor
        startFaceMonitor();

        bindNav();
        renderQuestion();

        document.getElementById('prevQ').onclick = () => goto(state.currentIdx - 1);
        document.getElementById('nextQ').onclick = () => goto(state.currentIdx + 1);
        document.getElementById('markReview').onclick = toggleMark;
        document.getElementById('submitExam').onclick = () => confirmSubmit();
    }

    function setFaceStatus(ok, label) {
        const dot = document.getElementById('faceDot');
        const lbl = document.getElementById('faceLbl');
        if (dot) dot.style.background = ok ? 'var(--c-success, #10b981)' : 'var(--c-danger, #ef4444)';
        if (lbl) lbl.textContent = label;
    }

    async function startFaceMonitor() {
        try {
            await window.epFace.loadModels();
            const v = document.getElementById('faceMonitor');
            await window.epFace.startCamera(v);
            setFaceStatus(true, 'Yuz: tekshirilmoqda');

            const threshold = faceThreshold || 0.55;

            setInterval(async () => {
                try {
                    // Detect ALL faces — multiple faces is a violation
                    const all = await window.epFace.detectAllDescriptors(v);
                    if (all.length === 0) {
                        state.faceOk = false;
                        state.consecutiveFaceFails++;
                        setFaceStatus(false, 'Yuz topilmadi');
                        window.epExamSecurity.report('FaceNotDetected', 'no face');
                        return;
                    }
                    if (all.length > 1) {
                        state.faceOk = false;
                        setFaceStatus(false, `${all.length} ta yuz!`);
                        window.epExamSecurity.report('MultipleFaces', `${all.length} faces`);
                        return;
                    }
                    // Single face — verify identity vs registered descriptor
                    const live = all[0];
                    if (stored && stored.length === 128) {
                        const v2 = window.epFace.verify(live, stored, threshold);
                        if (!v2.match) {
                            state.faceOk = false;
                            state.consecutiveFaceFails++;
                            setFaceStatus(false, `Begona yuz (d=${v2.distance.toFixed(2)})`);
                            window.epExamSecurity.report('FaceNotDetected', `mismatch d=${v2.distance.toFixed(3)}`);
                            return;
                        }
                    }
                    state.faceOk = true;
                    state.consecutiveFaceFails = 0;
                    setFaceStatus(true, 'Yuz: ✓ tasdiqlandi');
                } catch (e) {
                    console.warn('face check error', e);
                }
            }, 5000);
        } catch (e) {
            console.warn('Face monitor unavailable:', e);
            setFaceStatus(false, 'Kamera xato: ' + (e.message || ''));
            // No camera = treat as repeated FaceNotDetected
            setInterval(() => window.epExamSecurity.report('FaceNotDetected', 'no camera'), 30000);
        }
    }

    function bindNav() {
        document.querySelectorAll('#qNav button').forEach((b, i) => {
            b.addEventListener('click', () => goto(i));
        });
    }

    function paintNav() {
        document.querySelectorAll('#qNav button').forEach((b, i) => {
            const q = questions[i];
            b.classList.remove('answered', 'visited', 'review', 'current');
            if (state.marked.has(i)) b.classList.add('review');
            else if (state.answers[q.id]) b.classList.add('answered');
            else if (state.visited.has(i)) b.classList.add('visited');
            if (i === state.currentIdx) b.classList.add('current');
        });
        const prog = document.getElementById('qProgress'); if (prog) prog.textContent = (state.currentIdx + 1).toString();
    }

    function renderQuestion() {
        const q = questions[state.currentIdx];
        state.visited.add(state.currentIdx);
        const c = document.getElementById('questionContainer');
        const sel = (state.answers[q.id] || '').split(',').filter(Boolean);

        let optionsHtml = '';
        if (q.questionType === 0 || q.questionType === 1) {
            const isMulti = q.questionType === 1;
            optionsHtml = q.options.map(o => `
                <div class="ep-option ${sel.includes(o.id) ? 'selected' : ''}" data-aid="${o.id}">
                    <input type="${isMulti ? 'checkbox' : 'radio'}" name="opt" value="${o.id}" ${sel.includes(o.id) ? 'checked' : ''}/>
                    <span>${escapeHtml(o.text)}</span>
                </div>`).join('');
        } else if (q.questionType === 2) {
            optionsHtml = q.options.map(o => `
                <div class="ep-option ${sel.includes(o.id) ? 'selected' : ''}" data-aid="${o.id}">
                    <input type="radio" name="opt" value="${o.id}" ${sel.includes(o.id) ? 'checked' : ''}/>
                    <span>${escapeHtml(o.text)}</span>
                </div>`).join('');
        } else {
            optionsHtml = `<input class="form-control" id="textAns" placeholder="Javobingizni yozing..." value="${escapeHtml(state.answers[q.id] || '')}" />`;
        }

        c.innerHTML = `
            <div class="ep-question">
                <h5><strong>${state.currentIdx + 1}.</strong> ${escapeHtml(q.text)} <small class="text-muted-2">(${q.points} ball)</small></h5>
                ${q.imagePath ? `<img src="${q.imagePath}" class="img-fluid my-3 rounded" />` : ''}
                <div class="mt-3">${optionsHtml}</div>
            </div>`;

        c.querySelectorAll('.ep-option').forEach(el => {
            el.addEventListener('click', () => {
                const aid = el.dataset.aid;
                if (q.questionType === 1) {
                    const cur = (state.answers[q.id] || '').split(',').filter(Boolean);
                    const i = cur.indexOf(aid);
                    if (i >= 0) cur.splice(i, 1); else cur.push(aid);
                    state.answers[q.id] = cur.join(',');
                } else {
                    state.answers[q.id] = aid;
                }
                renderQuestion(); saveAnswer(q.id);
            });
        });
        const ti = document.getElementById('textAns');
        if (ti) {
            let to = null;
            ti.addEventListener('input', () => {
                state.answers[q.id] = ti.value;
                clearTimeout(to); to = setTimeout(() => saveAnswer(q.id), 700);
            });
        }

        document.getElementById('prevQ').disabled = state.currentIdx === 0;
        document.getElementById('nextQ').disabled = state.currentIdx === questions.length - 1;
        document.getElementById('markReview').classList.toggle('active', state.marked.has(state.currentIdx));
        paintNav();
        if (conn && conn.state === 'Connected') conn.invoke('UpdateProgress', sessionId, state.currentIdx, Object.keys(state.answers).length).catch(()=>{});
    }

    async function saveAnswer(qId) {
        const q = questions.find(x => x.id === qId);
        const isText = q && q.questionType === 3;
        const val = state.answers[qId] || '';
        const body = {
            sessionId, questionId: qId,
            selectedAnswerIds: isText ? '' : val,
            textAnswer: isText ? val : null,
            markedForReview: state.marked.has(questions.indexOf(q))
        };
        try {
            await fetch('/Exam/SaveAnswer', {
                method: 'POST',
                headers: { 'Content-Type': 'application/json' },
                body: JSON.stringify(body)
            });
        } catch (e) { console.warn('Save error', e); }
    }

    function goto(i) { if (i < 0 || i >= questions.length) return; state.currentIdx = i; renderQuestion(); }
    function toggleMark() { if (state.marked.has(state.currentIdx)) state.marked.delete(state.currentIdx); else state.marked.add(state.currentIdx); paintNav(); }

    function confirmSubmit() {
        const unanswered = questions.filter(q => !state.answers[q.id]).length;
        Swal.fire({
            icon: 'question', title: 'Testni topshirasizmi?',
            text: unanswered > 0 ? `${unanswered} ta javobsiz savol qoldi.` : 'Barcha savollarga javob berildi.',
            showCancelButton: true, confirmButtonText: 'Topshirish', cancelButtonText: 'Bekor qilish',
        }).then(r => { if (r.isConfirmed) submitExam(false); });
    }

    async function submitExam(auto) {
        window.epExamTimer.stop();
        const tok = document.querySelector('#afForm input[name="__RequestVerificationToken"]')?.value || '';
        try {
            const fd = new FormData();
            fd.append('sessionId', sessionId);
            fd.append('__RequestVerificationToken', tok);
            const r = await fetch('/Exam/Submit', { method: 'POST', body: fd });
            if (r.redirected) window.location.href = r.url;
            else window.location.href = '/Exam/Result?sessionId=' + sessionId;
        } catch (e) { alert('Topshirishda xato: ' + e); }
    }

    function escapeHtml(s) { return (s || '').replace(/[&<>"']/g, c => ({ '&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c])); }

    document.addEventListener('DOMContentLoaded', init);
})();
