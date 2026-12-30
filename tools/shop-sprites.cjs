// Shared pixel-art components and offline atlas layout for branded stores.
'use strict';
const fs = require('node:fs');
const {raster, encode} = require('./room-motion-raster.cjs');

const ink='0c1424', black='0a0e1a', white='fffef4', silver='a4b9d1', ice='c6f5ff',
      steel='637998', alloy='354962', red='ff5266', cyan='49e7ff', amber='ffca55', mint='65ffc9';
function mix(a,b,t){
  return [0,2,4].map(k=>Math.round(parseInt(a.slice(k,k+2),16)*(1-t)+parseInt(b.slice(k,k+2),16)*t)
    .toString(16).padStart(2,'0')).join('');
}
function gradient(g,x,y,w,h,top,bottom){
  for(let i=0;i<h;i++)g.box(x,y+i,w,1,mix(top,bottom,i/(h-1)));
}
function logo(g,brand,cx,y,k=1,shadow=false) {
  function stamp(d){
    brand.mark.forEach((row,j)=>{
      for(let i=0;i<row.length;i++) if(row[i]!=='.')
        g.box(cx-Math.floor(13*k/2)+i*k,y+j*k+d,k,k,d?ink:row[i]==='#'?white:brand.accent);
    });
  }
  if(shadow)stamp(2);
  stamp(0);
}
// The entrance is recessed in the left wall. Leave the first bay clear of fixtures.
function entry(g,b) {
  const {box:r}=g;
  for(let i=0;i<18;i++){
    const t=11+Math.floor(i*.29), foot=53-Math.floor(i*.5);
    r(i+1,t,1,foot-t+1,ink);
    r(i+1,t+1,1,foot-t-1,steel);
    gradient(g,i+1,t+3,1,foot-t-5,'7fd4f9','1a4260');
    r(i+1,foot-1,1,1,ice);
    for(let y=t+4;y<foot-3;y++)if((y+i*2)%23<3)r(i+1,y,1,1,'c0ffff67');
    const y=34-Math.floor(i*.19);
    r(i+1,y,1,2,b.paint);r(i+1,y+1,1,1,b.accent);
  }
  r(1,12,2,41,alloy);r(2,13,1,39,silver);
  r(16,15,4,30,ink);r(16,15,1,30,silver);r(18,16,2,28,alloy);
  r(4,16,4,2,ink);r(5,16,2,1,mint);
  r(12,28,2,9,ink);r(12,28,1,8,white);
  for(let j=0;j<7;j++){
    const x=18-j*2;
    r(x,45+j,10,1,ink);if(j>0&&j<6)r(x+1,45+j,8,1,steel);
  }
}

// Equal motorized panels surround the backlit sign. The handle
// travels with the curtain and every panel lands on the same sill.
function shutter(w,[count,pitch]) {
  const g=raster(w,44),{box:r}=g;
  const left=count*pitch,right=w-left;
  const edges=Array.from({length:count},(_,i)=>i*pitch);
  const xPositions=[...edges,...edges.map(i=>right+i)];
  r(0,0,w,44,ink);
  for(const x of xPositions){
    for(let j=0;j<13;j++){
      const y=1+j*3, mid=mix('52677f','1e3049',j/13);
      for(let i=2;i<pitch-1;i++){
        const s=(i-2)/(pitch-4);
        const sheen=.18*Math.exp(-((s-.24)**2)/.022)+.06*Math.exp(-((s-.77)**2)/.01);
        const c=i<4||i>pitch-4?mix(mid,ink,.45):mix(mid,ice,sheen);
        r(x+i,y,1,1,mix(c,'bed4e6',.23));r(x+i,y+1,1,1,c);
        r(x+i,y+2,1,1,mix(black,c,.28));
      }
    }
    const cx=x+(pitch>>1);
    r(x+1,1,1,41,steel);r(x+pitch-1,1,1,41,'283c52');
    r(cx-5,36,11,3,ink);r(cx-4,36,9,1,steel);r(cx-3,37,7,1,silver);
  }
  for(let i=left+1;i<right-1;i++){
    const c=(i-(w>>1))%3?'253246':'35465e';
    gradient(g,i,1,1,39,c,mix(c,black,.47));
  }
  for(const x of [...xPositions,left]){
    const width=x===left?right-left:pitch;
    r(x+1,39,width-2,1,ink);r(x+1,40,width-2,1,silver);
    r(x+1,41,width-2,1,alloy);
    for(const k of [3,width-4]) r(x+k,41,1,1,white);
  }
  r(0,42,w,1,'162435');r(0,43,w,1,ink);
  return g;
}
function closedShop(b,panel,header) {
  const w=panel.w,cx=w>>1,g=raster(w,56),{box:r}=g;
  header(g,b);g.paste(panel,0,12);
  for(let j=0;j<35;j++) {
    const wide=16+Math.min(11,j);
    r(cx-wide,13+j,2*wide+1,1,b.paint+'48');
  }
  for(const s of [-1,1]){
    const x=cx+s*(w>=213?27:23);
    r(x-3,12,7,2,b.paint);r(x-2,13,5,1,white);
    for(let j=0;j<12;j++)r(x-2-(j>>2),14+j,5+(j>>2)*2,1,'fffeda1b');
    for(let j=0;j<3;j++){
      const d=(j-1)*4;
      for(let k=-2;k<=2;k++)r(x+d-s*Math.abs(k),29+k,2,1,j===1?b.accent:b.paint);
    }
  }
  logo(g,b,cx,14,3,true);
  r(cx-16,41,33,9,ink);r(cx-15,42,31,7,'a32943');r(cx-15,42,31,1,red);
  g.text('CLOSED',cx-11,43,white);
  return g;
}

