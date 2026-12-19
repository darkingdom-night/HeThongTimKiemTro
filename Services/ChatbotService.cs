using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using HeThongTimKiemTro.Data;

namespace HeThongTimKiemTro.Services;

public record ChatRequest(string Message, ChatFilters? Context=null);
public record ChatFilters(string? WardId=null,string? TypeId=null,decimal? MaxPrice=null,decimal? MinPrice=null,decimal? Area=null,int? UtilityCount=null,string[]? AmenityIds=null,string? Mode=null);
public record ChatRoom(string Id,string Title,string Address,decimal Price,decimal Area);
public record ChatReply(string Reply,string Intent,double Confidence,ChatRoom[] Rooms,ChatFilters? Context,string[] Suggestions);

public sealed class ChatbotService(Database db,ChatIntentModel model,PriceModel priceModel)
{
    static readonly string[] DefaultSuggestions=["Tìm trọ dưới 3 triệu","Dự đoán giá phòng","Cách đặt cọc"];
    static readonly CultureInfo Vi=CultureInfo.GetCultureInfo("vi-VN");
    static string S(Dictionary<string,object?> r,string k)=>Convert.ToString(r[k])??"";
    static string Norm(string s)=>ChatIntentModel.Normalize(s);
    static string Format(decimal v)=>v.ToString("N0",Vi)+" đ";
    static bool Has(string text,string word)=>Regex.IsMatch(text,@"(?<![a-z0-9])"+Regex.Escape(Norm(word))+@"(?![a-z0-9])");
    static decimal? Number(string value)
    {
        if(Regex.IsMatch(value,@"^\d{1,3}([.,]\d{3})+$"))value=value.Replace(".","").Replace(",","");
        else value=value.Replace(',','.');
        return decimal.TryParse(value,NumberStyles.AllowDecimalPoint,CultureInfo.InvariantCulture,out var result)?result:null;
    }
    static decimal? Money(string number,string unit,string tail="")
    {
        var value=Number(number);if(value is null)return null;
        decimal result=value.Value;
        if(unit is "trieu" or "tr"){
            result*=1000000;
            if(tail.Length>0&&decimal.TryParse(tail,NumberStyles.None,CultureInfo.InvariantCulture,out var digits))result+=digits*(tail.Length==1?100000:tail.Length==2?10000:1000);
        }else if(unit is "k" or "nghin" or "ngan")result*=1000;
        return result is >=10000 and <=1000000000?result:null;
    }
    static (decimal? min,decimal? max) ParseBudget(string text)
    {
        const string n=@"(\d+(?:[.,]\d+)*)";
        const string u=@"(trieu|tr|nghin|ngan|k|vnd|dong|d)";
        var range=Regex.Match(text,@"(?:tu\s+)?"+n+@"\s*(?:"+u+@")?\s*(?:den|toi|-)\s*"+n+@"\s*"+u+@"(?![a-z])");
        if(range.Success){
            var second=range.Groups[4].Value;
            var a=Money(range.Groups[1].Value,range.Groups[2].Success?range.Groups[2].Value:second);
            var b=Money(range.Groups[3].Value,second);
            if(a.HasValue&&b.HasValue)return (Math.Min(a.Value,b.Value),Math.Max(a.Value,b.Value));
        }
        var m=Regex.Match(text,n+@"\s*"+u+@"(\d{1,3})?(?![a-z0-9])");
        if(!m.Success){
            var raw=Regex.Match(text,@"(?:gia|duoi|toi da|ngan sach|tren|toi thieu)\s*"+n+@"(?![a-z0-9])");
            if(raw.Success&&Number(raw.Groups[1].Value) is decimal amount&&amount is >=100000 and <=1000000000)
                return Has(text,"tren")||Has(text,"toi thieu")?(amount,null):(null,amount);
            return (null,null);
        }
        var amount2=Money(m.Groups[1].Value,m.Groups[2].Value,m.Groups[3].Value);
        return Has(text,"tren")||Has(text,"toi thieu")||Has(text,"tu")&&!Has(text,"duoi")?(amount2,null):(null,amount2);
    }
    static decimal? ParseArea(string text)
    {
        var m=Regex.Match(text,@"(\d+(?:[.,]\d+)?)\s*(?:m2|m\s*2|met vuong)(?![a-z0-9])");
        if(!m.Success)m=Regex.Match(text,@"dien tich\s*(\d+(?:[.,]\d+)?)(?![a-z0-9])");
        return m.Success && Number(m.Groups[1].Value) is decimal v && v is >=1 and <=1000?v:null;
    }
    static int? ParseUtilityCount(string text)
    {
        var m=Regex.Match(text,@"(\d{1,2})\s*tien ich");
        return m.Success&&int.TryParse(m.Groups[1].Value,out var v)?v:null;
    }
    static Dictionary<string,object?>? MatchName(List<Dictionary<string,object?>> rows,string label,string text)
        =>rows.OrderByDescending(r=>S(r,label).Length).FirstOrDefault(r=>Has(text,S(r,label)));
    static ChatReply Answer(string reply,ChatIntentModel.Intent predicted,ChatFilters? context=null,ChatRoom[]? rooms=null,string[]? suggestions=null,string? intent=null)
        =>new(reply,intent??predicted.Label,predicted.Confidence,rooms??[],context,suggestions??DefaultSuggestions);

