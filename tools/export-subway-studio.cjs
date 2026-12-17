// Run node tools/export-subway-studio.cjs after capturing the Subway art in Godot.
// Input: artifacts/metro-frames/<city>/000.png through 099.png, at native tower scale.
// Optional arguments: [capture directory] [destination directory]. No external packages.
'use strict';
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const assert = require('node:assert/strict');

const art = path.resolve(__dirname, '../artifacts');
const source = path.resolve(process.argv[2] || path.join(art, 'metro-frames'));
const out = path.resolve(process.argv[3] || art);
const W = 645, H = 184, N = 100, delay = 60;
const cities = [
    ['tokyo', 'Tokyo', 'Ginza', 'Ginza Line', 'ff9c2c'],
    ['osaka', 'Osaka', 'Umeda', 'Midosuji Line', 'ef4157'],
    ['seoul', 'Seoul', 'Gangnam', 'Line 2', '25cf87'],
    ['dubai', 'Dubai', 'BurJuman', 'Red Line', 'f54c55'],
    ['new-york', 'New York', '42 St', 'A train', '5696ff'],
    ['shanghai', 'Shanghai', 'Lujiazui', 'Line 2', 'a4d64c'],
    ['hong-kong', 'Hong Kong', 'Central', 'Tsuen Wan Line', 'ff4759'],
    ['beijing', 'Beijing', 'Tiananmen East', 'Line 1', 'e34b4b'],
    ['san-francisco', 'San Francisco', 'Powell St', 'BART Yellow Line', 'ffd34a'],
    ['chicago', 'Chicago', 'Washington', 'Blue Line', '27b3f5']
];

// Read the non-interlaced RGB or RGBA PNGs emitted by Godot.
function readFrame(file) {
    const bytes = fs.readFileSync(file);
    const channels = bytes[25] === 2 ? 3 : 4;
    assert(bytes.readUInt32BE(0) === 0x89504e47 && bytes.readUInt32BE(16) === W &&
        bytes.readUInt32BE(20) === H && bytes[24] === 8 && [2,6].includes(bytes[25]) &&
        bytes[28] === 0, 'Expected a ' + W + ' × ' + H + ' RGB(A) capture in ' + file);
    const chunks = [];
    for (let i=8; i<bytes.length;) {
        const size = bytes.readUInt32BE(i);
        if (bytes.toString('ascii', i+4, i+8) === 'IDAT') chunks.push(bytes.subarray(i+8, i+8+size));
        i += size + 12;
    }
    const stride = W * channels + 1;
    const raw = zlib.inflateSync(Buffer.concat(chunks));
    assert.equal(raw.length, stride*H);
    const rgb = new Uint32Array(W*H);
    for (let y=0; y<H; y++) {
        const base = y*stride, filter = raw[base];
        assert(filter <= 4);
        for (let i=base+1; i<base+stride; i++) {
            const a = i>base+channels ? raw[i-channels] : 0;
            const b = y ? raw[i-stride] : 0;
            const c = i>base+channels && y ? raw[i-stride-channels] : 0;
            if (filter === 1) raw[i] += a;
            else if (filter === 2) raw[i] += b;
            else if (filter === 3) raw[i] += (a+b)>>1;
            else if (filter === 4) {
                const da = Math.abs(b-c), db = Math.abs(a-c), dc = Math.abs(a+b-2*c);
                raw[i] += da<=db && da<=dc ? a : db<=dc ? b : c;
            }
        }
        for (let x=0, i=base+1; x<W; x++, i+=channels) {
            if (channels===4 && raw[i+3]!==255) throw Error('Transparent capture at '+x+', '+y+' in '+file);
            rgb[y*W+x] = raw[i]<<16 | raw[i+1]<<8 | raw[i+2];
        }
    }
    return rgb;
}

