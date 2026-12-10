# AgriTrace Platform — Hệ thống Quản lý Truy xuất Nguồn gốc Nông sản theo Lô

Giải pháp quản lý vùng sản xuất, số hóa nhật ký canh tác điện tử, chứng nhận kiểm định chất lượng, quản lý lô tem QR chống giả và truy xuất nguồn gốc nông sản theo tiêu chuẩn Quốc gia (TCVN 12850:2019 & GS1).

---

## 1. Kiến trúc công nghệ
- **Backend & Web Application:** ASP.NET Core MVC (.NET 9.0, C#)
- **Cơ sở dữ liệu & ORM:** Entity Framework Core + **Microsoft SQL Server** (`AgriTracePlatformDb`)
- **Định danh & Chống giả:** Bộ sinh mã **Dynamic QR Code chuẩn ISO/IEC 18004** (C# thuần, hỗ trợ in tem nhiệt/A4 và khóa mã từ xa) kết hợp trình quét Camera trực tiếp trên trình duyệt.

---

## 2. Hướng dẫn khởi chạy

### Chạy bằng .NET CLI
```powershell
cd C:\Users\Admin\.gemini\antigravity\scratch\AgriTraceSystem
dotnet run
```
Truy cập ứng dụng tại: **`http://localhost:5088`**

### Mở trên Visual Studio
1. Mở `AgriTraceSystem.sln`.
2. Kiểm tra chuỗi kết nối SQL Server trong `appsettings.json`.
3. Nhấn **F5** để khởi chạy (hệ thống tự động khởi tạo CSDL và nạp dữ liệu vận hành mẫu).

---

## 3. Tài khoản Vận hành Mẫu (Mật khẩu mặc định: `123456`)

| Họ và tên | Vai trò vận hành | Email |
|---|---|---|
| **Nguyễn Minh Quân** | Quản trị hệ thống (`Admin`) | `admin@agritrace.vn` |
| **Lê Văn Thành** | Kỹ thuật sản xuất HTX (`Producer`) | `sanxuat@agritrace.vn` |
| **Đặng Hoàng Nam** | Phụ trách đóng gói & Tem QR (`Packager`) | `donggoi@agritrace.vn` |
| **Trần Thu Hà** | Chuyên viên kiểm định (`Inspector`) | `kiemdinh@agritrace.vn` |
| **Phạm Đức Anh** | Điều phối phân phối (`Distributor`) | `phanphoi@agritrace.vn` |

---

## 4. Mã định danh QR tra cứu nhanh (`/Trace/Scan`)
- **`VN-AT-893601`** (`LOT-BDX-261101`): Bưởi Da Xanh Ruột Hồng Bến Tre — Đã xác thực nguồn gốc.
- **`VN-AT-893602`** (`LOT-NND-261102`): Ngô Ngọt Đỏ Hữu Cơ Vũ Hòa — Đã xác thực nguồn gốc.
- **`VN-AT-893606`** (`LOT-CBX-261106`): Cải Bó Xôi Thủy Canh Đà Lạt — Đang kích hoạt cảnh báo thu hồi sản phẩm.
