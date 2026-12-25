// Offline sprite source. Run with node tools/draw-high-lifts.cjs from the repository root.
const fs = require('node:fs'), {deflateSync} = require('node:zlib');
const path = 'vd_world/art/';
fs.mkdirSync(path,{recursive:true});
const u32 = n => {let b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b};
function chunk(tag, data) {
  const b=Buffer.concat([Buffer.from(tag),data]); let c=-1;
  for(let n of b){c^=n;for(let i=0;i<8;i++)c=(c>>>1)^((c&1)?0xedb88320:0)}
  return Buffer.concat([u32(data.length),b,u32(~c)]);
}
function canvas(w,h){
  const buf=Buffer.alloc((w*4+1)*h), colors=new Map();
  function box(x,y,a,b,s) {
    if(!colors.has(s))colors.set(s,Buffer.from(s+(s.length==6?'ff':''),'hex'));
    x=Math.round(x);y=Math.round(y);const fill=colors.get(s);
    for(let j=Math.max(0,y);j<Math.min(h,y+b);j++)
      buf.fill(fill,1+j*(w*4+1)+Math.max(0,x)*4,1+j*(w*4+1)+Math.min(w,x+a)*4);
  }
  function line(x1,y1,x2,y2,c) {
    let n=Math.max(Math.abs(x2-x1),Math.abs(y2-y1),1);
    for(let j=0;j<=n;j++)box(x1+(x2-x1)*j/n,y1+(y2-y1)*j/n,1,1,c);
  }
  function save(key) {
    fs.writeFileSync(path+key+'.png',Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
      chunk('IHDR',Buffer.concat([u32(w),u32(h),Buffer.from([8,6,0,0,0])])),
      chunk('IDAT',deflateSync(buf,{level:9})),chunk('IEND',Buffer.alloc(0))]));
  }
  return {box,line,save};
}
for(const express of [false,true]){
 const tag=express?'express-':'large-', w=express?81:54, bw=w-8;
 const deep='111c30', dark='22324a', mid='3c536c', steel='71899c', shine='b1c9d4', white='eaf8ff';
 const [accent,base,glow]=express?['ffb542','b95325','fff2b0']:['44e6d9','147b91','b9fff4'];
 const digits={2:['111','001','111','100','111'],3:['111','001','111','001','111'],4:['101','101','111','001','001']};
 function sign(g,x,y) {
   const b=g.box;
   b(x-4,y-2,24,9,deep); b(x-4,y-2,1,9,accent);
   for(let j=0;j<2;j++)digits[(express?'32':'24')[j]].forEach((row,i)=>[...row].forEach((bit,k)=>{
     if(+bit)b(x+5*j+k,y+i,1,1,glow);
   }));
   for(let j=0;j<(express?2:1);j++)for(let i=0;i<=2;i++){
     b(x+11+4*j+i,y+i,1,1,accent);b(x+11+4*j+i,y+4-i,1,1,accent);
   }
 }
 function shaft(g,x,y,through){
   const b=g.box; b(x,y,w,64,deep);
   b(x+4,y,w-8,64,dark);
   for(let i=7;i<w-9;i+=7)b(x+i,y,1,64,'192c42');
   for(let k=0;k<2;k++){
     const a=x+(k?w-6:1);
     b(a,y,5,64,'0e192c'); b(a+1,y,2,64,steel);b(a+1,y,1,64,shine);
     for(const j of [7,49]){b(a,y+j,5,6,mid);b(a,y+j,5,1,shine);b(a+2,y+j+2,1,1,white)}
   }
   for(let i=0;i<4;i++) b(x+Math.floor(w/2)-5+i*3,y,1,64,steel);
   if(through){
     for(let i=0;i<2;i++){
       let a=x+7+i*Math.floor((w-14)/2),z=a+Math.floor((w-16)/2);
       for(let j=0;j<3;j++){g.line(a,y+4+j,z,y+55+j,j===0?steel:mid);g.line(z,y+4+j,a,y+55+j,j===0?steel:mid)}
     }
     b(x+6,y+58,w-12,5,mid);b(x+6,y+58,w-12,1,steel);
     b(x+7,y+60,5,1,accent);b(x+w-12,y+60,5,1,accent);return;
   }
   b(x+5,y+1,w-10,59,mid);b(x+6,y+2,w-12,56,deep);
   b(x+7,y+3,w-14,6,steel);b(x+8,y+3,w-16,1,shine);b(x+8,y+6,w-16,2,base);
   for(let i=0;i<2;i++){
     let a=x+(i?Math.floor(w/2)+1:9),z=Math.floor(w/2)-10;
     b(a,y+12,z,45,mid); b(a,y+13,1,43,steel);b(a+2,y+14,z-4,38,'354960');
     b(a+3,y+15,4,36,'465b73');b(a+8,y+15,1,36,'526980');
     b(a+2,y+33,z-5,1,base);b(a+2,y+34,z-5,1,'98b1c0');
   }
   sign(g,x+Math.floor(w/2)-8,y+4);
   b(x+5,y+58,w-10,6,'536376');b(x+5,y+58,w-10,2,shine);b(x+6,y+60,w-12,1,deep);b(x+7,y+62,w-14,1,steel);
   for(let i=8;i<w-8;i+=6)b(x+i,y+58,3,1,accent);
 }
 function person(g,x,y,i){
   const b=g.box, shirt=['3f91c1','ec8353','bd939e','3fa78f','7e86c8','dbab52','d6e0de','b0445b'][i];
   const skin=['ffcea1','c98563','edb792','ffdbb3'][i%4];
   const hair=['2a2233','533831','34283e','4c3030','1d2434','975539','211d2b','633832'][i];
   const t=y+i%2; b(x+1,t+1,7,5,hair);b(x+2,t,5,7,hair);b(x+2,t+3,5,4,skin);b(x+4,t+4,1,1,deep);
   if(i%2)b(x+6,t+1,2,8,hair);else b(x+1,t+2,4,2,hair);
   b(x+3,t+7,3,1,skin);b(x+1,t+8,7,7,deep);b(x+1,t+8,6,6,shirt);
   b(x+2,t+8,1,5,white);b(x+6,t+9,1,5,dark);b(x+1,t+14,2,1,skin);b(x+6,t+14,2,1,skin);
   b(x+2,t+15,5,2,dark); b(x+2,t+17,2,5,deep);b(x+5,t+17,2,5,deep);b(x+1,t+21,2,1,'080e1a');b(x+4,t+21,3,1,'080e1a');
 }
 function crowd(g,x,y){
   const n=express?6:4;
   for(let j=0;j<2;j++)for(let i=0;i<n;i++)person(g,x+Math.floor((bw-n*9)/2)+9*i+(j?-1:2),y+11+j*5,(3*i+j*5+Number(express))%8);
 }
 function cabin(g,x,y){
   const b=g.box; b(x,y,bw,46,deep);b(x+1,y+1,bw-2,43,shine);b(x+3,y+2,bw-6,40,mid);
   b(x+6,y+4,bw-12,35,'41596a');b(x+8,y+5,bw-16,32,'697f8a');
   for(let i=9;i<bw-11;i+=5)b(x+i,y+7,1,28,steel);
   b(x+6,y+6,bw-12,2,'ffc680');b(x+9,y+6,bw-18,1,'fff9da');
   b(x+7,y+9,bw-14,10,'5b727f');b(x+7,y+21,bw-14,1,'ddcfa9');b(x+6,y+36,bw-12,5,'384558');
 }
 function doors(g,x,y,f){
   const b=g.box, side=5+Math.floor((bw/2-5)*(3-f)/3);
   for(let k=0;k<2;k++){
     const a=x+(k?bw-side:0), z=x+(k?bw-5:0);
     b(a,y+3,side,39,mid); b(a+1,y+4,side-2,36,'527189');b(a+1,y+4,1,36,shine);
     if(side>9){
       b(a+2,y+6,side-4,28,deep);b(a+3,y+7,side-6,26,'37739b70');
       b(a+3,y+8,side-6,1,'b6edffad');b(a+4,y+9,1,23,'63a8b8b0');
       for(let i=0;i<Math.min(11,side-8);i++)b(a+side-5-i,y+10+i,2,3,'b0e6ff55');
       b(a+2,y+35,side-4,2,base);b(a+2,y+35,side-4,1,accent);
     }
     b(z,y+2,5,40,dark);b(z+1,y+3,3,37,steel);b(z+1,y+5,1,33,white);
     b(z+1,y+12,3,16,base);b(z+2,y+13,1,14,accent);
   }
   b(x,y,bw,4,mid);b(x+1,y+1,bw-2,2,base);b(x+3,y+1,bw-6,1,accent);
   b(x+9,y+3,bw-18,1,glow);b(x,y+41,bw,5,dark);b(x+1,y+41,bw-2,2,shine);b(x+3,y+44,bw-6,1,accent);
 }
 let a=canvas(w*2,64);shaft(a,0,0,false);shaft(a,w,0,true);a.save(tag+'shaft');
 a=canvas(5*bw,46);cabin(a,0,0);for(let f=0;f<=3;f++)doors(a,(f+1)*bw,0,f);a.save(tag+'car');
 a=canvas(9*8,23);for(let i=0;i<8;i++)person(a,i*9,0,i);a.save(tag+'riders');
 a=canvas(bw,46);crowd(a,0,0);a.save(tag+'crowd');
 a=canvas(180,90);
 const b=a.box,x=Math.floor((180-w)/2);
 b(0,0,180,90,'1a3043');b(0,8,180,72,mid);
 for(let i=3;i<174;i+=12){b(i,10,10,66,'567287');b(i+1,11,1,62,'7997a5');b(i,15,10,2,base)}
 b(0,63,180,10,dark);b(0,73,180,10,steel);b(0,75,180,1,shine);
 for(let i=0;i<180;i+=8)b(i,73,1,9,mid);
 b(0,80,180,2,dark);b(0,82,180,1,base);
 for(let i of [7,154]){b(i,24,19,26,deep);b(i+1,25,17,24,white);b(i+2,26,15,22,base);
   for(let j=0;j<(express?2:1);j++)for(let k=0;k<6;k++){b(i+4+k,36-k+j*7,1,3,glow);b(i+14-k,36-k+j*7,1,3,glow)}
   b(i-3,9,25,2,glow)}
 shaft(a,x,14,false);cabin(a,x+4,26);crowd(a,x+4,26);doors(a,x+4,26,3);
 for(let i=0;i<3;i++){person(a,6+i*10,52+i%2,i+1);person(a,148+9*i,51+i%2,7-i)}
 a.save(tag+'card');
}

