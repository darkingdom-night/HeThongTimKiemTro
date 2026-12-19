// Kiểm thử logic khởi tạo và render với DOM/API giả lập.
// Không thay thế kiểm thử trình duyệt và HTTP thật trong SmokeTest.ps1.
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');
const vm=require('node:vm');
const root=path.join(__dirname,'..','HeThongTimKiemTro','wwwroot');
const html=fs.readFileSync(path.join(root,'index.html'),'utf8');
const source=fs.readFileSync(path.join(root,'app.js'),'utf8');
for(const id of ['app','dialog','nav','account','toast'])assert.match(html,new RegExp('id="'+id+'"'));
const elements=new Map();
const get=selector=>{
  if(!elements.has(selector))elements.set(selector,{innerHTML:'',textContent:'',isConnected:true,classList:{add(){},remove(){}},showModal(){},close(){}});
  return elements.get(selector);
};
const catalog={wards:[{maPhuongXa:'PX0',tenPhuongXa:'Hải Châu'}],types:[{maLoaiPhong:'LP0',tenLoaiPhong:'Phòng trọ'}],amenities:[],assets:[]};
const result={items:[{maPhongTro:'PT0',tieuDe:'Phòng kiểm thử',giaThue:2400000,dienTich:25,tinhTrangPhong:'Trong',tenLoaiPhong:'Phòng trọ',tenPhuongXa:'Hải Châu',diaChiChiTiet:'Đà Nẵng',soTienIch:3}],total:1,page:1,pageSize:9};
const metrics={trainCount:168,testCount:42,trainedAt:'2026-12-18',linearRegression:{mae:100000,rmse:130000,r2:.96},knnRegression:{mae:200000,rmse:220000,r2:.8},note:'Demo'};
let fail=false;
const requests=[];
const listeners={};
const context=vm.createContext({
  document:{querySelector:get,addEventListener(){}},
  window:{addEventListener(event,fn){listeners[event]=fn}},
  location:{hash:''},URLSearchParams,console,setTimeout,clearTimeout,
  fetch:async (url,options)=>{
    requests.push([url,options.method]);
    if(fail&&url==='/api/catalogs')throw new Error('API offline');
    let data,status=200;
    if(url==='/api/catalogs')data=catalog;
    else if(url==='/api/auth/me'){status=401;data={message:'Đăng nhập'};}
    else if(url.startsWith('/api/rooms?'))data=result;
    else if(url==='/api/ml/metrics')data=metrics;
    else throw new Error('Unexpected '+url);
    return {ok:status<400,status,json:async()=>data};
  }
});
(async()=>{
  await vm.runInContext(source,context);
  // render() launches listRooms asynchronously.
  await new Promise(r=>setImmediate(r));
  assert.match(get('#app').innerHTML,/Tìm nơi ở phù hợp/);
  assert.match(get('#results').innerHTML,/Phòng kiểm thử/);
  assert.match(get('#nav').innerHTML,/\/swagger\/index.html/);
  context.location.hash='#ml';
  await vm.runInContext('render()',context);
  assert.match(get('#app').innerHTML,/Dự đoán giá thuê bằng học máy/);
  assert.match(get('#metrics').innerHTML,/Ridge Regression/);
  assert.match(get('#metrics').innerHTML,/KNN Regression/);
  assert.equal(requests.some(([url])=>url==='/api/ml/metrics'),true);
  console.log('PASS: frontend home, mock API room list, Swagger navigation, ML metrics.');
})().catch(e=>{console.error(e);process.exitCode=1;});
