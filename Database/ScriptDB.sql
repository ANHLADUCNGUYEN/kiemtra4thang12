-- ============================================================================
-- HỆ THỐNG QUẢN LÝ BÀN BIDA & DỊCH VỤ GIẢI TRÍ (BILLIARDS CLUB MANAGEMENT)
-- File: Database/ScriptDB.sql
-- Mô tả: Tạo CSDL BilliardsDB, các bảng dữ liệu, ràng buộc và dữ liệu mẫu
-- ============================================================================

USE master;
GO

IF DB_ID(N'BilliardsDB') IS NOT NULL
BEGIN
    ALTER DATABASE BilliardsDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE BilliardsDB;
END
GO

CREATE DATABASE BilliardsDB;
GO

USE BilliardsDB;
GO

-- ============================================================================
-- 1. TẠO CÁC BẢNG DỮ LIỆU & RÀNG BUỘC
-- ============================================================================

-- 1.1. Bảng BanBida (Danh sách bàn chơi)
CREATE TABLE BanBida
(
    MaBan       INT IDENTITY(1,1) PRIMARY KEY,
    TenBan      NVARCHAR(50)    NOT NULL,
    LoaiBan     NVARCHAR(30)    NOT NULL,
    GiaTheoGio  DECIMAL(18,2)   NOT NULL CHECK (GiaTheoGio >= 0),
    TrangThai   NVARCHAR(20)    NOT NULL CONSTRAINT DF_BanBida_TrangThai DEFAULT N'Trống',
    CONSTRAINT CK_BanBida_TrangThai CHECK (TrangThai IN (N'Trống', N'Đang chơi', N'Bảo trì'))
);
GO

-- 1.2. Bảng MenuDichVu (Đồ ăn, nước uống, phụ kiện)
CREATE TABLE MenuDichVu
(
    MaDV        INT IDENTITY(1,1) PRIMARY KEY,
    TenDV       NVARCHAR(100)   NOT NULL,
    LoaiDV      NVARCHAR(30)    NOT NULL,
    DonGia      DECIMAL(18,2)   NOT NULL CHECK (DonGia >= 0),
    TonKho      INT             NOT NULL CONSTRAINT DF_MenuDichVu_TonKho DEFAULT 0 CHECK (TonKho >= 0),
    CONSTRAINT CK_MenuDichVu_LoaiDV CHECK (LoaiDV IN (N'Đồ uống', N'Đồ ăn', N'Phụ kiện'))
);
GO

-- 1.3. Bảng HoaDon (Hóa đơn tính tiền)
CREATE TABLE HoaDon
(
    MaHD        INT IDENTITY(1,1) PRIMARY KEY,
    MaBan       INT             NOT NULL,
    GioBatDau   DATETIME        NOT NULL,
    GioKetThuc  DATETIME        NULL,
    TienGioChoi DECIMAL(18,2)   NOT NULL CONSTRAINT DF_HoaDon_TienGioChoi DEFAULT 0,
    TienDichVu  DECIMAL(18,2)   NOT NULL CONSTRAINT DF_HoaDon_TienDichVu DEFAULT 0,
    GiamGia     DECIMAL(18,2)   NOT NULL CONSTRAINT DF_HoaDon_GiamGia DEFAULT 0,
    TrangThai   BIT             NOT NULL CONSTRAINT DF_HoaDon_TrangThai DEFAULT 0, -- 0: Chưa thanh toán, 1: Đã thanh toán
    CONSTRAINT FK_HoaDon_BanBida FOREIGN KEY (MaBan) REFERENCES BanBida(MaBan)
);
GO

-- 1.4. Bảng ChiTietHoaDon (Chi tiết dịch vụ gọi thêm)
CREATE TABLE ChiTietHoaDon
(
    MaHD        INT             NOT NULL,
    MaDV        INT             NOT NULL,
    SoLuong     INT             NOT NULL CHECK (SoLuong > 0),
    DonGia      DECIMAL(18,2)   NOT NULL CHECK (DonGia >= 0),
    CONSTRAINT PK_ChiTietHoaDon PRIMARY KEY (MaHD, MaDV),
    CONSTRAINT FK_ChiTietHoaDon_HoaDon FOREIGN KEY (MaHD) REFERENCES HoaDon(MaHD),
    CONSTRAINT FK_ChiTietHoaDon_MenuDichVu FOREIGN KEY (MaDV) REFERENCES MenuDichVu(MaDV)
);
GO

