const fs=require('fs'),assert=require('assert');
const script=fs.readFileSync('src/inject.js','utf8');
let queue=[],clicks=0,n=1,stall=false;
global.location=new URL('https://chatgpt.com/');
global.window=global;global.setTimeout=f=>queue.push(f);global.MutationObserver=class{observe(){}};
const root={querySelectorAll:()=>[other,btn],parentElement:null,scrollHeight:0,clientHeight:0};
const btn={innerText:'查看更多',getClientRects:()=>[1],getAttribute:()=>null,closest:()=>null,compareDocumentPosition:()=>2,click(){clicks++;if(!stall)n++}};
const other={...btn,innerText:'刪除聊天',click(){throw Error('wrong control')}};
const box={};const link=i=>({pathname:'/c/'+String(i).padStart(36,'0'),innerText:'title'+i,querySelector:s=>s.startsWith('input')?box:null,getAttribute:()=>null,closest:()=>root,parentElement:root,compareDocumentPosition:()=>4,getClientRects:()=>[1]});
global.document={documentElement:{},hidden:false,querySelector:()=>null,querySelectorAll:()=>Array.from({length:n},(_,i)=>link(i))};
root.querySelectorAll=()=>n<4?[other,btn]:[other];
eval(script);
function drain(){for(let i=0;i<100&&queue.length;i++)queue.shift()();assert(!queue.length)}
drain();assert.equal(clicks,3);assert.equal(n,4);
n=1;stall=true;window.__deskExpand();drain();assert.equal(clicks,4);
console.log('PASS multi-page, end, stalled page, unrelated control');
window.__deskExpand();window.__deskStop();drain();assert.equal(clicks,4);
n=4;root.scrollHeight=500;root.clientHeight=200;global.getComputedStyle=()=>({overflowY:'auto'});
let pos=12;Object.defineProperty(root,'scrollTop',{get(){return pos},set(v){pos=v;if(v===500&&n<7)n++}});
window.__deskExpand();drain();assert.equal(n,7);assert.equal(pos,12);console.log('PASS stop, lazy loading and scroll restoration');


