-- DaNangHome: 20 bảng theo ERD; độ dài và NULL được suy ra.

IF OBJECT_ID(N'dbo.TaiKhoan',N'U') IS NULL
CREATE TABLE dbo.TaiKhoan (
  maTaiKhoan char(32) NOT NULL PRIMARY KEY,
  tenDangNhap nvarchar(100) NOT NULL UNIQUE,
  matKhauHash nvarchar(300) NOT NULL,
  hoTen nvarchar(150) NOT NULL,
  email varchar(254) NOT NULL UNIQUE,
  soDienThoai varchar(20) NULL,
  vaiTro nvarchar(30) NOT NULL,
  trangThai nvarchar(30) NOT NULL,
  ngayTao datetime NOT NULL
);

IF OBJECT_ID(N'dbo.PhuongXa',N'U') IS NULL
CREATE TABLE dbo.PhuongXa (
  maPhuongXa char(32) NOT NULL PRIMARY KEY,
  tenPhuongXa nvarchar(150) NOT NULL UNIQUE
);

IF OBJECT_ID(N'dbo.LoaiPhong',N'U') IS NULL
CREATE TABLE dbo.LoaiPhong (
  maLoaiPhong char(32) NOT NULL PRIMARY KEY,
  tenLoaiPhong nvarchar(100) NOT NULL UNIQUE,
  moTa nvarchar(1000) NULL
);

IF OBJECT_ID(N'dbo.DanhMucVatDung',N'U') IS NULL
CREATE TABLE dbo.DanhMucVatDung (
  maVatDung char(32) NOT NULL PRIMARY KEY,
  tenVatDung nvarchar(100) NOT NULL UNIQUE,
  moTa nvarchar(1000) NULL
);

IF OBJECT_ID(N'dbo.TienIch',N'U') IS NULL
CREATE TABLE dbo.TienIch (
  maTienIch char(32) NOT NULL PRIMARY KEY,
  tenTienIch nvarchar(100) NOT NULL UNIQUE
);

IF OBJECT_ID(N'dbo.PhongTro',N'U') IS NULL
CREATE TABLE dbo.PhongTro (
  maPhongTro char(32) NOT NULL PRIMARY KEY,
  maChuTro char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maLoaiPhong char(32) NOT NULL REFERENCES LoaiPhong(maLoaiPhong),
  maPhuongXa char(32) NOT NULL REFERENCES PhuongXa(maPhuongXa),
  diaChiChiTiet nvarchar(300) NOT NULL,
  viDo decimal(10,7) NULL,
  kinhDo decimal(10,7) NULL,
  giaThue decimal(18,2) NOT NULL,
  dienTich decimal(10,2) NOT NULL,
  tinhTrangPhong nvarchar(30) NOT NULL,
  ngayTao datetime NOT NULL,
  ngayCapNhat datetime NOT NULL,
  CHECK(giaThue>0 AND dienTich>0)
);

IF OBJECT_ID(N'dbo.BaiDang',N'U') IS NULL
CREATE TABLE dbo.BaiDang (
  maBaiDang char(32) NOT NULL PRIMARY KEY,
  maNguoiDang char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maNguoiDuyet char(32) NULL REFERENCES TaiKhoan(maTaiKhoan),
  tieuDe nvarchar(200) NOT NULL,
  moTa nvarchar(2000) NOT NULL,
  trangThaiBaiDang nvarchar(30) NOT NULL,
  trangThaiDuyet nvarchar(30) NOT NULL,
  ngayDang datetime NOT NULL,
  ngayCapNhat datetime NOT NULL,
  ngayDuyet datetime NULL,
  lyDoTuChoi nvarchar(500) NULL,
  lyDoXoa nvarchar(500) NULL
);