-- ============================================================================
-- 2. DỮ LIỆU MẪU (SEED DATA)
-- ============================================================================

-- 2.1. Dữ liệu bảng BanBida (12 bàn: 6 Pool, 4 Carom, 2 Snooker)
INSERT INTO BanBida (TenBan, LoaiBan, GiaTheoGio, TrangThai) VALUES
(N'Bàn Lỗ 01',          N'Pool (Lỗ)',       60000,  N'Đang chơi'), -- MaBan = 1
(N'Bàn Lỗ 02',          N'Pool (Lỗ)',       60000,  N'Trống'),     -- MaBan = 2
(N'Bàn Lỗ 03',          N'Pool (Lỗ)',       60000,  N'Trống'),     -- MaBan = 3
(N'Bàn Lỗ 04',          N'Pool (Lỗ)',       60000,  N'Trống'),     -- MaBan = 4
(N'Bàn Lỗ 05',          N'Pool (Lỗ)',       65000,  N'Trống'),     -- MaBan = 5
(N'Bàn Lỗ 06',          N'Pool (Lỗ)',       65000,  N'Bảo trì'),   -- MaBan = 6
(N'Bàn Carom 01',       N'Carom (Phăng)',   80000,  N'Đang chơi'), -- MaBan = 7
(N'Bàn Carom 02',       N'Carom (Phăng)',   80000,  N'Trống'),     -- MaBan = 8
(N'Bàn Carom 03',       N'Carom (Phăng)',   80000,  N'Trống'),     -- MaBan = 9
(N'Bàn Carom 04',       N'Carom (Phăng)',   85000,  N'Trống'),     -- MaBan = 10
(N'Bàn Snooker VIP 01', N'Snooker',        120000,  N'Đang chơi'), -- MaBan = 11
(N'Bàn Snooker VIP 02', N'Snooker',        120000,  N'Trống');     -- MaBan = 12
GO

-- 2.2. Dữ liệu bảng MenuDichVu (13 mặt hàng; bao gồm các mặt hàng tồn kho <= 10 để cảnh báo)
INSERT INTO MenuDichVu (TenDV, LoaiDV, DonGia, TonKho) VALUES
(N'Nước tăng lực Sting Dâu',  N'Đồ uống',  15000,  4),   -- MaDV = 1 (Cảnh báo)
(N'Bò húc (RedBull Thái)',    N'Đồ uống',  18000,  7),   -- MaDV = 2 (Cảnh báo)
(N'Trà xanh Không Độ',        N'Đồ uống',  15000,  32),  -- MaDV = 3
(N'Nước suối Aquafina',       N'Đồ uống',  10000,  45),  -- MaDV = 4
(N'Cà phê sữa đá',            N'Đồ uống',  22000,  25),  -- MaDV = 5
(N'Bia Heineken lon',         N'Đồ uống',  28000,  40),  -- MaDV = 6
(N'Mì xào bò trứng',          N'Đồ ăn',    35000,  5),   -- MaDV = 7 (Cảnh báo)
(N'Cơm chiên dương châu',     N'Đồ ăn',    45000,  18),  -- MaDV = 8
(N'Khô gà lá chanh',          N'Đồ ăn',    25000,  9),   -- MaDV = 9 (Cảnh báo)
(N'Xúc xích nướng',           N'Đồ ăn',    20000,  22),  -- MaDV = 10
(N'Thuê gậy Carbon Pro',      N'Phụ kiện', 50000,  12),  -- MaDV = 11 (Không trừ kho)
(N'Phấn bida cao cấp',        N'Phụ kiện', 15000,  30),  -- MaDV = 12 (Không trừ kho)
(N'Găng tay bida',            N'Phụ kiện', 25000,  15);  -- MaDV = 13 (Không trừ kho)
GO

-- 2.3. Dữ liệu lịch sử HoaDon (Đã thanh toán - trong 10 ngày gần nhất) & ChiTietHoaDon
-- Sử dụng ngày tương đối theo GETDATE() để báo cáo thống kê luôn có dữ liệu đẹp
DECLARE @Today DATETIME = CAST(CAST(GETDATE() AS DATE) AS DATETIME);

