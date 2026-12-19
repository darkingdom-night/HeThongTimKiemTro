-- DaNangHome: 20 bảng theo ERD; độ dài và NULL được suy ra.

PRAGMA foreign_keys=ON;

CREATE TABLE IF NOT EXISTS TaiKhoan (
  maTaiKhoan TEXT NOT NULL PRIMARY KEY,
  tenDangNhap TEXT NOT NULL UNIQUE,
  matKhauHash TEXT NOT NULL,
  hoTen TEXT NOT NULL,
  email TEXT NOT NULL UNIQUE,
  soDienThoai TEXT NULL,
  vaiTro TEXT NOT NULL,
  trangThai TEXT NOT NULL,
  ngayTao TEXT NOT NULL
);

CREATE TABLE IF NOT EXISTS PhuongXa (
  maPhuongXa TEXT NOT NULL PRIMARY KEY,
  tenPhuongXa TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS LoaiPhong (
  maLoaiPhong TEXT NOT NULL PRIMARY KEY,
  tenLoaiPhong TEXT NOT NULL UNIQUE,
  moTa TEXT NULL
);

CREATE TABLE IF NOT EXISTS DanhMucVatDung (
  maVatDung TEXT NOT NULL PRIMARY KEY,
  tenVatDung TEXT NOT NULL UNIQUE,
  moTa TEXT NULL
);

CREATE TABLE IF NOT EXISTS TienIch (
  maTienIch TEXT NOT NULL PRIMARY KEY,
  tenTienIch TEXT NOT NULL UNIQUE
);

CREATE TABLE IF NOT EXISTS PhongTro (
  maPhongTro TEXT NOT NULL PRIMARY KEY,
  maChuTro TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maLoaiPhong TEXT NOT NULL REFERENCES LoaiPhong(maLoaiPhong),
  maPhuongXa TEXT NOT NULL REFERENCES PhuongXa(maPhuongXa),
  diaChiChiTiet TEXT NOT NULL,
  viDo NUMERIC NULL,
  kinhDo NUMERIC NULL,
  giaThue NUMERIC NOT NULL,
  dienTich NUMERIC NOT NULL,
  tinhTrangPhong TEXT NOT NULL,
  ngayTao TEXT NOT NULL,
  ngayCapNhat TEXT NOT NULL,
  CHECK(giaThue>0 AND dienTich>0)
);

CREATE TABLE IF NOT EXISTS BaiDang (
  maBaiDang TEXT NOT NULL PRIMARY KEY,
  maNguoiDang TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maNguoiDuyet TEXT NULL REFERENCES TaiKhoan(maTaiKhoan),
  tieuDe TEXT NOT NULL,
  moTa TEXT NOT NULL,
  trangThaiBaiDang TEXT NOT NULL,
  trangThaiDuyet TEXT NOT NULL,
  ngayDang TEXT NOT NULL,
  ngayCapNhat TEXT NOT NULL,
  ngayDuyet TEXT NULL,
  lyDoTuChoi TEXT NULL,
  lyDoXoa TEXT NULL
);

CREATE TABLE IF NOT EXISTS PhongTro_VatDung (
  maPhongTroVatDung TEXT NOT NULL PRIMARY KEY,
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  maVatDung TEXT NOT NULL REFERENCES DanhMucVatDung(maVatDung),
  maDinhDanhTaiSan TEXT NOT NULL,
  tinhTrangHienTai TEXT NOT NULL,
  moTa TEXT NULL,
  ngayThem TEXT NOT NULL,
  UNIQUE(maPhongTro,maDinhDanhTaiSan)
);

CREATE TABLE IF NOT EXISTS PhongTro_TienIch (
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  maTienIch TEXT NOT NULL REFERENCES TienIch(maTienIch),
  PRIMARY KEY(maPhongTro,maTienIch)
);

CREATE TABLE IF NOT EXISTS HinhAnhPhong (
  maHinhAnh TEXT NOT NULL PRIMARY KEY,
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  duongDanAnh TEXT NOT NULL,
  laAnhDaiDien INTEGER NOT NULL,
  thuTu INTEGER NOT NULL
);

CREATE TABLE IF NOT EXISTS HangDoi (
  maHangDoi TEXT NOT NULL PRIMARY KEY,
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  maNguoiDangKy TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  viTriHangDoi INTEGER NOT NULL,
  trangThaiHangDoi TEXT NOT NULL,
  thoiGianDangKy TEXT NOT NULL,
  thoiGianThongBao TEXT NULL,
  thoiGianPhanHoi TEXT NULL,
  CHECK(viTriHangDoi>0)
);

CREATE TABLE IF NOT EXISTS BaiDangChoThue (
  maBaiDang TEXT NOT NULL PRIMARY KEY REFERENCES BaiDang(maBaiDang),
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro)
);

