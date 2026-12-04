# HỆ THỐNG QUẢN LÝ BÀN BIDA & DỊCH VỤ GIẢI TRÍ (BILLIARDS CLUB MANAGEMENT SYSTEM)

> **Bài 6.8** — Ứng dụng WinForms quản lý câu lạc bộ Bida theo kiến trúc phân tầng **3-Tier (`DTO` – `DAL` – `BUS` – `GUI`)**, kết hợp **Mô hình ngắt kết nối (`SqlDataAdapter` + `DataTable`)**, **Giao dịch toàn vẹn (`SqlTransaction`)** và **Phân hệ Báo cáo & Thống kê vận hành**.

---

## 1. Thông tin sinh viên & Link Video Demo

- **Tên thư mục / Repository nộp bài:** `D19CNPM3_24810310226_Nguyễn Minh Đức_BilliardsClub`
- **Link Video chạy Demo (YouTube / Google Drive):** https://drive.google.com/file/d/1dkzS5YHTZ-Adu3H4LASaRU1owdmAeIqo/view?usp=drive_link

---

## 2. Kiến trúc Solution 3-Tier

```text
├── .gitignore
├── README.md
├── Database/
│   └── ScriptDB.sql              # Script tạo CSDL BilliardsDB, 4 bảng, ràng buộc và dữ liệu mẫu
├── docs/
│   ├── 01_so_do_ban.png          # Sơ đồ bàn trực quan (Trống / Đang chơi / Bảo trì + Timer)
│   ├── 02_goi_dich_vu.png        # Giao diện gọi đồ uống & DataGridView (Disconnected Model)
│   ├── 03_thanh_toan.png         # Hộp thoại xác nhận thanh toán & tính tiền tự động
│   ├── 04_bao_cao_doanh_thu.png  # Báo cáo cơ cấu doanh thu & hiệu suất khai thác từng bàn
│   └── 05_canh_bao_ton_kho.png   # Top 5 dịch vụ bán chạy, khung giờ vàng & cảnh báo tồn kho
└── src/
    ├── BilliardsClub.sln
    ├── DTO/                      # BanBidaDTO, MenuDichVuDTO, HoaDonDTO, ChiTietHoaDonDTO, ThongKeDTO
    ├── DAL/                      # DBConnection, BanBidaDAL, MenuDichVuDAL, HoaDonDAL (SqlTransaction), ThongKeDAL
    ├── BUS/                      # BanBidaBUS, MenuDichVuBUS, HoaDonBUS, ThongKeBUS
    └── GUI/                      # frmMain, TableCardControl, frmChuyenBan, frmThanhToan, frmStatistics, frmQuanLyMenu
```

---

## 3. Các chức năng đã hoàn thiện

### 3.1. Cơ sở dữ liệu (`Database/ScriptDB.sql`)
- Tạo CSDL **`BilliardsDB`** gồm 4 bảng: `BanBida`, `MenuDichVu`, `HoaDon`, `ChiTietHoaDon` với đầy đủ khóa chính, khóa ngoại, khóa chính tổ hợp `(MaHD, MaDV)` và ràng buộc `CHECK`/`DEFAULT`.
- Khởi tạo sẵn dữ liệu mẫu: 12 bàn (`Pool (Lỗ)`, `Carom (Phăng)`, `Snooker`), 13 mặt hàng (`Đồ uống`, `Đồ ăn`, `Phụ kiện`), 23 hóa đơn lịch sử trong 7 ngày gần nhất và 3 bàn đang phục vụ kèm 1 bàn bảo trì.

### 3.2. Sơ đồ Bàn Bida Trực Quan & Mở / Chuyển bàn (`frmMain`, `TableCardControl`, `frmChuyenBan`)
- Đọc danh sách bàn từ SQL Server và sinh động các thẻ `TableCardControl` đưa vào `FlowLayoutPanel`.
- Phân biệt màu trạng thái trực quan:
  - **Trống:** Xanh lá (`#28A745`)
  - **Đang chơi:** Đỏ cam (`#DC3545`), hiển thị đồng hồ đếm giờ thực tế (`HH:mm:ss`) cập nhật mỗi giây bằng `System.Windows.Forms.Timer`
  - **Bảo trì:** Xám (`#6C757D`), vô hiệu hóa nút `[Mở bàn]`
- Hỗ trợ **[Mở bàn]**, **[Chuyển bàn]** (giao dịch nguyên tử đổi `MaBan` trong `HoaDon` và đảo trạng thái 2 bàn) và chuyển trạng thái **[Bảo trì / Mở lại bàn]**.

### 3.3. Gọi Đồ Uống / Đồ Ăn / Phụ Kiện — Mô hình Ngắt Kết Nối (`SqlDataAdapter` + `DataTable`)
- Khi chọn bàn đang chơi, `HoaDonDAL.GetOrderDetailsDataTable` dùng `SqlDataAdapter` nạp dữ liệu vào `DataTable` (có khóa chính `(MaHD, MaDV)` và cột biểu thức `ThanhTien = SoLuong * DonGia`), hiển thị lên `DataGridView` (`AutoGenerateColumns = false`).
- Hỗ trợ thêm món mới, tự động cộng dồn số lượng nếu món đã có, giảm số lượng hoặc xóa món khi chưa thanh toán và đồng bộ lại CSDL qua `SqlDataAdapter.Update(dt)`.
- Kiểm tra tồn kho trước khi gọi đối với nhóm **`Đồ ăn`** và **`Đồ uống`** (cảnh báo nếu vượt quá `TonKho`).

