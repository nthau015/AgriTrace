namespace AgriTraceSystem.Models
{
    public class QrScanLog
    {
        public int Id { get; set; }
        public string QrCode { get; set; } = string.Empty; // Mã QR hoặc ID của bao bì/lô hàng
        public DateTime ScannedAt { get; set; } = DateTime.UtcNow;
        public string? IpAddress { get; set; }
        public string? UserAgent { get; set; } // Thông tin thiết bị / trình duyệt
    }
}