-- Ngày -6
INSERT INTO HoaDon (MaBan, GioBatDau, GioKetThuc, TienGioChoi, TienDichVu, GiamGia, TrangThai) VALUES
(1,  DATEADD(HOUR, 9,  DATEADD(DAY, -6, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 9,  DATEADD(DAY, -6, @Today))), 120000, 81000, 0, 1),
(7,  DATEADD(HOUR, 14, DATEADD(DAY, -6, @Today)), DATEADD(MINUTE, 90,  DATEADD(HOUR, 14, DATEADD(DAY, -6, @Today))), 120000, 68000, 0, 1),
(11, DATEADD(HOUR, 19, DATEADD(DAY, -6, @Today)), DATEADD(MINUTE, 150, DATEADD(HOUR, 19, DATEADD(DAY, -6, @Today))), 300000, 146000, 20000, 1),

-- Ngày -5
(2,  DATEADD(HOUR, 10, DATEADD(DAY, -5, @Today)), DATEADD(MINUTE, 90,  DATEADD(HOUR, 10, DATEADD(DAY, -5, @Today))), 90000,  48000, 0, 1),
(8,  DATEADD(HOUR, 15, DATEADD(DAY, -5, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 15, DATEADD(DAY, -5, @Today))), 160000, 95000, 0, 1),
(3,  DATEADD(HOUR, 20, DATEADD(DAY, -5, @Today)), DATEADD(MINUTE, 135, DATEADD(HOUR, 20, DATEADD(DAY, -5, @Today))), 135000, 102000, 0, 1),

-- Ngày -4
(4,  DATEADD(HOUR, 13, DATEADD(DAY, -4, @Today)), DATEADD(MINUTE, 105, DATEADD(HOUR, 13, DATEADD(DAY, -4, @Today))), 105000, 63000, 0, 1),
(9,  DATEADD(HOUR, 18, DATEADD(DAY, -4, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 18, DATEADD(DAY, -4, @Today))), 160000, 111000, 0, 1),
(12, DATEADD(HOUR, 21, DATEADD(DAY, -4, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 21, DATEADD(DAY, -4, @Today))), 240000, 138000, 0, 1),

-- Ngày -3
(1,  DATEADD(HOUR, 10, DATEADD(DAY, -3, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 10, DATEADD(DAY, -3, @Today))), 120000, 74000, 0, 1),
(5,  DATEADD(HOUR, 16, DATEADD(DAY, -3, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 16, DATEADD(DAY, -3, @Today))), 130000, 88000, 0, 1),
(7,  DATEADD(HOUR, 19, DATEADD(DAY, -3, @Today)), DATEADD(MINUTE, 150, DATEADD(HOUR, 19, DATEADD(DAY, -3, @Today))), 200000, 126000, 15000, 1),
(11, DATEADD(HOUR, 20, DATEADD(DAY, -3, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 20, DATEADD(DAY, -3, @Today))), 240000, 161000, 0, 1),

-- Ngày -2
(2,  DATEADD(HOUR, 9,  DATEADD(DAY, -2, @Today)), DATEADD(MINUTE, 75,  DATEADD(HOUR, 9,  DATEADD(DAY, -2, @Today))), 75000,  45000, 0, 1),
(3,  DATEADD(HOUR, 14, DATEADD(DAY, -2, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 14, DATEADD(DAY, -2, @Today))), 120000, 92000, 0, 1),
(10, DATEADD(HOUR, 19, DATEADD(DAY, -2, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 19, DATEADD(DAY, -2, @Today))), 170000, 107000, 0, 1),
(12, DATEADD(HOUR, 20, DATEADD(DAY, -2, @Today)), DATEADD(MINUTE, 150, DATEADD(HOUR, 20, DATEADD(DAY, -2, @Today))), 300000, 154000, 30000, 1),

-- Ngày -1 (Hôm qua)
(1,  DATEADD(HOUR, 11, DATEADD(DAY, -1, @Today)), DATEADD(MINUTE, 90,  DATEADD(HOUR, 11, DATEADD(DAY, -1, @Today))), 90000,  65000, 0, 1),
(4,  DATEADD(HOUR, 15, DATEADD(DAY, -1, @Today)), DATEADD(MINUTE, 120, DATEADD(HOUR, 15, DATEADD(DAY, -1, @Today))), 120000, 86000, 0, 1),
(8,  DATEADD(HOUR, 19, DATEADD(DAY, -1, @Today)), DATEADD(MINUTE, 135, DATEADD(HOUR, 19, DATEADD(DAY, -1, @Today))), 180000, 121000, 0, 1),
(11, DATEADD(HOUR, 20, DATEADD(DAY, -1, @Today)), DATEADD(MINUTE, 180, DATEADD(HOUR, 20, DATEADD(DAY, -1, @Today))), 360000, 198000, 25000, 1),