IF OBJECT_ID(N'dbo.PhongTro_VatDung',N'U') IS NULL
CREATE TABLE dbo.PhongTro_VatDung (
  maPhongTroVatDung char(32) NOT NULL PRIMARY KEY,
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  maVatDung char(32) NOT NULL REFERENCES DanhMucVatDung(maVatDung),
  maDinhDanhTaiSan nvarchar(100) NOT NULL,
  tinhTrangHienTai nvarchar(100) NOT NULL,
  moTa nvarchar(1000) NULL,
  ngayThem datetime NOT NULL,
  UNIQUE(maPhongTro,maDinhDanhTaiSan)
);

IF OBJECT_ID(N'dbo.PhongTro_TienIch',N'U') IS NULL
CREATE TABLE dbo.PhongTro_TienIch (
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  maTienIch char(32) NOT NULL REFERENCES TienIch(maTienIch),
  PRIMARY KEY(maPhongTro,maTienIch)
);

IF OBJECT_ID(N'dbo.HinhAnhPhong',N'U') IS NULL
CREATE TABLE dbo.HinhAnhPhong (
  maHinhAnh char(32) NOT NULL PRIMARY KEY,
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  duongDanAnh varchar(500) NOT NULL,
  laAnhDaiDien bit NOT NULL,
  thuTu int NOT NULL
);

IF OBJECT_ID(N'dbo.HangDoi',N'U') IS NULL
CREATE TABLE dbo.HangDoi (
  maHangDoi char(32) NOT NULL PRIMARY KEY,
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  maNguoiDangKy char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  viTriHangDoi int NOT NULL,
  trangThaiHangDoi nvarchar(30) NOT NULL,
  thoiGianDangKy datetime NOT NULL,
  thoiGianThongBao datetime NULL,
  thoiGianPhanHoi datetime NULL,
  CHECK(viTriHangDoi>0)
);

IF OBJECT_ID(N'dbo.BaiDangChoThue',N'U') IS NULL
CREATE TABLE dbo.BaiDangChoThue (
  maBaiDang char(32) NOT NULL PRIMARY KEY REFERENCES BaiDang(maBaiDang),
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro)
);

IF OBJECT_ID(N'dbo.YeuThich',N'U') IS NULL
CREATE TABLE dbo.YeuThich (
  maTaiKhoan char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  ngayThem datetime NOT NULL,
  PRIMARY KEY(maTaiKhoan,maPhongTro)
);

IF OBJECT_ID(N'dbo.DatCoc',N'U') IS NULL
CREATE TABLE dbo.DatCoc (
  maDatCoc char(32) NOT NULL PRIMARY KEY,
  maPhongTro char(32) NOT NULL REFERENCES PhongTro(maPhongTro),
  maNguoiDatCoc char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maHangDoi char(32) NOT NULL REFERENCES HangDoi(maHangDoi),
  soTienCoc decimal(18,2) NOT NULL,
  trangThaiDatCoc nvarchar(30) NOT NULL,
  ngayDatCoc datetime NOT NULL,
  ngayDuKienNhanPhong datetime NOT NULL,
  ghiChu nvarchar(500) NULL,
  ngayHuy datetime NULL,
  lyDoHuy nvarchar(500) NULL,
  maGiaoDich varchar(100) NULL,
  phuongThucThanhToan nvarchar(30) NOT NULL,
  trangThaiThanhToan nvarchar(30) NOT NULL,
  thoiGianThanhToan datetime NULL,
  CHECK(soTienCoc>0)
);

IF OBJECT_ID(N'dbo.LuotThue',N'U') IS NULL
CREATE TABLE dbo.LuotThue (
  maLuotThue char(32) NOT NULL PRIMARY KEY,
  maDatCoc char(32) NOT NULL UNIQUE REFERENCES DatCoc(maDatCoc),
  trangThaiLuotThue nvarchar(30) NOT NULL,
  ngayBatDau datetime NOT NULL,
  ngayNhanPhong datetime NULL,
  ngayTraPhong datetime NULL,
  ngayHuy datetime NULL,
  lyDoHuy nvarchar(500) NULL
);

