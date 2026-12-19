"""Kiểm tra riêng DDL SQLite; không thay thế test API C#."""
from pathlib import Path
import sqlite3
db=sqlite3.connect(':memory:')
db.executescript((Path(__file__).parents[1]/'HeThongTimKiemTro/Data/schema.sqlite.sql').read_text())
tables={x[0] for x in db.execute("SELECT name FROM sqlite_master WHERE type='table'")}
assert tables==set("TaiKhoan PhuongXa LoaiPhong PhongTro BaiDang DanhMucVatDung TienIch PhongTro_VatDung PhongTro_TienIch HinhAnhPhong HangDoi BaiDangChoThue YeuThich DatCoc LuotThue DanhGia BienBanBanGiao ChiTietBanGiao BoiThuong ChiTietBoiThuong".split())
now='2026-12-18 10:00:00'
def insert(table,*values):
    db.execute(f'INSERT INTO {table} VALUES({",".join("?" for _ in values)})',values)
for key,role in [('O','ChuTro'),('T','NguoiThue'),('A','Admin')]:insert('TaiKhoan',key,key,'hash',key,key+'@example.test',None,role,'HoatDong',now)
insert('PhuongXa','PX','Hải Châu');insert('LoaiPhong','LP','Studio',None);insert('TienIch','TI','Wi-Fi');insert('DanhMucVatDung','VD','Giường',None)
insert('PhongTro','P','O','LP','PX','Địa chỉ mẫu',None,None,2500000,25,'Trong',now,now)
insert('BaiDang','B','O','A','Studio mẫu','Demo','HienThi','DaDuyet',now,now,now,None,None)
insert('BaiDangChoThue','B','P');insert('PhongTro_TienIch','P','TI');insert('PhongTro_VatDung','PV','P','VD','TS1','Tot',None,now)
insert('HinhAnhPhong','HA','P','https://example.test/room.jpg',1,1);insert('YeuThich','T','P',now)
insert('HangDoi','H','P','T',1,'DaDatCoc',now,now,now)
insert('DatCoc','D','P','T','H',2500000,'DaXacNhan',now,now,None,None,None,'DEMO-1','MoPhong','DaThanhToan',now)
insert('LuotThue','L','D','DaTraPhong',now,now,now,None,None)
insert('BienBanBanGiao','BB','L','O','TraPhong',now,None);insert('ChiTietBanGiao','CT','BB','PV','HuHong','Demo',None,None)
insert('BoiThuong','BT','L','O',now,'Demo',100000,100000,'ChapNhan',None)
insert('ChiTietBoiThuong','CB','BT','CT',1,'Hỏng',100000,None)
insert('DanhGia','DG','L',5,'Demo','HienThi',now,now)
assert db.execute('PRAGMA foreign_key_check').fetchall()==[]
for table,values in [('YeuThich',('T','P',now)),('PhongTro_TienIch',('P','TI')),('LuotThue',('L2','D','ChoNhanPhong',now,None,None,None,None)),('HangDoi',('X','NO','T',1,'DangCho',now,None,None)),('DanhGia',('DG2','L',6,'X','HienThi',now,now))]:
    try:insert(table,*values)
    except sqlite3.IntegrityError:pass
    else:raise AssertionError('Expected constraint error '+table)
print('PASS: 20 bảng, mọi bảng có dữ liệu liên kết; FK, khóa ghép, cọc-lượt thuê unique và CHECK sao.')
