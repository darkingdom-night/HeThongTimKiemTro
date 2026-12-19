using HeThongTimKiemTro.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using System.Net.Mail;
namespace HeThongTimKiemTro.Services;

public sealed class ApiFault(int status,string message):Exception(message){public int Status=>status;}
public record Login(string TenDangNhap,string MatKhau);
public record Register(string TenDangNhap,string MatKhau,string HoTen,string Email,string? SoDienThoai,string VaiTro);
public record RoomInput(string MaLoaiPhong,string MaPhuongXa,string DiaChiChiTiet,decimal GiaThue,decimal DienTich,decimal? ViDo,decimal? KinhDo,string[]? TienIch,string? DuongDanAnh);
public record PostInput(string MaPhongTro,string TieuDe,string MoTa);
public record Decision(string TrangThai,string? LyDo);
public record AssetInput(string MaVatDung,string MaDinhDanhTaiSan,string TinhTrang,string? MoTa);
public record DepositInput(string MaHangDoi,DateTime NgayDuKienNhanPhong,string? GhiChu);
public record HandoverItem(string MaPhongTroVatDung,string TinhTrang,string? MoTa,string? DuongDanHinhAnh);
public record HandoverInput(string LoaiBienBan,string? GhiChu,HandoverItem[] ChiTiet);
public record CompensationItem(string MaChiTietBanGiao,int SoLuongHuHong,string MoTaHuHong,decimal ChiPhiBoiThuong,string? DuongDanMinhChung);
public record CompensationInput(string LyDo,CompensationItem[] ChiTiet);
public record ReviewInput(int SoSao,string NoiDung);
public record CatalogInput(string Ten,string? MoTa);
public record PredictInput(string MaPhuongXa,string MaLoaiPhong,decimal DienTich,int SoTienIch);
public static class Api
{
    static string Id(HttpContext c)=>c.User.FindFirstValue(ClaimTypes.NameIdentifier)!;
    static string S(Dictionary<string,object?> r,string k)=>Convert.ToString(r[k])??"";
    static decimal D(Dictionary<string,object?> r,string k)=>Convert.ToDecimal(r[k]);
    static void Need(bool x,string msg,int status=400){if(!x)throw new ApiFault(status,msg);}
    static Dictionary<string,object?> Get(Database db,string sql,params object?[] p)=>db.One(sql,p)??throw new ApiFault(404,"Không tìm thấy dữ liệu.");
    static string Valid(string? x,int max,string label){Need(!string.IsNullOrWhiteSpace(x)&&x.Length<=max,label+" không hợp lệ.");return x!.Trim();}
    static string? Image(string? x){if(string.IsNullOrWhiteSpace(x))return null;Need(x.Length<=500&&Uri.TryCreate(x,UriKind.Absolute,out var uri)&&uri.Scheme=="https","Ảnh phải là URL HTTPS (tối đa 500 ký tự).");return x;}
    static IResult Created(string url,string id)=>Results.Created(url,new{ id });
    static string RoomOwner(Database db,string room)=>S(Get(db,"SELECT maChuTro FROM PhongTro WHERE maPhongTro=?",room),"maChuTro");
    static void Own(Database db,HttpContext c,string room)=>Need(RoomOwner(db,room)==Id(c),"Bạn không sở hữu phòng này.",403);
    static Dictionary<string,object?> Rental(Database db,string id)=>Get(db,@"SELECT l.*,d.maPhongTro,d.maNguoiDatCoc,p.maChuTro FROM LuotThue l JOIN DatCoc d ON l.maDatCoc=d.maDatCoc JOIN PhongTro p ON d.maPhongTro=p.maPhongTro WHERE l.maLuotThue=?",id);
    static Dictionary<string,object?> Deposit(Database db,string id)=>Get(db,@"SELECT d.*,p.maChuTro,p.tinhTrangPhong FROM DatCoc d JOIN PhongTro p ON d.maPhongTro=p.maPhongTro WHERE d.maDatCoc=?",id);
    static Dictionary<string,object?> Queue(Database db,string id)=>Get(db,@"SELECT h.*,p.maChuTro,p.tinhTrangPhong,p.giaThue FROM HangDoi h JOIN PhongTro p ON h.maPhongTro=p.maPhongTro WHERE h.maHangDoi=?",id);
    const string Cards=@"SELECT p.maPhongTro,p.maPhuongXa,p.maLoaiPhong,p.diaChiChiTiet,p.giaThue,p.dienTich,p.tinhTrangPhong,p.viDo,p.kinhDo,x.tenPhuongXa,l.tenLoaiPhong,b.maBaiDang,b.tieuDe,b.moTa,b.trangThaiDuyet,b.trangThaiBaiDang,b.ngayDang,
        (SELECT COUNT(*) FROM PhongTro_TienIch ti WHERE ti.maPhongTro=p.maPhongTro) AS soTienIch, (SELECT MIN(ha.duongDanAnh) FROM HinhAnhPhong ha WHERE ha.maPhongTro=p.maPhongTro AND ha.laAnhDaiDien=1) AS anhDaiDien
        FROM PhongTro p JOIN PhuongXa x ON p.maPhuongXa=x.maPhuongXa JOIN LoaiPhong l ON p.maLoaiPhong=l.maLoaiPhong JOIN BaiDangChoThue bc ON p.maPhongTro=bc.maPhongTro JOIN BaiDang b ON bc.maBaiDang=b.maBaiDang";
    const string Public=" b.trangThaiDuyet='DaDuyet' AND b.trangThaiBaiDang='HienThi' ";
    static object RoomDetail(Database db,string id)
    {
        var room=Get(db,Cards+" WHERE "+Public+" AND p.maPhongTro=? ORDER BY b.ngayDang DESC",id);
        return new{room,images=db.All("SELECT * FROM HinhAnhPhong WHERE maPhongTro=? ORDER BY thuTu",id),amenities=db.All("SELECT t.* FROM TienIch t JOIN PhongTro_TienIch pt ON t.maTienIch=pt.maTienIch WHERE pt.maPhongTro=?",id),reviews=db.All("SELECT dg.soSao,dg.noiDung,dg.ngayDanhGia,t.hoTen FROM DanhGia dg JOIN LuotThue l ON l.maLuotThue=dg.maLuotThue JOIN DatCoc d ON d.maDatCoc=l.maDatCoc JOIN TaiKhoan t ON t.maTaiKhoan=d.maNguoiDatCoc WHERE d.maPhongTro=? AND dg.trangThaiDanhGia='HienThi'",id)};
    }
    public static void Map(WebApplication app)
    {
        var api=app.MapGroup("/api");
        var chat=api.MapGroup("/chatbot").WithTags("Chatbot học máy");
        chat.MapPost("/message",(ChatRequest input,ChatbotService bot)=>bot.Message(input));
        chat.MapGet("/metrics",(ChatIntentModel model)=>model.Metrics());
        var auth=api.MapGroup("/auth").WithTags("Tài khoản");
        auth.MapPost("/register",(Register x,Database db)=>{
            // Đăng ký công khai chỉ tạo tài khoản Người thuê. Tài khoản Chủ trọ do Admin cấp (xem admin.MapPost("/accounts")).
            var user=Valid(x.TenDangNhap,100,"Tên đăng nhập");var pass=Valid(x.MatKhau,128,"Mật khẩu");
            Need(pass.Length>=8,"Mật khẩu ít nhất 8 ký tự.");
            var email=Valid(x.Email,254,"Email"); Need(MailAddress.TryCreate(email,out _),"Email không hợp lệ.");
            string id=Database.Id();db.Exec("INSERT INTO TaiKhoan VALUES(?,?,?,?,?,?,?,?,?)",id,user,PasswordService.Hash(pass),Valid(x.HoTen,150,"Họ tên"),email,x.SoDienThoai,"NguoiThue","HoatDong",Database.Now());
            return Created("/api/auth/me",id);
        });
        auth.MapPost("/login",async (Login x,Database db,HttpContext c)=>{
            var row=db.One("SELECT * FROM TaiKhoan WHERE tenDangNhap=?",x.TenDangNhap??"");
            if(row==null||!PasswordService.Verify(x.MatKhau??"",S(row,"matKhauHash"))||S(row,"trangThai")!="HoatDong")return Results.Json(new{message="Sai thông tin đăng nhập hoặc tài khoản bị khóa."},statusCode:401);
            var identity=new ClaimsIdentity(new[]{new Claim(ClaimTypes.NameIdentifier,S(row,"maTaiKhoan")),new Claim(ClaimTypes.Name,S(row,"hoTen")),new Claim(ClaimTypes.Role,S(row,"vaiTro"))},CookieAuthenticationDefaults.AuthenticationScheme);
            await c.SignInAsync(new ClaimsPrincipal(identity));
            return Results.Ok(new{maTaiKhoan=S(row,"maTaiKhoan"),hoTen=S(row,"hoTen"),vaiTro=S(row,"vaiTro")});
        });
        auth.MapGet("/me",(HttpContext c,Database db)=>Get(db,"SELECT maTaiKhoan,tenDangNhap,hoTen,email,soDienThoai,vaiTro,trangThai FROM TaiKhoan WHERE maTaiKhoan=?",Id(c))).RequireAuthorization();
        auth.MapPost("/logout",async (HttpContext c)=>{await c.SignOutAsync();return Results.NoContent();}).RequireAuthorization();
        api.MapGet("/catalogs",(Database db)=>new{wards=db.All("SELECT * FROM PhuongXa ORDER BY tenPhuongXa"),types=db.All("SELECT * FROM LoaiPhong"),amenities=db.All("SELECT * FROM TienIch"),assets=db.All("SELECT * FROM DanhMucVatDung")}).WithTags("Danh mục");
        var rooms=api.MapGroup("/rooms").WithTags("Tìm phòng");
        rooms.MapGet("/",(Database db,string? q,string? ward,string? type,decimal? min,decimal? max,string? status,string? sort,int? page)=>{
            var list=db.All(Cards+" WHERE "+Public+" ORDER BY b.ngayDang DESC");
            var filtered=list.GroupBy(r=>S(r,"maPhongTro")).Select(g=>g.First()).Where(r=>(string.IsNullOrWhiteSpace(q)||new[]{"tieuDe","diaChiChiTiet","tenPhuongXa"}.Any(k=>S(r,k).Contains(q,StringComparison.OrdinalIgnoreCase)))&&(string.IsNullOrEmpty(ward)||S(r,"maPhuongXa")==ward)&&(string.IsNullOrEmpty(type)||S(r,"maLoaiPhong")==type)&&(!min.HasValue||D(r,"giaThue")>=min.Value)&&(!max.HasValue||D(r,"giaThue")<=max.Value)&&(string.IsNullOrEmpty(status)||S(r,"tinhTrangPhong")==status)).ToList();
            if(sort=="price")filtered=filtered.OrderBy(r=>D(r,"giaThue")).ToList();else if(sort=="area")filtered=filtered.OrderByDescending(r=>D(r,"dienTich")).ToList();
            int p=Math.Clamp(page??1,1,10000);return new{items=filtered.Skip((p-1)*9).Take(9),total=filtered.Count,page=p,pageSize=9};
        });
        rooms.MapGet("/{id}",(string id,Database db)=>RoomDetail(db,id));
        var tenant=api.MapGroup("/tenant").RequireAuthorization(p=>p.RequireRole("NguoiThue")).WithTags("Người thuê");
        tenant.MapGet("/favorites",(Database db,HttpContext c)=>db.All(Cards+" JOIN YeuThich y ON y.maPhongTro=p.maPhongTro WHERE "+Public+" AND y.maTaiKhoan=?",Id(c)));
        tenant.MapPut("/favorites/{id}",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            Get(db,Cards+" WHERE "+Public+" AND p.maPhongTro=?",id);
            if(db.One("SELECT * FROM YeuThich WHERE maTaiKhoan=? AND maPhongTro=?",Id(c),id)==null)db.Exec("INSERT INTO YeuThich VALUES(?,?,?)",Id(c),id,Database.Now());return Results.NoContent();
        }));
        tenant.MapDelete("/favorites/{id}",(string id,Database db,HttpContext c)=>{db.Exec("DELETE FROM YeuThich WHERE maTaiKhoan=? AND maPhongTro=?",Id(c),id);return Results.NoContent();});
        tenant.MapGet("/queue",(Database db,HttpContext c)=>db.All("SELECT h.*,p.diaChiChiTiet,p.giaThue FROM HangDoi h JOIN PhongTro p ON h.maPhongTro=p.maPhongTro WHERE h.maNguoiDangKy=? ORDER BY h.thoiGianDangKy DESC",Id(c)));
        tenant.MapPost("/queue/{room}",(string room,Database db,HttpContext c)=>db.Tx(()=>{
            Get(db,Cards+" WHERE "+Public+" AND p.maPhongTro=?",room);
            Need(db.One("SELECT maHangDoi FROM HangDoi WHERE maPhongTro=? AND maNguoiDangKy=? AND trangThaiHangDoi IN ('DangCho','DaThongBao')",room,Id(c))==null,"Bạn đã có trong hàng đợi.",409);
            int pos=Convert.ToInt32(db.One("SELECT COALESCE(MAX(viTriHangDoi),0) AS v FROM HangDoi WHERE maPhongTro=?",room)!["v"])+1;
            string id=Database.Id();db.Exec("INSERT INTO HangDoi VALUES(?,?,?,?,?,?,?,?)",id,room,Id(c),pos,"DangCho",Database.Now(),null,null);return Created("/api/tenant/queue",id);
        }));
        tenant.MapDelete("/queue/{id}",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            var h=Queue(db,id);Need(S(h,"maNguoiDangKy")==Id(c),"Không có quyền.",403);Need(S(h,"trangThaiHangDoi") is "DangCho" or "DaThongBao","Không thể hủy hàng đợi.");
            db.Exec("UPDATE HangDoi SET trangThaiHangDoi='DaHuy',thoiGianPhanHoi=? WHERE maHangDoi=?",Database.Now(),id);return Results.NoContent();
        }));
        tenant.MapPost("/deposits",(DepositInput x,Database db,HttpContext c)=>db.Tx(()=>{
            var h=Queue(db,x.MaHangDoi);Need(S(h,"maNguoiDangKy")==Id(c),"Không có quyền.",403);Need(S(h,"trangThaiHangDoi")=="DaThongBao"&&S(h,"tinhTrangPhong")=="Trong","Cần được chủ trọ thông báo và phòng còn trống.",409);
            Need(x.NgayDuKienNhanPhong.Date>=DateTime.UtcNow.Date,"Ngày nhận phòng không hợp lệ.");
            var room=S(h,"maPhongTro");Need(db.One("SELECT maDatCoc FROM DatCoc WHERE maPhongTro=? AND trangThaiDatCoc IN ('ChoThanhToan','DaThanhToan','DaXacNhan')",room)==null,"Phòng đã có cọc.",409);
            string id=Database.Id();var now=Database.Now();
            db.Exec("INSERT INTO DatCoc VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?,?)",id,room,Id(c),x.MaHangDoi,D(h,"giaThue"),"ChoThanhToan",now,x.NgayDuKienNhanPhong,x.GhiChu,null,null,null,"MoPhong","ChuaThanhToan",null);
            db.Exec("UPDATE HangDoi SET trangThaiHangDoi='DaDatCoc',thoiGianPhanHoi=? WHERE maHangDoi=?",now,x.MaHangDoi);db.Exec("UPDATE PhongTro SET tinhTrangPhong='GiuCho',ngayCapNhat=? WHERE maPhongTro=?",now,room);
            return Created("/api/tenant/deposits",id);
        }));
        tenant.MapGet("/deposits",(Database db,HttpContext c)=>db.All("SELECT d.*,p.diaChiChiTiet FROM DatCoc d JOIN PhongTro p ON d.maPhongTro=p.maPhongTro WHERE d.maNguoiDatCoc=?",Id(c)));
        tenant.MapPost("/deposits/{id}/pay",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            var d=Deposit(db,id);Need(S(d,"maNguoiDatCoc")==Id(c),"Không có quyền.",403);Need(S(d,"trangThaiDatCoc")=="ChoThanhToan","Cọc không chờ thanh toán.",409);
            db.Exec("UPDATE DatCoc SET trangThaiDatCoc='DaThanhToan',trangThaiThanhToan='DaThanhToan',maGiaoDich=?,thoiGianThanhToan=? WHERE maDatCoc=?","DEMO-"+Database.Id(),Database.Now(),id);return Results.Ok(new{message="Thanh toán giả lập, không thu tiền."});
        }));
        tenant.MapPatch("/deposits/{id}/cancel",(string id,Decision x,Database db,HttpContext c)=>db.Tx(()=>{
            var d=Deposit(db,id);Need(S(d,"maNguoiDatCoc")==Id(c),"Không có quyền.",403);Need(S(d,"trangThaiDatCoc")=="ChoThanhToan","Chỉ hủy cọc chưa thanh toán.");
            db.Exec("UPDATE DatCoc SET trangThaiDatCoc='DaHuy',ngayHuy=?,lyDoHuy=? WHERE maDatCoc=?",Database.Now(),Valid(x.LyDo,500,"Lý do"),id);
            db.Exec("UPDATE PhongTro SET tinhTrangPhong='Trong',ngayCapNhat=? WHERE maPhongTro=?",Database.Now(),S(d,"maPhongTro"));return Results.NoContent();
        }));
        tenant.MapGet("/rentals",(Database db,HttpContext c)=>db.All("SELECT l.*,d.maPhongTro,p.diaChiChiTiet FROM LuotThue l JOIN DatCoc d ON l.maDatCoc=d.maDatCoc JOIN PhongTro p ON d.maPhongTro=p.maPhongTro WHERE d.maNguoiDatCoc=?",Id(c)));
        tenant.MapPost("/rentals/{id}/reviews",(string id,ReviewInput x,Database db,HttpContext c)=>db.Tx(()=>{
            var l=Rental(db,id);Need(S(l,"maNguoiDatCoc")==Id(c),"Không có quyền.",403);Need(S(l,"trangThaiLuotThue")=="DaTraPhong","Chỉ đánh giá sau trả phòng.");
            Need(x.SoSao is >=1 and <=5,"Số sao từ 1 đến 5.");Need(db.One("SELECT maDanhGia FROM DanhGia WHERE maLuotThue=?",id)==null,"Đã đánh giá.",409);
            string key=Database.Id();db.Exec("INSERT INTO DanhGia VALUES(?,?,?,?,?,?,?)",key,id,x.SoSao,Valid(x.NoiDung,1000,"Nội dung"),"HienThi",Database.Now(),Database.Now());return Created("/api/rooms/"+S(l,"maPhongTro"),key);
        }));
        var owner=api.MapGroup("/owner").RequireAuthorization(p=>p.RequireRole("ChuTro")).WithTags("Chủ trọ");
        owner.MapGet("/rooms",(Database db,HttpContext c)=>db.All(@"SELECT p.*,x.tenPhuongXa,l.tenLoaiPhong FROM PhongTro p JOIN PhuongXa x ON p.maPhuongXa=x.maPhuongXa JOIN LoaiPhong l ON p.maLoaiPhong=l.maLoaiPhong WHERE p.maChuTro=? AND (p.maPhongTro NOT LIKE 'PT%' OR EXISTS(SELECT 1 FROM BaiDangChoThue b WHERE b.maPhongTro=p.maPhongTro)) ORDER BY p.ngayTao DESC",Id(c)));
        owner.MapPost("/rooms",(RoomInput x,Database db,HttpContext c)=>db.Tx(()=>SaveRoom(db,c,x,null)));
        owner.MapPut("/rooms/{id}",(string id,RoomInput x,Database db,HttpContext c)=>db.Tx(()=>SaveRoom(db,c,x,id)));
        owner.MapGet("/rooms/{id}",(string id,Database db,HttpContext c)=>{Own(db,c,id);return new{room=Get(db,"SELECT * FROM PhongTro WHERE maPhongTro=?",id),amenities=db.All("SELECT maTienIch FROM PhongTro_TienIch WHERE maPhongTro=?",id),images=db.All("SELECT * FROM HinhAnhPhong WHERE maPhongTro=?",id)};});
        owner.MapDelete("/rooms/{id}",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            Own(db,c,id);
            Need(db.One("SELECT maBaiDang FROM BaiDangChoThue WHERE maPhongTro=?",id)==null && db.One("SELECT maHangDoi FROM HangDoi WHERE maPhongTro=?",id)==null && db.One("SELECT maDatCoc FROM DatCoc WHERE maPhongTro=?",id)==null,"Phòng đã phát sinh bài đăng hoặc lịch sử; hãy gỡ bài thay vì xóa.",409);
            db.Exec("DELETE FROM YeuThich WHERE maPhongTro=?",id);db.Exec("DELETE FROM PhongTro_TienIch WHERE maPhongTro=?",id);db.Exec("DELETE FROM HinhAnhPhong WHERE maPhongTro=?",id);db.Exec("DELETE FROM PhongTro_VatDung WHERE maPhongTro=?",id);db.Exec("DELETE FROM PhongTro WHERE maPhongTro=?",id);
            return Results.NoContent();
        }));
        owner.MapGet("/rooms/{id}/assets",(string id,Database db,HttpContext c)=>{Own(db,c,id);return db.All("SELECT pt.*,dm.tenVatDung FROM PhongTro_VatDung pt JOIN DanhMucVatDung dm ON dm.maVatDung=pt.maVatDung WHERE pt.maPhongTro=?",id);});
        owner.MapPost("/rooms/{id}/assets",(string id,AssetInput x,Database db,HttpContext c)=>db.Tx(()=>{
            Own(db,c,id);Need(S(Get(db,"SELECT tinhTrangPhong FROM PhongTro WHERE maPhongTro=?",id),"tinhTrangPhong")=="Trong","Chỉ thêm vật dụng khi phòng trống.");
            string key=Database.Id();db.Exec("INSERT INTO PhongTro_VatDung VALUES(?,?,?,?,?,?,?)",key,id,x.MaVatDung,Valid(x.MaDinhDanhTaiSan,100,"Mã tài sản"),Valid(x.TinhTrang,100,"Tình trạng"),x.MoTa,Database.Now());return Created("/api/owner/rooms/"+id+"/assets",key);
        }));
        owner.MapGet("/posts",(Database db,HttpContext c)=>db.All(Cards+" WHERE p.maChuTro=?",Id(c)));
        owner.MapPost("/posts",(PostInput x,Database db,HttpContext c)=>db.Tx(()=>{
            Own(db,c,x.MaPhongTro);Need(db.One("SELECT b.maBaiDang FROM BaiDang b JOIN BaiDangChoThue bc ON bc.maBaiDang=b.maBaiDang WHERE bc.maPhongTro=? AND b.trangThaiBaiDang='HienThi' AND b.trangThaiDuyet<>'TuChoi'",x.MaPhongTro)==null,"Phòng đang có bài đăng.",409);
            string id=Database.Id();var now=Database.Now();db.Exec("INSERT INTO BaiDang VALUES(?,?,?,?,?,?,?,?,?,?,?,?)",id,Id(c),null,Valid(x.TieuDe,200,"Tiêu đề"),Valid(x.MoTa,2000,"Mô tả"),"HienThi","ChoDuyet",now,now,null,null,null);db.Exec("INSERT INTO BaiDangChoThue VALUES(?,?)",id,x.MaPhongTro);return Created("/api/owner/posts",id);
        }));
        owner.MapPut("/posts/{id}",(string id,PostInput x,Database db,HttpContext c)=>db.Tx(()=>{
            var b=Get(db,"SELECT b.*,bc.maPhongTro FROM BaiDang b JOIN BaiDangChoThue bc ON b.maBaiDang=bc.maBaiDang WHERE b.maBaiDang=?",id);
            Need(S(b,"maNguoiDang")==Id(c)&&S(b,"maPhongTro")==x.MaPhongTro,"Không có quyền hoặc sai phòng.",403);
            Need(S(b,"trangThaiBaiDang")=="HienThi","Không sửa bài đã gỡ.");
            db.Exec("UPDATE BaiDang SET tieuDe=?,moTa=?,trangThaiDuyet='ChoDuyet',maNguoiDuyet=NULL,ngayDuyet=NULL,lyDoTuChoi=NULL,ngayCapNhat=? WHERE maBaiDang=?",Valid(x.TieuDe,200,"Tiêu đề"),Valid(x.MoTa,2000,"Mô tả"),Database.Now(),id);
            return Results.NoContent();
        }));
        owner.MapDelete("/posts/{id}",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            var b=Get(db,"SELECT * FROM BaiDang WHERE maBaiDang=?",id);Need(S(b,"maNguoiDang")==Id(c),"Không có quyền.",403);
            db.Exec("UPDATE BaiDang SET trangThaiBaiDang='DaXoa',lyDoXoa='Chu tro go tin',ngayCapNhat=? WHERE maBaiDang=?",Database.Now(),id);return Results.NoContent();
        }));
        owner.MapGet("/queue",(Database db,HttpContext c)=>db.All("SELECT h.*,p.diaChiChiTiet,t.hoTen FROM HangDoi h JOIN PhongTro p ON h.maPhongTro=p.maPhongTro JOIN TaiKhoan t ON h.maNguoiDangKy=t.maTaiKhoan WHERE p.maChuTro=? ORDER BY h.maPhongTro,h.viTriHangDoi",Id(c)));
        owner.MapPatch("/queue/{id}/notify",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            var h=Queue(db,id);Need(S(h,"maChuTro")==Id(c),"Không có quyền.",403);Need(S(h,"trangThaiHangDoi")=="DangCho"&&S(h,"tinhTrangPhong")=="Trong","Phòng không trống hoặc hàng đợi không hợp lệ.");
            var room=S(h,"maPhongTro");var first=Get(db,"SELECT maHangDoi FROM HangDoi WHERE maPhongTro=? AND trangThaiHangDoi IN ('DangCho','DaThongBao') ORDER BY viTriHangDoi",room);
            Need(S(first,"maHangDoi")==id,"Cần xử lý người đứng đầu hàng đợi.",409);
            db.Exec("UPDATE HangDoi SET trangThaiHangDoi='DaThongBao',thoiGianThongBao=? WHERE maHangDoi=?",Database.Now(),id);return Results.NoContent();
        }));
        owner.MapGet("/deposits",(Database db,HttpContext c)=>db.All("SELECT d.*,p.diaChiChiTiet,t.hoTen FROM DatCoc d JOIN PhongTro p ON p.maPhongTro=d.maPhongTro JOIN TaiKhoan t ON t.maTaiKhoan=d.maNguoiDatCoc WHERE p.maChuTro=?",Id(c)));
        owner.MapPost("/deposits/{id}/confirm",(string id,Database db,HttpContext c)=>db.Tx(()=>{
            var d=Deposit(db,id);Need(S(d,"maChuTro")==Id(c),"Không có quyền.",403);Need(S(d,"trangThaiDatCoc")=="DaThanhToan","Chỉ xác nhận cọc đã thanh toán.",409);
            string key=Database.Id();db.Exec("UPDATE DatCoc SET trangThaiDatCoc='DaXacNhan' WHERE maDatCoc=?",id);
            db.Exec("INSERT INTO LuotThue VALUES(?,?,?,?,?,?,?,?)",key,id,"ChoNhanPhong",d["ngayDuKienNhanPhong"],null,null,null,null);
            return Created("/api/owner/rentals",key);
        }));
        owner.MapGet("/rentals",(Database db,HttpContext c)=>db.All("SELECT l.*,d.maPhongTro,p.diaChiChiTiet,t.hoTen FROM LuotThue l JOIN DatCoc d ON d.maDatCoc=l.maDatCoc JOIN PhongTro p ON p.maPhongTro=d.maPhongTro JOIN TaiKhoan t ON t.maTaiKhoan=d.maNguoiDatCoc WHERE p.maChuTro=?",Id(c)));
        owner.MapPost("/rentals/{id}/handover",(string id,HandoverInput x,Database db,HttpContext c)=>db.Tx(()=>Handover(db,c,id,x)));
        owner.MapPost("/rentals/{id}/compensations",(string id,CompensationInput x,Database db,HttpContext c)=>db.Tx(()=>Compensate(db,c,id,x)));
        var shared=api.MapGroup("/rentals").RequireAuthorization().WithTags("Bàn giao & bồi thường");
        shared.MapGet("/{id}/handover",(string id,Database db,HttpContext c)=>{
            var l=Rental(db,id);Need(S(l,"maChuTro")==Id(c)||S(l,"maNguoiDatCoc")==Id(c)||c.User.IsInRole("Admin"),"Không có quyền.",403);
            return new{forms=db.All("SELECT * FROM BienBanBanGiao WHERE maLuotThue=?",id),items=db.All("SELECT ct.*,b.loaiBienBan,v.maDinhDanhTaiSan FROM ChiTietBanGiao ct JOIN BienBanBanGiao b ON b.maBienBan=ct.maBienBan JOIN PhongTro_VatDung v ON ct.maPhongTroVatDung=v.maPhongTroVatDung WHERE b.maLuotThue=?",id)};
        });
        shared.MapGet("/{id}/compensations",(string id,Database db,HttpContext c)=>{
            var l=Rental(db,id);Need(S(l,"maChuTro")==Id(c)||S(l,"maNguoiDatCoc")==Id(c)||c.User.IsInRole("Admin"),"Không có quyền.",403);
            return new{forms=db.All("SELECT * FROM BoiThuong WHERE maLuotThue=?",id),items=db.All("SELECT ct.* FROM ChiTietBoiThuong ct JOIN BoiThuong b ON ct.maBoiThuong=b.maBoiThuong WHERE b.maLuotThue=?",id)};
        });
        tenant.MapPatch("/compensations/{id}",(string id,Decision x,Database db,HttpContext c)=>db.Tx(()=>{
            var b=Get(db,"SELECT * FROM BoiThuong WHERE maBoiThuong=?",id);var l=Rental(db,S(b,"maLuotThue"));Need(S(l,"maNguoiDatCoc")==Id(c),"Không có quyền.",403);
            Need(S(b,"trangThai")=="ChoPhanHoi"&&(x.TrangThai is "ChapNhan" or "TranhChap"),"Phản hồi không hợp lệ.");
            db.Exec("UPDATE BoiThuong SET trangThai=?,tongTienChapNhan=?,ghiChu=? WHERE maBoiThuong=?",x.TrangThai,x.TrangThai=="ChapNhan"?(decimal?)D(b,"tongTienDeXuat"):null,x.LyDo,id);return Results.NoContent();
        }));
        var admin=api.MapGroup("/admin").RequireAuthorization(p=>p.RequireRole("Admin")).WithTags("Quản trị");
        admin.MapGet("/posts",(Database db)=>db.All(Cards+" ORDER BY b.ngayDang DESC"));
        admin.MapPatch("/posts/{id}",(string id,Decision x,Database db,HttpContext c)=>db.Tx(()=>{
            var b=Get(db,"SELECT * FROM BaiDang WHERE maBaiDang=?",id);Need(S(b,"trangThaiDuyet")=="ChoDuyet"&&S(b,"trangThaiBaiDang")=="HienThi","Bài không chờ duyệt.");
            Need(x.TrangThai is "DaDuyet" or "TuChoi","Trạng thái không hợp lệ.");
            db.Exec("UPDATE BaiDang SET trangThaiDuyet=?,maNguoiDuyet=?,ngayDuyet=?,ngayCapNhat=?,lyDoTuChoi=? WHERE maBaiDang=?",x.TrangThai,Id(c),Database.Now(),Database.Now(),x.TrangThai=="TuChoi"?Valid(x.LyDo,500,"Lý do từ chối"):null,id);return Results.NoContent();
        }));
        admin.MapGet("/accounts",(Database db)=>db.All("SELECT maTaiKhoan,tenDangNhap,hoTen,email,vaiTro,trangThai,ngayTao FROM TaiKhoan"));
        admin.MapPost("/accounts",(Register x,Database db)=>{
            // Admin cấp tài khoản Chủ trọ (hoặc Người thuê) trực tiếp — chủ trọ không tự đăng ký.
            var user=Valid(x.TenDangNhap,100,"Tên đăng nhập");var pass=Valid(x.MatKhau,128,"Mật khẩu");
            Need(pass.Length>=8,"Mật khẩu ít nhất 8 ký tự.");Need(x.VaiTro is "ChuTro" or "NguoiThue","Vai trò không hợp lệ.");
            Need(db.One("SELECT maTaiKhoan FROM TaiKhoan WHERE tenDangNhap=?",user)==null,"Tên đăng nhập đã tồn tại.");
            var email=Valid(x.Email,254,"Email"); Need(MailAddress.TryCreate(email,out _),"Email không hợp lệ.");
            string id=Database.Id();db.Exec("INSERT INTO TaiKhoan VALUES(?,?,?,?,?,?,?,?,?)",id,user,PasswordService.Hash(pass),Valid(x.HoTen,150,"Họ tên"),email,x.SoDienThoai,x.VaiTro,"HoatDong",Database.Now());
            return Created("/api/admin/accounts",id);
        });
        admin.MapPatch("/accounts/{id}",(string id,Decision x,Database db,HttpContext c)=>db.Tx(()=>{
            Need(id!=Id(c),"Không khóa chính mình.");Need(x.TrangThai is "HoatDong" or "BiKhoa","Trạng thái không hợp lệ.");
            Get(db,"SELECT maTaiKhoan FROM TaiKhoan WHERE maTaiKhoan=?",id);db.Exec("UPDATE TaiKhoan SET trangThai=? WHERE maTaiKhoan=?",x.TrangThai,id);return Results.NoContent();
        }));
        admin.MapGet("/stats",(Database db)=>new{accounts=db.One("SELECT COUNT(*) AS total FROM TaiKhoan"),rooms=db.One("SELECT COUNT(*) AS total FROM PhongTro"),posts=db.All("SELECT trangThaiDuyet,COUNT(*) AS total FROM BaiDang GROUP BY trangThaiDuyet"),rentals=db.All("SELECT trangThaiLuotThue,COUNT(*) AS total FROM LuotThue GROUP BY trangThaiLuotThue"),deposits=db.All("SELECT trangThaiDatCoc,COUNT(*) AS total FROM DatCoc GROUP BY trangThaiDatCoc")});
        admin.MapPost("/catalogs/{kind}",(string kind,CatalogInput x,Database db)=>{
            var id=Database.Id();var name=Valid(x.Ten,100,"Tên danh mục");
            switch(kind){case "wards":db.Exec("INSERT INTO PhuongXa VALUES(?,?)",id,name);break;case "types":db.Exec("INSERT INTO LoaiPhong VALUES(?,?,?)",id,name,x.MoTa);break;case "amenities":db.Exec("INSERT INTO TienIch VALUES(?,?)",id,name);break;case "assets":db.Exec("INSERT INTO DanhMucVatDung VALUES(?,?,?)",id,name,x.MoTa);break;default:throw new ApiFault(404,"Danh mục không tồn tại.");}return Created("/api/catalogs",id);
        });
        admin.MapGet("/reviews",(Database db)=>db.All("SELECT * FROM DanhGia"));
        admin.MapPatch("/reviews/{id}",(string id,Decision x,Database db)=>{Need(x.TrangThai is "HienThi" or "An","Trạng thái không hợp lệ.");Get(db,"SELECT * FROM DanhGia WHERE maDanhGia=?",id);db.Exec("UPDATE DanhGia SET trangThaiDanhGia=?,ngayCapNhat=? WHERE maDanhGia=?",x.TrangThai,Database.Now(),id);return Results.NoContent();});
        var ml=api.MapGroup("/ml").WithTags("Machine Learning");
        ml.MapGet("/metrics",(PriceModel model)=>model.Metrics());
        ml.MapPost("/predict",(PredictInput x,PriceModel model)=>model.Predict(x));
        ml.MapPost("/train",(PriceModel model)=>model.Train()).RequireAuthorization(p=>p.RequireRole("Admin"));
    }
    static IResult SaveRoom(Database db,HttpContext c,RoomInput x,string? id){
        Need(x.GiaThue is >0 and <=1000000000&&x.DienTich is >0 and <=1000,"Giá hoặc diện tích không hợp lệ.");Need((x.ViDo is null or >=-90 and <=90)&&(x.KinhDo is null or >=-180 and <=180),"Tọa độ không hợp lệ.");
        var addr=Valid(x.DiaChiChiTiet,300,"Địa chỉ");var image=Image(x.DuongDanAnh);var now=Database.Now();bool create=id==null;id??=Database.Id();
        if(create)db.Exec("INSERT INTO PhongTro VALUES(?,?,?,?,?,?,?,?,?,?,?,?)",id,Id(c),x.MaLoaiPhong,x.MaPhuongXa,addr,x.ViDo,x.KinhDo,x.GiaThue,x.DienTich,"Trong",now,now);
        else{Own(db,c,id);Need(S(Get(db,"SELECT tinhTrangPhong FROM PhongTro WHERE maPhongTro=?",id),"tinhTrangPhong")=="Trong","Chỉ sửa phòng trống.");db.Exec("UPDATE PhongTro SET maLoaiPhong=?,maPhuongXa=?,diaChiChiTiet=?,viDo=?,kinhDo=?,giaThue=?,dienTich=?,ngayCapNhat=? WHERE maPhongTro=?",x.MaLoaiPhong,x.MaPhuongXa,addr,x.ViDo,x.KinhDo,x.GiaThue,x.DienTich,now,id);}
        db.Exec("DELETE FROM PhongTro_TienIch WHERE maPhongTro=?",id);
        foreach(var amenity in (x.TienIch??[]).Distinct())db.Exec("INSERT INTO PhongTro_TienIch VALUES(?,?)",id,amenity);
        db.Exec("DELETE FROM HinhAnhPhong WHERE maPhongTro=?",id);if(image!=null)db.Exec("INSERT INTO HinhAnhPhong VALUES(?,?,?,?,?)",Database.Id(),id,image,true,1);
        return create?Created("/api/owner/rooms",id):Results.Ok(new{id});
    }
    static IResult Handover(Database db,HttpContext c,string id,HandoverInput x){
        var l=Rental(db,id);Need(S(l,"maChuTro")==Id(c),"Không có quyền.",403);var room=S(l,"maPhongTro");
        Need((x.LoaiBienBan=="NhanPhong"&&S(l,"trangThaiLuotThue")=="ChoNhanPhong")||(x.LoaiBienBan=="TraPhong"&&S(l,"trangThaiLuotThue")=="DangThue"),"Luồng bàn giao không hợp lệ.",409);
        var assets=db.All("SELECT maPhongTroVatDung FROM PhongTro_VatDung WHERE maPhongTro=?",room).Select(r=>S(r,"maPhongTroVatDung")).ToHashSet();
        Need(x.ChiTiet!=null&&x.ChiTiet.Length==assets.Count&&x.ChiTiet.Select(a=>a.MaPhongTroVatDung).ToHashSet().SetEquals(assets),"Phải kiểm kê đúng toàn bộ vật dụng của phòng.");
        var key=Database.Id();var now=Database.Now();db.Exec("INSERT INTO BienBanBanGiao VALUES(?,?,?,?,?,?)",key,id,Id(c),x.LoaiBienBan,now,x.GhiChu);
        foreach(var item in x.ChiTiet!){var state=Valid(item.TinhTrang,100,"Tình trạng");db.Exec("INSERT INTO ChiTietBanGiao VALUES(?,?,?,?,?,?,?)",Database.Id(),key,item.MaPhongTroVatDung,state,item.MoTa,Image(item.DuongDanHinhAnh),null);db.Exec("UPDATE PhongTro_VatDung SET tinhTrangHienTai=? WHERE maPhongTroVatDung=?",state,item.MaPhongTroVatDung);}
        if(x.LoaiBienBan=="NhanPhong"){db.Exec("UPDATE LuotThue SET trangThaiLuotThue='DangThue',ngayNhanPhong=? WHERE maLuotThue=?",now,id);db.Exec("UPDATE PhongTro SET tinhTrangPhong='DangThue',ngayCapNhat=? WHERE maPhongTro=?",now,room);}
        else{db.Exec("UPDATE LuotThue SET trangThaiLuotThue='DaTraPhong',ngayTraPhong=? WHERE maLuotThue=?",now,id);db.Exec("UPDATE DatCoc SET trangThaiDatCoc='HoanTat' WHERE maDatCoc=?",S(l,"maDatCoc"));db.Exec("UPDATE PhongTro SET tinhTrangPhong='Trong',ngayCapNhat=? WHERE maPhongTro=?",now,room);}
        return Created("/api/rentals/"+id+"/handover",key);
    }
    static IResult Compensate(Database db,HttpContext c,string id,CompensationInput x){
        var l=Rental(db,id);Need(S(l,"maChuTro")==Id(c),"Không có quyền.",403);Need(S(l,"trangThaiLuotThue")=="DaTraPhong","Chỉ đề xuất sau trả phòng.");Need(x.ChiTiet!=null&&x.ChiTiet.Length>0,"Cần chi tiết hư hỏng.");
        Need(x.ChiTiet!.Select(i=>i.MaChiTietBanGiao).Distinct().Count()==x.ChiTiet.Length,"Không trùng chứng cứ.");
        foreach(var i in x.ChiTiet){Get(db,"SELECT ct.maChiTietBanGiao FROM ChiTietBanGiao ct JOIN BienBanBanGiao b ON b.maBienBan=ct.maBienBan WHERE ct.maChiTietBanGiao=? AND b.maLuotThue=? AND b.loaiBienBan='TraPhong' AND ct.tinhTrang<>'Tot'",i.MaChiTietBanGiao,id);Need(i.SoLuongHuHong>0&&i.ChiPhiBoiThuong is >=0 and <=100000000,"Chi phí hoặc số lượng không hợp lệ.");Need(db.One("SELECT maChiTietBoiThuong FROM ChiTietBoiThuong WHERE maChiTietBanGiao=?",i.MaChiTietBanGiao)==null,"Chứng cứ đã được dùng.",409);}
        var key=Database.Id();db.Exec("INSERT INTO BoiThuong VALUES(?,?,?,?,?,?,?,?,?)",key,id,Id(c),Database.Now(),Valid(x.LyDo,1000,"Lý do"),x.ChiTiet.Sum(i=>i.ChiPhiBoiThuong),null,"ChoPhanHoi",null);
        foreach(var i in x.ChiTiet)db.Exec("INSERT INTO ChiTietBoiThuong VALUES(?,?,?,?,?,?,?)",Database.Id(),key,i.MaChiTietBanGiao,i.SoLuongHuHong,Valid(i.MoTaHuHong,1000,"Mô tả"),i.ChiPhiBoiThuong,Image(i.DuongDanMinhChung));
        return Created("/api/rentals/"+id+"/compensations",key);
    }
}