// Use a fixed palette across the full trip to prevent flicker on signs and tilework.
// Bisect high-variance colors, then refine the centroids. Keep 255 for transparency.
function palette(frames) {
    const histogram = new Map();
    for (const image of frames) {
        for (const pixel of image) histogram.set(pixel, (histogram.get(pixel)||0)+1);
    }
    const values = [...histogram].map(([key,f])=>[key>>16,key>>8&255,key&255,Math.pow(f,.77),key]);
    const weights = [.93,1.15,.86];
    function center(items) {
        let n=0,r=0,g=0,b=0;
        for (const c of items) {
            n+=c[3]; r+=c[0]*c[3]; g+=c[1]*c[3]; b+=c[2]*c[3];
        }
        return [r/n,g/n,b/n];
    }
    function cluster(items) {
        const c = center(items), variances=[0,0,0];
        for (const item of items) {
            for (let i=0; i<3; i++) variances[i]+=(item[i]-c[i])**2*weights[i]*item[3];
        }
        const axis = variances.indexOf(Math.max(...variances));
        return {items,c,axis,score:items.length>1 ? variances[axis] : 0};
    }
    const groups = [cluster(values)];
    while (groups.length<255) {
        let best=0;
        for (let i=1; i<groups.length; i++) if (groups[i].score>groups[best].score) best=i;
        const {items,c,axis,score}=groups[best];
        if (!score) break;
        const lo=[], hi=[];
        for (const v of items) (v[axis]<c[axis] ? lo:hi).push(v);
        groups[best]=cluster(lo);
        groups.push(cluster(hi));
    }
    const colors = groups.map(g=>g.c.map(Math.round));
    const indices = new Map();
    for (let pass=0; pass<=5; pass++) {
        const bins = colors.map(()=>[]);
        for (const v of values) {
            let best=Infinity,index=0;
            for (let i=0; i<colors.length; i++) {
                const c = colors[i];
                const error=(v[0]-c[0])**2*weights[0]+(v[1]-c[1])**2*weights[1]+(v[2]-c[2])**2*weights[2];
                if (error<best) { best=error; index=i; }
            }
            if (pass<5) bins[index].push(v);
            else indices.set(v[4],index);
        }
        for (let i=0; i<bins.length; i++) if (bins[i].length) colors[i]=center(bins[i]).map(Math.round);
    }
    const table = Buffer.alloc(768);
    Buffer.from(colors.flat()).copy(table);
    return {table,indices};
}

function lzw(raw) {
    const dict=new Map(), codes=[];
    let next=258, bits=9, accum=0, taken=0;
    function put(n) {
        accum|=n<<taken;
        taken+=bits;
        while (taken>=8) { codes.push(accum&255); accum>>>=8; taken-=8; }
    }
    function clear() {
        put(256); dict.clear(); next=258; bits=9;
    }
    clear();
    let prefix=raw[0];
    for (let i=1; i<raw.length; i++) {
        const b=raw[i], key=prefix*256+b, prev=dict.get(key);
        if (prev!==undefined) { prefix=prev; continue; }
        put(prefix);
        if (next===(1<<bits) && bits<12) bits++;
        if (next<4096) dict.set(key,next++);
        else clear();
        prefix=b;
    }
    put(prefix);
    if (next===(1<<bits) && bits<12) bits++;
    put(257);
    if (taken) codes.push(accum&255);
    const bytes=[8];
    for (let j=0; j<codes.length; j+=255) bytes.push(Math.min(255,codes.length-j),...codes.slice(j,j+255));
    bytes.push(0);
    return Buffer.from(bytes);
}