function gallery(rooms,closed,{title,brands,bays,capacity,suffix,galleryName}) {
  const step=rooms[0].w*3+18,img=raster(2*step+18,1996);
  img.box(0,0,img.w,img.h,'0b1628');
  img.text('VERTICAL DISTRICT   /   '+title,18,15,'f3f8ff',4);
  const caption='20 STOREFRONTS   /   '+bays+' X 1 BAYS   /   CAPACITY '+capacity;
  img.text(closed?'AFTER HOURS   /   20 ILLUMINATED LOGOS':caption,18,44,closed?'ffadbd':'6bdeee',2);
  rooms.forEach((g,n)=>{
    const x0=18+step*(n%2),y0=64+192*Math.floor(n/2);
    img.text(String(n+1).padStart(2,'0')+'   '+brands[n].name+' '+suffix,x0,y0,'afd6f6',2);
    for(let j=0;j<g.h;j++)for(let i=0;i<g.w;i++)
      img.box(x0+i*3,y0+16+j*3,3,3,g.sample(i,j));
  });
  fs.writeFileSync('docs/'+galleryName+'-'+(closed?'shutters':'stores')+'.png',encode(img));
}
function buildStore(store){
  const {id,brands,header,openShop,bays,legacyBays,panels}=store;
  if(brands.length!==20 || new Set(brands.map(b=>b.mark.join('').replaceAll('o','.'))).size!==20 ||
      brands.some(b=>b.mark.length!==9 || b.mark.some(row=>!/^[.#o]{13}$/.test(row))))throw Error('Invalid logo');
  const width=27*bays-3, compact=27*legacyBays-3;
  const sheet=raster(4*width,1164),frames={},day=[],night=[];
  const rollers=[shutter(width,panels[0]),shutter(compact,panels[1])];
  for(let n=0;n<brands.length;n++){
    const x=width*(n%4), y=Math.floor(n/4)*56;
    for(const [row,prefix] of ['day-','closed-','compact-','compact-closed-'].entries()){
      const img=row%2?closedShop(brands[n],rollers[row>>1],header):openShop(n,row>=2);
      if(img.w!==rollers[row>>1].w || img.h!==56)throw Error('Wrong shop dimensions');
      if(row===0)day.push(img);
      if(row===1)night.push(img);
      sheet.paste(img,x,y+280*row);
      frames[prefix+n]=[0,x,y+280*row,img.w,img.h];
    }
  }
  for(const [i,panel] of rollers.entries()){
    const x=(width+2)*i;
    sheet.paste(panel,x,1120);
    frames[i?'compact-roller':'roller']=[0,x,1120,panel.w,panel.h];
  }
  frames['vacant-0']=frames['day-0'];
  const root='Assets/Rooms/',file=root+'frames.json',source=fs.readFileSync(file,'utf8');
  const entry=JSON.parse(source)[id];
  const start=source.indexOf('  "'+id+'": {'),end=source.indexOf('\n  },',start);
  const first=source.indexOf('    "frames": {',start);
  if(start<0||first<start||end<first||entry.sheets[0]!=='Shops/'+id+'.png')throw Error('Missing shop index');
  for(const [k,rect] of Object.entries(entry.frames))if(k.startsWith('motion-')){
    const [page,,y]=rect;
    frames[k]=[page,Number(k.at(-1))*width,y,width,56];
  }
  const nl=source.includes('\r\n')?'\r\n':'\n';
  const body=Object.entries(frames).map(([k,v])=>'      "'+k+'": '+JSON.stringify(v)).join(','+nl);
  const updated=source.slice(0,first)+'    "frames": {'+nl+body+nl+'    }'+nl+source.slice(end+1);
  JSON.parse(updated);
  if(updated!==source)fs.writeFileSync(file,updated);
  fs.writeFileSync(root+entry.sheets[0],encode(sheet));
  require('./draw-shop-foregrounds.cjs')(id);
  gallery(day,false,store);gallery(night,true,store);
}
module.exports={ink,black,white,silver,ice,steel,alloy,red,cyan,amber,mint,mix,gradient,logo,entry,buildStore};
