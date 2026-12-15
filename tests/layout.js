const assert=require('assert'),fs=require('fs');
const html=fs.readFileSync('src/ui.html','utf8');
assert(html.includes('<button id="gpt">ChatGPT</button><button id="codex">Codex</button>'));
assert(!html.includes('id="both"'));
assert(html.indexOf('id="rows"')<html.indexOf('</aside>'));
console.log('PASS shared sidebar');
