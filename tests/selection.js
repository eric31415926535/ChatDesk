const assert=require('assert'),fs=require('fs');
global.window=global;global.location=new URL('https://chatgpt.com/c/'+'a'.repeat(36));global.MutationObserver=class{observe(){}};global.setTimeout=()=>{};
function mock(k){let box;return {pathname:'/c/'+k.repeat(36),innerText:k,getClientRects:()=>[1],getAttribute:()=>null,querySelector:s=>s.startsWith('input')?box:null,prepend:b=>box=b}}
const links=[mock('a'),mock('b')];
global.document={querySelectorAll:()=>links,createElement:()=>({dataset:{},style:{},addEventListener(k,f){this[k]=f}})};
eval(fs.readFileSync('src/inject.js','utf8'));
for(const a of links){const b=a.querySelector('input');assert(!b.disabled);b.checked=true;b.change()}
assert.deepEqual(__deskSelection(false).map(x=>x.title),['b','a']);
__deskDone('b'.repeat(36));assert.deepEqual(__deskSelection(false).map(x=>x.title),['a']);assert(links[0].querySelector('input').checked);
console.log('PASS current chat selected, processed last, pending selection retained');


