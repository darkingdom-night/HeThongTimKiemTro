# Run against a NEW demo database, while Visual Studio project is running.
param([string]$BaseUrl="http://localhost:5106")
$ErrorActionPreference="Stop"
function Request($Path,$Method="GET",$Body=$null,$Session=$null){
  $p=@{Uri="$BaseUrl/api$Path";Method=$Method}
  if($null -ne $Session){$p.WebSession=$Session}
  if($null -ne $Body){$p.ContentType="application/json";$p.Body=($Body|ConvertTo-Json -Depth 9 -Compress)}
  Invoke-RestMethod @p
}
function SignIn($User){
  $s=New-Object Microsoft.PowerShell.Commands.WebRequestSession
  Request "/auth/login" "POST" @{tenDangNhap=$User;matKhau="Demo1234!"} $s|Out-Null
  return $s
}
Invoke-RestMethod "$BaseUrl/swagger/v1/swagger.json"|Out-Null
$c=Request "/catalogs";$m=Request "/ml/metrics"
if($m.trainCount -lt 16 -or $m.testCount -lt 4){throw "Missing ML samples"}
Request "/ml/predict" "POST" @{maPhuongXa=$c.wards[0].maPhuongXa;maLoaiPhong=$c.types[0].maLoaiPhong;dienTich=25;soTienIch=3}|Out-Null
$t=SignIn "thue";$o=SignIn "chutro";$a=SignIn "admin"
$room=(Request "/owner/rooms" "POST" @{maLoaiPhong=$c.types[0].maLoaiPhong;maPhuongXa=$c.wards[0].maPhuongXa;diaChiChiTiet="Smoke test";giaThue=2300000;dienTich=25;tienIch=@($c.amenities[0].maTienIch)} $o).id
$asset=(Request "/owner/rooms/$room/assets" "POST" @{maVatDung=$c.assets[0].maVatDung;maDinhDanhTaiSan="SMOKE";tinhTrang="Tot"} $o).id
$post=(Request "/owner/posts" "POST" @{maPhongTro=$room;tieuDe="Smoke test";moTa="Test API"} $o).id
Request "/admin/posts/$post" "PATCH" @{trangThai="DaDuyet"} $a|Out-Null
Request "/rooms/$room"|Out-Null
Request "/tenant/favorites/$room" "PUT" $null $t|Out-Null
$q=(Request "/tenant/queue/$room" "POST" $null $t).id
Request "/owner/queue/$q/notify" "PATCH" $null $o|Out-Null
$d=(Request "/tenant/deposits" "POST" @{maHangDoi=$q;ngayDuKienNhanPhong=(Get-Date).AddDays(2).ToString("yyyy-MM-dd")} $t).id
Request "/tenant/deposits/$d/pay" "POST" $null $t|Out-Null
$l=(Request "/owner/deposits/$d/confirm" "POST" $null $o).id
Request "/owner/rentals/$l/handover" "POST" @{loaiBienBan="NhanPhong";chiTiet=@(@{maPhongTroVatDung=$asset;tinhTrang="Tot"})} $o|Out-Null
Request "/owner/rentals/$l/handover" "POST" @{loaiBienBan="TraPhong";chiTiet=@(@{maPhongTroVatDung=$asset;tinhTrang="HuHong";moTa="Smoke damage"})} $o|Out-Null
$h=Request "/rentals/$l/handover" "GET" $null $t
$i=($h.items|Where-Object {$_.loaiBienBan -eq "TraPhong"})[0].maChiTietBanGiao
$b=(Request "/owner/rentals/$l/compensations" "POST" @{lyDo="Smoke";chiTiet=@(@{maChiTietBanGiao=$i;soLuongHuHong=1;moTaHuHong="Smoke";chiPhiBoiThuong=100000})} $o).id
Request "/tenant/compensations/$b" "PATCH" @{trangThai="ChapNhan"} $t|Out-Null
Request "/tenant/rentals/$l/reviews" "POST" @{soSao=5;noiDung="Smoke review"} $t|Out-Null
Request "/tenant/favorites/$room" "DELETE" $null $t|Out-Null
Write-Host "PASS - API, Swagger, ML va luong thue phong."
