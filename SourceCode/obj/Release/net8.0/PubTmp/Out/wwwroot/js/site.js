function switchTraceTab(tabId, btnElement) {
    document.querySelectorAll('.tab-pane').forEach(p => p.classList.remove('active'));
    document.querySelectorAll('.trace-tab-btn').forEach(b => b.classList.remove('active'));
    const target = document.getElementById(tabId);
    if (target) target.classList.add('active');
    if (btnElement) btnElement.classList.add('active');
}

function toggleFormDrawer(drawerId, forceOpen) {
    const el = document.getElementById(drawerId);
    if (!el) return;
    if (forceOpen === true) {
        el.classList.add('open');
        el.scrollIntoView({ behavior: 'smooth', block: 'start' });
    } else if (forceOpen === false) {
        el.classList.remove('open');
    } else {
        el.classList.toggle('open');
    }
}

function filterDataTable(inputEl, tableId) {
    const kw = (inputEl.value || '').toLowerCase().trim();
    const table = tableId ? document.getElementById(tableId) : document.querySelector('table.data-table');
    if (!table) return;
    const rows = table.querySelectorAll('tbody tr');
    rows.forEach(row => {
        const text = (row.textContent || '').toLowerCase();
        row.style.display = text.includes(kw) ? '' : 'none';
    });
}

function fallbackCopyText(text) {
    const ta = document.createElement('textarea');
    ta.value = text;
    ta.style.position = 'fixed';
    ta.style.opacity = '0';
    document.body.appendChild(ta);
    ta.focus();
    ta.select();
    try {
        document.execCommand('copy');
        alert('Đã sao chép liên kết truy xuất:\n' + text);
    } catch (_) {
        prompt('Sao chép liên kết truy xuất:', text);
    }
    document.body.removeChild(ta);
}

function copyTraceUrl(url) {
    if (navigator.clipboard && window.isSecureContext) {
        navigator.clipboard.writeText(url)
            .then(() => alert('Đã sao chép liên kết truy xuất:\n' + url))
            .catch(() => fallbackCopyText(url));
    } else {
        fallbackCopyText(url);
    }
}

function downloadQrSvg(containerId, fileName) {
    const el = document.getElementById(containerId);
    if (!el) return;
    const svg = el.innerHTML;
    const blob = new Blob([svg], { type: 'image/svg+xml;charset=utf-8' });
    const url = URL.createObjectURL(blob);
    const a = document.createElement('a');
    a.href = url;
    a.download = (fileName || 'tem-truy-xuat-qr') + '.svg';
    document.body.appendChild(a);
    a.click();
    document.body.removeChild(a);
    URL.revokeObjectURL(url);
}

let activeStream = null;
let scanInterval = null;

async function startCameraQrScan() {
    const video = document.getElementById('qrVideo');
    const canvas = document.getElementById('qrCanvas');
    const statusEl = document.getElementById('scannerStatusText');
    const placeholder = document.getElementById('scannerPlaceholder');
    if (!video) return;

    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
        if (statusEl) statusEl.textContent = 'Thiết bị chưa cấp quyền Camera hoặc đang mở qua HTTP không bảo mật. Vui lòng chọn ảnh mã QR hoặc nhập mã bên dưới.';
        return;
    }

    try {
        activeStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
        video.srcObject = activeStream;
        video.style.display = 'block';
        if (placeholder) placeholder.style.display = 'none';
        await video.play();
        if (statusEl) statusEl.textContent = 'Đang quét — Hướng camera vào mã QR trên tem sản phẩm...';

        const hasBarcodeDetector = 'BarcodeDetector' in window;
        const detector = hasBarcodeDetector ? new BarcodeDetector({ formats: ['qr_code'] }) : null;
        const hasJsQr = typeof jsQR === 'function';

        if (!hasBarcodeDetector && !hasJsQr) {
            if (statusEl) statusEl.textContent = 'Camera đã bật. Vui lòng nhập mã định danh bên dưới hoặc chọn mẫu tem bên cạnh.';
            return;
        }

        scanInterval = setInterval(async () => {
            if (video.readyState !== video.HAVE_ENOUGH_DATA) return;
            try {
                if (detector) {
                    const codes = await detector.detect(video);
                    if (codes && codes.length > 0) {
                        stopCameraQrScan();
                        window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(codes[0].rawValue);
                        return;
                    }
                }
                if (hasJsQr && canvas) {
                    canvas.width = video.videoWidth;
                    canvas.height = video.videoHeight;
                    const ctx = canvas.getContext('2d');
                    ctx.drawImage(video, 0, 0, canvas.width, canvas.height);
                    const imgData = ctx.getImageData(0, 0, canvas.width, canvas.height);
                    const qr = jsQR(imgData.data, imgData.width, imgData.height, { inversionAttempts: 'dontInvert' });
                    if (qr && qr.data) {
                        stopCameraQrScan();
                        window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(qr.data);
                    }
                }
            } catch (_) { }
        }, 400);
    } catch (err) {
        if (statusEl) statusEl.textContent = 'Không thể mở Camera (' + err.message + '). Vui lòng nhập mã lô hoặc chọn mẫu tem bên cạnh.';
    }
}

function stopCameraQrScan() {
    if (scanInterval) { clearInterval(scanInterval); scanInterval = null; }
    if (activeStream) { activeStream.getTracks().forEach(t => t.stop()); activeStream = null; }
    const video = document.getElementById('qrVideo');
    const placeholder = document.getElementById('scannerPlaceholder');
    if (video) video.style.display = 'none';
    if (placeholder) placeholder.style.display = 'block';
}

async function decodeQrFromImageFile(input) {
    if (!input.files || input.files.length === 0) return;
    const file = input.files[0];
    const statusEl = document.getElementById('scannerStatusText');

    try {
        const bitmap = await createImageBitmap(file);

        if ('BarcodeDetector' in window) {
            const detector = new BarcodeDetector({ formats: ['qr_code'] });
            const codes = await detector.detect(bitmap);
            if (codes && codes.length > 0) {
                window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(codes[0].rawValue);
                return;
            }
        }

        if (typeof jsQR === 'function') {
            const canvas = document.createElement('canvas');
            canvas.width = bitmap.width;
            canvas.height = bitmap.height;
            const ctx = canvas.getContext('2d');
            ctx.drawImage(bitmap, 0, 0);
            const imgData = ctx.getImageData(0, 0, canvas.width, canvas.height);
            const qr = jsQR(imgData.data, imgData.width, imgData.height);
            if (qr && qr.data) {
                window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(qr.data);
                return;
            }
        }

        if (statusEl) statusEl.textContent = 'Không nhận diện được mã QR trong ảnh đã chọn. Vui lòng thử ảnh rõ nét hơn hoặc nhập mã bên dưới.';
    } catch (e) {
        if (statusEl) statusEl.textContent = 'Lỗi đọc ảnh mã QR: ' + e.message;
    }
}