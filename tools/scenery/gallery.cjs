'use strict';
// A single offline file for inspecting the actual Godot captures at full scale.
const fs=require('node:fs'),path=require('node:path');
const root=path.join(__dirname,'../..');
const read=name=>fs.readFileSync(path.join(root,name));
const catalog=require('../../Data/backgrounds.json');
const {locations}=require('../../Data/locations.json');
const notes={
    tokyo:['Tokyo Bay from Odaiba','Rainbow Bridge · Azabudai Hills · Tokyo Tower · Toranomon · Skytree'],
    seoul:['Along the Han River','Parc.1 · 63 Building · N Seoul Tower · Lotte World Tower · Banpo Bridge'],
    osaka:['Dōtonbori canal','Tombori River Walk · Ebisu wheel · canal-side signs and lanterns'],
    dubai:['Creek Harbour','Downtown Dubai · Burj Khalifa · Emirates Towers · Museum of the Future'],
    'abu-dhabi':['Corniche from the marina','Etihad Towers · coastal high-rises · Emirates Palace'],
    'hong-kong':['Victoria Harbour · Wan Chai to West Kowloon','Central Plaza · Bank of China Tower · Two IFC · International Commerce Centre'],
    'las-vegas':['The Strip from the east','Welcome to Fabulous Las Vegas · Mandalay Bay · Luxor · Excalibur · New York-New York · MGM Grand · Planet Hollywood · Cosmopolitan · Rio · Paris · Caesars Palace · Hard Rock · Treasure Island · Venetian · Sphere · Wynn · Trump International · Resorts World · Fontainebleau · SAHARA · The STRAT'],
    'san-francisco':['San Francisco Bay from the Pacific','Golden Gate Bridge · Angel Island · Alcatraz · Coit Tower · Fort Point'],
    'new-york':['Midtown from Queens','Empire State Building · Chrysler Building · Billionaires’ Row · Central Park Tower'],
    chicago:['Lake Michigan','Willis Tower · riverfront · Navy Pier · John Hancock Center'],
    beijing:['Guomao from the southeast','China Zun · CCTV Headquarters · western ridges'],
    hawaii:['Waikīkī from the water','Sheraton · Royal Hawaiian · Diamond Head · beach and palms'],
    shanghai:['Pudong from the Bund','Oriental Pearl · World Financial Center · Jin Mao · Shanghai Tower · Aurora Plaza']
};
const phases=['morning','noon','sunset','night'];
const entries=catalog.profiles.map(p=>{
    const loc=locations.find(l=>l.id===p.id);
    const images=phases.map(k=>'data:image/png;base64,'+read('artifacts/scenery-'+p.id+'-'+k+'.png').toString('base64'));
    return [loc.name,...notes[p.id],images];
});
const html=`<!doctype html>
<html lang="en"><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Vertical District · Skylines</title>
<style>
@font-face{font-family:Jersey;src:url(data:font/ttf;base64,${read('Assets/Type/Jersey10-Regular.ttf').toString('base64')})}
*{box-sizing:border-box}body{margin:0;color:#e5f4ff;background:#091322;font:16px/1.45 system-ui,sans-serif}
main{width:min(97vw,1700px);margin:auto;padding:20px 10px}
header,nav,footer,.tools{display:flex;align-items:center;gap:8px;flex-wrap:wrap}
header{height:46px;color:#75dafe;letter-spacing:3px;border-bottom:1px solid #264662;font:24px Jersey}
header span{margin-left:auto;letter-spacing:1px;color:#c2d5ee}
h1{font:clamp(34px,4vw,60px)/1 Jersey;margin:12px 0 0}
#place{color:#90b3d4;font-size:16px;margin:2px 0 16px}
.tools,footer{justify-content:space-between}
button,select{background:#112840;color:#d9edff;border:1px solid #3b5873;border-radius:4px;padding:8px 14px;cursor:pointer;font:22px/1.1 Jersey}
button[aria-pressed=true],button:hover,select:hover{background:#205183;border-color:#65c7ec;color:white}
button:focus-visible,select:focus-visible{outline:2px solid #ffe4a0;outline-offset:3px}
#window{overflow:auto;line-height:0;border:1px solid #355670;max-height:70vh;background:#20313b}
#window img{display:block;width:100%;margin-bottom:var(--trim,-9.48%);image-rendering:pixelated}
#window.actual img{width:max-content;margin-bottom:-158px}
footer{padding:10px 0 16px;color:#a6c6df}footer b{font:24px Jersey;color:#ebf5ff}
p,details{color:#98b3cd;margin:10px 0;font-size:14px}pre{white-space:pre-wrap}summary{cursor:pointer}
@media(max-width:700px){main{padding-top:6px}header{font-size:18px}button,select{font-size:19px;padding:7px}nav{gap:4px}#window{max-height:60vh}}
</style>
<main><header>VERTICAL DISTRICT<span id="count"></span></header>
<div class="tools"><div><h1 id="city"></h1><p id="place"></p></div>
<nav aria-label="Location"><button id="prev" aria-label="Previous city">←</button><select id="where" aria-label="Choose city"></select><button id="next" aria-label="Next city">→</button></nav></div>
<div id="window"><img id="shot" alt=""></div>
<footer><nav id="hours" aria-label="Time of day"><button>08:12</button><button>12:30</button><button>Sunset</button><button>22:00</button></nav><button id="zoom">View actual pixels</button></footer>
<footer><b id="features"></b></footer>
<p>Use ← and → to change location. Press 1 to 4 to switch the light. Each view is a frame captured in Godot with the playable tower hidden. Distances and viewing angles are compressed for the cutaway.</p>
<details><summary>Font license</summary><pre>${read('Assets/Type/Jersey10-OFL.txt').toString().replaceAll('&','&amp;').replaceAll('<','&lt;')}</pre></details>
</main>
<script>
const data=${JSON.stringify(entries).replaceAll('<','\\u003c')};
const field=id=>document.getElementById(id);
let city=0,time=1;
data.forEach((row,i)=>field('where').add(new Option(row[0],i)));
const hours=[...field('hours').children];
function show(){
  const [name,view,features,frames]=data[city];
  field('where').value=city;
  field('city').textContent=name;
  field('count').textContent=String(city+1).padStart(2,'0')+' / '+data.length;
  field('place').textContent=view;
  field('features').textContent=features;
  hours.forEach((button,i)=>button.setAttribute('aria-pressed',String(i===time)));
  field('shot').alt=name+' · '+hours[time].textContent;
  field('shot').style.setProperty('--trim',name==='Las Vegas'?'-6.17%':'-9.48%');
  field('shot').src=frames[time];
}
function move(step){city=(city+step+data.length)%data.length;show()}
field('prev').onclick=()=>move(-1);
field('next').onclick=()=>move(1);
field('where').onchange=e=>{city=Number(e.target.value);show()};
hours.forEach((button,i)=>button.onclick=()=>{time=i;show()});
field('zoom').onclick=e=>{const actual=field('window').classList.toggle('actual');e.target.textContent=actual?'Fit to window':'View actual pixels'};
document.addEventListener('keydown',e=>{
  if(e.target.tagName==='SELECT'||e.metaKey||e.ctrlKey||e.altKey)return;
  if(e.key==='ArrowRight'||e.key==='ArrowLeft'){e.preventDefault();move(e.key==='ArrowRight'?1:-1)}
  if(/^[1-4]$/.test(e.key)){time=Number(e.key)-1;show()}
});
show();
</script></html>`;
fs.writeFileSync(path.join(root,'artifacts/VerticalDistrict-Skylines.html'),html);
console.log(entries.length*4,'views,',Buffer.byteLength(html),'bytes');
