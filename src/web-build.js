// Makes the one-file web demo from web.html and the bear shader.  Run in the project folder: node src/web-build.js
const fs=require('fs'),p=require('path'),f=n=>fs.readFileSync(p.join(__dirname,n),'utf8').replace(/\r\n/g,'\n');
const frag=f('bear.frag').replace('#version 330','#version 300 es\nprecision highp float;\nprecision highp int;');
// One call of pixel() compiles about five times faster in Windows browsers; the page smooths by drawing larger instead.
const web=frag.slice(0,frag.indexOf('void main(){'))+'void main(){ frag=pixel(gl_FragCoord.xy); }';
const page=f('web.html').replace('@@FRAG@@',()=>web).replace('@@STRIP@@',f('loading-bear.txt').trim())
  .replace('@@LOADING@@',()=>'data:image/png;base64,'+fs.readFileSync(p.join(__dirname,'loading-bear.png')).toString('base64'));
const size=Math.round(fs.statSync(p.join(__dirname,'..','BearCursor.exe')).size/1024);
const get=`<a class="get" href="BearCursor.exe" download>下載到 Windows 桌面</a>
<p class="soft">免費，${size} KB，不用安裝。需要 Windows 10 或 11 的電腦。</p>
<details><summary>怎麼使用</summary><ul>
<li>連點兩下 BearCursor.exe，小熊就會來到箭頭旁邊。</li>
<li>要關閉時，在螢幕右下角的小熊圖示按右鍵，選「結束」。</li>
<li>這是個人做的小程式，沒有數位簽章，Windows 第一次可能會提醒「不明的發行者」。信任這個來源再執行。</li>
<li>程式不會連上網路，也不會記錄你打的字。</li>
</ul></details>
`;
const out=(n,s)=>fs.writeFileSync(p.join(__dirname,'..',n),s);
out('小熊試玩.html',page.replace('<!--DOWNLOAD-->',''));                    // one file, works offline
out('index.html',page.replace('<!--DOWNLOAD-->',()=>get).replace('<title>愛心小熊試玩</title>','<title>愛心小熊</title>'));   // GitHub Pages home
