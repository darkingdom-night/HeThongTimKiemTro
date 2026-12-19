'use strict';
const $=s=>document.querySelector(s), app=$('#app'), dialog=$('#dialog');
const esc=v=>String(v??'').replace(/[&<>"']/g,x=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[x]));
const money=v=>Number(v??0).toLocaleString('vi-VN')+' đ';
const date=v=>v?String(v).slice(0,10):'—';
const statuses={Trong:'Còn phòng',GiuCho:'Đang giữ chỗ',DangThue:'Đang thuê',ChoDuyet:'Chờ duyệt',DaDuyet:'Đã duyệt',TuChoi:'Từ chối',HienThi:'Hiển thị',DaXoa:'Đã gỡ',DangCho:'Đang chờ',DaThongBao:'Đã thông báo',DaDatCoc:'Đã đặt cọc',DaHuy:'Đã hủy',ChoThanhToan:'Chờ thanh toán',DaThanhToan:'Đã thanh toán',DaXacNhan:'Đã xác nhận',ChoNhanPhong:'Chờ nhận phòng',DaTraPhong:'Đã trả phòng',HoanTat:'Hoàn tất',ChoPhanHoi:'Chờ phản hồi',ChapNhan:'Chấp nhận',TranhChap:'Tranh chấp',HoatDong:'Hoạt động',BiKhoa:'Bị khóa',NguoiThue:'Người thuê',ChuTro:'Chủ trọ',Admin:'Quản trị',Tot:'Tốt',HuHong:'Hư hỏng',Thieu:'Thiếu',NhanPhong:'Nhận phòng',TraPhong:'Trả phòng',An:'Ẩn'};
const status=v=>esc(statuses[v]??v??'—'), badge=v=>'<span class="badge">'+status(v)+'</span>';
let me=null,catalogs={wards:[],types:[],amenities:[],assets:[]}, tab='',filter={},page=1,toastTimer,renderId=0;
async function api(path,method='GET',body){
 const res=await fetch('/api'+path,{method,credentials:'same-origin',headers:body===undefined?{}:{'Content-Type':'application/json'},body:body===undefined?undefined:JSON.stringify(body)});
 if(res.status===204)return null;
 const data=await res.json().catch(()=>({message:'API không trả về JSON ('+res.status+')'}));
 if(!res.ok)throw new Error(data.message??(res.status===401?'Bạn cần đăng nhập.':res.status===403?'Không có quyền thực hiện.':'Lỗi API '+res.status));return data;
}
function toast(msg){const t=$('#toast');t.textContent=msg;t.classList.add('show');clearTimeout(toastTimer);toastTimer=setTimeout(()=>t.classList.remove('show'),4800);}
function go(route){if(location.hash==='#'+route)render();else location.hash=route;}
function btn(label,act,id='',extra='',cls='sub small'){return '<button type="button" class="'+esc(cls)+'" data-action="'+esc(act)+'" data-id="'+esc(id)+'" data-extra="'+esc(extra)+'">'+esc(label)+'</button>'}
function field(label,name,type='text',value='',attrs=''){return '<label>'+esc(label)+'<input name="'+esc(name)+'" type="'+esc(type)+'" value="'+esc(value)+'" '+attrs+'></label>'}
function area(label,name,value='',attrs='required'){return '<label class="wide">'+esc(label)+'<textarea name="'+esc(name)+'" '+attrs+'>'+esc(value)+'</textarea></label>'}
function options(items,key,label,selected='',empty=''){return (empty?'<option value="">'+esc(empty)+'</option>':'')+items.map(r=>'<option value="'+esc(r[key])+'" '+(String(r[key])===String(selected)?'selected':'')+'>'+esc(r[label])+'</option>').join('')}
function select(label,name,items,key,desc,selected='',empty=''){return '<label>'+esc(label)+'<select name="'+esc(name)+'">'+options(items,key,desc,selected,empty)+'</select></label>'}
const basic=(label,name,values,selected)=>select(label,name,values.map(x=>({id:x,name:statuses[x]??x})),'id','name',selected);
const title=(h,p='')=>'<div class="section-head"><div><h2>'+esc(h)+'</h2>'+(p?'<p class="muted">'+esc(p)+'</p>':'')+'</div></div>';
const empty=msg=>'<div class="empty">'+esc(msg)+'</div>';
function table(headers,rows){return rows.length?'<div class="tablebox"><table><thead><tr>'+headers.map(h=>'<th>'+esc(h)+'</th>').join('')+'</tr></thead><tbody>'+rows.map(r=>'<tr>'+r.map(c=>'<td>'+c+'</td>').join('')+'</tr>').join('')+'</tbody></table></div>':empty('Chưa có dữ liệu.');
}
function modal(h,content){$('#dialogBody').innerHTML='<div class="row between"><h2>'+esc(h)+'</h2><button class="close" data-action="close">✕</button></div>'+content; if(!dialog.open)dialog.showModal();}
function form(name,content,label='Lưu',id=''){return '<form data-form="'+esc(name)+'" data-id="'+esc(id)+'"><div class="fields">'+content+'</div><button class="spaced" type="submit">'+esc(label)+'</button></form>'}
function updateNav(){
 const isAdmin=me?.vaiTro==='Admin',apiLink='<a href="/swagger/index.html" target="_blank" rel="noopener">REST API ↗</a>';
 $('#nav').innerHTML='<a href="#home">Tìm phòng</a><a href="#ml">Dự đoán giá ML</a>'+(me?'<a href="#dashboard">'+esc(isAdmin?'Dashboard':statuses[me.vaiTro])+'</a>':'')+(isAdmin?apiLink:'');
 const fa=$('#footApi');if(fa)fa.innerHTML=isAdmin?'<a href="/swagger/index.html" target="_blank" rel="noopener">Tài liệu REST API</a>':'';
 $('#account').innerHTML=me?'<span>'+esc(me.hoTen)+'</span>'+btn('Đăng xuất','logout','','','sub small'):'<button data-go="login">Đăng nhập</button>';
}
function card(r,favorite=false){
 const id=esc(r.maPhongTro);const image=r.anhDaiDien&&String(r.anhDaiDien).startsWith('https://')?'<img src="'+esc(r.anhDaiDien)+'" alt="Ảnh phòng" loading="lazy">':'<div><div class="type">'+esc(r.tenLoaiPhong)+'</div><small>'+esc(r.tenPhuongXa)+'</small></div><span>'+esc(r.dienTich)+' m²</span>';
 return '<article class="room"><div class="room-visual">'+image+'</div><div class="room-body"><div class="row between">'+badge(r.tinhTrangPhong)+'<span class="muted">'+esc(r.soTienIch)+' tiện ích</span></div><h3 style="margin-top:12px">'+esc(r.tieuDe)+'</h3><div class="price">'+money(r.giaThue)+' <small>/tháng</small></div><div class="mini-info">'+esc(r.diaChiChiTiet)+' · '+esc(r.dienTich)+' m²</div><div class="actions">'+btn('Xem chi tiết','detail',id,'','small')+(me?.vaiTro==='NguoiThue'?favorite?btn('Bỏ lưu','unfavorite',id):btn('♡ Lưu','favorite',id):'')+'</div></div></article>';
}
function home(){
 app.innerHTML='<section class="hero"><span class="eyebrow">Phòng trọ · Studio · Căn hộ mini</span><h1>Tìm nơi ở phù hợp<br>tại Đà Nẵng.</h1><p>Tìm kiếm theo khu vực, giá thuê và loại phòng. Theo dõi hàng đợi, đặt cọc và quản lý quá trình thuê trên một nền tảng.</p></section><form class="panel filter" data-form="filter">'+field('Từ khóa','q','text',filter.q||'','placeholder="Ví dụ: Studio"')+select('Phường / xã','ward',catalogs.wards,'maPhuongXa','tenPhuongXa',filter.ward,'Tất cả')+select('Loại phòng','type',catalogs.types,'maLoaiPhong','tenLoaiPhong',filter.type,'Tất cả')+field('Giá tối đa (đ)','max','number',filter.max||'','min="0" placeholder="Không giới hạn"')+'<button>Tìm phòng</button><label>Trạng thái<select name="status"><option value="">Tất cả</option>'+options([{id:'Trong',name:'Còn phòng'},{id:'DangThue',name:'Đang thuê'},{id:'GiuCho',name:'Giữ chỗ'}],'id','name',filter.status)+'</select></label><label>Sắp xếp<select name="sort"><option value="">Mới nhất</option>'+options([{id:'price',name:'Giá tăng dần'},{id:'area',name:'Diện tích giảm dần'}],'id','name',filter.sort)+'</select></label></form><div id="results"><p>Đang tải phòng...</p></div>';
 listRooms();
}
async function listRooms(){
 const dest=$('#results');if(!dest)return;
 try{const query=new URLSearchParams({...filter,page});const r=await api('/rooms?'+query);if(!dest.isConnected)return;dest.innerHTML='<div class="section-head"><div><h2>Khám phá phòng trọ</h2><p class="muted">'+r.total+' kết quả · Tin mẫu đã được duyệt</p></div><a class="btn sub" href="#ml">Ước tính giá bằng học máy ↗</a></div>'+(r.items.length?'<div class="grid">'+r.items.map(x=>card(x)).join('')+'</div><div class="pagination">'+(page>1?btn('Trang trước','page',page-1):'')+'<span>Trang '+page+' / '+Math.ceil(r.total/r.pageSize)+'</span>'+(page*r.pageSize<r.total?btn('Trang sau','page',page+1):'')+'</div>':empty('Không tìm thấy phòng phù hợp.'));}catch(e){dest.innerHTML='<div class="error">'+esc(e.message)+'</div>';}
}
function login(register=false){
 app.innerHTML='<section class="panel login"><h2>'+(register?'Tạo tài khoản người thuê':'Đăng nhập')+'</h2>'+(register?'<p class="muted">Đăng ký ở đây dành cho người đi thuê trọ. Tài khoản chủ trọ do quản trị viên cấp.</p>':'')+form(register?'register':'login',field('Tên đăng nhập','tenDangNhap','text','','required maxlength="100"')+field('Mật khẩu','matKhau','password','','required minlength="8"')+(register?field('Họ tên','hoTen','text','','required')+field('Email','email','email','','required')+field('Điện thoại','soDienThoai','tel'):''),register?'Đăng ký':'Đăng nhập')+'<p class="spaced"><a href="#'+(register?'login':'register')+'">'+(register?'Đã có tài khoản? Đăng nhập':'Chưa có tài khoản? Đăng ký')+'</a></p>'+(register?'':'<p class="muted spaced">Là chủ trọ? Liên hệ quản trị viên để được cấp tài khoản.</p>')+'</section>';
}
async function ml(){
 app.innerHTML=title('Dự đoán giá thuê bằng học máy','Hai mô hình được huấn luyện từ dữ liệu phòng trong database: Ridge Regression và KNN Regression.')+'<section class="panel">'+form('predict',select('Phường / xã','maPhuongXa',catalogs.wards,'maPhuongXa','tenPhuongXa')+select('Loại phòng','maLoaiPhong',catalogs.types,'maLoaiPhong','tenLoaiPhong')+field('Diện tích (m²)','dienTich','number',25,'min="1" max="1000" step=".1" required')+field('Số tiện ích','soTienIch','number',3,'min="0" max="100" required'),'Dự đoán')+'<p class="muted spaced">Kết quả minh họa, không phải giá thị trường thực tế.</p><div id="prediction"></div></section><section class="panel" id="metrics"><p>Đang tải đánh giá mô hình…</p></section>';
 try{const m=await api('/ml/metrics');if($('#metrics'))showMetrics(m);}catch(e){if($('#metrics'))$('#metrics').innerHTML=esc(e.message);}
}
function showMetrics(m){
 const part=(name,data)=>'<div class="metric"><h3>'+name+'</h3><p>MAE: <strong>'+money(data.mae)+'</strong></p><p>RMSE: <strong>'+money(data.rmse)+'</strong></p><p>R²: <strong>'+esc(data.r2)+'</strong></p></div>';
 $('#metrics').innerHTML='<h3>Đánh giá trên tập kiểm tra</h3><p>'+m.trainCount+' mẫu huấn luyện · '+m.testCount+' mẫu kiểm tra · '+date(m.trainedAt)+'</p><div class="metrics">'+part('Ridge Regression',m.linearRegression)+part('KNN Regression (k = 5)',m.knnRegression)+'</div><p class="muted spaced">'+esc(m.note)+'</p>'+(me?.vaiTro==='Admin'?btn('Huấn luyện lại','train','','','small'):'');
}
const tabDefs={NguoiThue:[['favorites','Yêu thích'],['queue','Hàng đợi'],['deposits','Đặt cọc'],['rentals','Lượt thuê']],ChuTro:[['rooms','Phòng trọ'],['posts','Bài đăng'],['queue','Hàng đợi'],['deposits','Đặt cọc'],['rentals','Lượt thuê']],Admin:[['stats','Thống kê'],['posts','Duyệt bài'],['accounts','Tài khoản'],['catalogs','Danh mục'],['reviews','Đánh giá']]};
async function dashboard(){
 if(!me){go('login');return;}
 const tabs=tabDefs[me.vaiTro]||[];if(!tabs.some(t=>t[0]===tab))tab=tabs[0]?.[0]||'';
 app.innerHTML=title('Quản lý '+(statuses[me.vaiTro]||''),'Xin chào '+me.hoTen)+ '<div class="tabs">'+tabs.map(([k,n])=>'<button class="'+(tab===k?'active':'')+'" data-action="tab" data-id="'+k+'">'+n+'</button>').join('')+'</div><div class="panel" id="dashBody">Đang tải dữ liệu…</div>';
 const el=$('#dashBody'),role=me.vaiTro,section=tab;
 try{
 let html='';
 if(role==='NguoiThue'){
   if(section==='favorites'){const r=await api('/tenant/favorites');html=r.length?'<div class="grid">'+r.map(x=>card(x,true)).join('')+'</div>':empty('Chưa lưu phòng nào.');}
   if(section==='queue'){const r=await api('/tenant/queue');html=table(['Phòng','Vị trí','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),esc(x.viTriHangDoi),badge(x.trangThaiHangDoi),(x.trangThaiHangDoi==='DaThongBao'?btn('Đặt cọc','deposit',x.maHangDoi):'')+(['DangCho','DaThongBao'].includes(x.trangThaiHangDoi)?btn('Rời hàng đợi','queue-cancel',x.maHangDoi):'')]));}
   if(section==='deposits'){const r=await api('/tenant/deposits');html='<p class="muted">Thanh toán mô phỏng, không thu tiền thật.</p>'+table(['Phòng','Tiền cọc','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),money(x.soTienCoc),badge(x.trangThaiDatCoc),x.trangThaiDatCoc==='ChoThanhToan'?btn('Thanh toán demo','pay',x.maDatCoc,'','small')+btn('Hủy','cancel-deposit',x.maDatCoc):'']));}
   if(section==='rentals'){const r=await api('/tenant/rentals');html=table(['Phòng','Trạng thái','Ngày nhận','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),badge(x.trangThaiLuotThue),date(x.ngayNhanPhong),btn('Bàn giao','view-handover',x.maLuotThue)+btn('Bồi thường','view-compensation',x.maLuotThue)+(x.trangThaiLuotThue==='DaTraPhong'?btn('Đánh giá','review',x.maLuotThue):'')]));}
 } else if(role==='ChuTro'){
   if(section==='rooms'){const r=await api('/owner/rooms');html='<div class="row between"><h3>Danh sách phòng</h3>'+btn('+ Thêm phòng','room-form','','','small')+'</div>'+table(['Phòng','Giá thuê','Diện tích','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),money(x.giaThue),esc(x.dienTich)+' m²',badge(x.tinhTrangPhong),btn('Sửa','room-form',x.maPhongTro)+btn('Vật dụng','assets',x.maPhongTro)+btn('Đăng tin','post-form',x.maPhongTro)+btn('Xóa','delete-room',x.maPhongTro)]));}
   if(section==='posts'){const r=await api('/owner/posts');html=table(['Tiêu đề','Trạng thái','Duyệt','Thao tác'],r.map(x=>[esc(x.tieuDe),badge(x.trangThaiBaiDang),badge(x.trangThaiDuyet),x.trangThaiBaiDang==='HienThi'?btn('Sửa tin','edit-post',x.maBaiDang)+btn('Gỡ tin','remove-post',x.maBaiDang):'']));}
   if(section==='queue'){const r=await api('/owner/queue');html=table(['Phòng','Người thuê','Vị trí','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),esc(x.hoTen),esc(x.viTriHangDoi),badge(x.trangThaiHangDoi),x.trangThaiHangDoi==='DangCho'?btn('Thông báo','notify',x.maHangDoi,'','small'):'']));}
   if(section==='deposits'){const r=await api('/owner/deposits');html=table(['Phòng','Người thuê','Tiền cọc','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiChiTiet),esc(x.hoTen),money(x.soTienCoc),badge(x.trangThaiDatCoc),x.trangThaiDatCoc==='DaThanhToan'?btn('Xác nhận và tạo lượt thuê','confirm',x.maDatCoc,'','small'):'']));}
   if(section==='rentals'){const r=await api('/owner/rentals');html=table(['Phòng','Người thuê','Trạng thái','Thao tác'],r.map(x=>[esc(x.diaChiTiet??x.diaChiChiTiet),esc(x.hoTen),badge(x.trangThaiLuotThue),(x.trangThaiLuotThue==='ChoNhanPhong'?btn('Lập biên bản nhận','handover',x.maLuotThue,x.maPhongTro+'|NhanPhong'):x.trangThaiLuotThue==='DangThue'?btn('Lập biên bản trả','handover',x.maLuotThue,x.maPhongTro+'|TraPhong'):btn('Đề xuất bồi thường','compensation',x.maLuotThue))+btn('Xem bàn giao','view-handover',x.maLuotThue)+btn('Xem bồi thường','view-compensation',x.maLuotThue)]));}
 }else{
  if(section==='stats'){const r=await api('/admin/stats');html='<div class="metrics"><div class="metric"><h3>Tài khoản</h3><div class="price">'+r.accounts.total+'</div></div><div class="metric"><h3>Phòng trong database</h3><div class="price">'+r.rooms.total+'</div></div></div><h3 class="spaced">Bài đăng</h3>'+table(['Trạng thái','Số lượng'],r.posts.map(x=>[badge(x.trangThaiDuyet),esc(x.total)]))+'<h3 class="spaced">Lượt thuê</h3>'+table(['Trạng thái','Số lượng'],r.rentals.map(x=>[badge(x.trangThaiLuotThue),esc(x.total)]))+'<h3 class="spaced">Đặt cọc</h3>'+table(['Trạng thái','Số lượng'],r.deposits.map(x=>[badge(x.trangThaiDatCoc),esc(x.total)]));}
  if(section==='posts'){const r=await api('/admin/posts');html=table(['Tiêu đề','Phường / xã','Duyệt','Thao tác'],r.map(x=>[esc(x.tieuDe),esc(x.tenPhuongXa),badge(x.trangThaiDuyet),x.trangThaiDuyet==='ChoDuyet'&&x.trangThaiBaiDang==='HienThi'?btn('Duyệt','approve',x.maBaiDang,'','small')+btn('Từ chối','reject',x.maBaiDang):'']));}
  if(section==='accounts'){const r=await api('/admin/accounts');html='<div class="row between"><h3>Danh sách tài khoản</h3>'+btn('+ Cấp tài khoản chủ trọ','grant-account','','','small')+'</div>'+table(['Họ tên','Tài khoản','Vai trò','Trạng thái','Thao tác'],r.map(x=>[esc(x.hoTen),esc(x.tenDangNhap),status(x.vaiTro),badge(x.trangThai),x.maTaiKhoan!==me.maTaiKhoan?btn(x.trangThai==='HoatDong'?'Khóa':'Mở khóa','account-state',x.maTaiKhoan,x.trangThai==='HoatDong'?'BiKhoa':'HoatDong'):'']));}
  if(section==='catalogs'){html=['wards','types','amenities','assets'].map((k,i)=>'<div class="section-head"><h3>'+['Phường/xã','Loại phòng','Tiện ích','Vật dụng'][i]+'</h3>'+btn('Thêm','catalog',k)+'</div><div class="checklist">'+catalogs[k].map(r=>badge(r[['tenPhuongXa','tenLoaiPhong','tenTienIch','tenVatDung'][i]])).join('')+'</div>').join('');}
  if(section==='reviews'){const r=await api('/admin/reviews');html=table(['Sao','Nội dung','Trạng thái','Thao tác'],r.map(x=>[esc(x.soSao),esc(x.noiDung),badge(x.trangThaiDanhGia),btn(x.trangThaiDanhGia==='HienThi'?'Ẩn':'Hiện','review-state',x.maDanhGia,x.trangThaiDanhGia==='HienThi'?'An':'HienThi')]));}
 }
 if(el.isConnected)el.innerHTML=html||empty('Chưa có dữ liệu.');
 }catch(e){if(el.isConnected)el.innerHTML='<div class="error">'+esc(e.message)+'</div>';}
}
async function render(){
 const rid=++renderId;const route=location.hash.slice(1)||'home';updateNav();if(route==='login'||route==='register')login(route==='register');else if(route==='ml')await ml();else if(route==='dashboard')await dashboard();else home();
}
async function roomForm(id){
 const d=id?await api('/owner/rooms/'+id):{room:{},amenities:[],images:[]},r=d.room;const chosen=d.amenities.map(a=>a.maTienIch);
 const checks='<div class="wide"><label>Tiện ích</label><div class="checklist">'+catalogs.amenities.map(t=>'<label><input type="checkbox" name="amenity" value="'+esc(t.maTienIch)+'" '+(chosen.includes(t.maTienIch)?'checked':'')+'>'+esc(t.tenTienIch)+'</label>').join('')+'</div></div>';
 modal(id?'Sửa phòng':'Thêm phòng',form('room',select('Phường / xã','maPhuongXa',catalogs.wards,'maPhuongXa','tenPhuongXa',r.maPhuongXa)+select('Loại phòng','maLoaiPhong',catalogs.types,'maLoaiPhong','tenLoaiPhong',r.maLoaiPhong)+field('Địa chỉ chi tiết','diaChiChiTiet','text',r.diaChiChiTiet,'required maxlength="300"')+field('Giá thuê (đ)','giaThue','number',r.giaThue,'required min="1"')+field('Diện tích (m²)','dienTich','number',r.dienTich,'required min="1" step=".1"')+field('URL ảnh HTTPS (tùy chọn)','duongDanAnh','url',d.images[0]?.duongDanAnh)+field('Vĩ độ','viDo','number',r.viDo,'step="any"')+field('Kinh độ','kinhDo','number',r.kinhDo,'step="any"')+checks,'Lưu phòng',id));
}
async function action(act,id,extra){
 switch(act){
 case 'close':dialog.close();return;
 case 'logout':await api('/auth/logout','POST');me=null;tab='';go('home');return;
 case 'tab':tab=id;await dashboard();return;
 case 'page':page=Number(id);await listRooms();return;
 case 'detail':{
  const d=await api('/rooms/'+id),r=d.room;modal(r.tieuDe,(d.images[0]?.duongDanAnh?.startsWith('https://')?'<img class="detail-pic" src="'+esc(d.images[0].duongDanAnh)+'" alt="Ảnh phòng">':'')+'<div class="price">'+money(r.giaThue)+' / tháng</div><p>'+esc(r.diaChiChiTiet)+' · '+esc(r.dienTich)+' m² · '+badge(r.tinhTrangPhong)+'</p><p>'+esc(r.moTa)+'</p><div class="checklist">'+d.amenities.map(a=>badge(a.tenTienIch)).join('')+'</div><h3>Đánh giá người thuê</h3>'+(d.reviews.length?d.reviews.map(x=>'<p>'+esc(x.soSao)+' ★ · '+esc(x.hoTen)+': '+esc(x.noiDung)+'</p>').join(''):empty('Chưa có đánh giá.'))+'<div class="actions">'+(me?.vaiTro==='NguoiThue'?btn('Đăng ký hàng đợi','join',id,'','small')+btn('Lưu yêu thích','favorite',id):!me?btn('Đăng nhập để đăng ký','login'): '')+'</div>');return;
 }
 case 'login':dialog.close();go('login');return;
 case 'favorite':await api('/tenant/favorites/'+id,'PUT');toast('Đã lưu phòng.');return;
 case 'unfavorite':await api('/tenant/favorites/'+id,'DELETE');break;
 case 'join':await api('/tenant/queue/'+id,'POST');dialog.close();toast('Đã đăng ký hàng đợi. Vào mục Người thuê để theo dõi.');return;
 case 'queue-cancel':await api('/tenant/queue/'+id,'DELETE');break;
 case 'deposit':modal('Đặt cọc giữ phòng',form('deposit',field('Ngày dự kiến nhận phòng','ngayDuKienNhanPhong','date',new Date().toISOString().slice(0,10),'required')+area('Ghi chú','ghiChu','',''),'Tạo đặt cọc',id));return;
 case 'pay':if(!confirm('Xác nhận thanh toán giả lập, không chuyển tiền thật?'))return;await api('/tenant/deposits/'+id+'/pay','POST');break;
 case 'cancel-deposit':modal('Hủy đặt cọc',form('cancel-deposit',area('Lý do hủy','lyDo'),'Xác nhận',id));return;
 case 'confirm':await api('/owner/deposits/'+id+'/confirm','POST');break;
 case 'notify':await api('/owner/queue/'+id+'/notify','PATCH');break;
 case 'room-form':await roomForm(id);return;
 case 'delete-room':if(!confirm('Xóa phòng chưa có lịch sử?'))return;await api('/owner/rooms/'+id,'DELETE');break;
 case 'edit-post':{const r=(await api('/owner/posts')).find(x=>x.maBaiDang===id);if(!r)throw new Error('Không tìm thấy bài');modal('Sửa và gửi duyệt lại',form('edit-post','<input type="hidden" name="maPhongTro" value="'+esc(r.maPhongTro)+'">'+field('Tiêu đề','tieuDe','text',r.tieuDe,'required maxlength="200"')+area('Mô tả','moTa',r.moTa),'Gửi duyệt lại',id));return;}
 case 'post-form':modal('Đăng tin cho thuê',form('post',field('Tiêu đề','tieuDe','text','','required maxlength="200"')+area('Mô tả','moTa'),'Gửi admin duyệt',id));return;
 case 'remove-post':if(!confirm('Gỡ bài đăng này?'))return;await api('/owner/posts/'+id,'DELETE');break;
 case 'assets':{const r=await api('/owner/rooms/'+id+'/assets');modal('Vật dụng của phòng',table(['Vật dụng','Mã tài sản','Tình trạng'],r.map(x=>[esc(x.tenVatDung),esc(x.maDinhDanhTaiSan),status(x.tinhTrangHienTai)]))+form('asset',select('Loại vật dụng','maVatDung',catalogs.assets,'maVatDung','tenVatDung')+field('Mã định danh tài sản','maDinhDanhTaiSan','text','','required')+basic('Tình trạng','tinhTrang',['Tot','HuHong','Thieu'],'Tot')+area('Mô tả','moTa','',''),'Thêm vật dụng',id));return;}
 case 'handover':{const [room,kind]=extra.split('|');const r=await api('/owner/rooms/'+room+'/assets');modal('Biên bản '+status(kind),form('handover',area('Ghi chú','ghiChu','','')+'<div class="wide"><input type="hidden" name="loaiBienBan" value="'+esc(kind)+'">'+r.map(x=>'<div class="panel"><h3>'+esc(x.tenVatDung)+' — '+esc(x.maDinhDanhTaiSan)+'</h3><input type="hidden" name="assetId" value="'+esc(x.maPhongTroVatDung)+'">'+basic('Tình trạng','state-'+x.maPhongTroVatDung,['Tot','HuHong','Thieu'],x.tinhTrangHienTai)+field('Mô tả','desc-'+x.maPhongTroVatDung)+field('URL ảnh minh chứng','img-'+x.maPhongTroVatDung,'url')+'</div>').join('')+'</div>','Lập biên bản',id));return;}
 case 'view-handover':{const r=await api('/rentals/'+id+'/handover');modal('Biên bản bàn giao',r.forms.map(x=>'<p>'+badge(x.loaiBienBan)+' '+date(x.ngayLap)+' — '+esc(x.ghiChu)+'</p>').join('')+table(['Loại','Mã tài sản','Tình trạng','Mô tả'],r.items.map(x=>[status(x.loaiBienBan),esc(x.maDinhDanhTaiSan),status(x.tinhTrang),esc(x.moTaTinhTrang)])));return;}
 case 'compensation':{const r=await api('/rentals/'+id+'/handover'),damaged=r.items.filter(x=>x.loaiBienBan==='TraPhong'&&x.tinhTrang!=='Tot');if(!damaged.length){toast('Không có vật dụng hư hỏng trong biên bản trả.');return;}modal('Đề xuất bồi thường',form('compensation',area('Lý do','lyDo')+'<div class="wide">'+damaged.map(x=>'<div class="panel"><label><input type="checkbox" name="damageId" value="'+esc(x.maChiTietBanGiao)+'"> '+esc(x.maDinhDanhTaiSan)+' — '+status(x.tinhTrang)+'</label>'+field('Mô tả hư hỏng','desc-'+x.maChiTietBanGiao,'text',x.moTaTinhTrang)+field('Chi phí đề xuất (đ)','cost-'+x.maChiTietBanGiao,'number',0,'min="0"')+field('Số lượng','qty-'+x.maChiTietBanGiao,'number',1,'min="1"')+field('URL minh chứng','img-'+x.maChiTietBanGiao,'url')+'</div>').join('')+'</div>','Gửi đề xuất',id));return;}
 case 'view-compensation':{const r=await api('/rentals/'+id+'/compensations');modal('Bồi thường',table(['Lý do','Đề xuất','Chấp nhận','Trạng thái','Thao tác'],r.forms.map(x=>[esc(x.lyDo),money(x.tongTienDeXuat),x.tongTienChapNhan===null?'—':money(x.tongTienChapNhan),badge(x.trangThai),me?.vaiTro==='NguoiThue'&&x.trangThai==='ChoPhanHoi'?btn('Chấp nhận','comp-state',x.maBoiThuong,'ChapNhan')+btn('Tranh chấp','comp-state',x.maBoiThuong,'TranhChap'):'']))+table(['Mô tả','Số lượng','Chi phí'],r.items.map(i=>[esc(i.moTaHuHong),esc(i.soLuongHuHong),money(i.chiPhiBoiThuong)])));return;}
 case 'comp-state':await api('/tenant/compensations/'+id,'PATCH',{trangThai:extra,lyDo:extra==='TranhChap'?'Người thuê yêu cầu xem xét lại':null});dialog.close();break;
 case 'review':modal('Đánh giá phòng',form('review',field('Số sao (1–5)','soSao','number',5,'min="1" max="5" required')+area('Nội dung','noiDung'),'Gửi đánh giá',id));return;
 case 'approve':await api('/admin/posts/'+id,'PATCH',{trangThai:'DaDuyet'});break;
 case 'reject':modal('Từ chối bài đăng',form('reject',area('Lý do','lyDo'),'Từ chối',id));return;
 case 'account-state':await api('/admin/accounts/'+id,'PATCH',{trangThai:extra});break;
 case 'review-state':await api('/admin/reviews/'+id,'PATCH',{trangThai:extra});break;
 case 'catalog':modal('Thêm danh mục',form('catalog',field('Tên','ten','text','','required')+area('Mô tả','moTa','',''),'Thêm',id));return;
 case 'grant-account':modal('Cấp tài khoản chủ trọ',form('grant-account',field('Tên đăng nhập','tenDangNhap','text','','required maxlength="100"')+field('Mật khẩu tạm thời','matKhau','password','','required minlength="8"')+field('Họ tên','hoTen','text','','required')+field('Email','email','email','','required')+field('Điện thoại','soDienThoai','tel')+basic('Vai trò','vaiTro',['ChuTro','NguoiThue'],'ChuTro'),'Cấp tài khoản'));return;
 case 'train':{const m=await api('/ml/train','POST');showMetrics(m);toast('Đã huấn luyện lại.');return;}
 default:return;
 }
 toast('Đã cập nhật thành công.');await dashboard();
}
async function submit(f){
 const d=new FormData(f),x=Object.fromEntries(d),id=f.dataset.id||'',k=f.dataset.form;
 switch(k){
 case 'filter':filter=Object.fromEntries(Object.entries(x).filter(([_,v])=>v!==''));page=1;await listRooms();return;
 case 'login':me=await api('/auth/login','POST',x);tab='';toast('Đăng nhập thành công.');go(me.vaiTro==='NguoiThue'?'home':'dashboard');return;
 case 'register':await api('/auth/register','POST',x);toast('Đăng ký thành công.');go('login');return;
 case 'grant-account':await api('/admin/accounts','POST',x);break;
 case 'predict':{const r=await api('/ml/predict','POST',{...x,dienTich:Number(x.dienTich),soTienIch:Number(x.soTienIch)});$('#prediction').innerHTML='<div class="metrics spaced"><div class="metric"><h3>Ridge Regression</h3><div class="price">'+money(r.linearRegression)+'</div></div><div class="metric"><h3>KNN Regression</h3><div class="price">'+money(r.knnRegression)+'</div></div></div><p class="muted spaced">'+esc(r.note)+'</p>';showMetrics(r.metrics);return;}
 case 'room':await api('/owner/rooms'+(id?'/'+id:''),id?'PUT':'POST',{...x,giaThue:Number(x.giaThue),dienTich:Number(x.dienTich),viDo:x.viDo===''?null:Number(x.viDo),kinhDo:x.kinhDo===''?null:Number(x.kinhDo),tienIch:d.getAll('amenity')});break;
 case 'asset':await api('/owner/rooms/'+id+'/assets','POST',x);break;
 case 'edit-post':await api('/owner/posts/'+id,'PUT',x);break;
 case 'post':await api('/owner/posts','POST',{...x,maPhongTro:id});break;
 case 'deposit':await api('/tenant/deposits','POST',{...x,maHangDoi:id});break;
 case 'cancel-deposit':await api('/tenant/deposits/'+id+'/cancel','PATCH',{trangThai:'DaHuy',lyDo:x.lyDo});break;
 case 'review':await api('/tenant/rentals/'+id+'/reviews','POST',{...x,soSao:Number(x.soSao)});break;
 case 'handover':await api('/owner/rentals/'+id+'/handover','POST',{loaiBienBan:x.loaiBienBan,ghiChu:x.ghiChu,chiTiet:d.getAll('assetId').map(a=>({maPhongTroVatDung:a,tinhTrang:x['state-'+a],moTa:x['desc-'+a],duongDanHinhAnh:x['img-'+a]}))});break;
 case 'compensation':await api('/owner/rentals/'+id+'/compensations','POST',{lyDo:x.lyDo,chiTiet:d.getAll('damageId').map(a=>({maChiTietBanGiao:a,soLuongHuHong:Number(x['qty-'+a]),moTaHuHong:x['desc-'+a],chiPhiBoiThuong:Number(x['cost-'+a]),duongDanMinhChung:x['img-'+a]}))});break;
 case 'reject':await api('/admin/posts/'+id,'PATCH',{trangThai:'TuChoi',lyDo:x.lyDo});break;
 case 'catalog':await api('/admin/catalogs/'+id,'POST',x);catalogs=await api('/catalogs');break;
 default:return;
 }
 if(dialog.open)dialog.close();toast('Đã lưu thành công.');await dashboard();
}
document.addEventListener('click',async e=>{const b=e.target.closest('button');if(!b)return;if((b.id==='dnh-assistant'||b.id==='chat-launcher')&&!b.dataset.ready){toast('Chưa tải được trợ lý. Nhấn Ctrl + F5 và kiểm tra tệp wwwroot/chatbot.js.');return;}if(b.dataset.go){go(b.dataset.go);return;}if(!b.dataset.action)return;b.disabled=true;try{await action(b.dataset.action,b.dataset.id,b.dataset.extra);}catch(err){toast(err.message);}finally{b.disabled=false;}});
document.addEventListener('submit',async e=>{const f=e.target;if(!f.dataset.form)return;e.preventDefault();const b=f.querySelector('button[type=submit],button:not([type])');if(b)b.disabled=true;try{await submit(f);}catch(err){toast(err.message);}finally{if(b)b.disabled=false;}});
window.addEventListener('hashchange',()=>render().catch(e=>{app.innerHTML='<div class="error">'+esc(e.message)+'</div>';}));
(async()=>{try{catalogs=await api('/catalogs');try{me=await api('/auth/me');}catch{}await render();}catch(e){app.innerHTML='<section class="panel"><h2>Không kết nối được REST API</h2><p class="error">'+esc(e.message)+'</p><p>Kiểm tra cửa sổ chạy ASP.NET Core trong Visual Studio.</p><button onclick="location.reload()">Thử lại</button></section>';}})();
