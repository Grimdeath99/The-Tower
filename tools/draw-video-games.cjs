// Bake native-resolution pixel art for the 8-bay and legacy 6-bay game stores.
// Run node tools/draw-video-games.cjs from the project root. Only PNGs ship to Godot.
'use strict';
const fs = require('node:fs');
const {raster, encode} = require('./room-motion-raster.cjs');

// Each brand has a two-ink, 13 by 9 mark. The facade, register and illuminated
// shutter sign use the same pixel master. The three letters specify fixtures.
const brands = [
  ['JOYPORT','12bfca','ff637d','BHG', '............./.####...####./.###########./###.#####o###/##...###o#o##/###.#####o###/####.....####/###.......###/.............'],
  ['BOOST','f04b38','ffcf48','AGB', '........##.../......####.../.....##oo#.../....##oo##.../..########.../.###.###...../....##.#...../..oo..##...../.oo...#......'],
  ['BOSS KEY','8756e4','ffdb65','GBH', '............./.####......../##oo##......./#oooo#######./#oooo########/##oo##..##.##/.####...##.../............./.............'],
  ['WARP','4058d5','4ffff0','HBA', '.....####..../...###..###../..##......##./.##..oooo..##/.#..oo..oo..#/.##..oooo..##/..##......##./...###..###../.....####....'],
  ['HEART UP','dc326c','55f5ea','BCH', '............./.####...####./######.######/##oo#########/#############/.###########./..#########../....#####..../......#......'],
  ['FABLE','077a69','f6b551','CAB', '..........###/.........####/........####./...o...####../...oo.####.../....o####..../...##oo....../..###.oo...../.###...o.....'],
  ['ARCADE','2474db','ff7764','HGB', '.....###...../....#####..../....#####..../.....###...../......#....../......#..oo../.###########./##ooooooooo##/#############'],
  ['FORT','c07628','ffdf77','GBC', '##...###...##/##...###...##/#############/.###########./..#########../..###ooo###../..##ooooo##../..##oo.oo##../.####...####.'],
  ['BIT CAT','af54d3','ffb1db','BAC', '.##.......##./.####...####./.###########./#############/###o#####o###/###o#####o###/.#####o#####./..###...###../.............'],
  ['NITRO','df392f','46c7ff','CGA', '............./.###ooo###ooo/.###ooo###ooo/.ooo###ooo###/.ooo###ooo###/.###ooo###ooo/.###ooo###ooo/.#.........../.#...........'],
  ['HEX','1598ba','bcfe68','GHG', '....#####..../..###...###../.##..ooo..##./##..oo.oo..##/##..o...o..##/##..oo.oo..##/.##..ooo..##./..###...###../....#####....'],
  ['QUEST','9740cd','6bffcd','BCA', '....#####..../.....#.#...../.....#.#...../....##.##..../...##ooo##.../..##o.ooo##../.##ooooooo##./.##ooooooo##./..#########..'],
  ['WING','3155b2','fff082','ABH', '............./..###########/.###########./.###........./.##########../.#########.../.###........./.#######...../.ooooo.......'],
  ['BLOOM','eb6086','ffdf58','HCB', '.....###...../....#####..../.##.#####.##./#####ooo#####/####ooooo####/.####ooo####./...#######.../..####.####../...##...##...'],
  ['COIN OP','de7329','fff553','CBA', '....#####..../..#########../.###o#o#o###./.##oo#o#oo##./.##ooo#ooo##./.##oo#o#oo##./.###o#o#o###./..#########../....#####....'],
  ['MECHA','426c87','67e9ff','GHA', '#...#####...#/##.#######.##/.###########./..##.....##../.##ooo.ooo##./.###.....###./..#########../...##.#.##.../....#####....'],
  ['ECHO','088b8e','ff8c63','HAB', '....#####..../..#########../.###.....###./.##.......##./###o.....o###/###o.....o###/###o.....o###/.##o.....o##./.............'],
  ['EMBER','d34132','ffb441','BAG', '......##...../.....####..../....#####..#./.##.########./.#####o#####./.####ooo####./..##ooooo##../...##ooo##.../....#####....'],
  ['DEEP SEA','136abe','7cffff','AGH', '....#####..../...#######.../..#########../.###########./.##oo###oo##./.##oo###oo##./..#########../.###.###.###./##..##.##..##'],
  ['RANK UP','913c92','ffc142','CBG', '......#....../#....###....#/##..#####..##/#############/.#####o#####./.####ooo####./..#########../............./..#########..']
].map(([name,paint,accent,plan,mark])=>({name,paint,accent,plan,mark:mark.split('/')}));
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
function header(g,b){
  const {w,box:r}=g,cx=w>>1,txt=b.name+' GAMES',l=cx-((txt.length*4+16)>>1);
  const a=b.paint,h=mix(a,white,.56);
  r(0,0,w,12,ink); r(1,1,w-2,9,mix(a,ink,.6));
  r(1,1,w-2,1,a);r(1,2,w-2,1,h);r(1,8,w-2,2,mix(a,ink,.24));
  for(let s of [-1,1]){
    for(let i=0;i<4;i++){
      const x=s>0?w-8-i*5:4+i*5;
      for(let t=0;t<6;t++)r(x+Math.floor(t/2)*s,3+t,3,1,[b.accent,a,h,a][i]);
    }
    const length=l-35;
    for(let j=0;j<length;j++){
      const x=s<0?27+j:w-28-j;
      r(x,5,1,1,mix(a,b.accent,j/length));
      if(j%6<3)r(x,7,1,1,a);
    }
    r(s<0?8:w-37,10,29,1,steel);
    r(s<0?9:w-36,10,27,1,ice);
    r(s<0?11:w-34,11,23,1,mix(a,white,.4));
  }
  for(let j=0;j<11;j++){
    const inset=Math.max(0,j-5);
    r(l-9+inset,1+j,2*(cx-l+9-inset)+1,1,j===10?ink:mix(a,black,.8));
    if(j>=3&&j<10)for(let s of [-1,1]) r(cx+s*(cx-l+7-inset),1+j,1,1,b.accent);
  }
  r(l-3,11,2*(cx-l+3)+1,1,b.accent);
  logo(g,b,l+6,1);
  g.text(txt,l+17,3,white);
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

// Original miniature worlds for the central demo wall.
function demo(g,n,cx,w,b){
  const half=w>>1, x0=cx-half, panel=raster(w,21),{box:r,oval:disc,line}=panel;
  const theme=[0,1,2,4,3,2,0,1,3,4,1,2,3,0,4,1,3,2,0,4][n];
  const colors=[['191442','f9636d','f38f58'],['0e1749','472588','3efadf'],['398aca','ffe298','87d378'],
    ['673996','fea557','41dfdb'],['312073','f982b6','5bf5f5']][theme];
  const [sky,horizon,neon]=colors;
  const sun=Math.floor(w*(n%2?.28:.68));
  gradient(panel,0,0,w,18,mix(sky,b.paint,.24),horizon);
  for(let i=0;i<20;i++)r((i*17+n)%w,(i*7+n)%11,1,1,'fff9da99');
  if(theme===1){
    const c=half+(n%2?7:-7);
    disc(c,9,7,7,b.accent);disc(c+2,8,6,6,mix(b.paint,ink,.25));
    disc(c+1,9,5,5,mix(b.paint,ink,.43));
    line(c-14,13,c+11,5,'ffd3a8');line(c-12,13,c+13,5,white);
    for(let i=0;i<6;i++)disc((n+i*9)%w,22-(i%3),6,4,'181d48');
    const ship=half+(n%2?-9:9);
    r(ship-3,11,6,1,ice);r(ship-2,10,3,3,white);r(ship-3,13,2,1,white);
    r(ship-4,11,2,1,amber);r(ship-8,11,4,1,'ff5151');
  } else {
    disc(sun,8,6,6,'fff391');disc(sun,7,5,5,'fffad4');
    if(theme===0){
      for(let p=0;p<2;p++)for(let i=0;i<w;i+=4+p){
        const y=5+((i*7+n*2+p*3)%10)+p*3;
        const c=p?'131330':'5c4176';
        r(i,y,4+p,21-y,c);r(i+1,y-2,1,3,c);
        if(i%3===0)r(i+1,y-3,1,1,neon);
        for(let j=y+2;j<19;j+=3)r(i+1,j,2,1,(j+i)%2?neon:cyan);
        if(p)r(i,y+2,1,5,n%2?red:b.accent);
      }
      r(0,19,w,2,'14132c');r(1,19,w,1,b.paint);
    }else if(theme===2){
      for(let i=0;i<w;i++){
        const t=Math.floor(Math.abs(half-i-7)%14);
        r(i,8+Math.min(t,14-t),1,13,'6987bb');
        r(i,15+Math.round(Math.sin(i*.27)*2),1,9,'328269');
        r(i,18+Math.round(Math.cos(i*.32)*2),1,6,'17344c');
      }
      const c=w-sun;
      r(c-5,10,11,7,'322346');r(c-2,6,5,10,'403553');
      for(const i of [c-5,c,c+5]){
        const y=i===c?3:7;
        for(let j=0;j<=2;j++)r(i-j,j+y,1+j*2,1,b.paint);
        r(i-1,y+3,3,7,'343553');r(i-1,y+3,1,5,'ffd987');r(i,y+4,1,1,white);
      }
      r(c-1,14,3,3,'ffce72');r(c,1,1,3,'332b4b');r(c+1,1,3,1,red);
    } else if(theme===3) {
      gradient(panel,0,12,w,9,neon,'2150a2');
      for(let i=0;i<8;i++)r(sun-5+i%4,12+i,10-i,1,i%2?'fefcce':'ffb672');
      for(const s of [-1,1]){
        const c=half+s*(half-6),y=s<0?6:9;
        line(c,y,c+2*s,17,ink);line(c+1,y,c+2*s+1,17,ink);
        for(let k=0;k<6;k++){
          r(c-k,y+Math.floor(k*.55),2,1,ink);r(c+k,y+Math.floor(k*.45),2,1,ink);
          r(c-k,y-2+Math.floor(k*.38),2,1,ink);r(c+k,y-2+Math.floor(k*.25),2,1,ink);
        }
        disc(c,20,11,4,'132346');
      }
    } else {
      for(let i=0;i<w;i++)r(i,9+Math.floor(Math.abs(Math.sin(.3*i+n))*4),1,12,'322757');
      for(let j=0;j<10;j++){
        const d=2+j*2;
        r(half-d,11+j,2*d+1,1,'171b35');
        for(let s of [-1,1])r(half+s*d-1,11+j,2,1,neon);
        if(j%4<2)r(half,11+j,1,1,white);
      }
      const c=half+(n%2?-5:5);
      r(c-5,16,11,4,ink);r(c-4,15,9,3,b.paint);r(c-2,14,5,2,ice);
      r(c-4,17,3,1,red);r(c+2,17,3,1,red);r(c-1,18,3,1,white);
    }
  }
  g.box(x0-3,12,w+6,25,mix(b.paint,ink,.5));
  g.box(x0-2,12,w+4,25,ink);g.box(x0-1,13,w+2,1,steel);
  g.paste(panel,x0,14);g.box(cx-3,35,7,1,silver);g.box(x0+w-2,35,1,1,mint);
}
function pad(g,x,y,c){
  const {box:r}=g;
  r(x+1,y,8,4,black);r(x,y+2,3,3,black);r(x+7,y+2,3,3,black);
  r(x+1,y,8,3,c);r(x,y+1,2,3,c);r(x+8,y+1,2,3,c);
  r(x+2,y,1,3,ink);r(x+1,y+1,3,1,ink);
  r(x+7,y,1,1,red);r(x+6,y+1,1,1,ink);r(x+7,y+2,1,1,ink);
}
function phones(g,x,y,c){
  const {box:r}=g;
  r(x+2,y,5,1,silver);r(x+1,y+1,7,1,c);
  for(const a of [x,x+6]){
    r(a+1,y+2,1,4,c);r(a,y+4,3,4,ink);r(a,y+4,2,3,c);r(a,y+4,1,1,white);
  }
}
function consoleUnit(g,x,y,c){
  const {box:r}=g;
  r(x,y+1,6,11,ink);r(x+1,y,2,11,c);r(x+4,y,2,11,silver);
  r(x+1,y,1,10,white);r(x+3,y+1,1,6,cyan);r(x+4,y+8,1,2,ink);
}

function merchandise(g,x,w,kind,n,b){
  const {box:r}=g;
  const label={B:'GAMES',H:'AUDIO',C:'GEAR',A:'PADS',G:'NEW'}[kind], c=x+(w>>1);
  const a=mix(b.paint,ink,.33), h=mix(b.paint,white,.6);
  r(x,12,w,34,ink);gradient(g,x+1,19,w-2,24,alloy,mix(b.paint,ink,.67));
  r(x+1,12,w-2,7,a);r(x+1,19,w-2,1,b.accent);
  if(w>label.length*4)g.text(label,c-label.length*2,13,white);
  else g.text('NEW',c-6,13,white);
  r(x+1,20,1,24,steel);r(x+w-2,20,1,24,steel);
  const colors=[b.accent,'4d96fa','f67867','ffe68e','8adfa8','eb9ada','58d9f3',white,'ac90ff'];
  function shelf(y){
    r(x+2,y,w-4,2,ink);r(x+2,y,w-4,1,silver);
    for(let i=4;i<w-6;i+=9)r(x+i,y,3,1,white);
  }
  function boxes(y){
    for(let i=0;i<Math.floor((w-5)/4);i++){
      const left=x+3+i*4,col=colors[(i*5+y+n)%9];
      r(left,y,3,6,col);r(left,y,3,1,ice);
      r(left,y+2,2,2,colors[(i*3+n)%9]);r(left,y+4,3,1,mix(col,ink,.5));
      r(left+2,y+2,1,3,'00003b62');r(left,y+4,1,1,'fffcd7ae');
    }
    shelf(y+6);
  }
  if(kind==='C'){
    for(let i=x+4;i<x+w-7;i+=8) consoleUnit(g,i,21,white);
    shelf(33);boxes(36);
  } else if(kind==='G'){
    for(let i=x+3;i<x+w-10;i+=10){
      const col=colors[(i+n)%9];
      r(i,21,9,12,black);r(i,21,8,11,col);r(i,21,8,1,white);
      g.oval(i+4,26,2,2,amber);
      for(let j=0;j<8;j++)r(i+j,30-j%4,1,2+j%4,mix(col,ink,.45));
      r(i+2,30,4,1,white);
    }
    shelf(33);boxes(36);
  } else if(kind==='H'||kind==='A'){
    for(let j=0;j<2;j++) {
      const slots=Math.floor((w-3)/12);
      for(let i=0;i<slots;i++){
        const left=c-slots*6+i*12+1, col=[white,b.accent,mint,red][(i+j+n)%4];
        if(kind==='H')phones(g,left,21+11*j,col);
        else pad(g,left,23+11*j,col);
      }
      shelf(30+j*11);
    }
  } else for(let j=0;j<3;j++)boxes(20+j*8);
  r(x+1,44,w-2,1,h);
  r(x,46,w,1,'0e142678');r(x+1,19,1,24,silver);
  for(let i=4;i<w-3;i+=10){
    r(x+i,20,3,1,'ffffdebd');r(x+i-1,21,5,6,'ffffe117');
  }
}
function display(g,x,y,w,b,n){
  const {box:r}=g,tone=mix(b.paint,ink,.61);
  r(x-1,y+10,w+2,2,'0813228c');
  r(x,y,w,11,ink);r(x+1,y+1,w-2,8,tone);r(x+1,y,w-2,1,silver);
  r(x+2,y-1,w-4,1,white);r(x+3,y+1,w-6,1,b.accent);
  for(let i=x+3;i<x+w-4;i+=5){
    const c=[b.paint,ice,b.accent,white,'7881c1'][(n+Math.floor(i/5)*3)%5];
    r(i,y+3,4,5,mix(c,ink,.25));r(i,y+3,4,1,c);r(i+1,y+5,2,1,mix(c,white,.6));
  }
  r(x+2,y+9,w-4,1,b.paint);r(x+5,y+9,w-10,1,mix(b.accent,white,.3));
}
function register(g,b,small){
  const {box:r}=g, w=small?31:38,x=g.w-2-w,c=x+(w>>1);
  const tone=mix(b.paint,ink,.46);
  r(x,12,w,33,ink);gradient(g,x+1,13,w-2,28,tone,mix(b.paint,ink,.76));
  for(let i=2;i<w-2;i+=3)r(x+i,13,1,21,'11162d67');
  r(x+1,12,w-2,1,b.accent);
  for(let s of [-1,1]){
    r(c+11*s,14,1,9,b.paint);r(c+13*s,16,1,5,b.accent);
  }
  logo(g,b,c,14,1,true);
  // Card reader, dual displays and receipt slot.
  r(x+4,28,12,8,black);r(x+5,29,10,5,'193555');
  r(x+6,30,6,1,ice);r(x+6,32,8,1,mint);r(x+8,35,3,3,steel);
  r(x+3,37,12,1,ink);r(x+3,36,6,1,white);
  r(x+w-10,31,6,8,ink);r(x+w-9,32,4,4,steel);r(x+w-9,32,4,2,ice);
  const trim=mix(white,b.paint,.09);
  r(x-1,38,w+2,13,ink);r(x,38,w,2,white);r(x,40,w,1,b.paint);
  r(x+1,41,w-2,9,silver);r(x+2,41,w-4,7,trim);
  r(x+4,42,w-8,6,tone);
  r(x+2,52,w-4,3,b.paint+'22');g.text('PAY',c-5,42,white);
  for(let s of [-1,1])r(c+8*s,43,1,3,b.accent);
  r(x+2,49,w-4,1,b.accent);
  r(x+4,30,1,4,steel);r(x+6,35,7,1,steel);
  r(x+3,39,w-6,1,ice);r(x+2,50,w-4,1,mix(b.paint,ink,.5));
  r(x+1,13,1,24,steel);r(x+w-2,13,1,24,alloy);
}
function openShop(n,small){
  const b=brands[n],w=small?159:213,g=raster(w,56),{box:r}=g,cx=w>>1;
  const a=b.paint,accent=b.accent,sw=small?41:55,left=cx-(sw>>1)-3,right=cx+(sw>>1)+4;
  r(0,0,w,56,ink);
  gradient(g,1,12,w-2,32,mix(a,alloy,.6),'222940');
  gradient(g,1,44,w-2,11,mix(a,ink,.65),mix(a,silver,.66));
  for(let y of [47,51,54]){
    r(1,y,w-2,1,'14244764');
    for(let i=3;i<w-1;i+=17)r(i,y+1,1,55-y,'17213a4a');
  }
  for(let i=4;i<w-9;i+=17){
    r(i,52+((i+n)%2),6,1,'edffff7a');r(i+4,45,5,1,'b6e0fd62');
  }
  entry(g,b);
  if(small) merchandise(g,20,left-20,b.plan[0],n,b);
  else {
    const split=[49,46,52,47][n%4];
    merchandise(g,20,split-20,b.plan[0],n,b);
    merchandise(g,split,left-split,b.plan[1],n+1,b);
  }
  merchandise(g,right,w-(small?33:40)-right,b.plan[2],n+2,b);
  demo(g,n,cx,sw,b);
  // Backlit controller demo island and two playable kiosks.
  r(left+1,37,right-left-2,1,a);r(left+2,38,right-left-4,1,accent);
  const width=small?41:53;
  const x=cx-(width>>1);
  r(x,48,width,4,'081222aa');r(x+3,40,width-6,11,ink);
  r(x+4,43,width-8,6,mix(a,ink,.54));
  r(x,40,width,4,ink);r(x+1,40,width-2,2,white);r(x+2,42,width-4,1,steel);
  r(x+5,44,width-10,1,a);r(x+6,49,width-12,1,accent);
  for(let s of [-1,1]){
    const center=cx+s*(small?12:16);
    r(center,37,1,3,black);
    pad(g,center-5,36,s===1?accent:white);
    r(center-4,46,9,2,ink);r(center-3,46,6,1,ice);
    r(center-2,52,5,1,accent+'5e');r(center-4,53,8,1,accent+'29');
  }
  r(cx-4,36,9,4,ink);r(cx-3,37,7,2,silver);r(cx,38,3,1,ink);
  for(let j=0;j<3;j++){
    r(cx-4+3*j,46,2,2,j===1?white:accent);
  }
  if(!small){
    const x0=n%2?34:29;
    display(g,x0,40,n%3===0?32:27,b,n);
    if(n%3===0)pad(g,x0+11,35,white);
    else if(n%3===1) phones(g,x0+9,31,accent);
    else { r(x0+6,35,15,4,ink);r(x0+8,36,11,2,ice);r(x0+4,36,3,3,red);r(x0+19,36,3,3,cyan); }
    if(n%2===0)display(g,142,39,26,b,n+2);
  }
  register(g,b,small);
  header(g,b);
  return g;
}

// Four equal motorized panels surround the backlit sign. The handle
// travels with the curtain and every panel lands on the same sill.
function shutter(small) {
  const pitch=small?25:35,w=small?159:213,g=raster(w,44),{box:r}=g;
  r(0,0,w,44,ink);
  for(const x of [0,pitch,w-2*pitch,w-pitch]){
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
  const left=2*pitch,right=w-left;
  for(let i=left+1;i<right-1;i++){
    const c=(i-(w>>1))%3?'253246':'35465e';
    gradient(g,i,1,1,39,c,mix(c,black,.47));
  }
  for(const x of [0,pitch,left,right,w-pitch]){
    const count=x===left?right-left:pitch;
    r(x+1,39,count-2,1,ink);r(x+1,40,count-2,1,silver);
    r(x+1,41,count-2,1,alloy);
    for(const k of [3,count-4]) r(x+k,41,1,1,white);
  }
  r(0,42,w,1,'162435');r(0,43,w,1,ink);
  return g;
}
function closedShop(n,panel) {
  const w=panel.w,cx=w>>1,b=brands[n],g=raster(w,56),{box:r}=g;
  header(g,b);g.paste(panel,0,12);
  for(let j=0;j<35;j++) {
    const wide=16+Math.min(11,j);
    r(cx-wide,13+j,2*wide+1,1,b.paint+'48');
  }
  for(const s of [-1,1]){
    const x=cx+s*(w===213?27:23);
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

function gallery(rooms,closed) {
  const img=raster(1332,1996);
  img.box(0,0,img.w,img.h,'0b1628');
  img.text('VERTICAL DISTRICT   /   VIDEO GAME STORE',18,15,'f3f8ff',4);
  img.text(closed?'AFTER HOURS   /   20 ILLUMINATED LOGOS':'20 STOREFRONTS   /   8 X 1 BAYS   /   CAPACITY 20',18,44,closed?'ffadbd':'6bdeee',2);
  rooms.forEach((g,n)=>{
    const x0=18+657*(n%2),y0=64+192*Math.floor(n/2);
    img.text(String(n+1).padStart(2,'0')+'   '+brands[n].name+' GAMES',x0,y0,'afd6f6',2);
    for(let j=0;j<g.h;j++)for(let i=0;i<g.w;i++)
      img.box(x0+i*3,y0+16+j*3,3,3,g.sample(i,j));
  });
  fs.writeFileSync('docs/video-game-'+(closed?'shutters':'stores')+'.png',encode(img));
}
function build(){
  if(brands.length!==20 || new Set(brands.map(b=>b.mark.join('').replaceAll('o','.'))).size!==20 ||
      brands.some(b=>b.mark.length!==9 || b.mark.some(row=>row.length!==13)))throw Error('Invalid logo');
  const sheet=raster(852,1164),frames={},day=[],night=[];
  const rollers=[shutter(false),shutter(true)];
  for(let n=0;n<brands.length;n++){
    const x=213*(n%4), y=Math.floor(n/4)*56;
    for(const [row,prefix] of ['day-','closed-','compact-','compact-closed-'].entries()){
      const img=row%2?closedShop(n,rollers[row>>1]):openShop(n,row>=2);
      if(row===0)day.push(img);
      if(row===1)night.push(img);
      sheet.paste(img,x,y+280*row);
      frames[prefix+n]=[0,x,y+280*row,img.w,img.h];
    }
  }
  for(const [i,panel] of rollers.entries()){
    sheet.paste(panel,215*i,1120);
    frames[i?'compact-roller':'roller']=[0,215*i,1120,panel.w,panel.h];
  }
  frames['vacant-0']=frames['day-0'];
  const root='Assets/Rooms/',file=root+'frames.json',source=fs.readFileSync(file,'utf8');
  const start=source.indexOf('  "video-games": {'),end=source.indexOf('\n  },',start);
  const entry=JSON.parse(source)['video-games'];
  if(start<0||end<0||entry.sheets[0]!=='Shops/video-games.png')throw Error('Missing shop index');
  for(const [k,rect] of Object.entries(entry.frames))if(k.startsWith('motion-')){
    const [page,,y]=rect;
    frames[k]=[page,Number(k.at(-1))*213,y,213,56];
  }
  const body=Object.entries(frames).map(([k,v])=>'      "'+k+'": '+JSON.stringify(v)).join(',\n');
  const first=source.indexOf('    "frames": {',start);
  const updated=source.slice(0,first)+'    "frames": {\n'+body+'\n    }'+source.slice(end);
  JSON.parse(updated);
  fs.writeFileSync(file,updated);
  fs.writeFileSync(root+entry.sheets[0],encode(sheet));
  gallery(day,false);gallery(night,true);
}
build();
