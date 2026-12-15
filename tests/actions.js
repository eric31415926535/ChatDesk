global.window=global;const assert=require('node:assert/strict'),run=eval('('+require('fs').readFileSync('src/actions.js','utf8').trim()+')');
global.location=new URL('https://chatgpt.com/');global.MouseEvent=class{};
const id='12345678-1234-1234-1234-123456789012';
let state=0,deleted=0,pin='釘選聊天',duplicate=false,ready=false;
const el=(innerText,click)=>({innerText,click,getClientRects:()=>[1],getAttribute:()=>null,dispatchEvent(){}});
const trigger={...el('',()=>state=1),tagName:'DIV',getAttribute:k=>k==='aria-expanded'?String(state===1):k==='aria-controls'?'menu-1':k==='aria-haspopup'?'menu':null};
const a={...el('Demo'),pathname:'/c/'+id,scrollIntoView(){},querySelector:()=>null,querySelectorAll:()=>[]};
const row={querySelectorAll:s=>s.includes('a[href')?[a]:ready&&s.includes('role="button"')?[trigger]:[]};a.parentElement=row;
const menu={id:"menu-1",...el(''),querySelectorAll:()=>[el(pin),el('刪除聊天',()=>state=2)]};
const del=el('刪除',()=>{deleted++;state=3});
const dialog={...el('刪除 Demo？'),querySelectorAll:()=>duplicate?[del,del]:[del]};
const other={...a,pathname:'/c/'+ 'b'.repeat(36)};global.document={querySelector:()=>true,querySelectorAll:s=>s.startsWith('nav')?(state===3?[other]:[other,a]):s.includes('dialog')?(state===2?[dialog]:[]):state===1?[menu]:[]};
a.closest=()=>ready?row:null;location.pathname='/c/'+id;const step=x=>run(x,id,'Demo',true);
assert.equal(step('open'),false);ready=true;assert(step('open'));pin='取消釘選聊天';assert.throws(()=>step('menu'));pin='釘選聊天';assert(step('menu'));duplicate=true;assert.throws(()=>step('confirm'));assert.equal(deleted,0);duplicate=false;const orig=a.pathname;a.pathname=other.pathname;assert.throws(()=>step('confirm'));a.pathname=orig;assert(step('confirm'));location.pathname='/';assert(step('gone'));assert.equal(deleted,1);console.log('PASS delayed sibling trigger, pin guard, duplicate guard, confirmation');




state=0;deleted=0;location.pathname='/';
assert(step('open'));menu.id='other-menu';assert.throws(()=>step('menu'));assert.equal(deleted,0);
menu.id='menu-1';assert(step('menu'));dialog.innerText='刪除 Demo plus？';assert.throws(()=>step('confirm'));dialog.innerText='刪除其他對話？';assert.throws(()=>step('confirm'));assert.equal(deleted,0);
dialog.innerText='刪除 Demo？';trigger.isConnected=false;assert.throws(()=>step('confirm'));assert.equal(deleted,0);
console.log('PASS same-title distinct IDs, unrelated menu, changed title, detached trigger');

