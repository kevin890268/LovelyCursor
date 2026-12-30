// Makes the one-file web demo from web.html and the bear shader.  Run in the project folder: node src/web-build.js
const fs=require('fs'),p=require('path'),f=n=>fs.readFileSync(p.join(__dirname,n),'utf8').replace(/\r\n/g,'\n');
const frag=f('bear.frag').replace('#version 330','#version 300 es\nprecision highp float;\nprecision highp int;');
// One call of pixel() compiles about five times faster in Windows browsers; the page smooths by drawing larger instead.
const web=frag.slice(0,frag.indexOf('void main(){'))+'void main(){ frag=pixel(gl_FragCoord.xy); }';
fs.writeFileSync(p.join(__dirname,'..','小熊試玩.html'),f('web.html').replace('@@FRAG@@',()=>web).replace('@@STRIP@@',f('loading.txt').trim())
  .replace('@@LOADING@@',()=>'data:image/png;base64,'+fs.readFileSync(p.join(__dirname,'loading.png')).toString('base64')));