function gif(frames,scale) {
    const {table,indices}=palette(frames);
    const word=n=>[n&255,n>>8];
    const parts=[Buffer.from('GIF89a'),Buffer.from([...word(W*scale),...word(H*scale),247,0,0]),
        table, Buffer.from([33,255,11]),Buffer.from('NETSCAPE2.0'),Buffer.from([3,1,0,0,0])];
    const changed = Buffer.alloc(W*H), previous = Buffer.alloc(W*H,255);
    for (const image of frames) {
        let left=W, top=H, right=-1, bottom=-1;
        for (let i=0; i<W*H; i++) {
            const k=indices.get(image[i]);
            if (previous[i]===k) { changed[i]=255; continue; }
            changed[i]=previous[i]=k;
            const x=i%W, y=Math.floor(i/W);
            if (x<left) left=x;
            if (x>right) right=x;
            if (y<top) top=y;
            bottom=y;
        }
        if (right<0) left=right=top=bottom=0;
        const w=(right-left+1)*scale, h=(bottom-top+1)*scale, patch=Buffer.alloc(w*h);
        let cursor=0;
        for (let y=top; y<=bottom; y++) {
            for (let x=left; x<=right; x++) {
                const k=changed[y*W+x];
                patch[cursor++]=k;
                if (scale===2) patch[cursor++]=k;
            }
            if (scale===2) { patch.copy(patch,cursor,cursor-w,cursor); cursor+=w; }
        }
        parts.push(Buffer.from([33,249,4,5,...word(delay/10),255,0,44,
            ...word(left*scale),...word(top*scale),...word(w),...word(h),0]), lzw(patch));
    }
    parts.push(Buffer.from([59]));
    return Buffer.concat(parts);
}

// The viewer keeps the original colors. Each atlas tile holds only pixels that
// changed since the preceding frame. Every tenth frame is a fresh seek point.
function chunk(name,bytes) {
    const data=Buffer.concat([Buffer.from(name),bytes]);
    const size=Buffer.alloc(4), crc=Buffer.alloc(4);
    size.writeUInt32BE(bytes.length);
    crc.writeUInt32BE(zlib.crc32(data));
    return Buffer.concat([size,data,crc]);
}

function atlas(frames) {
    const cols=5, width=W*cols, height=H*N/cols;
    const stride=1+4*width, raw=Buffer.alloc(stride*height);
    for (let frame=0; frame<N; frame++) {
        const image=frames[frame], last=frame%10 ? frames[frame-1] : null;
        const origin=Math.floor(frame/cols)*H*stride+frame%cols*W*4+1;
        for (let y=0; y<H; y++) {
            for (let x=0; x<W; x++) {
                const i=y*W+x, c=image[i];
                if (!last || last[i]!==c) raw.writeUInt32BE(c*256+255,origin+stride*y+x*4);
            }
        }
    }
    const header=Buffer.alloc(13);
    header.writeUInt32BE(width); header.writeUInt32BE(height,4);
    header[8]=8; header[9]=6;
    return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',header),
        chunk('IDAT',zlib.deflateSync(raw,{level:4})),chunk('IEND',Buffer.alloc(0))]);
}

