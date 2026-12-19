using HeThongTimKiemTro.Services;
namespace HeThongTimKiemTro.Data;
public static class SeedData
{
    public static void Initialize(Database db, bool demo){
        if(!demo || db.One("SELECT maTaiKhoan FROM TaiKhoan")!=null) return;
        db.Tx(()=>{
            foreach(var (id,user,name,role) in new[]{("TENANT","thue","Người thuê demo","NguoiThue"),("OWNER","chutro","Chủ trọ demo","ChuTro"),("ADMIN","admin","Quản trị viên","Admin")})
                db.Exec("INSERT INTO TaiKhoan VALUES(?,?,?,?,?,?,?,?,?)",id,user,PasswordService.Hash("Demo1234!"),name,user+"@demo.vn",null,role,"HoatDong",Database.Now());
            string[] wards=["Hải Châu","Thanh Khê","Sơn Trà","Ngũ Hành Sơn","Liên Chiểu","Cẩm Lệ","Hòa Vang"];
            string[] types=["Phòng trọ","Studio","Căn hộ mini"];
            string[] amenities=["Wi-Fi","Điều hòa","Máy giặt","Bếp riêng","Chỗ để xe","Ban công"];
            string[] assets=["Giường","Tủ quần áo","Điều hòa"];
            for(int i=0;i<wards.Length;i++) db.Exec("INSERT INTO PhuongXa VALUES(?,?)","PX"+i,wards[i]);
            for(int i=0;i<types.Length;i++) db.Exec("INSERT INTO LoaiPhong VALUES(?,?,?)","LP"+i,types[i],"Loại phòng minh họa");
            for(int i=0;i<amenities.Length;i++) db.Exec("INSERT INTO TienIch VALUES(?,?)","TI"+i,amenities[i]);
            for(int i=0;i<assets.Length;i++) db.Exec("INSERT INTO DanhMucVatDung VALUES(?,?,?)","VD"+i,assets[i],"Vật dụng kiểm kê");
            var random=new Random(2026);
            for(int i=0;i<210;i++){
                int ward=i%7,type=random.Next(3),size=random.Next(15,46),count=random.Next(1,7);
                double price=Math.Round((550000+size*65000+type*480000+count*130000+(6-ward)*90000+random.Next(-180000,180001))/10000.0)*10000;
                string id="PT"+i; var now=Database.Now();
                db.Exec("INSERT INTO PhongTro VALUES(?,?,?,?,?,?,?,?,?,?,?,?)",id,"OWNER","LP"+type,"PX"+ward,"Địa chỉ minh họa, "+wards[ward],null,null,price,size,"Trong",now,now);
                for(int a=0;a<count;a++)db.Exec("INSERT INTO PhongTro_TienIch VALUES(?,?)",id,"TI"+a);
                if(i<12){
                    var title=types[type]+" "+(i%3==0?"thoáng sáng":i%3==1?"gần tiện ích":"không gian riêng")+" tại "+wards[ward];
                    db.Exec("INSERT INTO BaiDang VALUES(?,?,?,?,?,?,?,?,?,?,?,?)","BD"+i,"OWNER",i==11?null:"ADMIN",title,"Phòng mẫu có diện tích "+size+" m². Dữ liệu giả lập để học tập, không phải tin cho thuê thật.","HienThi",i==11?"ChoDuyet":"DaDuyet",now,now,i==11?null:now,null,null);
                    db.Exec("INSERT INTO BaiDangChoThue VALUES(?,?)","BD"+i,id);
                    for(int a=0;a<3;a++) db.Exec("INSERT INTO PhongTro_VatDung VALUES(?,?,?,?,?,?,?)",id+"VD"+a,id,"VD"+a,"TS-"+(i+1)+"-"+(a+1),"Tot","Tài sản bàn giao mẫu",now);
                }
            }
            return true;
        });
    }
}
