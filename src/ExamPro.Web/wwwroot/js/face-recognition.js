// face-recognition.js — wraps face-api.js (Uzbek messages)
(function () {
    let modelsLoaded = false;
    let modelsLoading = null;

    async function loadModels() {
        if (modelsLoaded) return;
        if (modelsLoading) return modelsLoading;
        if (typeof faceapi === 'undefined') throw new Error('face-api.js yuklanmadi');
        const url = '/models';
        modelsLoading = Promise.all([
            faceapi.nets.tinyFaceDetector.loadFromUri(url),
            faceapi.nets.faceLandmark68TinyNet.loadFromUri(url),
            faceapi.nets.faceRecognitionNet.loadFromUri(url),
        ]).then(() => { modelsLoaded = true; modelsLoading = null; });
        return modelsLoading;
    }

    async function startCamera(videoEl) {
        if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
            throw new Error('Brauzeringiz kamerani qoʻllab-quvvatlamaydi');
        }
        const stream = await navigator.mediaDevices.getUserMedia({
            video: { width: { ideal: 480 }, height: { ideal: 360 }, facingMode: 'user' },
            audio: false
        });
        videoEl.srcObject = stream;
        await new Promise(res => {
            if (videoEl.readyState >= 2) return res();
            videoEl.onloadedmetadata = () => res();
        });
        try { await videoEl.play(); } catch (e) { /* autoplay may be blocked, ignore */ }
        // Wait until video has actual frames
        for (let i = 0; i < 30; i++) {
            if (videoEl.videoWidth > 0) break;
            await new Promise(r => setTimeout(r, 100));
        }
        return stream;
    }

    async function captureDescriptor(videoEl) {
        await loadModels();
        if (!videoEl || videoEl.videoWidth === 0) return null;
        const opts = new faceapi.TinyFaceDetectorOptions({ inputSize: 416, scoreThreshold: 0.4 });
        try {
            const det = await faceapi.detectSingleFace(videoEl, opts).withFaceLandmarks(true).withFaceDescriptor();
            if (!det) return null;
            return Array.from(det.descriptor);
        } catch (e) {
            console.warn('captureDescriptor error', e);
            return null;
        }
    }

    async function detectAllDescriptors(videoEl) {
        await loadModels();
        if (!videoEl || videoEl.videoWidth === 0) return [];
        const opts = new faceapi.TinyFaceDetectorOptions({ inputSize: 416, scoreThreshold: 0.4 });
        try {
            const det = await faceapi.detectAllFaces(videoEl, opts).withFaceLandmarks(true).withFaceDescriptors();
            return det.map(d => Array.from(d.descriptor));
        } catch (e) {
            console.warn('detectAll error', e);
            return [];
        }
    }

    async function captureMultiple(videoEl, count, statusEl) {
        const samples = [];
        let attempts = 0;
        const maxAttempts = count * 6;
        while (samples.length < count && attempts < maxAttempts) {
            attempts++;
            if (statusEl) statusEl.textContent = `Surat olinmoqda ${samples.length + 1}/${count}…`;
            const d = await captureDescriptor(videoEl);
            if (d) samples.push(d);
            await new Promise(r => setTimeout(r, 500));
        }
        if (samples.length < Math.min(3, count)) return null;
        // Average descriptors
        const avg = new Array(128).fill(0);
        for (const s of samples) for (let i = 0; i < 128; i++) avg[i] += s[i];
        for (let i = 0; i < 128; i++) avg[i] /= samples.length;
        if (statusEl) statusEl.textContent = `✓ ${samples.length} ta yuz tasviri saqlandi`;
        return avg;
    }

    function distance(a, b) {
        if (!a || !b || a.length !== b.length) return 999;
        let sum = 0;
        for (let i = 0; i < a.length; i++) { const d = a[i] - b[i]; sum += d * d; }
        return Math.sqrt(sum);
    }

    function verify(currentDescriptor, storedDescriptor, threshold) {
        threshold = threshold || 0.55;
        const d = distance(currentDescriptor, storedDescriptor);
        return { match: d < threshold, distance: d, threshold };
    }

    window.epFace = { loadModels, startCamera, captureDescriptor, detectAllDescriptors, captureMultiple, distance, verify };
})();
