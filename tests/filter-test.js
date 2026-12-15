const assert=require('assert'),fs=require('fs');
const src=fs.readFileSync('src/ui.html','utf8').split('<script>')[1].split('</script>')[0];
const es={},get=id=>es[id]??={value:'',checked:false,dataset:{},append(){},replaceChildren(){},setAttribute(){},children:[]};
global.document={getElementById:get,createElement:()=>get(Math.random()),querySelectorAll:()=>[]};
let receive;global.chrome={webview:{postMessage(){},addEventListener:(k,f)=>receive=f}};
eval(src+`
$('codex').onclick();const data=[{id:'a',title:'Guardian review',sub:true},{id:'b',title:'Guardian review',sub:false},{id:'c',title:'Other',sub:true}].map(c=>({...c,stamp:Date.now()}));
receive({data:{type:'rows',rows:data}});
assert.deepEqual(visible,['b']);assert.equal(focusId,'b');
$('system').checked=true;$('system').oninput();$('all').onclick();assert.equal(selected.size,3);show(data[0]);
$('system').checked=false;$('system').oninput();assert.equal(selected.size,0);assert.equal(focusId,'b');$('all').onclick();assert.deepEqual([...selected],['b']);
receive({data:{type:'rows',rows:[data[0]]}});assert.equal(focusId,'');assert.equal(visible.length,0);
console.log('PASS visibility, preview, toggle, selection, same title, empty list');
`);