CREATE TABLE IF NOT EXISTS YeuThich (
  maTaiKhoan TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  ngayThem TEXT NOT NULL,
  PRIMARY KEY(maTaiKhoan,maPhongTro)
);

CREATE TABLE IF NOT EXISTS DatCoc (
  maDatCoc TEXT NOT NULL PRIMARY KEY,
  maPhongTro TEXT NOT NULL REFERENCES PhongTro(maPhongTro),
  maNguoiDatCoc TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  maHangDoi TEXT NOT NULL REFERENCES HangDoi(maHangDoi),
  soTienCoc NUMERIC NOT NULL,
  trangThaiDatCoc TEXT NOT NULL,
  ngayDatCoc TEXT NOT NULL,
  ngayDuKienNhanPhong TEXT NOT NULL,
  ghiChu TEXT NULL,
  ngayHuy TEXT NULL,
  lyDoHuy TEXT NULL,
  maGiaoDich TEXT NULL UNIQUE,
  phuongThucThanhToan TEXT NOT NULL,
  trangThaiThanhToan TEXT NOT NULL,
  thoiGianThanhToan TEXT NULL,
  CHECK(soTienCoc>0)
);

CREATE TABLE IF NOT EXISTS LuotThue (
  maLuotThue TEXT NOT NULL PRIMARY KEY,
  maDatCoc TEXT NOT NULL UNIQUE REFERENCES DatCoc(maDatCoc),
  trangThaiLuotThue TEXT NOT NULL,
  ngayBatDau TEXT NOT NULL,
  ngayNhanPhong TEXT NULL,
  ngayTraPhong TEXT NULL,
  ngayHuy TEXT NULL,
  lyDoHuy TEXT NULL
);

CREATE TABLE IF NOT EXISTS DanhGia (
  maDanhGia TEXT NOT NULL PRIMARY KEY,
  maLuotThue TEXT NOT NULL REFERENCES LuotThue(maLuotThue),
  soSao INTEGER NOT NULL,
  noiDung TEXT NOT NULL,
  trangThaiDanhGia TEXT NOT NULL,
  ngayDanhGia TEXT NOT NULL,
  ngayCapNhat TEXT NOT NULL,
  CHECK(soSao BETWEEN 1 AND 5)
);

CREATE TABLE IF NOT EXISTS BienBanBanGiao (
  maBienBan TEXT NOT NULL PRIMARY KEY,
  maLuotThue TEXT NOT NULL REFERENCES LuotThue(maLuotThue),
  maNguoiLap TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  loaiBienBan TEXT NOT NULL,
  ngayLap TEXT NOT NULL,
  ghiChu TEXT NULL
);

CREATE TABLE IF NOT EXISTS ChiTietBanGiao (
  maChiTietBanGiao TEXT NOT NULL PRIMARY KEY,
  maBienBan TEXT NOT NULL REFERENCES BienBanBanGiao(maBienBan),
  maPhongTroVatDung TEXT NOT NULL REFERENCES PhongTro_VatDung(maPhongTroVatDung),
  tinhTrang TEXT NOT NULL,
  moTaTinhTrang TEXT NULL,
  duongDanHinhAnh TEXT NULL,
  ghiChu TEXT NULL,
  UNIQUE(maBienBan,maPhongTroVatDung)
);

CREATE TABLE IF NOT EXISTS BoiThuong (
  maBoiThuong TEXT NOT NULL PRIMARY KEY,
  maLuotThue TEXT NOT NULL REFERENCES LuotThue(maLuotThue),
  maNguoiLap TEXT NOT NULL REFERENCES TaiKhoan(maTaiKhoan),
  ngayLap TEXT NOT NULL,
  lyDo TEXT NOT NULL,
  tongTienDeXuat NUMERIC NOT NULL,
  tongTienChapNhan NUMERIC NULL,
  trangThai TEXT NOT NULL,
  ghiChu TEXT NULL,
  CHECK(tongTienDeXuat>=0 AND (tongTienChapNhan IS NULL OR tongTienChapNhan>=0))
);

CREATE TABLE IF NOT EXISTS ChiTietBoiThuong (
  maChiTietBoiThuong TEXT NOT NULL PRIMARY KEY,
  maBoiThuong TEXT NOT NULL REFERENCES BoiThuong(maBoiThuong),
  maChiTietBanGiao TEXT NOT NULL REFERENCES ChiTietBanGiao(maChiTietBanGiao),
  soLuongHuHong INTEGER NOT NULL,
  moTaHuHong TEXT NOT NULL,
  chiPhiBoiThuong NUMERIC NOT NULL,
  duongDanMinhChung TEXT NULL,
  CHECK(soLuongHuHong>0 AND chiPhiBoiThuong>=0)
);