### 3.4. Tính Tiền & Thanh Toán an toàn với `SqlTransaction` (`frmThanhToan`, `HoaDonDAL`)
- Hỗ trợ 2 chế độ tính tiền giờ: **Làm tròn theo block 15 phút** (tối thiểu 15 phút = 0.25 giờ) hoặc **Tính chính xác theo từng phút**, kèm nhập **Giảm giá** (VNĐ hoặc nút nhanh 0% / 10% / 20%).
- Thực thi `SqlTransaction` tại tầng DAL (`HoaDonDAL.CheckoutWithTransaction`):
  1. Cập nhật `GioKetThuc = GETDATE()`, `TienGioChoi`, `TienDichVu`, `GiamGia`, `TrangThai = 1` cho `HoaDon`.
  2. Duyệt `ChiTietHoaDon`: trừ `TonKho` trong `MenuDichVu` (bỏ qua nhóm `Phụ kiện`). Nếu tồn kho không đủ sẽ ném ngoại lệ và `Rollback()`.
  3. Trả trạng thái bàn về `Trống`.
  4. `Commit()` khi toàn bộ các bước thành công.

### 3.5. Phân hệ Báo cáo & Thống kê Kinh doanh (`frmStatistics`)
- Bộ lọc theo khoảng thời gian (`Từ ngày` – `Đến ngày`) và `Loại bàn`.
- **Tab 1 — Cơ cấu Doanh thu & Hiệu suất Bàn:**
  - 4 thẻ KPI tổng quan: Tổng doanh thu, Doanh thu tiền giờ (% tỷ trọng), Doanh thu dịch vụ (% tỷ trọng), Tổng lượt khách (số hóa đơn & trung bình/hóa đơn).
  - Biểu đồ cột chồng doanh thu theo ngày (`Tiền giờ chơi` vs `Tiền dịch vụ & đồ uống`), biểu đồ tròn tỷ trọng doanh thu theo loại bàn, bảng `dgvHieuSuatBan` và bảng `dgvDoanhThuNgay`.
  - Hỗ trợ xuất báo cáo doanh thu ra file CSV.
- **Tab 2 — Top Dịch vụ, Khung giờ Vàng & Cảnh báo Tồn kho:**
  - Biểu đồ Top 5 dịch vụ bán chạy nhất theo số lượng & doanh thu.
  - Biểu đồ phân bố lượt mở bàn theo khung giờ (`Sáng 08h-12h`, `Chiều 12h-18h`, `Tối 18h-24h`).
  - Bảng `dgvCanhBaoTonKho` lọc các mặt hàng `Đồ ăn`, `Đồ uống` có `TonKho <= 10`, tô đỏ nổi bật qua sự kiện `CellFormatting` và nút **[Xuất Phiếu Nhập Kho (CSV)]**.

### 3.6. Quản lý Thực đơn & Nhập kho (`frmQuanLyMenu`)
- Thêm, sửa, xóa mặt hàng (`MenuDichVu`) và nhập nhanh thêm số lượng vào tồn kho.

---

## 4. Hướng dẫn cài đặt & chạy ứng dụng

### Yêu cầu môi trường
- Windows 10 / 11
- **.NET 8.0 SDK** (`net8.0-windows`)
- **SQL Server** (mặc định kết nối tới `.\SQLEXPRESS`, Windows Authentication)

### Các bước thực hiện
1. **Khởi tạo cơ sở dữ liệu:**
   - Mở SQL Server Management Studio (SSMS) hoặc chạy `sqlcmd` với file `Database/ScriptDB.sql`:
     ```powershell
     sqlcmd -S ".\SQLEXPRESS" -E -f 65001 -i "Database\ScriptDB.sql"
     ```
2. **Kiểm tra chuỗi kết nối (nếu không dùng `.\SQLEXPRESS`):**
   - Chỉnh sửa chuỗi kết nối `BilliardsDB` trong file `src/GUI/App.config`.
3. **Biên dịch và chạy ứng dụng:**
   ```powershell
   dotnet build src\BilliardsClub.sln
   dotnet run --project src\GUI\GUI.csproj
   ```
   Hoặc mở file `src/BilliardsClub.sln` bằng Visual Studio 2022 và nhấn `F5`.

---

## 5. Hình ảnh minh họa các chức năng

### 5.1. Sơ đồ bàn trực quan & đếm giờ thời gian thực
![Sơ đồ bàn trực quan](docs/01_so_do_ban.png)

### 5.2. Gọi đồ uống, đồ ăn & phụ kiện (Mô hình ngắt kết nối)
![Gọi dịch vụ](docs/02_goi_dich_vu.png)

### 5.3. Xác nhận thanh toán & trừ kho bằng SqlTransaction
![Thanh toán hóa đơn](docs/03_thanh_toan.png)

### 5.4. Báo cáo cơ cấu doanh thu & hiệu suất khai thác từng bàn
![Báo cáo doanh thu](docs/04_bao_cao_doanh_thu.png)

### 5.5. Thống kê dịch vụ bán chạy, khung giờ vàng & cảnh báo tồn kho
![Cảnh báo tồn kho](docs/05_canh_bao_ton_kho.png)