// One machine room per physical shaft. Four sheave positions, plus an unlit frame.
for(const [family,w,accent,base] of [
  ['local',27,'8ad9ff','2c72ac'],['express-standard',27,'ffdc78','cf6c28'],
  ['service',27,'b5c7d7','477769'],['large',54,'48eee0','18818c'],['express',81,'ffc65d','b95129']]){
  const art=canvas(5*w,64);
  for(let f=0;f<5;f++){
    const x=w*f,b=(u,v,a,h,c)=>art.box(x+u,v,a,h,c), line=(u,v,i,j,c)=>art.line(x+u,v,x+i,j,c);
    const ink='101c2c',steel='667d92',edge='a4bfd0',shadow='233449',mid='405870',on=f===4?steel:accent;
    b(0,0,w,64,ink);b(1,1,w-2,60,steel);b(2,2,w-4,56,shadow);
    for(let i=3;i<w-3;i+=4)b(i,4,1,51,'1b293c');
    b(1,1,w-2,1,edge); b(3,3,w-6,3,ink);b(4,4,w-8,1,on);
    b(2,57,w-4,4,mid);b(2,57,w-4,1,edge);
    for(let i=3;i<w-5;i+=5)line(i,61,i+2,59,'edb15a');
    const narrow=w===27, cx=narrow?13:w===54?34:49,cy=narrow?33:30,r=narrow?10:15;
    // Drive controller, inspection lamps and louvres.
    const a=narrow?4:5,h=narrow?12:41,z=narrow?19:w===54?13:21,y=narrow?8:11;
    b(a,y,z,h,ink);b(a+1,y+1,z-2,h-2,steel);b(a+2,y+2,z-4,h-4,mid);
    b(a+2,y+2,z-4,5,ink);b(a+3,y+3,z-6,3,'224258');b(a+3,y+4,3+(f%4),1,on);
    for(let i=0;i<3;i++)b(a+2+3*i,y+8,2,2,i===0?on:i===1?'ffa351':ink);
    if(!narrow)for(let i=0;i<7;i++)b(a+3,y+16+i*3,z-6,1,ink);
    b(cx-r,cy+r+2,r*2+1,5,steel);b(cx-r,cy+r+2,r*2+1,1,edge);
    if(w===81){b(56,15,19,29,mid);for(let i=58;i<74;i+=3){b(i,16,2,25,steel);b(i,16,1,7,edge)}}
    for(const j of [cx-r+1,cx+r-3]){
      b(j,cy,3,56-cy,ink);b(j+1,cy,1,55-cy,edge);
    }
    for(let u=-r;u<=r;u++)for(let v=-r;v<=r;v++){
      const d=Math.hypot(u,v);
      if(d<=r)b(cx+u,cy+v,1,1,d>r-1?ink:d>r-2?(v<0?edge:steel):d>r-4?base:shadow);
    }
    for(let k=0;k<6;k++){
      const angle=Math.PI*(k/3+(f%4)/12);
      line(cx,cy,cx+Math.round((r-3)*Math.cos(angle)),cy+Math.round((r-3)*Math.sin(angle)),on);
    }
    b(cx-2,cy-2,5,5,ink);b(cx-1,cy-1,3,3,edge);b(cx,cy,1,1,steel);
    if(narrow)for(let i=0;i<3;i++)b(8,50+i*2,11,1,steel);
    else {b(cx-5,49,10,3,ink);b(cx-3,50,6,1,on)}
  }
  art.save(family+'-plant');
}
