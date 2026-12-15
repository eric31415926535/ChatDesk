(()=>{
 if(location.origin!=='https://chatgpt.com'||window.__deskMounted)return;
 window.__deskMounted=true;
 const selected=new Map();
 const selector='nav a[href^="/c/"], #history a[href^="/c/"], [data-testid="history-sidebar"] a[href^="/c/"]';
 let running=false,started=false,token=0;
 const historyLinks=()=>Array.from(document.querySelectorAll(selector)).filter(a=>/^\/c\/[\da-f-]{32,36}$/i.test(a.pathname)&&a.getClientRects().length);
 const more=/^(?:查看更多|顯示更多|顯示更多內容|載入更多|加载更多|显示更多|展開更多|看更多)(?:聊天|對話|对话|聊天紀錄|聊天记录)?$|^(?:see|show|load|view) more(?: chats| conversations)?$/i;
 function begin(){
 if(running)return;
 const seq=++token;started=running=true;
 let scrolled=false,lastKey='',wait=0,scroll=null,initial=0,passes=0;
 function finish(){
 if(seq!==token)return;
 running=false;
 if(scroll)scroll.scrollTop=initial;
 }
 function tick(){
 if(seq!==token)return;
 if(document.hidden||document.querySelector('[role="dialog"],[role="alertdialog"],[role="menu"]'))return finish();
 const links=historyLinks(),last=links[links.length-1];
 if(!last){started=false;return finish()}
 const root=last.closest('#history,[data-testid="history-sidebar"],nav');
 if(!root)return finish();
 const key=links.length+'|'+last.pathname;
 if(key===lastKey&&!scrolled){
 if(++wait>=16)return finish();
 return setTimeout(tick,500)
 }
 if(++passes>1000)return finish();
 const choices=Array.from(root.querySelectorAll('button,[role="button"]')).filter(b=>{
 const label=(b.innerText||b.getAttribute('aria-label')||'').trim().replace(/[.…。]+$/,'').trim();
 return more.test(label)&&b.getClientRects().length&&!b.closest('a,[role="menu"],[role="dialog"]')&&(last.compareDocumentPosition(b)&4);
 });
 if(choices.length>1)return finish();
 const button=choices[0];
 if(button){
 if(button.disabled||button.getAttribute('aria-disabled')==='true'){
 if(++wait>=16)return finish();
 return setTimeout(tick,500)}
 lastKey=key;scrolled=false;wait=0;button.click();
 }else{
 if(scrolled&&key===lastKey){if(++wait>=16)return finish();return setTimeout(tick,500)}
 let p=last.parentElement;
 while(p&&p!==document.body&&p!==document.documentElement){
 if(p.scrollHeight>p.clientHeight+4&&/auto|scroll/.test(getComputedStyle(p).overflowY))break;
 p=p.parentElement;
 }
 if(!p||p===document.body||p===document.documentElement){
 if(++wait<5)return setTimeout(tick,500);
 return finish()}
 if(!scroll){scroll=p;initial=p.scrollTop}
 if(scroll!==p)return finish();
 lastKey=key;scrolled=true;wait=0;p.scrollTop=p.scrollHeight;
 }
 setTimeout(tick,650)
 }
 setTimeout(tick,350)
 }
 window.__deskExpand=begin;
 window.__deskStop=()=>{token++;running=false;started=true};

 let pending=false;
 function update(){
 pending=false;
 if(!started&&historyLinks().length)begin();
 for(const a of document.querySelectorAll(selector)){
 if(!/^\/c\/[\da-f-]{32,36}$/i.test(a.pathname))continue;
 const id=a.pathname.slice(3),title=(a.querySelector('[dir="auto"]')||a).innerText.trim().split('\n')[0];
 if(!title)continue;
 let box=a.querySelector('input[data-chatdesk]');
 if(!box){
 box=document.createElement('input');box.type='checkbox';box.dataset.chatdesk='1';
 box.style.cssText='appearance:auto!important;display:block!important;flex:0 0 16px!important;width:16px!important;height:16px!important;accent-color:#10a37f;margin:0 9px 0 1px!important;cursor:pointer;position:relative;z-index:2';
 box.addEventListener('click',e=>e.stopPropagation());
 box.addEventListener('change',()=>{const k=a.pathname.slice(3);if(box.checked)selected.set(k,{id:k,title:box.title});else selected.delete(k)});
 a.prepend(box)}
 box.title=title;
 box.disabled=!!a.querySelector('[data-testid*="pin"],[aria-label*="置頂"],[aria-label*="Pinned"]');
 if(box.disabled)selected.delete(id);box.checked=selected.has(id);
 }}
 new MutationObserver(()=>{if(!pending){pending=true;requestAnimationFrame(update)}}).observe(document.documentElement,{subtree:true,childList:true,attributes:true,attributeFilter:['href','aria-current']});
 window.__deskDone=id=>{selected.delete(id);update()};
 window.__deskSelection=clear=>{if(clear)selected.clear();update();return [...selected.values()].sort((a,b)=>Number(location.pathname.endsWith("/c/"+a.id))-Number(location.pathname.endsWith("/c/"+b.id)))};update();
})()


