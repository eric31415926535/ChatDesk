(action,id,title,protectPin)=>{
 if(location.origin!=='https://chatgpt.com')throw Error('請先登入 ChatGPT');
 const all=(sel,el=document)=>Array.from(el.querySelectorAll(sel)).filter(e=>e.getClientRects().length);
 const links=()=>all('nav a[href^="/c/"], #history a[href^="/c/"], [data-testid="history-sidebar"] a[href^="/c/"]').filter(a=>/^\/c\/[\da-f-]{32,36}$/i.test(a.pathname));
 const key=a=>a.pathname.slice(3);
 const name=a=>(a.querySelector('[dir="auto"]')||a).innerText.trim().split('\n')[0];
 const pinned=a=>!!a.querySelector('[data-testid*="pin"],[aria-label*="置頂"],[aria-label*="Pinned"]');
 const active=a=>location.pathname.endsWith('/c/'+key(a))||a.getAttribute('aria-current')==='page';
 if(action==='list')return links().map(a=>({id:key(a),title:name(a),current:active(a),pin:pinned(a)})).filter(a=>a.title);
 const found=links().filter(a=>key(a)===id);
 if(action==='gone')return found.length===0&&!location.pathname.endsWith('/c/'+id)&&!all('[role="dialog"],[role="alertdialog"]').length&&!!document.querySelector('nav,#history,[data-testid="history-sidebar"]');
 if(action==='open'&&found.length===0)return false;
 if(found.length!==1||name(found[0])!==title)throw Error('聊天已變動，請重新整理');
 if(action==='read'){found[0].click();return true}
 const a=found[0],menu=all('[role="menu"]'),dialogs=all('[role="dialog"],[role="alertdialog"]');
 const unique=(xs,label)=>{
 if(xs.length>1)throw Error(label+'有多個符合項目，已停止以避免誤刪');
 return xs[0];
 };
 const label=e=>(e.innerText||e.getAttribute('aria-label')||'').trim().split(/[\n\t]/)[0].replace(/[.…]+$/,'').trim();
 const press=b=>{
 if(!b||b.disabled||b.getAttribute('aria-disabled')==='true')return false;
 b.click();return true;
 };
 function trigger(){
 const selector='button[aria-haspopup="menu"],[role="button"][aria-haspopup="menu"],[data-testid$="-options"],button[aria-label],[role="button"][aria-label]';
 const row=a.closest?.('[data-sidebar-archive-chatgpt-id],[data-sidebar-cycle-item]');
 if(row){
 const peers=Array.from(row.querySelectorAll('a[href*="/c/"]'));
 if(peers.length!==1||peers[0]!==a)throw Error('聊天列包含多個連結，已停止');
 const buttons=all('button[aria-haspopup="menu"],[role="button"][aria-haspopup="menu"]',row);
 if(buttons.length)return unique(buttons,'聊天列的選單按鈕');
 }
 for(let scope=a,depth=0;scope&&depth<8;scope=scope.parentElement,depth++){
 if(scope!==a){
 const peers=Array.from(scope.querySelectorAll('a[href*="/c/"]'));
 if(peers.length!==1||peers[0]!==a)break;
 }
 const options=all(selector,scope).filter(b=>b!==a&&(
 b.getAttribute('aria-haspopup')==='menu'||/-options$/.test(b.getAttribute('data-testid')||'')||
 /^(?:開啟對話選項|開啟聊天選項|聊天選項|更多選項|更多操作|對話選項|打开对话选项|更多选项|Open conversation options|Chat options|More options|More actions)$/i.test(b.getAttribute('aria-label')||'')));
 if(options.length)return unique(options,'聊天列的選單按鈕');
 }
 }
 if(action==='open'){
 if(menu.length||dialogs.length||protectPin&&pinned(a))throw Error('請關閉選單或確認置頂狀態');
 a.scrollIntoView({block:'center'});
 for(const target of [a,a.parentElement]){
 if(!target?.dispatchEvent)continue;
 if(typeof PointerEvent==='function')target.dispatchEvent(new PointerEvent('pointerover',{bubbles:true,pointerType:'mouse'}));
 target.dispatchEvent(new MouseEvent('mouseover',{bubbles:true}));
 }
 const b=trigger();
 if(!b)return false;
 window.__deskTarget={b,id,title,anchor:a};
 return press(b);
 }
 const context=window.__deskTarget;
 if(!context||context.id!==id||context.title!==title)throw Error('聊天目標已變動，請重新整理');
 const norm=x=>x.normalize('NFC').replace(/[\u200b\u200e\u200f\ufeff]/g,'').replace(/\s+/g,' ').trim();

 if(action==='menu'){
 const m=unique(menu,'聊天選單');
 if(!m)return false;
 const b=context.b;
 if(b!==trigger())throw Error('選單與聊天列不符，已停止');
 const controls=b.getAttribute('aria-controls');
 if(controls&&controls!==m.id)throw Error('選單與聊天列不符，已停止');
 if(b.getAttribute('aria-expanded')!=='true'&&b.getAttribute('data-state')!=='open'&&!controls)return false;
 const items=all('[role="menuitem"],button:not([role])',m);
 if(!items.length)return false;
 if(protectPin&&items.some(e=>/^(取消釘選|取消置頂|Unpin)/i.test(label(e))))throw Error("這筆聊天已置頂，已停止。請關閉選單並取消勾選該筆聊天。");
 if(protectPin&&!items.some(e=>/^(?:(?:Pin)(?: chat| conversation)?|(?:置頂|釘選|固定|置顶)(?:此)?(?:聊天|對話|对话)?)$/i.test(label(e))))throw Error('未找到釘選選項，無法確認是否已置頂，已停止');
 const remove=unique(items.filter(e=>/^(?:Delete(?: chat| conversation)?|(?:刪除|删除)(?:此)?(?:聊天|對話|对话)?)$/i.test(label(e))),'選單中的刪除項目');
 if(!remove)return false;
 if(dialogs.length)throw Error('已存在其他確認視窗');
 context.bound=!!controls&&controls===m.id&&context.anchor===a;
 if(!context.bound)throw Error('未能核實選單來源，已跳過');
 context.menu=true;return press(remove);
 }
 if(action==='confirm'){
 if(!context.menu)throw Error('未確認聊天選單');
 const dialog=unique(dialogs,'刪除確認視窗');
 if(!dialog)return false;
 const text=norm(dialog.innerText), expected=norm(title);
 const exact=Array.from(dialog.querySelectorAll('strong,b,[data-thread-title]')).some(x=>norm(x.innerText)===expected);
 const quoted=[['「','」'],['“','”'],['"','"'],['《','》']].some(([l,r])=>text.includes(l+expected+r));
 if(!expected||!(exact||quoted||['刪除 '+expected+'？','Delete '+expected+'?'].includes(text)))throw Error('確認視窗標題與勾選時不同，已跳過');
 if(!context.bound||context.anchor!==a||context.b.isConnected===false)throw Error('聊天的原始列已變動，已跳過');
 const refs=Array.from(dialog.querySelectorAll('a[href^="/c/"]')).filter(x=>x.pathname);
 if(refs.some(x=>key(x)!==id))throw Error('確認視窗指向另一筆對話');
 const confirm=unique(all('button,[role="button"]',dialog).filter(b=>/^(?:Delete(?: chat| conversation)?|(?:確認|确认)?(?:刪除|删除)(?:聊天|對話|对话)?)$/i.test(label(b))),'視窗中的刪除按鈕');
 if(!press(confirm))return false;
 delete window.__deskTarget;return true;
 }
}