    public ChatReply Message(ChatRequest input)
    {
        if(string.IsNullOrWhiteSpace(input.Message)||input.Message.Length>500)throw new ApiFault(400,"Nhập câu hỏi từ 1 đến 500 ký tự.");
        var text=Norm(input.Message);
        var predicted=model.Classify(input.Message);
        var wards=db.All("SELECT maPhuongXa,tenPhuongXa FROM PhuongXa");
        var types=db.All("SELECT maLoaiPhong,tenLoaiPhong FROM LoaiPhong");
        var amenities=db.All("SELECT maTienIch,tenTienIch FROM TienIch");
        var ward=MatchName(wards,"tenPhuongXa",text);
        var type=MatchName(types,"tenLoaiPhong",text);
        // 'phong tro' is commonly generic: only restrict to that type when requested explicitly.
        var requestedAmenities=amenities.Where(a=>Has(text,S(a,"tenTienIch")) || (Norm(S(a,"tenTienIch"))=="wi-fi"&&Has(text,"wifi"))).Select(a=>S(a,"maTienIch")).ToArray();
        var (low,high)=ParseBudget(text);var area=ParseArea(text);var utilityCount=ParseUtilityCount(text);
        bool hasFilter=ward is not null||type is not null||low.HasValue||high.HasValue||area.HasValue||requestedAmenities.Length>0||utilityCount.HasValue;
        // Exact entity parsing complements the classifier; only search/estimate use these filters.
        string intent=predicted.Label;
        if(intent=="unknown"&&hasFilter)intent="search";
        if(intent=="greeting"&&hasFilter)intent="search";
        if(intent=="search"&&(Has(text,"du doan")||Has(text,"uoc tinh")||Has(text,"du bao")||Has(text,"uoc luong")))intent="estimate";
        if(intent=="unknown"&&(Has(text,"du doan")||Has(text,"uoc tinh")))intent="estimate";
        if(Has(text,"tim lai")||Has(text,"xoa bo loc")){input=input with {Context=null};intent="search";}
        else if(input.Context?.Mode=="estimate"&&hasFilter&&(intent is "search" or "unknown")&&!Has(text,"tim")&&!Has(text,"goi y"))intent="estimate";
        if(intent!="estimate"&&type is not null&&Norm(S(type,"tenLoaiPhong"))=="phong tro"&&!Has(text,"loai phong tro"))type=null;
        if(intent is "search" or "estimate"){
            var prev=input.Context??new ChatFilters();
            string? wardId=ward is null?prev.WardId:S(ward,"maPhuongXa");
            string? typeId=type is null?prev.TypeId:S(type,"maLoaiPhong");
            if(!wards.Any(r=>S(r,"maPhuongXa")==wardId))wardId=null;
            if(!types.Any(r=>S(r,"maLoaiPhong")==typeId))typeId=null;
            var priorAmenityIds=(prev.AmenityIds??[]).Take(30).Where(id=>amenities.Any(a=>S(a,"maTienIch")==id)).Distinct().ToArray();
            var filters=new ChatFilters(wardId,typeId,high??(low.HasValue?null:prev.MaxPrice is >=10000 and <=1000000000?prev.MaxPrice:null),low??(high.HasValue?null:prev.MinPrice is >=10000 and <=1000000000?prev.MinPrice:null),area??(prev.Area is >=1 and <=1000?prev.Area:null),utilityCount??(prev.UtilityCount is >=0 and <=100?prev.UtilityCount:null),requestedAmenities.Length>0?requestedAmenities:priorAmenityIds,intent);
            if(intent=="estimate")return Estimate(filters,predicted);
            return FindRooms(filters,predicted,wards,types,amenities);
        }
        return intent switch{
            "greeting"=>Answer("Chào bạn! Mình là trợ lý DaNangHome. Bạn muốn tìm trọ theo khu vực, giá thuê, tiện ích hay dự đoán giá phòng?",predicted,input.Context),
            "queue"=>Answer("Đăng nhập vai trò Người thuê, vào chi tiết phòng và chọn Tham gia hàng đợi. Trong Quản lý → Hàng đợi, bạn theo dõi lượt và có thể rời hàng. Khi chủ trọ thông báo, bạn mới có thể đặt cọc.",predicted,input.Context,suggestions:["Cách đặt cọc","Tìm phòng còn trống"]),
            "deposit"=>Answer("Đăng nhập Người thuê, tham gia hàng đợi và chờ thông báo từ chủ trọ. Vào Đặt cọc để chọn ngày nhận phòng, xác nhận và thanh toán mô phỏng. Chỉ cọc chưa thanh toán được hủy theo quy trình hiện tại. Website đồ án không thu tiền thật.",predicted,input.Context,suggestions:["Cách vào hàng đợi","Cách bàn giao phòng"]),
            "handover"=>Answer("Khi cọc được xác nhận, chủ trọ lập biên bản nhận/trả phòng và kiểm kê vật dụng trong Quản lý → Lượt thuê. Nếu có hư hỏng khi trả phòng, chủ trọ có thể đề xuất bồi thường; người thuê xem, chấp nhận hoặc tranh chấp đề xuất.",predicted,input.Context,suggestions:["Cách đánh giá phòng","Cách đặt cọc"]),
            "account"=>Answer("Chọn Đăng nhập ở thanh trên. Nếu chưa có tài khoản, chọn Đăng ký và chọn Người thuê hoặc Chủ trọ. Nếu tài khoản bị khóa hoặc quên mật khẩu, liên hệ quản trị viên; phiên bản này chưa tích hợp tự khôi phục mật khẩu.",predicted,input.Context,suggestions:["Cách đăng tin","Cách tìm trọ"]),
            "posting"=>Answer("Đăng nhập Chủ trọ → Quản lý → Phòng trọ → Thêm phòng. Điền thông tin, tiện ích và vật dụng, sau đó đăng tin. Quản trị viên duyệt thì bài mới hiện trên trang tìm phòng.",predicted,input.Context,suggestions:["Cách bàn giao phòng","Cách đặt cọc"]),
            "review"=>Answer("Người thuê có thể đánh giá sau khi lượt thuê đã trả phòng. Vào Quản lý → Lượt thuê → Đánh giá, nhập 1–5 sao và nhận xét. Chỉ được đánh giá lượt thuê của mình.",predicted,input.Context),
            "thanks"=>Answer("Rất vui được hỗ trợ bạn! Nếu cần tìm phòng hoặc tham khảo giá thuê, cứ nhắn mình.",predicted,input.Context),
            _=>Answer("Mình chưa hiểu rõ câu hỏi. Mình hỗ trợ tìm phòng, dự đoán giá, tài khoản, hàng đợi, đặt cọc, bàn giao, đăng tin và đánh giá. Bạn có thể thử một gợi ý bên dưới.",predicted,input.Context)
        };
    }

