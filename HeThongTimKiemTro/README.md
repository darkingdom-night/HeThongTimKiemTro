# DaNangHome — Hệ thống tìm & quản lý thuê phòng trọ Đà Nẵng

Đồ án học phần, xây dựng website tìm phòng trọ, quản lý cho thuê và chatbot tư vấn bằng học máy. Hệ thống dùng ASP.NET Core Minimal API (.NET 10), lưu dữ liệu bằng SQLite (mặc định) hoặc SQL Server/LocalDB theo cấu hình, frontend HTML/CSS/JavaScript thuần (fetch API) độc lập khỏi MVC View, kèm hai mô hình học máy: dự đoán giá thuê (Ridge Regression + KNN) và chatbot phân loại ý định (Naive Bayes).

## Mục lục
1. [Tổng quan](#1-tổng-quan)
2. [Công nghệ và kiến trúc](#2-công-nghệ-và-kiến-trúc)
3. [Chức năng](#3-chức-năng)
4. [Cài đặt và khởi chạy](#4-cài-đặt-và-khởi-chạy)
5. [Tài khoản và phân quyền](#5-tài-khoản-và-phân-quyền)
6. [Quy trình sử dụng](#6-quy-trình-sử-dụng)
7. [Hai mô hình học máy](#7-hai-mô-hình-học-máy)
8. [Dữ liệu và lược đồ CSDL](#8-dữ-liệu-và-lược-đồ-csdl)
9. [Cấu trúc mã nguồn](#9-cấu-trúc-mã-nguồn)
10. [Các đường dẫn chính](#10-các-đường-dẫn-chính)
11. [SQL Server và triển khai](#11-sql-server-và-triển-khai)
12. [Xử lý sự cố thường gặp](#12-xử-lý-sự-cố-thường-gặp)
13. [Phạm vi hiện tại và tài liệu liên quan](#13-phạm-vi-hiện-tại-và-tài-liệu-liên-quan)

## 1. Tổng quan
Hệ thống phục vụ ba nhóm người dùng:

- **Người thuê**: tìm phòng theo khu vực / giá / loại phòng, lưu yêu thích, đăng ký hàng đợi, đặt cọc, theo dõi lượt thuê, xem biên bản bàn giao, phản hồi đề xuất bồi thường, đánh giá sau khi trả phòng, và trò chuyện với chatbot tư vấn.
- **Chủ trọ**: đăng phòng, quản lý vật dụng/tài sản từng phòng, đăng tin cho thuê (chờ Admin duyệt), xử lý hàng đợi và đặt cọc, lập biên bản nhận/trả phòng, đề xuất bồi thường hư hỏng.
- **Admin**: duyệt/từ chối bài đăng, cấp tài khoản chủ trọ, khóa/mở khóa tài khoản, quản lý danh mục (phường/xã, loại phòng, tiện ích, vật dụng), ẩn/hiện đánh giá, xem thống kê và huấn luyện lại mô hình dự đoán giá.

SQLite là nơi lưu trữ mặc định của phiên bản này — không cần cài SQL Server để chạy thử.

## 2. Công nghệ và kiến trúc
| Thành phần | Công nghệ / vai trò |
|---|---|
| Nền tảng | C#, ASP.NET Core Minimal API, net10.0 |
| Giao diện | HTML/CSS/JavaScript thuần (SPA tại `wwwroot/`), fetch API, không dùng framework frontend |
| Lưu trữ | SQLite (mặc định) hoặc SQL Server/LocalDB qua ADO.NET tham số hóa (`Microsoft.Data.Sqlite`, `Microsoft.Data.SqlClient`) |
| Xác thực | Cookie Authentication, vai trò `NguoiThue` / `ChuTro` / `Admin`, băm mật khẩu bằng `PasswordService` |
| Tài liệu API | Swagger / Swashbuckle, chỉ Admin được xem (`/swagger`) |
| Học máy giá thuê | Ridge Regression (gradient descent, L2) + KNN Regression (k = 5), huấn luyện từ dữ liệu `PhongTro` thật trong DB |
| Chatbot tư vấn | Phân loại ý định bằng Naive Bayes, huấn luyện từ `Data/chat-intents.json` |
| MVC gốc | `HomeController` và Razor Views giữ lại để tương thích khung project ban đầu; route mặc định chuyển hướng ra `index.html` |

Mọi API thay đổi dữ liệu đều được kiểm tra tại máy chủ (độ dài, định dạng, quyền sở hữu, trạng thái hợp lệ trước khi chuyển bước); các thao tác nhiều bảng dùng transaction (`Database.Tx`).

## 3. Chức năng

### Người thuê
| Nhóm | Chức năng |
|---|---|
| Tìm phòng | Tìm theo từ khóa, phường/xã, loại phòng, giá tối đa, trạng thái, sắp xếp theo giá/diện tích |
| Chi tiết | Ảnh, mô tả, tiện ích, đánh giá của người thuê trước |
| Yêu thích | Lưu / bỏ lưu phòng quan tâm |
| Hàng đợi | Đăng ký giữ chỗ khi phòng đang được thuê, theo dõi vị trí hàng đợi, rời hàng đợi |
| Đặt cọc | Tạo đặt cọc khi được thông báo còn chỗ, thanh toán mô phỏng (demo, không chuyển tiền thật), hủy đặt cọc |
| Lượt thuê | Xem biên bản nhận/trả phòng, phản hồi đề xuất bồi thường (chấp nhận/tranh chấp), đánh giá sau khi trả phòng |
| Chatbot | Hỏi về khu vực, mức giá, loại phòng; bot gợi ý phòng phù hợp kèm nút xem chi tiết |

### Chủ trọ (tài khoản do Admin cấp, không tự đăng ký)
| Nhóm | Chức năng |
|---|---|
| Phòng trọ | Thêm/sửa/xóa phòng, gắn tiện ích, quản lý vật dụng/tài sản kèm mã định danh |
| Bài đăng | Đăng tin cho thuê (gửi Admin duyệt), sửa và gửi duyệt lại, gỡ tin |
| Hàng đợi | Xem danh sách chờ theo phòng, thông báo khi có chỗ trống |
| Đặt cọc | Xem đặt cọc đã thanh toán, xác nhận và tạo lượt thuê |
| Lượt thuê | Lập biên bản nhận phòng / trả phòng theo từng vật dụng, đề xuất bồi thường dựa trên biên bản trả |

### Admin
| Nhóm | Chức năng |
|---|---|
| Tài khoản | **Cấp tài khoản Chủ trọ** (hoặc Người thuê) trực tiếp, khóa/mở khóa tài khoản |
| Bài đăng | Duyệt / từ chối (kèm lý do) các tin đang chờ duyệt |
| Danh mục | Thêm phường/xã, loại phòng, tiện ích, vật dụng |
| Đánh giá | Ẩn/hiện đánh giá không phù hợp |
| Thống kê | Số tài khoản, số phòng, phân bố bài đăng / lượt thuê / đặt cọc theo trạng thái |
| Học máy | Xem MAE / RMSE / R² của hai mô hình, huấn luyện lại sau khi dữ liệu thay đổi |

## 4. Cài đặt và khởi chạy

### Yêu cầu
- .NET 10 SDK.
- Visual Studio (khuyến nghị) hoặc VS Code có công cụ C#.
- Không cần Node.js, SQL Server hoặc Python để chạy bản demo (SQLite tự tạo file DB).

### Chạy bằng Visual Studio
1. Mở `HeThongTimKiemTro/HeThongTimKiemTro.slnx`.
2. Restore NuGet (Build → Rebuild Solution).
3. Chọn profile **http**, nhấn F5 hoặc Ctrl+F5.
4. Trình duyệt tự mở `http://localhost:5106`. Tài liệu REST API (chỉ Admin): `http://localhost:5106/swagger/index.html`.

### Chạy bằng dòng lệnh
```powershell
dotnet restore .\HeThongTimKiemTro\HeThongTimKiemTro.csproj
dotnet run --project .\HeThongTimKiemTro\HeThongTimKiemTro.csproj --launch-profile http
```
Mở `http://localhost:5106`. Dừng bằng `Ctrl+C`. Sau khi sửa mã nguồn C#, khởi động lại ứng dụng để nạp bản mới.

### Chạy bằng HTTPS
```powershell
dotnet dev-certs https --trust
dotnet run --project .\HeThongTimKiemTro\HeThongTimKiemTro.csproj --launch-profile https
```
Profile này dùng `https://localhost:7217` và `http://localhost:5106` (xem `Properties/launchSettings.json`).

SQLite tự tạo file `hethongtimkiemtro.db` tại thư mục chạy ứng dụng theo `appsettings.json` (`ConnectionStrings:SQLite`).

## 5. Tài khoản và phân quyền

### Tạo tài khoản
- **Người thuê**: tự đăng ký tại trang **Đăng ký**. Vai trò luôn là `NguoiThue`, kể cả khi dữ liệu gửi lên khác đi — máy chủ ép cứng giá trị này tại `POST /api/auth/register`.
- **Chủ trọ**: **không tự đăng ký được**. Admin cấp trực tiếp tại **Quản lý → Tài khoản → "+ Cấp tài khoản chủ trọ"** (`POST /api/admin/accounts`), nhập sẵn tên đăng nhập, mật khẩu tạm, họ tên, email, điện thoại.
- **Admin**: không có giao diện tự tạo; được seed sẵn trong dữ liệu demo hoặc tạo trực tiếp trong CSDL khi triển khai thật.

### Phân quyền
| Đối tượng | Quyền truy cập |
|---|---|
| Chưa đăng nhập | Xem danh sách phòng, chi tiết phòng, dùng chatbot ở chế độ gợi ý công khai |
| Người thuê | Yêu thích, hàng đợi, đặt cọc, lượt thuê, đánh giá, phản hồi bồi thường của chính mình |
| Chủ trọ | Quản lý phòng/bài đăng/hàng đợi/đặt cọc/lượt thuê thuộc sở hữu của mình (kiểm tra `maChuTro` ở mọi thao tác) |
| Admin | Duyệt bài, quản lý tài khoản, danh mục, đánh giá, thống kê, huấn luyện lại mô hình giá |

### Cơ chế xác thực
- Mật khẩu được băm bằng `PasswordService`, không lưu mật khẩu gốc.
- Cookie đăng nhập `HeThongTimKiemTro.Auth`: `HttpOnly`, `SameSite=Strict`, hết hạn sau 8 giờ.
- Mỗi yêu cầu được xác thực lại trạng thái tài khoản (`OnValidatePrincipal`): tài khoản bị khóa hoặc đổi vai trò sẽ bị đăng xuất ngay ở lượt truy cập kế tiếp.
- Các yêu cầu ghi dữ liệu (POST/PUT/PATCH/DELETE) tới `/api` bị chặn nếu header `Origin` khác nguồn với server.
- `/swagger` chỉ Admin truy cập được; chưa đăng nhập trả 401, sai vai trò trả 403.

### Tài khoản demo
| Tên đăng nhập | Mật khẩu | Vai trò |
|---|---|---|
| thue | Demo1234! | Người thuê |
| chutro | Demo1234! | Chủ trọ |
| admin | Demo1234! | Quản trị |

Chỉ seed khi `SeedDemo=true` trong `appsettings.json` và bảng `TaiKhoan` đang trống. **Không hiển thị bảng này trên giao diện công khai và không triển khai thật với mật khẩu demo** — đổi mật khẩu hoặc tắt `SeedDemo` trước khi dùng dữ liệu thật.

## 6. Quy trình sử dụng

### Thuê trọ trọn vòng
1. **Chủ trọ**: *Phòng trọ* → Thêm phòng, thêm vật dụng → *Đăng tin*.
2. **Admin**: *Duyệt bài* → Duyệt.
3. **Người thuê**: *Tìm phòng* → *Chi tiết* → Lưu yêu thích / Đăng ký hàng đợi.
4. **Chủ trọ**: *Hàng đợi* → Thông báo người đầu tiên khi phòng trống.
5. **Người thuê**: *Hàng đợi* → *Đặt cọc* → chọn ngày nhận phòng → *Thanh toán demo*.
6. **Chủ trọ**: *Đặt cọc* → Xác nhận và tạo lượt thuê.
7. **Chủ trọ**: *Lượt thuê* → Lập biên bản nhận phòng (kiểm kê toàn bộ vật dụng) → sau khi ở, lập biên bản trả phòng, đánh dấu vật dụng hư hỏng nếu có.
8. **Chủ trọ**: Đề xuất bồi thường dựa trên biên bản trả → **Người thuê**: *Lượt thuê* → *Bồi thường* → Chấp nhận hoặc Tranh chấp.
9. **Người thuê**: Đánh giá phòng sau khi trả phòng.
10. **Admin**: xem thống kê, duyệt/ẩn đánh giá, khóa tài khoản vi phạm, thêm danh mục khi cần.

### Chatbot tư vấn
Mở biểu tượng **Chatbot** ở góc dưới màn hình hoặc nút **Chatbot** trên thanh menu. Gõ câu hỏi tự nhiên (ví dụ: "trọ Sơn Trà dưới 3 triệu") — bot phân loại ý định bằng Naive Bayes rồi truy vấn phòng phù hợp, trả về danh sách kèm giá và nút xem chi tiết.

## 7. Hai mô hình học máy

### Dự đoán giá thuê (`Services/PriceModel.cs`)
- **Ridge Regression** bằng gradient descent có điều chuẩn L2.
- **KNN Regression**, k = 5.
- Dữ liệu huấn luyện lấy trực tiếp từ bảng `PhongTro` và số tiện ích đếm được trong `PhongTro_TienIch` — không dùng công thức giá cố định khi dự đoán.
- Mã hóa one-hot cho phường/xã và loại phòng; chuẩn hóa theo tập train; chia train/test ngẫu nhiên với seed cố định = 42 (tỉ lệ 80/20).
- Đánh giá bằng MAE, RMSE (VNĐ/tháng) và R² trên tập test.
- Huấn luyện lần đầu khi có yêu cầu dự đoán, kết quả cache trong bộ nhớ; Admin có thể huấn luyện lại thủ công (`POST /api/ml/train`) sau khi dữ liệu thay đổi.
- Với 210 phòng demo mặc định: 168 mẫu train, 42 mẫu test.

### Chatbot tư vấn (`Services/ChatbotService.cs`, `Services/ChatIntentModel.cs`)
- Phân loại ý định (chào hỏi, tìm phòng, hỏi giá, hỏi tiện ích...) bằng **Naive Bayes**, huấn luyện từ câu mẫu trong `Data/chat-intents.json`.
- Ý định được ánh xạ sang bộ lọc tìm phòng thật trong CSDL (khu vực, mức giá, loại phòng) rồi trả kết quả kèm thẻ phòng.
- `GET /api/chatbot/metrics` trả độ chính xác huấn luyện của mô hình phân loại.

Cả hai mô hình dùng dữ liệu mẫu minh họa, **không phải công cụ định giá hay tư vấn thị trường thực tế**.

## 8. Dữ liệu và lược đồ CSDL
- Lược đồ gốc theo ERD 20 bảng (`thiet-ke/ERD-goc.webp`), có kịch bản vật lý riêng cho từng hệ quản trị:
  - `HeThongTimKiemTro/Data/schema.sqlite.sql` — mặc định.
  - `HeThongTimKiemTro/Data/schema.sqlserver.sql` — dùng khi `DatabaseProvider=SqlServer`.
- `Database.cs` tự chạy script DDL tương ứng khi khởi động nếu bảng chưa tồn tại; mọi câu lệnh SQL trong `Services/Api.cs` đều dùng tham số hóa (`?` → `@pN`), không nối chuỗi trực tiếp.
- `Data/SeedData.cs` chỉ chèn dữ liệu khi `SeedDemo=true` và bảng `TaiKhoan` đang trống: 3 tài khoản mẫu, 7 phường/xã, 3 loại phòng, 6 tiện ích, 3 loại vật dụng, 210 phòng và 12 bài đăng (11 đã duyệt, 1 đang chờ).
- `Data/chat-intents.json`: câu mẫu huấn luyện Naive Bayes cho chatbot.

## 9. Cấu trúc mã nguồn
```
HeThongTimKiemTro/
├── Controllers/
│   └── HomeController.cs        # Giữ lại route MVC gốc, chuyển hướng ra index.html
├── Services/
│   ├── Api.cs                   # Toàn bộ REST endpoint (auth, rooms, tenant, owner, admin, ml)
│   ├── PriceModel.cs            # Ridge Regression + KNN, huấn luyện & dự đoán giá thuê
│   ├── ChatbotService.cs        # Xử lý hội thoại, ánh xạ ý định sang truy vấn phòng
│   ├── ChatIntentModel.cs       # Naive Bayes phân loại ý định chatbot
│   └── PasswordService.cs       # Băm / xác thực mật khẩu
├── Data/
│   ├── Database.cs              # ADO.NET tham số hóa, SQLite/SQL Server, transaction
│   ├── SeedData.cs              # Seed tài khoản, danh mục, phòng, bài đăng demo
│   ├── schema.sqlite.sql
│   ├── schema.sqlserver.sql
│   └── chat-intents.json
├── Models/, Views/               # MVC mặc định giữ lại để tương thích khung project gốc
├── wwwroot/
│   ├── index.html, app.js, style.css      # Frontend SPA chính
│   ├── chatbot.js, chatbot.css            # Giao diện chatbot
│   └── lib/                               # jQuery, Bootstrap, jQuery Validation có sẵn
├── Program.cs                    # DI, cookie auth, CORS same-origin, Swagger, routing
└── HeThongTimKiemTro.csproj
thiet-ke/        # ERD gốc, sơ đồ use case, kiến trúc, luồng nghiệp vụ (.dot/.png)
bao-cao/         # Báo cáo đồ án (.docx)
tests/           # check_schema.py, frontend-smoke.cjs, SmokeTest.ps1
legacy-tests/    # Mã test MVC .NET Framework gốc, không chạy trên .NET 10
```

## 10. Các đường dẫn chính
Tất cả API nằm dưới tiền tố `/api`, trả JSON, có trong Swagger (chỉ Admin xem được).

| Đường dẫn | Quyền / mục đích |
|---|---|
| `GET /api/catalogs` | Danh mục phường/xã, loại phòng, tiện ích, vật dụng |
| `GET /api/rooms`, `GET /api/rooms/{id}` | Tìm phòng / chi tiết phòng (công khai) |
| `POST /api/auth/register` | Đăng ký tài khoản Người thuê (công khai) |
| `POST /api/auth/login`, `POST /api/auth/logout`, `GET /api/auth/me` | Đăng nhập / đăng xuất / thông tin tài khoản |
| `GET/PUT/DELETE /api/tenant/favorites/{id}` | Yêu thích (Người thuê) |
| `POST/DELETE /api/tenant/queue/{id}` | Hàng đợi (Người thuê) |
| `POST /api/tenant/deposits`, `POST /api/tenant/deposits/{id}/pay`, `PATCH .../cancel` | Đặt cọc (Người thuê) |
| `POST /api/tenant/rentals/{id}/reviews`, `PATCH /api/tenant/compensations/{id}` | Đánh giá / phản hồi bồi thường (Người thuê) |
| `GET/POST/PUT/DELETE /api/owner/rooms`, `/api/owner/rooms/{id}/assets` | Quản lý phòng & vật dụng (Chủ trọ) |
| `GET/POST/PUT/DELETE /api/owner/posts` | Quản lý bài đăng (Chủ trọ) |
| `PATCH /api/owner/queue/{id}/notify`, `POST /api/owner/deposits/{id}/confirm` | Xử lý hàng đợi / đặt cọc (Chủ trọ) |
| `POST /api/owner/rentals/{id}/handover`, `POST /api/owner/rentals/{id}/compensations` | Biên bản bàn giao / đề xuất bồi thường (Chủ trọ) |
| `GET /api/admin/accounts`, **`POST /api/admin/accounts`** | Danh sách tài khoản / **cấp tài khoản Chủ trọ** (Admin) |
| `PATCH /api/admin/accounts/{id}` | Khóa / mở khóa tài khoản (Admin) |
| `GET/PATCH /api/admin/posts/{id}` | Duyệt / từ chối bài đăng (Admin) |
| `POST /api/admin/catalogs/{kind}` | Thêm danh mục (Admin) |
| `GET/PATCH /api/admin/reviews/{id}` | Ẩn / hiện đánh giá (Admin) |
| `GET /api/admin/stats` | Thống kê tổng quan (Admin) |
| `GET /api/ml/metrics`, `POST /api/ml/predict`, `POST /api/ml/train` | Đánh giá / dự đoán / huấn luyện lại mô hình giá (huấn luyện chỉ Admin) |
| `POST /api/chatbot/message`, `GET /api/chatbot/metrics` | Chatbot tư vấn (công khai) |

## 11. SQL Server và triển khai
- Mặc định SQLite giữ nguyên tên bảng/cột, khóa chính, khóa ngoại, khóa duy nhất theo ERD; chỉ khác kiểu dữ liệu vật lý so với SQL Server.
- Để dùng SQL Server: cài SQL Server Express/LocalDB, sửa `appsettings.json` → `"DatabaseProvider": "SqlServer"`, chỉnh `ConnectionStrings:SqlServer` nếu cần. Ứng dụng tự tạo database qua `master` nếu tài khoản chạy có quyền `CREATE DATABASE`; nếu không, tạo database trống trước trong SSMS.
- Script vật lý: `Data/schema.sqlserver.sql` (SQL Server) hoặc `Data/schema.sqlite.sql` (SQLite).
- Trước khi triển khai thật: đặt `SeedDemo=false`, dùng database mới (không seed demo), tạo tài khoản Admin với mật khẩu hash hợp lệ, đổi mật khẩu các tài khoản nếu vẫn giữ seed để kiểm thử nội bộ.
- Build bản phát hành:
```powershell
dotnet publish -c Release -o ..\DaNangHome-publish
```
Sau khi publish, đảm bảo thư mục triển khai có `Data/*.sql`, `Data/chat-intents.json` và toàn bộ `wwwroot/` — các tệp này đã được cấu hình copy khi build trong `.csproj`. Không ghi đè file `hethongtimkiemtro.db` của môi trường đang chạy khi cập nhật ứng dụng.

## 12. Xử lý sự cố thường gặp
| Hiện tượng | Cách xử lý |
|---|---|
| Không nhận lệnh `dotnet` hoặc báo không hỗ trợ `net10.0` | Kiểm tra `dotnet --list-sdks`; cài SDK .NET 10 |
| Cổng 5106 đang được dùng | Dừng phiên chạy cũ hoặc chạy `dotnet run --launch-profile http --urls http://localhost:5200` |
| Chứng chỉ HTTPS chưa tin cậy | Dùng profile `http` khi phát triển, hoặc `dotnet dev-certs https --trust` |
| Đăng ký báo "Vai trò không hợp lệ" hoặc tạo nhầm Chủ trọ | Đăng ký công khai chỉ tạo Người thuê; cấp tài khoản Chủ trọ qua Admin → Tài khoản → "+ Cấp tài khoản chủ trọ" |
| `/swagger` trả 401/403 | Đăng nhập bằng tài khoản Admin trước, Swagger dùng chung cookie với web khi cùng địa chỉ |
| Yêu cầu ghi dữ liệu bị từ chối "Yêu cầu khác nguồn bị từ chối" | Gọi API cùng origin với web (không gọi trực tiếp từ domain khác); kiểm tra header `Origin` |
| Không ghi được SQLite | Kiểm tra quyền ghi thư mục chạy ứng dụng; tránh mở `hethongtimkiemtro.db` bằng công cụ khác trong lúc ứng dụng đang chạy |
| Dự đoán giá cho kết quả lạ | Huấn luyện lại (Admin → Dự đoán giá ML → Huấn luyện lại) sau khi thêm/sửa nhiều phòng |
| Chatbot trả lời sai ý định | Kiểm tra `Data/chat-intents.json` còn đủ câu mẫu, không lỗi JSON |

## 13. Phạm vi hiện tại và tài liệu liên quan

### Phạm vi hiện tại
Đã có: tìm/lọc/sắp xếp phòng, hàng đợi, đặt cọc mô phỏng, biên bản bàn giao theo từng vật dụng, đề xuất và phản hồi bồi thường, đánh giá, duyệt bài đăng, cấp tài khoản Chủ trọ bởi Admin, hai mô hình học máy (dự đoán giá + chatbot).

Chưa tích hợp (ngoài phạm vi đồ án): cổng thanh toán thật, gửi email/SMS xác nhận hoặc khôi phục mật khẩu, tự động hết hạn đặt cọc, giải quyết tranh chấp bồi thường tự động, upload ảnh (chỉ nhận URL HTTPS), phân quyền/triển khai nhiều máy chủ đồng thời.

### Tài liệu
| Tài liệu | Nội dung |
|---|---|
| `README.md` (gốc, thư mục cha) | Hướng dẫn chạy nhanh, tích hợp từ project gốc, kịch bản demo |
| `bao-cao/BaoCao_HeThongTimKiemTro_NET10_Nhom5.docx` | Báo cáo đồ án môn học |
| `thiet-ke/ERD-goc.webp` | Sơ đồ ERD gốc (20 bảng) |
| `thiet-ke/use-case.dot` / `.png` | Sơ đồ use case |
| `thiet-ke/architecture.dot` / `.png` | Sơ đồ kiến trúc hệ thống |
| `thiet-ke/flow.dot` / `.png` | Luồng nghiệp vụ chính |
| `tests/check_schema.py`, `tests/frontend-smoke.cjs`, `tests/SmokeTest.ps1` | Kiểm thử schema, frontend giả lập và smoke test API sau khi chạy |

Học phần: Lập trình Web / Phát triển phần mềm (theo đồ án nhóm). Dữ liệu demo là dữ liệu giả lập phục vụ học tập, không phải tin cho thuê hoặc giao dịch thật.