IF OBJECT_ID(N'dbo.DanhGia',N'U') IS NULL
CREATE TABLE dbo.DanhGia (
  maDanhGia char(32) NOT NULL PRIMARY KEY,
  maLuotThue char(32) NOT NULL REFERENCES LuotThue(maLuotThue),
  soSao smallint NOT NULL,
  noiDung nvarchar(1000) NOT NULL,
  trangThaiDanhGia nvarchar(30) NOT NULL,
  ngayDanhGia datetime NOT NULL,
  ngayCapNhat datetime NOT NULL,
  CHECK(soSao BETWEEN 1 AND 5)
);

IF OBJECT_ID(N'dbo.BienBanBanGiao',N'U') IS NULL
CREATE TABLE dbo.BienBanBanGiao (
  maBienBan char(32) NOT NULL PRIMARY KEY,
  maLuotThue char(32) NOT NULL REFERENCES LuotThue(maLuotThue),
  maNguoiLap char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  loaiBienBan nvarchar(30) NOT NULL,
  ngayLap datetime NOT NULL,
  ghiChu nvarchar(1000) NULL
);

IF OBJECT_ID(N'dbo.ChiTietBanGiao',N'U') IS NULL
CREATE TABLE dbo.ChiTietBanGiao (
  maChiTietBanGiao char(32) NOT NULL PRIMARY KEY,
  maBienBan char(32) NOT NULL REFERENCES BienBanBanGiao(maBienBan),
  maPhongTroVatDung char(32) NOT NULL REFERENCES PhongTro_VatDung(maPhongTroVatDung),
  tinhTrang nvarchar(100) NOT NULL,
  moTaTinhTrang nvarchar(1000) NULL,
  duongDanHinhAnh varchar(500) NULL,
  ghiChu nvarchar(500) NULL,
  UNIQUE(maBienBan,maPhongTroVatDung)
);

IF OBJECT_ID(N'dbo.BoiThuong',N'U') IS NULL
CREATE TABLE dbo.BoiThuong (
  maBoiThuong char(32) NOT NULL PRIMARY KEY,
  maLuotThue char(32) NOT NULL REFERENCES LuotThue(maLuotThue),
  maNguoiLap char(32) NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  ngayLap datetime NOT NULL,
  lyDo nvarchar(1000) NOT NULL,
  tongTienDeXuat decimal(18,2) NOT NULL,
  tongTienChapNhan decimal(18,2) NULL,
  trangThai nvarchar(30) NOT NULL,
  ghiChu nvarchar(1000) NULL,
  CHECK(tongTienDeXuat>=0 AND (tongTienChapNhan IS NULL OR tongTienChapNhan>=0))
);

IF OBJECT_ID(N'dbo.ChiTietBoiThuong',N'U') IS NULL
CREATE TABLE dbo.ChiTietBoiThuong (
  maChiTietBoiThuong char(32) NOT NULL PRIMARY KEY,
  maBoiThuong char(32) NOT NULL REFERENCES BoiThuong(maBoiThuong),
  maChiTietBanGiao char(32) NOT NULL REFERENCES ChiTietBanGiao(maChiTietBanGiao),
  soLuongHuHong int NOT NULL,
  moTaHuHong nvarchar(1000) NOT NULL,
  chiPhiBoiThuong decimal(18,2) NOT NULL,
  duongDanMinhChung varchar(500) NULL,
  CHECK(soLuongHuHong>0 AND chiPhiBoiThuong>=0)
);

IF NOT EXISTS(SELECT 1 FROM sys.indexes WHERE name='UX_DatCoc_MaGiaoDich' AND object_id=OBJECT_ID('dbo.DatCoc')) CREATE UNIQUE INDEX UX_DatCoc_MaGiaoDich ON dbo.DatCoc(maGiaoDich) WHERE maGiaoDich IS NOT NULL;