function playback(stations,w,h,count,ms) {
    const $=id=>document.getElementById(id);
    const canvas=$('scene'),ctx=canvas.getContext('2d',{alpha:false});
    ctx.imageSmoothingEnabled=false;
    const tabs=[];
    let current=-1, loaded=null, cursor=0, rendered=-1, epoch=0;
    let playing=!matchMedia('(prefers-reduced-motion: reduce)').matches;
    const two=n=>String(n).padStart(2,'0');
    function show(i) {
        cursor=(i+count)%count;
        if (!loaded || cursor===rendered) return;
        const keyFrame=Math.floor(cursor/10)*10;
        if (rendered>cursor || rendered<keyFrame) rendered=keyFrame-1;
        while (rendered<cursor) {
            const n=++rendered;
            ctx.drawImage(loaded,(n%5)*w,Math.floor(n/5)*h,w,h,0,0,w,h);
        }
        $('progress').value=cursor;
        $('time').textContent=two(cursor+1)+' / '+count;
    }
    async function select(i) {
        if (i===current) return;
        const [id,city,name,route,color,png]=stations[i];
        current=i;
        loaded=null;
        rendered=-1;
        tabs.forEach((b,j)=>b.setAttribute('aria-pressed',String(i===j)));
        document.documentElement.style.setProperty('--route','#'+color);
        $('place').textContent=name;
        $('line').textContent=city+'  ·  '+route;
        canvas.setAttribute('aria-label',name+' subway station in '+city);
        $('number').textContent=two(i+1);
        $('status').hidden=false;
        $('status').textContent='Loading '+city;
        const image=new Image();
        image.src='data:image/png;base64,'+png;
        try {
            await image.decode();
            if (i!==current) return;
            loaded=image;
            show(cursor);
            $('status').hidden=true;
            epoch=performance.now();
        } catch {
            if (i===current) $('status').textContent='Could not display '+city+'. Select another station.';
        }
    }
    function toggle(on) {
        playing=on;
        $('play').textContent=on?'Pause':'Play';
        epoch=performance.now();
    }
    function jump(i) { toggle(false); show(i); }
    stations.forEach((s,i)=>{
        const b=document.createElement('button');
        b.style.setProperty('--city','#'+s[4]);
        b.textContent=s[1];
        b.onclick=()=>select(i);
        tabs.push(b); $('stations').append(b);
    });
    function tick(now) {
        if (playing && loaded && !document.hidden) {
            const n=Math.floor((now-epoch)/ms);
            if (n>0) { show(cursor+n); epoch+=n*ms; }
        }
        requestAnimationFrame(tick);
    }
    document.addEventListener('visibilitychange',()=>epoch=performance.now());
    $('play').onclick=()=>toggle(!playing);
    $('prev').onclick=()=>jump(cursor-1);
    $('next').onclick=()=>jump(cursor+1);
    $('progress').oninput=e=>jump(Number(e.target.value));
    $('view').onchange=e=>{
        canvas.style.width=+e.target.value ? w*e.target.value+'px' : '100%';
        $('frame').scrollLeft=($('frame').scrollWidth-$('frame').clientWidth)/2;
    };
    $('light').oninput=e=>canvas.style.filter='brightness('+e.target.value+'%)';
    document.addEventListener('keydown',e=>{
        if (e.target.matches('button, input, select') || e.altKey || e.ctrlKey || e.metaKey) return;
        if (e.key===' ') toggle(!playing);
        else if (e.key==='ArrowLeft') jump(cursor-1);
        else if (e.key==='ArrowRight') jump(cursor+1);
        else return;
        e.preventDefault();
    });
    toggle(playing);
    select(0);
    requestAnimationFrame(tick);
}

