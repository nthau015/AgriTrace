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

function copyTraceUrl(url) {
    if (navigator.clipboard) {
        navigator.clipboard.writeText(url).then(() => {
            alert('Đã sao chép liên kết truy xuất:\n' + url);
        });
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
    const statusEl = document.getElementById('scannerStatusText');
    const placeholder = document.getElementById('scannerPlaceholder');
    if (!video) return;

    if (!navigator.mediaDevices || !navigator.mediaDevices.getUserMedia) {
        if (statusEl) statusEl.textContent = 'Thiết bị chưa cấp quyền Camera. Vui lòng tải ảnh mã QR hoặc nhập mã định danh để tra cứu.';
        return;
    }

    try {
        activeStream = await navigator.mediaDevices.getUserMedia({ video: { facingMode: 'environment' } });
        video.srcObject = activeStream;
        video.style.display = 'block';
        if (placeholder) placeholder.style.display = 'none';
        await video.play();
        if (statusEl) statusEl.textContent = 'Đang quét — Hướng camera vào mã QR trên tem sản phẩm...';

        if ('BarcodeDetector' in window) {
            const detector = new BarcodeDetector({ formats: ['qr_code'] });
            scanInterval = setInterval(async () => {
                try {
                    const codes = await detector.detect(video);
                    if (codes && codes.length > 0) {
                        stopCameraQrScan();
                        window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(codes[0].rawValue);
                    }
                } catch (_) { }
            }, 450);
        } else {
            if (statusEl) statusEl.textContent = 'Camera đã bật. Bạn cũng có thể tải ảnh mã QR hoặc nhập mã truy xuất trực tiếp bên dưới.';
        }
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

    if ('BarcodeDetector' in window) {
        try {
            const bitmap = await createImageBitmap(file);
            const detector = new BarcodeDetector({ formats: ['qr_code'] });
            const codes = await detector.detect(bitmap);
            if (codes && codes.length > 0) {
                window.location.href = '/Trace/Lookup?code=' + encodeURIComponent(codes[0].rawValue);
                return;
            }
            if (statusEl) statusEl.textContent = 'Không nhận diện được mã QR trong ảnh đã chọn.';
        } catch (e) {
            if (statusEl) statusEl.textContent = 'Lỗi đọc ảnh mã QR: ' + e.message;
        }
    } else {
        if (statusEl) statusEl.textContent = 'Trình duyệt chưa hỗ trợ giải mã ảnh trực tiếp — vui lòng nhập mã định danh bên dưới.';
    }
}
