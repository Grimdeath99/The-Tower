'use strict';
// Run Godot with -- --construction-smoke --room-motion-capture first.
// Then run node tools/export-room-animation.cjs [input directory] [output.gif] [frame count]
const fs=require('node:fs'), path=require('node:path');
const {readFrame}=require('./room-motion-raster.cjs');
const input=process.argv[2]||'.build/motion-proof',out=process.argv[3]||'artifacts/Room-Animations.gif';
const N=Number(process.argv[4] ?? 36),FPS=12;
if(!Number.isSafeInteger(N)||N<2)throw Error('Provide a frame count of at least two.');
let w,h;
const freq=new Map(),frames=[];
// Flatten any transparent edge against the presentation's deep navy background.
for(let t=0;t<N;t++){
  const name=path.join(input,'frame-'+String(t).padStart(2,'0')+'.png');
  const buf=fs.readFileSync(name);
  if(!w){w=buf.readUInt32BE(16);h=buf.readUInt32BE(20);}
  if(w!==buf.readUInt32BE(16)||h!==buf.readUInt32BE(20)||w>65535||h>65535)throw Error('PNG dimensions '+name);
  const {data}=readFrame(name,[0,0,0,w,h]),pixels=new Uint32Array(w*h);
  for(let i=0,j=0;i<data.length;i+=4,j++){
    const a=data[i+3]/255;
    const c=a===1?((data[i]<<16)|(data[i+1]<<8)|data[i+2]):
      (Math.round(12+(data[i]-12)*a)<<16)|(Math.round(22+(data[i+1]-22)*a)<<8)|Math.round(36+(data[i+2]-36)*a);
    pixels[j]=c;
    freq.set(c,(freq.get(c)||0)+1);
  }
  frames.push(pixels);
}
// Weighted adaptive palette; keep narrow pixel highlights vivid, avoid temporal dithering.
const colors=Array.from(freq,([k,n])=>[k>>16,(k>>8)&255,k&255,n**.7,k]);
function box(rows){
  let weight=0;
  const sum=[0,0,0],sq=[0,0,0];
  for(const p of rows){
    weight+=p[3];
    for(let i=0;i<3;i++){sum[i]+=p[i]*p[3];sq[i]+=p[i]*p[i]*p[3];}
  }
  const mean=sum.map(x=>x/weight);
  const loss=sq.map((v,i)=>(v-sum[i]*mean[i])*[1,1.4,.85][i]);
  const worst=Math.max(...loss);
  return {rows,mean,score:rows.length===1?-1:worst,axis:loss.indexOf(worst)};
}
const boxes=[box(colors)];
while(boxes.length<Math.min(255,colors.length)){
  boxes.sort((a,b)=>a.score-b.score);
  const {rows,axis,mean}=boxes.pop();
  const a=[],b=[];
  for(const p of rows)(p[axis]<=mean[axis]?a:b).push(p);
  if(!b.length||!a.length){a.length=b.length=0;rows.forEach((v,i)=>(i%2?a:b).push(v));}
  boxes.push(box(a),box(b));
}
const palette=boxes.map(b=>b.mean.map(Math.round));
for(let iter=0;iter<5;iter++){
  const sums=palette.map(()=>[0,0,0,0]);
  for(const c of colors){
    let best=Infinity,at=-1;
    for(let i=0;i<palette.length;i++){
      const p=palette[i],delta=(c[0]-p[0])**2+1.4*(c[1]-p[1])**2+.85*(c[2]-p[2])**2;
      if(delta<best){best=delta;at=i;if(!delta)break;}
    }
    const s=sums[at];
    for(let i=0;i<3;i++)s[i]+=c[i]*c[3];
    s[3]+=c[3];
    freq.set(c[4],at);
  }
  if(iter<4)for(let i=0;i<sums.length;i++)if(sums[i][3])palette[i]=sums[i].slice(0,3).map(v=>Math.round(v/sums[i][3]));
}
const parts=[],push=(...a)=>parts.push(Buffer.from(a)),word=(n)=>push(n&255,n>>8);
parts.push(Buffer.from('GIF89a'));word(w);word(h);push(0xf7,0,0);
for(let i=0;i<256;i++)push(...(palette[i]||[0,0,0]));
push(0x21,0xff,11);parts.push(Buffer.from('NETSCAPE2.0'));push(3,1,0,0,0);
function writeLzw(pixels){
  const lut=new Map();
  let next=258,size=9,pending=0,bits=0;
  const bytes=[];
  function emit(code){
    pending|=code<<bits;bits+=size;
    while(bits>=8){bytes.push(pending&255);pending>>>=8;bits-=8;}
    if(next===(1<<size)&&size<12)size++;
  }
  emit(256);
  let prefix=pixels[0];
  for(let i=1;i<pixels.length;i++){
    const value=pixels[i],key=prefix*256+value,found=lut.get(key);
    if(found!==undefined){prefix=found;continue;}
    emit(prefix);
    if(next<4096)lut.set(key,next++);
    else {emit(256);lut.clear();size=9;next=258;}
    prefix=value;
  }
  emit(prefix);emit(257);
  if(bits)bytes.push(pending&255);
  push(8);
  const packed=Buffer.from(bytes);
  for(let i=0;i<packed.length;i+=255){
    const block=packed.subarray(i,i+255);push(block.length);parts.push(block);
  }
  push(0);
}
let prior=null,changed=0;
for(let t=0;t<N;t++){
  const pixels=frames[t],idx=Buffer.alloc(pixels.length);
  let l=w,r=-1,u=h,d=-1;
  for(let i=0;i<idx.length;i++){
    const value=idx[i]=freq.get(pixels[i]);
    if(prior&&prior[i]===value)continue;
    const x=i%w,y=Math.floor(i/w);
    if(x<l)l=x;if(x>r)r=x;if(y<u)u=y;if(y>d)d=y;
  }
  if(r<0)l=r=u=d=0;
  else if(prior) changed++;
  const data=Buffer.alloc((r-l+1)*(d-u+1));
  for(let y=u,j=0;y<=d;y++)for(let x=l;x<=r;x++){
    let i=y*w+x;data[j++]=prior&&prior[i]===idx[i]?255:idx[i];
  }
  push(0x21,0xf9,4,0x04|(t?1:0));
  word(Math.round((t+1)*100/FPS)-Math.round(t*100/FPS));push(255,0,0x2c);
  word(l);word(u);word(r-l+1);word(d-u+1);push(0);
  writeLzw(data);prior=idx;
}
push(0x3b);
if(!changed)throw Error('No changes across the capture');
const gif=Buffer.concat(parts);
fs.mkdirSync(path.dirname(out),{recursive:true});
fs.writeFileSync(out,gif);
console.log(out+' — '+w+'x'+h+', '+N+' frames / '+(N/FPS)+' s, '+changed+' frame changes, '+colors.length+' colors to '+palette.length+', '+gif.length+' bytes');