    private ChatReply Estimate(ChatFilters f,ChatIntentModel.Intent predicted)
    {
        if(f.WardId is null||f.TypeId is null||f.Area is null)
            return Answer("Để dự đoán giá, mình cần khu vực, loại phòng và diện tích. Ví dụ: 'Dự đoán giá studio Hải Châu 25m2, 3 tiện ích'.",predicted,f,suggestions:["Dự đoán giá studio Hải Châu 25m2, 3 tiện ích","Dự đoán giá căn hộ mini Sơn Trà 30m2, 4 tiện ích"],intent:"estimate");
        int utilities=f.UtilityCount??(f.AmenityIds?.Length??0);
        try{
            var result=JsonSerializer.SerializeToElement(priceModel.Predict(new PredictInput(f.WardId,f.TypeId,f.Area.Value,utilities)));
            var ridge=result.GetProperty("linearRegression").GetDecimal();
            var knn=result.GetProperty("knnRegression").GetDecimal();
            return Answer($"Ước tính phòng {f.Area:0.#} m², {utilities} tiện ích:\n• Ridge Regression: {Format(ridge)}/tháng.\n• KNN Regression: {Format(knn)}/tháng.\nĐây là dự đoán từ dữ liệu minh họa, không phải báo giá thực tế.",predicted,f,suggestions:["Tìm phòng dưới 3 triệu","Cách đặt cọc"],intent:"estimate");
        }catch(ApiFault e){return Answer(e.Message,predicted,f,intent:"estimate");}
    }
    private ChatReply FindRooms(ChatFilters f,ChatIntentModel.Intent predicted,List<Dictionary<string,object?>> wards,List<Dictionary<string,object?>> types,List<Dictionary<string,object?>> amenities)
    {
        var sql=@"SELECT p.maPhongTro,p.maPhuongXa,p.maLoaiPhong,p.giaThue,p.dienTich,p.diaChiChiTiet,b.tieuDe
            FROM PhongTro p JOIN BaiDangChoThue bc ON bc.maPhongTro=p.maPhongTro
            JOIN BaiDang b ON b.maBaiDang=bc.maBaiDang
            JOIN TaiKhoan tk ON tk.maTaiKhoan=p.maChuTro
            WHERE b.trangThaiDuyet='DaDuyet' AND b.trangThaiBaiDang='HienThi' AND p.tinhTrangPhong='Trong' AND tk.trangThai='HoatDong'";
        var args=new List<object?>();
        void Filter(string clause,object? value){if(value is not null){sql+=clause;args.Add(value);}}
        Filter(" AND p.maPhuongXa=?",f.WardId);Filter(" AND p.maLoaiPhong=?",f.TypeId);Filter(" AND p.giaThue<=?",f.MaxPrice);Filter(" AND p.giaThue>=?",f.MinPrice);Filter(" AND p.dienTich>=?",f.Area);
        foreach(var id in f.AmenityIds??[]){sql+=" AND EXISTS(SELECT 1 FROM PhongTro_TienIch pt WHERE pt.maPhongTro=p.maPhongTro AND pt.maTienIch=?)";args.Add(id);}
        Filter(" AND (SELECT COUNT(*) FROM PhongTro_TienIch ti WHERE ti.maPhongTro=p.maPhongTro)>=?",f.UtilityCount);
        sql+=" ORDER BY p.giaThue ASC,p.maPhongTro";
        var rows=db.All(sql,args.ToArray()).GroupBy(r=>S(r,"maPhongTro")).Select(g=>g.First()).ToArray();
        var matches=rows.Take(5).Select(r=>new ChatRoom(S(r,"maPhongTro"),S(r,"tieuDe"),S(r,"diaChiChiTiet"),Convert.ToDecimal(r["giaThue"]),Convert.ToDecimal(r["dienTich"]))).ToArray();
        var criteria=new List<string>();
        if(f.WardId!=null)criteria.Add(S(wards.First(r=>S(r,"maPhuongXa")==f.WardId),"tenPhuongXa"));
        if(f.TypeId!=null)criteria.Add(S(types.First(r=>S(r,"maLoaiPhong")==f.TypeId),"tenLoaiPhong"));
        if(f.MinPrice.HasValue)criteria.Add("từ "+Format(f.MinPrice.Value));
        if(f.MaxPrice.HasValue)criteria.Add("tối đa "+Format(f.MaxPrice.Value));
        if(f.Area.HasValue)criteria.Add("từ "+f.Area.Value.ToString("0.#",Vi)+" m²");
        foreach(var id in f.AmenityIds??[])criteria.Add(S(amenities.First(a=>S(a,"maTienIch")==id),"tenTienIch"));
        if(f.UtilityCount.HasValue)criteria.Add("ít nhất "+f.UtilityCount+" tiện ích");
        var desc=criteria.Count>0?" ("+string.Join(", ",criteria)+")":"";
        var reply=matches.Length==0?"Chưa tìm thấy phòng trống phù hợp"+desc+". Bạn có thể tăng ngân sách hoặc chọn khu vực khác.":$"Mình tìm thấy {rows.Length} phòng trống đã duyệt{desc}. "+(rows.Length>5?"Hiển thị 5 phòng giá thấp nhất.":"Bạn có thể xem chi tiết bên dưới.")+" Dữ liệu phòng là minh họa.";
        return Answer(reply,predicted,f,matches,["Dưới 3 triệu","Studio Sơn Trà","Tìm lại phòng trọ"],"search");
    }
}
