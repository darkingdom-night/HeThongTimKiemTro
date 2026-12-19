'use strict';
(() => {
 const launcher=document.getElementById('chat-launcher'), panel=document.getElementById('chat-panel');
 const menu=document.getElementById('dnh-assistant');
 const triggers=[launcher,menu].filter(Boolean);
 if(!panel||!triggers.length)return;
 let lastTrigger=launcher||menu;
 const close=document.getElementById('chat-close'),reset=document.getElementById('chat-reset'),messages=document.getElementById('chat-messages'),form=document.getElementById('chat-form'),input=document.getElementById('chat-input'),send=document.getElementById('chat-send'),suggestions=document.getElementById('chat-suggestions');
 let context=null,busy=false,revision=0;
 const initial=['Tìm trọ dưới 3 triệu','Studio Hải Châu','Dự đoán giá phòng','Cách đặt cọc'];
 function bubble(text,role){const el=document.createElement('p');el.className='chat-bubble '+role;el.textContent=text;messages.append(el);messages.scrollTop=messages.scrollHeight;return el;}
 function makeSuggestions(values){
   suggestions.replaceChildren();for(const value of (values||[]).slice(0,4)){const b=document.createElement('button');b.type='button';b.textContent=value;b.disabled=busy;b.addEventListener('click',()=>ask(value));suggestions.append(b);}
 }
 function open(yes,trigger){
   if(trigger)lastTrigger=trigger;
   panel.hidden=!yes;
   for(const button of triggers)button.setAttribute('aria-expanded',String(yes));
   if(yes)input.focus({preventScroll:true});
   else lastTrigger.focus({preventScroll:true});
 }
 function intro(){
   messages.replaceChildren();bubble('Xin chào! Mình là trợ lý tìm trọ DaNangHome. Bạn muốn tìm phòng theo khu vực, giá thuê, tiện ích hay dự đoán giá?', 'bot');makeSuggestions(initial);
 }
 function roomCards(rooms){
   if(!Array.isArray(rooms)||!rooms.length)return;
   const group=document.createElement('div');group.className='chat-room-list';
   for(const room of rooms.slice(0,5)){
     const item=document.createElement('article');item.className='chat-room';
     const title=document.createElement('strong');title.textContent=room.title;
     const info=document.createElement('p');info.textContent=room.address+' · '+room.area+' m²';
     const price=document.createElement('span');price.className='chat-price';price.textContent=Number(room.price).toLocaleString('vi-VN')+' đ/tháng';
     const button=document.createElement('button');button.type='button';button.textContent='Xem chi tiết';button.dataset.action='detail';button.dataset.id=room.id;button.addEventListener('click',()=>open(false));
     item.append(title,info,price,button);group.append(item);
   }
   messages.append(group);messages.scrollTop=messages.scrollHeight;
 }
 function state(pending){busy=pending;send.disabled=pending;for(const b of suggestions.querySelectorAll('button'))b.disabled=pending;}
 async function ask(raw){
   const text=String(raw||'').trim();if(busy||!text)return;
   if(text.length>500){bubble('Vui lòng nhập không quá 500 ký tự.','bot');return;}
   const current=revision;input.value='';bubble(text,'user');state(true);const pending=bubble('Đang tìm câu trả lời…','bot pending');
   try{
     const response=await fetch('/api/chatbot/message',{method:'POST',credentials:'same-origin',headers:{'Content-Type':'application/json'},body:JSON.stringify({message:text,context})});
     if(response.status===404)throw new Error('Máy chủ chưa có API chatbot. Hãy chạy đúng dự án TimTro_Chatbot_V2.');
     const result=await response.json().catch(()=>{throw new Error('Máy chủ chưa trả về dữ liệu chatbot.');});
     if(current!==revision)return;
     if(!response.ok)throw new Error(result.message||'Không thể kết nối trợ lý.');
     pending.remove();bubble(result.reply,'bot');roomCards(result.rooms);context=result.context||null;makeSuggestions(result.suggestions);
   }catch(error){
     if(current!==revision)return;
     pending.remove();bubble('Xin lỗi, không thể gửi câu hỏi. '+(error.message||'Vui lòng thử lại.'),'bot');
   }finally{if(current===revision){state(false);messages.scrollTop=messages.scrollHeight;input.focus();}}
 }
 for(const button of triggers){
   button.addEventListener('click',()=>open(panel.hidden,button));
   button.dataset.ready='1';
 }
 close.addEventListener('click',()=>open(false));
 reset.addEventListener('click',()=>{revision++;context=null;state(false);intro();input.value='';input.focus();});
 form.addEventListener('submit',e=>{e.preventDefault();ask(input.value);});
 document.addEventListener('keydown',e=>{if(e.key==='Escape'&&!panel.hidden)open(false);});
 intro();
 // The Visual Studio demo link opens the assistant immediately.
 if(typeof location!=='undefined' && new URLSearchParams(location.search).get('mo')==='chat')open(true,menu||launcher);
})();
