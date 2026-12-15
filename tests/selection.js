const assert=require('assert'),fs=require('fs');
const script=fs.readFileSync('src/ui.html','utf8').split('<script>')[1].split('</script>')[0];
const es={},get=id=>es[id]??={value:'',checked:false,dataset:{},classList:{toggle(){}},append(){},replaceChildren(){},setAttribute(){},children:[]};
global.document={getElementById:get,createElement:()=>get(Math.random()),querySelectorAll:()=>[]};
let receive,last;global.chrome={webview:{postMessage(m){last=m},addEventListener:(k,f)=>receive=f}};
eval(script+`
receive({data:{type:'rows',rows:[{id:'a',title:'Local',stamp:Date.now()}]}});
receive({data:{type:'cloud',rows:[{id:'a',title:'Remote',current:true},{id:'b',title:'Pinned',pin:true}]}});
assert.deepEqual(visible,['g:a']);
$('all').onclick();$('codex').onclick();assert.deepEqual(visible,['a']);assert.equal(selected.size,0);$('all').onclick();
$('gpt').onclick();assert.deepEqual(visible,['g:a']);assert.equal(selected.size,0);$('all').onclick();$('del').onclick();
assert.deepEqual(last.ids,[]);assert.deepEqual(last.cloud,['a']);
$('q').value='Remote';$('q').oninput();assert.deepEqual(visible,['g:a']);
receive({data:{type:'done',ids:['g:a']}});assert.deepEqual([...selected],[]);
console.log('PASS ChatGPT first, identical IDs, active chat, pin protection, platform isolation and filters');
`);
