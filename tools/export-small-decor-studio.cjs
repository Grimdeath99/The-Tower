// Run node tools/export-small-decor-studio.cjs after exporting the PNG atlas.
// No Godot session or external files are needed to open the result.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const assert = require('node:assert/strict');
const root = path.join(__dirname, '..');
const read = file => fs.readFileSync(path.join(root, file));
const catalogue = read('src/VerticalDistrict.Core/DecorCatalog.cs').toString('utf8');
const units = JSON.parse(read('Data/construction.catalog.json')).minorUnitsPerMajor;
const amount = key => Number(catalogue.match(new RegExp(key+' = ([0-9_]+);'))[1].replaceAll('_',''));
const buildRate = amount('BenchCostMinor') / 100, dailyRate = amount('BenchDailyMinor');
const designs = [];
for (const match of catalogue.matchAll(/new\("([^"]+)", "([^"]+)", "([^"]+)", (\d+), (\d+), (\d+), "([^"]+)", (\d+), (\d+), (\d+), (\d+), (?:true|false), ([\d.]+)(?:, "([^"]+)")?\)/g)) {
    const [,id,name,group,rank,w,h,mount,seats,visitors,build,upkeep,fps,description] = match;
    designs.push({id,name,group,rank:+rank,w:+w,h:+h,mount,seats:+seats,visitors:+visitors,
        build:Math.round(build*buildRate)/units,upkeep:upkeep*dailyRate/units,fps:+fps,description});
}
assert.equal(designs.length,90);
assert.equal(new Set(designs.map(d=>d.id)).size,90);

function createModel(designs) {
    const items = Object.fromEntries(designs.map(d=>[d.id,d]));
    const one = designs.filter(d=>d.group==='1 Bay');
    const two = designs.filter(d=>d.group==='2 Bays');
    const gap = () => [{id:'reading-lounge',x:0,phase:0}, {id:'fern-bench',x:5,phase:1}];
    const stack = [];
    let rooms = gap(), serial = 2;
    const store = next => {
        stack.push(rooms);
        rooms = next;
    };
    const at = x => rooms.find(r=>x>=r.x && x<r.x+items[r.id].w);
    const fits = (id,x) => {
        const d=items[id];
        return d.mount==='room' && d.h===1 && x>=0 && x+d.w<=12 &&
            !rooms.some(r => x<r.x+items[r.id].w && r.x<x+d.w);
    };
    return {
        items,one,two,at,fits,
        get rooms(){return rooms},
        get canUndo(){return stack.length>0},
        place(id,x) {
            if (!fits(id,x)) return false;
            store([...rooms,{id,x,phase:serial++%4}]);
            return true;
        },
        remove(x) {
            const target = at(x);
            if (!target) return false;
            store(rooms.filter(r=>r!==target));
            return true;
        },
        reset(){store(gap())},
        clear(){store([])},
        fill(){store(one.map((d,x)=>({id:d.id,x,phase:x%4})))},
        undo(){if(stack.length) rooms=stack.pop()},
        total(key){return rooms.reduce((sum,r)=>sum+items[r.id][key],0)}
    };
}

function checkLayout() {
    const m=createModel(designs);
    assert.equal(m.one.length,12);
    assert.equal(m.two.length,6);
    const bench=m.at(5), neighbor=m.at(3);
    for(const d of m.one){
        assert(m.place(d.id,4));
        assert(m.remove(4));
        assert.equal(m.at(3),neighbor);
        assert.equal(m.at(6),bench);
    }
    for(const d of m.two) {
        assert(!m.place(d.id,4));
        assert(!m.place(d.id,11));
        assert(m.place(d.id,10));
        assert.equal(m.at(10),m.at(11));
        assert(m.remove(11));
        assert(!m.at(10));
    }
    m.fill();
    assert.equal(m.total('w'),12);
    assert.equal(m.total('visitors'),13);
    assert.equal(m.total('seats'),3);
    for(let i=0;i<12;i++){
        const before=m.rooms;
        assert(m.remove(i));
        assert(!m.at(i));
        m.undo();
        assert.equal(m.rooms,before);
    }
    m.clear();
    assert.equal(m.rooms.length,0);
    m.undo();
    assert.equal(m.at(11).id,'velvet-seat');
}
checkLayout();
if (process.argv.includes('--check-layout')) {
    console.log('Placement, removal and undo checks passed.');
    process.exit(0);
}

const index = JSON.parse(read('Assets/Rooms/frames.json'));
const sources=[], frames={}, pathKeys=new Map();
for (const id of [...designs.map(d=>d.id),'decor-states']) {
    assert(index[id],id+' missing from room index');
    frames[id]={};
    for (const [key,[sheet,x,y,w,h]] of Object.entries(index[id].frames)) {
        if (!/^(catalog-|piece-|construction-)/.test(key)) continue;
        const file=index[id].sheets[sheet];
        if(!pathKeys.has(file)) {
            const buffer=read('Assets/Rooms/'+file);
            pathKeys.set(file,{n:sources.length,w:buffer.readUInt32BE(16),h:buffer.readUInt32BE(20)});
            sources.push('data:image/png;base64,'+buffer.toString('base64'));
        }
        const img=pathKeys.get(file);
        assert(x>=0&&y>=0&&x+w<=img.w&&y+h<=img.h,id+' / '+key);
        frames[id][key]=[img.n,x,y,w,h];
    }
}
for (const d of designs) {
    assert(frames[d.id][d.mount==='room'?'catalog-0':'piece-0'],d.id);
    if (!['1 Bay','2 Bays'].includes(d.group)) continue;
    for(let i=0;i<4;i++){
        for(const state of ['catalog-'+i,'catalog-some-'+i,'catalog-busy-'+i,'catalog-closed'])
            assert.deepEqual(frames[d.id][state]?.slice(3),[40*d.w,48],d.id+' '+state);
        assert.deepEqual(frames['decor-states']['construction-'+d.w+'-'+i]?.slice(3),[40*d.w,48]);
    }
}

function studio(designs,frames,sources) {
    const m=createModel(designs), $=id=>document.getElementById(id);
    const images=sources.map(src=>{const img=new Image();img.src=src;return img});
    const groups=['1 Bay','2 Bays','Gardens','Lounges','Galleries','Atriums'];
    const asRoom=d=>d.mount==='room';
    const small=d=>groups.indexOf(d.group)>=0 && groups.indexOf(d.group)<2;
    const label=name=>name==='1 Bay'?'1 × 1 Rooms':name==='2 Bays'?'2 × 1 Rooms':name;
    const money=n=>'$'+n.toLocaleString('en-US');
    const pad=n=>String(n).padStart(2,'0');
    let tab=0,mode='build',hover=-1,phase=0,state='quiet',paused=matchMedia('(prefers-reduced-motion: reduce)').matches;
    const choices=['bonsai-nook','fern-stand'];
    const selected=()=>m.items[choices[tab]];
    const count=d=>d.seats+' seat'+(d.seats===1?'':'s');
    const stats=d=>d.w+' × '+d.h+'  ·  Rank '+d.rank+'  ·  '+(asRoom(d)?d.visitors+' max':d.mount)+'  ·  '+ count(d);
    const cost=d=>money(d.build)+'  ·  '+money(d.upkeep)+'/day';
    function paint(canvas,d,frame,display='quiet',x=0){
        let key='catalog-'+frame,id=d.id;
        if(!asRoom(d)) key='piece-'+frame;
        else if(small(d)){
            if(display==='closed')key='catalog-closed';
            else if(display==='construction'){key='construction-'+d.w+'-'+frame;id='decor-states'}
            else if(display!=='quiet')key='catalog-'+display+'-'+frame;
        }
        const set=frames[id];
        const [sheet,u,v,w,h]=set[key]||set[asRoom(d)?'catalog-0':'piece-0'];
        const ctx=canvas.getContext('2d');
        ctx.drawImage(images[sheet],u,v,w,h,x,0,w,h);
    }
    function draw(){
        const d=selected(),board=$('board'),view=$('view');
        view.width=d.w*40;view.height=d.h*48;
        paint(view,d,phase,state);
        const ctx=board.getContext('2d');
        ctx.clearRect(0,0,480,48);
        for(const r of m.rooms)paint(board,m.items[r.id],(phase+r.phase)%4,state,r.x*40);
        if(hover>=0){
            const r=m.at(hover),target=mode==='build'?null:r;
            const x=target?target.x:hover,w=target?m.items[target.id].w:mode==='build'?d.w:1;
            const ok=mode==='build'?m.fits(d.id,x):!!target;
            if(ok&&mode==='build'){ctx.globalAlpha=.55;paint(board,d,phase,state,x*40);ctx.globalAlpha=1}
            ctx.strokeStyle=ok&&mode!=='remove'?'#6cffff':'#ff716c';
            ctx.lineWidth=1;
            ctx.strokeRect(40*x+.5,.5,40*w-1,47);
        }
        $('frame').textContent='0'+(phase+1)+' / 04';
    }
    function tell(text){$('notice').textContent=text}
    function select(id){
        const d=m.items[id];
        tab=asRoom(d)?0:1;
        choices[tab]=id;
        mode=tab||d.h>1?'copy':'build';
        render();
        tell(tab?'Pieces are shown for reference. Install them inside a lobby or atrium in the game.':
            d.h>1?'This sample has one floor. Taller designs are available to inspect.':'Choose an empty bay for '+d.name+'.');
    }
    function switchTab(n){ select(choices[n]) }
    function mutate(cmd) {m[cmd]();render();tell('Layout updated. Choose a bay or undo the last change.')}
    function pick(x){
        const r=m.at(x);
        if(mode==='remove'){
            if(!m.remove(x))return tell('This bay is already empty.');
            render();return tell(m.items[r.id].name+' removed.');
        }
        if(mode==='copy'||r){
            if(!r)return tell('Choose a room on the board to copy its design.');
            select(r.id);
            return tell('Copied '+selected().name+' from bay '+pad(r.x+1)+'. Select a free bay to place another.');
        }
        const d=selected();
        if(!m.place(d.id,x))return tell('Bay '+pad(x+1)+' does not have '+d.w+' free bays in a row.');
        render();tell(d.name+' placed in bay '+pad(x+1)+'. Select another free bay to repeat.');
    }
    const bays=[];
    for(let i=0;i<12;i++){
        const cell=document.createElement('button');
        cell.textContent=pad(i+1);cell.onclick=()=>pick(i);
        cell.onfocus=cell.onmouseenter=()=>{hover=i;draw()};
        cell.onblur=cell.onmouseleave=()=>{hover=-1;draw()};
        $('bays').append(cell);bays.push(cell);
    }
    function active(el,isActive){el.setAttribute('aria-pressed',String(isActive))}
    function render(){
        const d=selected();
        for(const name of ['build','copy','remove'])active($(name),mode===name);
        $('build').disabled=tab===1||d.h>1;
        active($('rooms'),!tab);active($('pieces'),!!tab);
        $('undo').disabled=!m.canUndo;
        $('sum').textContent=m.rooms.length+' rooms   /   '+m.total('visitors')+' visitors   /   '+m.total('seats')+' seats';
        $('estimate').textContent=money(m.total('build'))+' build  ·  '+money(m.total('upkeep'))+'/day';
        bays.forEach((b,x)=>b.title='Bay '+pad(x+1)+' · '+(m.at(x)?m.items[m.at(x).id].name:'Empty'));
        const options=tab?[...new Set(designs.filter(item=>!asRoom(item)).map(item=>item.group))]:groups;
        $('group').replaceChildren(...options.map(g=>new Option(label(g),g)));
        $('group').value=d.group;
        const list=designs.filter(item=>item.group===d.group),p=Math.floor(list.indexOf(d)/6);
        $('page').textContent=(p+1)+' / '+Math.ceil(list.length/6);
        $('prev').disabled=p===0;
        $('next').disabled=(p+1)*6>=list.length;
        $('prev').onclick=()=>select(list[(p-1)*6].id);
        $('next').onclick=()=>select(list[(p+1)*6].id);
        $('cards').replaceChildren();
        for(const design of list.slice(p*6,p*6+6)){
            const b=document.createElement('button'),c=document.createElement('canvas');
            c.width=design.w*40;c.height=design.h*48;
            paint(c,design,0);b.append(c);
            for(const line of [design.name,stats(design),cost(design)]){
                const s=document.createElement('span');s.textContent=line;b.append(s);
            }
            active(b,design===d);b.onclick=()=>select(design.id);$('cards').append(b);
        }
        $('name').textContent=d.name;
        $('desc').textContent=d.description||'Individual furnishing for a lobby or atrium.';
        $('details').textContent=stats(d)+'  ·  '+cost(d);
        $('state').value=state;
        $('play').textContent=paused?'Play':'Pause';
        draw();
    }
    $('rooms').onclick=()=>switchTab(0);
    $('pieces').onclick=()=>switchTab(1);
    $('group').onchange=()=>select(designs.find(d=>d.group===$('group').value).id);
    for(const cmd of ['reset','clear','fill','undo']) $(cmd).onclick=()=>mutate(cmd);
    for(const key of ['build','copy','remove']) $(key).onclick=()=>{
        mode=key;render();
        tell(key==='copy'?'Select either bay of a room to copy its design.':key==='remove'?'Choose an occupied bay to remove the entire room.':'Select a free bay to place '+selected().name+'.');
    };
    $('state').onchange=()=>{state=$('state').value;draw()};
    $('play').onclick=()=>{paused=!paused;$('play').textContent=paused?'Play':'Pause'};
    $('step').onclick=()=>{paused=true;$('play').textContent='Play';phase=(phase+1)%4;draw()};
    Promise.all(images.map(i=>i.decode())).then(()=>{
        render();
        setInterval(()=>{if(!paused&&!document.hidden){phase=(phase+1)%4;draw()}},500);
    }).catch(e=>{tell('Could not open the sprite atlas.');console.error(e)});
}

const html=`<!DOCTYPE html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1"><title>Decor studio · Vertical District</title>
<style>
*{box-sizing:border-box}body{margin:0;color:#dfeefa;background:#07101d;font:15px "Segoe UI",sans-serif;color-scheme:dark}main{width:min(1210px,96%);margin:2vh auto}header,.row,.spread{display:flex;align-items:center;gap:8px;flex-wrap:wrap}header,.spread{justify-content:space-between}header{margin-bottom:14px}
h1,h2,p{margin:0}h1{font-size:27px}h2{font-size:21px}p{color:#b4cbe0;line-height:1.55}
.brand{font:bold 12px Consolas,monospace;text-transform:uppercase;letter-spacing:3px;color:#77d9fc}
#sum{font-size:18px;font-weight:600;white-space:pre}#estimate{color:#80e7b6;text-align:right;font-size:15px}
button,select{cursor:pointer;background:#142b42;color:inherit;border:1px solid #335475;border-radius:4px;padding:8px 13px;font:600 14px "Segoe UI",sans-serif}
button:hover,select:hover{border-color:#72dafa;background:#1a3b59}
button:disabled{opacity:.42;cursor:default}
button[aria-pressed=true]{color:white;border-color:#76deff;background:#153e61;box-shadow:inset 0 -3px 0 #5ddcff}
#remove{color:#ffafa2}#remove[aria-pressed=true]{background:#4f252a;border-color:#ff867f;box-shadow:none}
section{background:linear-gradient(130deg,#112439,#0a182a);border:1px solid #274662;border-radius:8px;padding:16px}
#deck{position:relative;margin:12px 0 7px;background:#112940}
canvas{image-rendering:pixelated;display:block}
#board{width:100%;margin-bottom:27px}
#bays{position:absolute;inset:0 0 -27px;display:grid;grid-template-columns:repeat(12,1fr)}
#bays button{display:flex;justify-content:center;align-items:end;background:linear-gradient(to top,#183451 26px,transparent 26px);border:0;border-left:1px solid #91baff21;border-radius:0;font:14px Consolas,monospace;padding:5px 0;color:#a8c5e1}
#bays button:hover{color:white;background:linear-gradient(to top,#17638d 26px,transparent 26px)}
#bays button:focus-visible{outline:2px solid #8ce7fc;z-index:2}
#notice{color:#89deff;margin-top:35px;font-size:14px}
.content{display:grid;grid-template-columns:1.92fr 1fr;gap:12px;margin:12px 0}
#cards{display:grid;grid-template-columns:repeat(3,1fr);gap:8px;margin-top:12px}
#cards button{display:grid;grid-template-rows:88px auto auto auto;gap:4px;justify-items:center;padding:11px 1px;line-height:1.3}
#cards canvas{width:94%;height:100%;object-fit:contain}
#cards span:first-of-type{font-size:16px}
#cards span:nth-of-type(2){font-size:12px;color:#bdd2e5;font-weight:400}
#cards span:last-of-type{color:#80e7b6;font-size:13px;font-weight:500}
#view{height:166px;width:100%;object-fit:contain;margin:12px 0;background:#081324}
#details{color:#83dafa;margin-bottom:8px;font-size:13px}
#desc{min-height:60px;font-size:14px}
#frame,#page{color:#c3d6e8;font:14px Consolas,monospace}footer{color:#87a3be;font-size:13px}
@media(max-width:980px){.content{grid-template-columns:1fr}#cards span:first-of-type{font-size:14px}#cards{grid-template-columns:repeat(auto-fit,minmax(170px,1fr))}}
@media(max-width:650px){section{padding:9px}#estimate{text-align:left}#cards{grid-template-columns:repeat(2,1fr)}button,select{font-size:13px;padding:7px 8px}#sum{font-size:15px}}
</style></head>
<body><main>
<header><div><div class="brand">Vertical District / Floor 1</div><h1>Decor studio</h1></div>
<div><div id="sum"></div><div id="estimate"></div></div></header>
<section><div class="spread">
<div class="row"><button id="build">Build</button><button id="copy">Copy</button><button id="remove">Remove</button><button id="undo">Undo</button></div>
<div class="row"><button id="reset">Restore gap</button><button id="fill">Place all 12</button><button id="clear">Clear floor</button></div></div>
<div id="deck"><canvas id="board" width="480" height="48" aria-label="Floor 1 layout"></canvas><div id="bays"></div></div>
<p id="notice" role="status">Choose bay 05 to fit a Bonsai Nook between Reading Lounge and Fern Bench.</p>
</section>
<div class="content">
<section>
<div class="spread"><div class="row"><button id="rooms">Rooms</button><button id="pieces">Pieces</button><select id="group" aria-label="Browse category"></select></div>
<div class="row"><button id="prev" aria-label="Previous page">◀</button><span id="page"></span><button id="next" aria-label="Next page">▶</button></div></div>
<div id="cards"></div>
</section>
<section>
<h2 id="name"></h2>
<canvas id="view" aria-label="Selected design"></canvas>
<p id="details"></p><p id="desc"></p>
<div class="spread"><select id="state" aria-label="Small room state"><option value="quiet">Quiet</option><option value="some">Some people</option><option value="busy">Busy</option><option value="closed">Closed</option><option value="construction">Construction</option></select>
<div class="row"><button id="play">Pause</button><button id="step">Step</button><span id="frame"></span></div></div>
</section></div>
<footer>Sample floor only. State controls apply to small rooms. The game manages actual guests, construction and billing. Seats count toward visitor capacity.</footer>
</main><script>
${createModel.toString()}
(${studio.toString()})(${[designs,frames,sources].map(v=>JSON.stringify(v).replaceAll('</','<\\/')).join(',')});
</script></body></html>`;
new Function(html.split('<script>')[1].split('</script>')[0]);
const output=path.join(root,'artifacts','Small-Decor-Studio.html');
fs.mkdirSync(path.dirname(output),{recursive:true});
fs.writeFileSync(output,html);
console.log('Verified catalogue, layouts, atlas and script. Saved',output);