-- Hôm nay (Đã thanh toán buổi sáng)
(2,  DATEADD(HOUR, 8,  @Today), DATEADD(MINUTE, 105, DATEADD(HOUR, 8,  @Today)), 105000, 68000, 0, 1),
(9,  DATEADD(HOUR, 9,  @Today), DATEADD(MINUTE, 90,  DATEADD(HOUR, 9,  @Today)), 120000, 89000, 0, 1);

-- 2.4. Chi tiết hóa đơn cho 23 hóa đơn đã thanh toán (MaHD 1..23)
INSERT INTO ChiTietHoaDon (MaHD, MaDV, SoLuong, DonGia) VALUES
(1, 1, 2, 15000), (1, 7, 1, 35000), (1, 4, 1, 10000),
(2, 2, 2, 18000), (2, 5, 1, 22000), (2, 4, 1, 10000),
(3, 6, 3, 28000), (3, 7, 1, 35000), (3, 9, 1, 25000),
(4, 1, 2, 15000), (4, 2, 1, 18000),
(5, 8, 1, 45000), (5, 11, 1, 50000),
(6, 6, 2, 28000), (6, 9, 1, 25000), (6, 1, 1, 15000),
(7, 3, 2, 15000), (7, 7, 1, 35000),
(8, 2, 2, 18000), (8, 8, 1, 45000), (8, 1, 2, 15000),
(9, 6, 2, 28000), (9, 11, 1, 50000), (9, 5, 1, 22000),
(10, 1, 3, 15000), (10, 10, 1, 20000),
(11, 2, 2, 18000), (11, 7, 1, 35000), (11, 3, 1, 15000),
(12, 6, 2, 28000), (12, 8, 1, 45000), (12, 9, 1, 25000),
(13, 11, 2, 50000), (13, 6, 2, 28000),
(14, 1, 3, 15000),
(15, 7, 2, 35000), (15, 5, 1, 22000),
(16, 2, 3, 18000), (16, 9, 2, 25000),
(17, 11, 1, 50000), (17, 6, 3, 28000), (17, 10, 1, 20000),
(18, 1, 2, 15000), (18, 7, 1, 35000),
(19, 2, 2, 18000), (19, 11, 1, 50000),
(20, 6, 2, 28000), (20, 8, 1, 45000), (20, 10, 1, 20000),
(21, 11, 2, 50000), (21, 6, 2, 28000), (21, 7, 1, 35000),
(22, 1, 2, 15000), (22, 2, 2, 18000),
(23, 5, 2, 22000), (23, 8, 1, 45000);

-- Cập nhật lại TienDichVu khớp tuyệt đối với tổng ChiTietHoaDon
UPDATE hd
SET TienDichVu = ISNULL(ct.TongDV, 0)
FROM HoaDon hd
OUTER APPLY (
    SELECT SUM(SoLuong * DonGia) AS TongDV
    FROM ChiTietHoaDon c
    WHERE c.MaHD = hd.MaHD
) ct
WHERE hd.TrangThai = 1;

-- 2.5. Hóa đơn đang mở (TrangThai = 0) tương ứng 3 bàn 'Đang chơi' (Bàn 1, Bàn 7, Bàn 11)
INSERT INTO HoaDon (MaBan, GioBatDau, GioKetThuc, TienGioChoi, TienDichVu, GiamGia, TrangThai) VALUES
(1,  DATEADD(MINUTE, -47, GETDATE()), NULL, 0, 0, 0, 0), -- MaHD = 24 (Bàn Lỗ 01)
(7,  DATEADD(MINUTE, -82, GETDATE()), NULL, 0, 0, 0, 0), -- MaHD = 25 (Bàn Carom 01)
(11, DATEADD(MINUTE, -25, GETDATE()), NULL, 0, 0, 0, 0); -- MaHD = 26 (Bàn Snooker VIP 01)

INSERT INTO ChiTietHoaDon (MaHD, MaDV, SoLuong, DonGia) VALUES
(24, 1, 2, 15000),
(24, 7, 1, 35000),
(25, 2, 2, 18000),
(25, 11, 1, 50000),
(26, 6, 2, 28000),
(26, 9, 1, 25000);
GO

-- Kiểm tra nhanh dữ liệu vừa khởi tạo
SELECT COUNT(*) AS TongBan FROM BanBida;
SELECT COUNT(*) AS TongDichVu FROM MenuDichVu;
SELECT COUNT(*) AS TongHoaDon FROM HoaDon;
GO
