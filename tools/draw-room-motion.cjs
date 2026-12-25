// From project root, run dotnet run --project tools/RoomMotionCatalog -c Release
// then node tools/draw-room-motion.cjs. Use --preview with room IDs for a contact sheet.
'use strict';
const fs=require('node:fs');
const {createHash}=require('node:crypto');
const {raster,encode,readFrame}=require('./room-motion-raster.cjs');
const root='Assets/Rooms/';
const index=JSON.parse(fs.readFileSync(root+'frames.json','utf8'));
const themed=new Map(require('../Data/local-rooms.json').map(r=>[r.id,r]));
const rooms=require('../.build/room-motion.json').map(d=>({...d,...themed.get(d.id)}));
const statesFor=r=>['some','busy','closed','construction',...(r.vacancy==='None'?[]:['vacant'])];
const phases=6;

function interior(r) {
  const w=r.width*27-3,h=r.height*64-8;
  if(r.utility)return readFrame(r.utility.slice(6),[0,0,0,w,h]);
  const {sheets,frames}=index[r.id];
  const key=['day-0','tokyo-station','tower-0'].find(k=>frames[k])||
    Object.keys(frames).find(k=>k.startsWith('tower-')&&k.includes('quiet')&&k.endsWith('-0'));
  if(!key||frames[key][3]!==w||frames[key][4]!==h)throw Error('Missing native interior for '+r.id);
  return readFrame(root+sheets[frames[key][0]],frames[key]);
}
function prepare(r){
  const base=interior(r);
  // Pick a characteristic saturated midtone from the actual furniture. Retain
  // the catalogue color on monochrome interiors. Keep light paint in gamut.
  const bins=new Map();
  for(let i=0;i<base.data.length;i+=4){
    const R=base.data[i],G=base.data[i+1],B=base.data[i+2];
    const max=Math.max(R,G,B),min=Math.min(R,G,B);
    if(base.data[i+3]<160||max<100||max-min<36)continue;
    const hex=base.data.toString('hex',i,i+3);
    bins.set(hex,(bins.get(hex)||0)+max-min);
  }
  r.accent=[...bins].sort((a,b)=>b[1]-a[1])[0]?.[0]||r.accent;
  r.light=Buffer.from(r.accent,'hex').map(x=>Math.round(x*.43+145)).toString('hex');
  return base;
}
function layer(r,base,state,t){
  const g=raster(base.w,base.h,base);
  const paint=state==='some'||state==='busy'?
    (themed.has(r.id)?require('./room-motion-local.cjs'):require('./room-motion-standard.cjs')):
    require('./room-motion-states.cjs');
  paint(g,r,state,t);
  // Do not fill the open lift shafts or multi-storey voids in the source.
  for(let i=3;i<base.data.length;i+=4) if(!base.data[i])g.data.writeUInt32BE(0,i-3);
  return g;
}
function composite(base,effect,state){
  const g=raster(base.w,base.h);
  const tint=state==='closed'?[.59,.66,.76]:state==='vacant'?[.8,.85,.9]:[1,1,1];
  for(let i=0;i<base.data.length;i+=4){
    const a=effect.data[i+3]/255;
    for(let k=0;k<3;k++)g.data[i+k]=Math.round(effect.data[i+k]*a+base.data[i+k]*tint[k]*(1-a));
    g.data[i+3]=Math.max(base.data[i+3],effect.data[i+3]);
  }
  return g;
}
function preview(ids,states){
  const selected=ids.map(id=>rooms.find(r=>r.id===id)??(()=>{throw Error('Unknown '+id)})());
  const w=Math.max(...selected.map(r=>27*r.width-3));
  const rows=selected.map(r=>(64*r.height+4)*statesFor(r).filter(s=>states.includes(s)).length+18);
  const img=raster(6*(w+6)+90,rows.reduce((a,b)=>a+b,4));
  img.box(0,0,img.w,img.h,'0c1624');
  let y=4;
  for(const r of selected){
    const base=prepare(r);
    img.text(r.name,6,y+3,'ffe6a3',2);y+=18;
    for(const state of statesFor(r).filter(s=>states.includes(s))){
      img.text(state,6,y+22,'c2e9ff');
      for(let t=0;t<6;t++)img.paste(composite(base,layer(r,base,state,t),state),84+t*(w+6),y);
      y+=base.h+12;
    }
  }
  fs.writeFileSync('.build/preview-'+ids[0]+'.png',encode(img));
}
function update(path,bytes){
  if(!fs.existsSync(path)||!fs.readFileSync(path).equals(bytes))fs.writeFileSync(path,bytes);
}
function build(){
  fs.mkdirSync(root+'Motion',{recursive:true});
  const loops=new Map(),pages=[],repeated=[];
  for(const r of rooms){
    const base=prepare(r),w=base.w,h=base.h,states=statesFor(r);
    const atlas=raster(phases*w,states.length*h);
    const file='Motion/'+r.id+'.png';
    const entry=index[r.id]??={sheets:[],frames:{}};
    entry.sheets=entry.sheets.filter(p=>!p.startsWith('Motion/'));
    for(const name in entry.frames)if(name.startsWith('motion-'))delete entry.frames[name];
    const page=entry.sheets.push(file)-1;
    pages.push('"res://'+root+file+'"');
    for(const [row,state] of states.entries()){
      const hashes=new Set(),sequence=createHash('sha256');
      for(let t=0;t<phases;t++){
        const frame=layer(r,base,state,t);
        const hash=createHash('sha256').update(frame.data).digest('hex');
        hashes.add(hash);sequence.update(hash);
        if(!frame.data.some(x=>x))throw Error('Empty frame '+r.id+' '+state+' '+t);
        atlas.paste(frame,w*t,h*row);
        entry.frames['motion-'+state+'-'+t]=[page,w*t,h*row,w,h];
      }
      const key=r.id+'/'+state,digest=sequence.digest('hex');
      if(hashes.size!==phases)repeated.push(key+' only '+hashes.size+' phases');
      if(loops.has(digest))repeated.push(key+' duplicates '+loops.get(digest));
      loops.set(digest,key);
    }
    update(root+file,encode(atlas));
  }
  if(repeated.length){
    fs.writeFileSync('.build/room-motion-repeats.txt',repeated.join('\n'));
    throw Error(repeated.length+' duplicate loops or frames. See .build/room-motion-repeats.txt');
  }
  const lines=Object.entries(index).map(([id,e])=>{
    const title=e.name?'    "name": '+JSON.stringify(e.name)+',\n':'';
    const keys=Object.entries(e.frames).map(([k,v])=>'      '+JSON.stringify(k)+': '+JSON.stringify(v));
    return '  '+JSON.stringify(id)+': {\n'+title+'    "sheets": '+JSON.stringify(e.sheets)+',\n    "frames": {\n'+keys.join(',\n')+'\n    }\n  }';
  });
  update(root+'frames.json',Buffer.from('{\n'+lines.join(',\n')+'\n}\n'));
  const config='export_presets.cfg';
  const preset=fs.readFileSync(config,'utf8').replace(/^export_files=PackedStringArray\((.*)\)$/m,(_,paths)=>{
    const keep=paths.split(', ').filter(p=>!p.startsWith('"res://Assets/Rooms/Motion/'));
    return 'export_files=PackedStringArray('+[...keep,...pages].join(', ')+')';
  });
  if(!pages.every(path=>preset.includes(path)))throw Error('Missing motion sheets in Windows export');
  update(config,Buffer.from(preset));
  console.log(rooms.length+' designs, '+loops.size+' unique loops, '+phases*loops.size+' frames.');
}
if(require.main===module){
  const [mode,...ids]=process.argv.slice(2);
  if(mode==='--preview')preview(ids,(process.env.MOTION_STATES||'some,busy,closed,construction,vacant').split(','));
  else if(!mode)build();
  else throw Error('Expected --preview or no arguments');
}
module.exports={rooms,prepare,layer,composite,statesFor};