function viewer(stations) {
    const font=fs.readFileSync(path.resolve(__dirname,'../Assets/Type/Jersey10-Regular.ttf')).toString('base64');
    const license=fs.readFileSync(path.resolve(__dirname,'../Assets/Type/Jersey10-OFL.txt'),'utf8');
    return `<!doctype html>
<html lang="en"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width, initial-scale=1">
<title>Subway studio · Vertical District</title>
<style>
@font-face{font-family:Jersey;src:url(data:font/ttf;base64,${font}) format("truetype")}
*{box-sizing:border-box}
:root{color-scheme:dark;--route:#ff9c2c;--edge:#284965}
body{margin:0;background:#07111d;color:#eef6ff;font:21px Jersey,monospace}
main{width:min(1332px,96%);margin:clamp(16px,5vh,64px) auto}
header,section,.row,.tools,footer{display:flex;align-items:center;gap:12px}
header,footer,.row{justify-content:space-between;flex-wrap:wrap}
header{margin-bottom:20px}
h1,h2{font-weight:400;margin:0;line-height:1}
h1{font-size:clamp(36px,4vw,55px)}h2{font-size:clamp(28px,3vw,40px)}
.brand{color:#74d5ff;letter-spacing:4px;text-transform:uppercase;font-size:19px}
#stations{display:grid;grid-template-columns:repeat(10,1fr);margin:0 0 16px;gap:6px}
button,select{background:#102438;color:#cee4f8;border:1px solid #335571;font:inherit;cursor:pointer;padding:7px 12px;border-radius:4px}
button:hover,select:hover{background:#1b3956;color:white;border-color:#95cefb}
button:focus-visible,select:focus-visible,input:focus-visible{outline:2px solid #8ce0ff}
#stations button{border-radius:0 0 4px 4px;border-top:4px solid var(--city);padding:11px 1px}
#stations [aria-pressed=true]{background:var(--city);color:#061322;border-color:var(--city)}
article{background:#0d1e30;border:1px solid var(--edge);padding:18px;border-radius:4px}
#number{display:grid;place-items:center;width:48px;height:48px;border-radius:50%;border:5px solid var(--route);font-size:32px}
#line{color:#bdd8f2}section{line-height:1.1}
.tools{flex-wrap:wrap}
label,footer{color:#9dbeda}
label{display:flex;align-items:center;gap:9px}
input{cursor:pointer;accent-color:var(--route);margin:0}
#frame{overflow:auto;background:#050a11}
#display{position:relative;margin:16px 0}
#status{position:absolute;inset:0;text-align:center;padding:36px 0;background:#08121f}
canvas{display:block;width:100%;margin:auto;image-rendering:pixelated}
#progress{flex:1;min-width:80px}
#time{min-width:68px;text-align:right}
#light{width:96px}
#play{min-width:84px;background:#1f4365;color:white}
footer{font-size:18px;margin-top:12px}
summary{cursor:pointer}
pre{font:13px/1.5 monospace;white-space:pre-wrap;max-width:70ch}
@media(max-width:1100px){#stations{grid-template-columns:repeat(5,1fr)}}
@media(max-width:640px){article{padding:10px}#stations{grid-template-columns:repeat(3,1fr)}
#stations button{font-size:18px;padding:5px 0}.tools{gap:6px}#play{min-width:56px}button,select{padding:6px 8px}#progress{order:1;flex-basis:100%}#time{margin-left:auto}}
</style></head>
<body><main>
<header><div class="brand">Vertical District</div><h1>Subway studio</h1></header>
<nav id="stations" aria-label="Select city"></nav>
<article>
<div class="row"><section aria-live="polite"><div id="number"></div><div><h2 id="place"></h2><div id="line"></div></div></section>
<div class="tools"><label>Light <input id="light" type="range" min="35" max="120" value="100"></label>
<label>Zoom <select id="view"><option value="0">Fit</option><option value="1">1×</option><option value="2">2×</option><option value="3">3×</option></select></label></div></div>
<div id="display"><div id="frame"><canvas id="scene" width="${W}" height="${H}"></canvas></div><div id="status">Loading</div></div>
<div class="tools"><button id="play">Play</button>
<button id="prev" aria-label="Previous frame">Back</button><button id="next" aria-label="Next frame">Step</button>
<input id="progress" type="range" min="0" max="${N-1}" value="0" aria-label="Animation frame"><span id="time"></span></div>
</article>
<footer><span>Pause to compare the same frame across cities. Scroll sideways when zoomed in.</span>
<details><summary>Font license</summary><pre>${license.replaceAll('&','&amp;').replaceAll('<','&lt;')}</pre></details></footer>
</main><script>
(${playback.toString()})(${JSON.stringify(stations)},${W},${H},${N},${delay});
</script></body></html>`;
}

fs.mkdirSync(out,{recursive:true});
for (const city of cities) {
    const id=city[0], frames=[];
    for (let i=0; i<N; i++) {
        frames.push(readFrame(path.join(source,id,String(i).padStart(3,'0')+'.png')));
    }
    const tokyo=id==='tokyo';
    const animation=gif(frames,tokyo?2:1);
    fs.writeFileSync(path.join(out,'Subway-'+(tokyo?'Tokyo':id)+'.gif'),animation);
    const sheet=atlas(frames);
    city.push(sheet.toString('base64'));
    console.log(id, animation.length+' GIF bytes', sheet.length+' atlas bytes');
}
const html=viewer(cities);
new Function(html.split('<script>')[1].split('</script>')[0]);
fs.writeFileSync(path.join(out,'Subway-Studio.html'),html);
console.log('Saved 10 loops and Subway-Studio.html to '+out);

