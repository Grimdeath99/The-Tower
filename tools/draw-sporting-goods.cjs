// Run node tools/draw-sporting-goods.cjs from the project root.
// Native pixel art for ten-bay stores and earlier eight-bay stores.
'use strict';
const {raster}=require('./room-motion-raster.cjs');
const {ink,black,white,silver,ice,steel,alloy,red,cyan,amber,mint,mix,gradient,logo,entry,buildStore}=require('./shop-sprites.cjs');

// Product display, merchandise zones (left to right) and a 13 × 9 enamel emblem.
// J jerseys, S shoes, R rackets, B balls, W boards, P packs.
const brands=[
  ['RIDGELINE','087866','ffd243','RIDE','PSJB',
   '.......#...../......###..../...#.#####.../..####oo###../.####o..o###./##oo#....o###/#..o....o..##/.......oo..../..ooooooooo..'],
  ['FULL COURT','e04a23','ff9c4c','HOOPS','JSBR',
   '....#####..../..###o#o###../.##o##o##o##./.#o###o###o#./.ooooooooooo./.#o###o###o#./.##o##o##o##./..###o#o###../....#####....'],
  ['OFFSHORE','007dba','56f3df','SURF','WSJP',
   '......#####../....######.#./...#####...../..####....o../.#####....oo./.######..oo../###..######../..oo...#####./ooooooo......'],
  ['SPLIT TIME','643ab5','f195ff','RUN','SJRP',
   '.....ooo...../.....###...../..#.#####.#../..###...###../..##..o..##../..##..ooo##../..###...###../...#######.../.....###.....'],
  ['ALPINE','1755ad','84e8ff','SNOW','SPWJ',
   '......#....../..#..###..#../..##..#..##../...##o#o##.../#####ooo#####/...##o#o##.../..##..#..##../..#..###..#../......#......'],
  ['TOPSPIN','147f51','d3fa42','TENNIS','RSBJ',
   '.......####../......##oo##./.....##oooo#./.....#oooo##./.....##oo##../....#######../...##......../..##........./.##..........'],
  ['PEDAL','b43435','ffe378','RIDE','JPSB',
   '.....###...../...##.o.##.../..##..o..##../..#.oo.oo.#../..#o.###.o#../..#.oo.oo.#../..##..o..##../...##.o.##.../.....###.....'],
  ['GOAL LINE','007d92','ff9948','PITCH','BJSR',
   '....#####..../..##ooooo##../.##oo###oo##./.#oo#####oo#./.##o#####o##./..##ooooo##../..o##ooo##o../....#####..../.....ooo.....'],
  ['FLEET','ba3267','ffcc78','RUN','SRJB',
   '............./..##o##....../..#####o...../..#######..../.##########../.####oooo###./.ooo#########/#############/.............'],
  ['PINE CREST','357448','eed65c','SNOW','PWJS',
   '......#....../.....###...../....#####..../.....###...../...#######.../....#####..../..#########../.....ooo...../....ooooo....'],
  ['MATCH','d6521d','63edff','TENNIS','BRSJ',
   '...#######.../.#o#ooooo#o#./.#o##ooo##o#./..#########../....#####..../.....###...../......#....../.....###...../...#######...'],
  ['POINT BREAK','13668e','ffa673','SURF','JWPS',
   '......##...../.....###...../....####...../...#####.o.../..######.oo../.#######.ooo./.........oooo/#############/.oo..oo..oo..'],
  ['SUMMIT','8b46b6','e1ff72','RIDE','WPSJ',
   '.....###...../....#####..../...##...##.../..##..o..##../.##..ooo..##./##..ooooo..##/...ooooooo.../..ooooooooo../.ooooooooooo.'],
  ['VARSITY','ab3035','ffdc83','HOOPS','BSJR',
   '##.........##/####.....####/.####...####./..####.####../...#######.../....#####..../.....###...../......#....../...ooooooo...'],
  ['NORTHSTAR','164c86','ffaf37','SNOW','JWSB',
   '......#....../.....###...../.....###...../#####ooo#####/.####ooo####./...#######.../...###.###.../..##.....##../..#.......#..'],
  ['FAST LANE','0c8b78','b9f845','RUN','SJPB',
   '...###...###./..###...###../.###...###.../###...###..../.###...###.../..###...###../...###...###./............./.ooooooooooo.'],
  ['STRIKER','225ac2','fe704d','PITCH','JBSW',
   '.###########./.#.........#./.##.......##./..##.ooo.##../...##ooo##.../....#ooo#..../.....###...../......#....../.....###.....'],
  ['DRIFT','087987','ff86a6','SURF','SWJP',
   '......o....../....ooooo..../...ooooooo.../..ooooooooo../...##...##.../.###.###.###./##.........##/...##...##.../.##..###..##.'],
  ['SET PLAY','993058','9ff8eb','TENNIS','RJBS',
   '.....###...../...###oo##.../..##...oo##../..##....oo#../..#oo....o#../..##oo...##../...##oo###.../.....###...../.............'],
  ['HANGTIME','404388','ff9c45','HOOPS','JBRS',
   '....#...#..../#...#...#...#/##..##.##..##/###.#####.###/.###########./...##ooo##.../....##o##..../.....###...../......#......']
].map(([name,paint,accent,feature,zones,glyph])=>({name,paint,accent,feature,zones,mark:glyph.split('/')}));

const oak='c88a50', lightOak='ffd694', cedar='875136', sky='63b5de';
const pigments=[white,red,'3c87fc',amber,mint,'fc8449','cd89ff',ice];
function header(g,b){
  const {w,box:r}=g,cx=w>>1,txt=b.name+' SPORTS',l=cx-2*txt.length-8;
  const dark=mix(b.paint,ink,.68);
  r(0,0,w,12,black);
  gradient(g,1,1,w-2,9,b.paint,dark);
  r(1,1,w-2,1,mix(b.paint,white,.6));
  for(let j=0;j<7;j++){
    const dx=Math.floor(j*.65);
    for(let i=0;i<4;i++){
      const x=4+dx+7*i;
      r(x,2+j,4,1,[dark,b.accent,white,dark][i]);
      r(w-x-4,2+j,4,1,[dark,b.accent,white,dark][i]);
    }
    const edge=l-10+dx;
    r(edge,j+2,w-edge*2,1,dark);
  }
  for(const s of [-1,1]){
    for(let i=0;i<2;i++){
      const x=s<0?31+i*30:w-51-i*30;
      r(x,4,20,3,dark);
      for(let j=0;j<5;j++)r(x+1+4*j,4,2,2,b.paint);
      r(x-1,10,22,1,steel);r(x+1,10,18,1,white);
    }
    const edge=s<0?1:w-l+4;
    r(edge,8,l-5,1,b.accent);
  }
  r(l-4,1,2*(cx-l)+9,10,dark);
  r(l-3,11,2*(cx-l)+7,1,mix(b.accent,white,.37));
  logo(g,b,l+6,1);g.text(txt,l+17,3,white);
}
function ball(g,cx,y,k,radius=4){
  const {box:r,oval,line}=g;
  const c=[white,'ff8c35','d4f161'][k];
  oval(cx,y,radius+1,radius+1,ink);
  oval(cx,y,radius,radius,c);
  if(k===0){
    if(radius>4){
      // Five outer panels and the seams of the pentagon facing the viewer.
      for(let j=0;j<5;j++){
        const a=j*2*Math.PI/5-Math.PI/2,dx=Math.cos(a),dy=Math.sin(a);
        line(cx+2*dx,y+2*dy,cx+6*dx,y+6*dy,alloy);
        g.oval(cx+Math.round(7*dx),y+Math.round(7*dy),2,2,ink);
      }
      r(cx-2,y-1,5,3,ink);r(cx-1,y-2,3,5,ink);
      r(cx-3,y+5,7,1,'14203733');
      return;
    }
    r(cx-1,y-1,3,2,ink);r(cx,y+1,1,1,ink);
    for(const s of [-1,1]){
      r(cx+s*(radius-1),y-2,1,2,alloy);r(cx+(s<0?-3:1),y+radius-2,2,1,ink);
    }
    r(cx-1,y-radius,2,1,ink);
  } else if(k===1){
    line(cx-1,y-radius,cx+1,y+radius,cedar);
    line(cx-radius,y+1,cx+radius,y-1,cedar);
    for(let j=-radius+1;j<radius;j++)for(const s of [-1,1])
      r(cx+s*(radius-1-Math.floor(j*j/radius)),y+j,1,1,cedar);
  } else {
    for(let j=-radius+1;j<radius;j++)r(cx+Math.round(Math.sin(j)*.8),y+j,1,1,white);
  }
  r(cx-2,y-2,2,1,'ffffffbe');r(cx-2,y+radius-1,5,1,'1e29404a');
}
// Each garment hangs by its shoulders. Numbers and trim change with the team.
function jersey(g,x,y,c,a,number){
  const {box:r,line}=g;
  const dark=mix(c,ink,.38);
  line(x,y,x-5,y+2,silver);line(x,y,x+5,y+2,silver);
  r(x-4,y+2,9,13,dark);r(x-3,y+2,7,12,c);
  for(const d of [-1,1]){
    r(x+d*5-1,y+2,3,5,c);r(x+d*5-1,y+6,3,1,a);
    r(x+d*5,y+2,1,3,a);r(x+d*4,y+7,1,7,dark);
  }
  r(x-2,y+2,5,1,ink);r(x-1,y+3,3,1,a);r(x-3,y+13,7,1,a);
  g.text(''+number,x-1,y+6,c===white?ink:white);
}
function shoe(g,x,y,c,sole){
  const {box:r}=g;
  r(x,y+3,12,3,ink);
  r(x,y,2,4,c);r(x+2,y+1,5,4,c);r(x+5,y,2,3,c);
  r(x+6,y+2,3,3,c);r(x+9,y+3,3,2,c);
  r(x+2,y+3,5,1,mix(c,ink,.5));r(x+1,y+1,2,1,silver);
  r(x+5,y+1,2,1,white);r(x+7,y+2,2,1,white);
  r(x,y+5,11,1,sole);r(x+11,y+4,1,1,sole);
}
function racket(g,x,y,c,s=1){
  const {line,oval,box:r}=g;
  line(x-7*s,y+14,x,y+2,black);
  line(x-6*s,y+14,x,y+2,silver);
  line(x-7*s,y+14,x-5*s,y+10,c);
  oval(x,y,5,6,ink);oval(x,y,4,5,c);oval(x,y,3,4,alloy);
  for(let j=-2;j<3;j+=2){
    r(x+j,y-3,1,7,'e1faffaf');r(x-3,y+j,7,1,'d2ebffa8');
  }
  r(x-2,y-4,4,1,white);
}
function board(g,x,y,c,stripe,height=24){
  const {box:r}=g;
  r(x-1,y,3,height,c);r(x-2,y+2,5,height-4,c);
  r(x-1,y+1,1,height-2,mix(c,white,.6));
  for(let j=-2;j<=2;j++){
    r(x+j,y+6-j,1,3,stripe);r(x+j,y+10-j,1,1,stripe);
  }
  r(x-1,y+height-5,3,1,stripe);
}
function pack(g,x,y,c){
  const {box:r}=g;
  r(x-2,y,5,2,ink);r(x-1,y,3,1,silver);
  r(x-5,y+4,11,9,black);r(x-4,y+2,9,10,mix(c,ink,.4));
  r(x-3,y+1,7,10,c);r(x-3,y+2,7,1,mix(c,white,.4));
  r(x-1,y+4,3,1,white);r(x-3,y+7,7,4,mix(c,ink,.27));r(x-3,y+7,7,1,ink);r(x+1,y+8,1,1,silver);
}
function fixture(g,x,w,kind,n,b){
  const {box:r}=g;
  const c=x+(w>>1),color=i=>[b.paint,b.accent,white,pigments[(n+2)%8]][(i+n)%4];
  const title={B:'BALLS',S:'SHOES',W:'BOARDS',P:'PACKS',R:'COURT',J:'TEAM'}[kind];
  r(x,12,w,34,ink);
  gradient(g,x+1,13,w-2,31,mix(b.paint,alloy,.6),'202836');
  for(let i=x+2;i<x+w-1;i+=4)r(i,19,1,25,'0c142440');
  r(x+1,12,w-2,7,mix(b.paint,ink,.51));
  g.text(title,c-title.length*2,13,white);
  r(x+1,19,w-2,1,b.accent);
  r(x+2,43,w-4,2,cedar);r(x+1,43,w-2,1,lightOak);
  const slots=d=>Math.floor((w-2)/d);
  function mount(d,fn){
    const count=slots(d);
    for(let j=0;j<count;j++)fn(c+Math.round(d*(j-(count-1)*.5)),j);
  }
  function shelf(y){
    r(x+2,y,w-4,2,ink);r(x+2,y,w-4,1,oak);
    r(x+3,y,w-6,1,lightOak);
  }
  if(kind==='S'){
    for(let j=0;j<3;j++){
      mount(14,(a,i)=>shoe(g,a-6,21+8*j,color(i+j),j===1?amber:white));
      shelf(27+8*j);
    }
  } else if(kind==='J'||kind==='P'){
    r(x+2,21,w-4,1,silver);
    mount(kind==='J'?14:12,(a,i)=>{
      if(kind==='J')jersey(g,a,21,color(i),i%2?amber:ice,1+(i+n*3)%9);
      else pack(g,a,21,color(i));
      for(let k=0;k<3;k++){
        r(a-5,41-k*2,10,2,mix(color(i+k+1),ink,.24));
        r(a-4,41-k*2,9,1,color(i+k+1));
      }
    });
  } else if(kind==='R'){
    mount(13,(a,i)=>racket(g,a+1,27,color(i)));
    r(x+3,41,5,2,'d7f155');
  } else if(kind==='W'){
    mount(7,(a,i)=>board(g,a,21,color(i),i%2?b.paint:ice,22));
  } else {
    for(let j=0;j<2;j++){
      mount(11,(a,i)=>ball(g,a,25+12*j,(i+j+n)%3));
      shelf(31+12*j);
    }
  }
  for(let j=0;j<3;j++){
    r(x+3+(j%2),20+j,w-6,1,'ffebce18');
  }
  r(x+1,45,w-2,1,mix(ink,oak,.32));
}

function bike(g,x,y,b){
  const {line,box:r,oval}=g;
  for(const s of [-1,1]){
    const cx=x+s*13;
    for(const [a,d] of [[6,3],[3,6],[0,6],[6,0],[-6,3],[-3,6]])line(cx-a,y-d,cx+a,y+d,'d6ebfb95');
    // Keep the mural visible through the spokes.
    for(const size of [8,7])for(let i=0;i<96;i++){
      const a=i*Math.PI/48;
      r(cx+size*Math.cos(a),y+size*Math.sin(a),1,1,size===7?white:black);
    }
    oval(cx,y,1,1,lightOak);
  }
  for(const d of [0,1]){
    const c=d?b.accent:ink;
    line(x-13,y-d,x-4,y-8-d,c);line(x-13,y+1-d,x,y+1-d,c);
    line(x,y+1-d,x-4,y-8-d,c);line(x,y+1-d,x+9,y-9-d,c);
    line(x-4,y-8-d,x+9,y-9-d,c);line(x+13,y-d,x+8,y-10-d,c);
  }
  line(x-4,y-8,x-6,y-12,ink);r(x-9,y-13,7,2,black);
  line(x+8,y-10,x+7,y-14,white);r(x+6,y-14,6,2,ink);
  oval(x,y+1,2,2,ink);line(x-1,y,x+2,y+3,silver);r(x+2,y+3,3,1,black);
}
function wall(g,b,n,w){
  const {box:r,oval,line}=g,cx=w>>1,theme=b.feature;
  const shade=mix(b.paint,ink,.49);
  if(theme==='SNOW'||theme==='RIDE'||theme==='SURF'){
    const sea=theme==='SURF';
    const sun=n%2?w-11:11;
    gradient(g,0,0,w,22,sea?'337dd3':sky,sea?'ffcd86':'f8edd3');
    oval(sun,8,5,5,'ffe698');oval(sun,8,4,4,'fff5ca');
    if(sea){
      gradient(g,0,14,w,17,'60eee7','195891');
      for(let j=0;j<22;j++)r((j*11+n)%w,15+(j*7)%13,6,1,'b7fff8ab');
      for(let j=0;j<7;j++)r(sun-4+j%3,14+j,8-j,1,'ffebb5');
      for(const s of [-1,1]){
        const x=s>0?w-6:5;
        line(x,6,x+s*3,21,ink);line(x+1,6,x+s*3+1,21,ink);
        for(let i=0;i<6;i++)for(let d of [-1,1]) {
          r(x+d*i,6+Math.floor(i*i*.11),2,1,'115257');
          r(x+d*i,4+Math.floor(i*.38),2,1,'193647');
        }
        oval(x,26,12,6,'225057');
      }
    } else {
      for(let i=0;i<w;i++){
        const d=Math.abs((i+4*n)%23-11),y=4+d;
        r(i,y,1,26,'567ea1');r(i,y,1,Math.max(1,6-d),white);
        const t=Math.floor(Math.sin(i*.37+n)*3);
        r(i,16+t,1,15,theme==='SNOW'?'97b6d2':'248074');
        r(i,21-t,1,12,theme==='SNOW'?ice:'88ae69');
      }
      for(let i=2;i<w;i+=5){
        const y=10+(i*3+n)%9;
        for(let j=0;j<8;j++)r(i-(j>>2),y+j,(j>>2)*2+1,1,'123d4c');
      }
    }
  } else {
    gradient(g,0,0,w,30,mix(b.paint,white,.25),shade);
    for(let y=0;y<27;y+=4)for(let x=0;x<w;x+=5){
      r(x,y,3,1,'09162730');
      if(y<12)r(x+1,y+1,1,1,'e8eff851');
    }
    for(const s of [-1,1]) {
      const x=cx+s*(cx-6);
      r(x-4,2,9,1,white);r(x-3,3,7,1,ice);
      for(let i=0;i<15;i++)r(x-3-(i>>2),4+i,7+(i>>2)*2,1,'fff4cf19');
    }
    const floor=theme==='PITCH'?'439953':theme==='TENNIS'?'227c99':theme==='HOOPS'?oak:'ac4935';
    r(0,20,w,11,floor);r(0,21,w,1,white);
    for(let j=0;j<3;j++){
      line(j*12+cx-12,20,cx-22+j*20,30,'fcffdfb8');
    }
    if(theme==='PITCH'){
      r(cx-20,6,41,2,white);
      for(const x of [cx-20,cx+19])r(x,7,2,15,white);
      for(let x=cx-17;x<cx+19;x+=3)r(x,8,1,12,'ffffff82');
      for(let y=9;y<21;y+=3)r(cx-18,y,37,1,'ffffff72');
    }
    if(theme==='HOOPS'){
      const x=cx+9;
      r(x-11,1,23,14,ink);r(x-10,2,21,12,white);r(x-9,3,19,10,'7e9ab5');
      r(x-5,6,11,7,white);r(x-4,7,9,6,shade);r(x-6,12,13,2,red);
      for(let i=0;i<5;i++)line(x-5+i*2.5,14,x-3+i*1.5,20,ice);
      r(x-3,20,7,1,white);
    }
  }
  if(theme==='RIDE')bike(g,cx,19,b);
  if(theme==='TENNIS'){
    racket(g,cx-7,10,white,-1);racket(g,cx+7,10,b.accent,1);ball(g,cx+14,24,2);
  }
  if(theme==='SURF'||theme==='SNOW'){
    for(let k=-1;k<=1;k++){
      const x=cx+k*10;
      r(x-3,4+Math.abs(k)*2,7,23,'14274595');
      board(g,x,2+Math.abs(k)*2,[b.accent,white,b.paint][k+1],k===1?white:b.paint,25);
      if(theme==='SNOW'){
        r(x-3,15,7,2,ink);r(x-3,20,7,2,ink);
      }
    }
  }
  if(theme==='RUN'){
    // High-top trainer on a transparent shoe stand.
    const x=cx-19, body=b.accent, trim=mix(b.paint,ink,.38);
    oval(cx,26,21,2,'110e2988');
    for(let i=0;i<38;i++){
      const top=i<4?8:i<12?12:i<18?8:Math.min(18,9+Math.floor((i-18)*.65));
      const lift=i<2?1:i>32?Math.floor((i-32)/2):0;
      r(x+i,top,1,26-top-lift,ink);
      r(x+i,top+1,1,20-top-lift,body);
      r(x+i,21-lift,1,3,white);r(x+i,24-lift,1,1,i%3?steel:ink);
    }
    r(x+1,10,3,10,b.paint);r(x+1,16,6,4,b.paint);
    for(let i=0;i<5;i++){
      r(x+4+i,12+i,5,1,trim);r(x+24+i,15+i,4,1,mix(body,white,.43));
    }
    line(x+8,19,x+15,13,trim);line(x+9,19,x+16,13,trim);
    line(x+12,19,x+18,15,trim);line(x+13,19,x+19,15,trim);
    r(x+3,22,10,1,steel);r(x+27,21,6,1,b.paint);
    for(let j=0;j<4;j++)line(x+14+j*3,11+j*2,x+18+j*3,10+j*2,white);
  }
  if(theme==='PITCH'||theme==='HOOPS'){
    jersey(g,cx-12,5,white,b.paint,1+n%9);
    ball(g,cx+1,18,theme==='PITCH'?0:1,8);
  }
}
function showcase(g,b,n,w){
  const cx=g.w>>1,x=cx-(w>>1),{box:r}=g,pane=raster(w-4,30);
  r(x,12,w,35,black);
  wall(pane,b,n,w-4);g.paste(pane,x+2,13);
  r(x+1,13,1,31,steel);r(x+w-2,13,1,31,steel);
  r(x+2,12,w-4,1,mix(b.accent,white,.5));
  r(x+3,46,w-6,5,'15202d6e');
  r(x+5,41,w-10,9,ink);r(x+6,42,w-12,6,mix(b.paint,ink,.6));
  r(x+2,41,w-4,2,oak);r(x+3,41,w-6,1,lightOak);
  r(x+7,48,w-14,1,b.accent);
  const mid=cx-b.feature.length*2;
  g.text(b.feature,mid,43,white);
  for(let s of [-1,1]){
    r(cx+s*((w>>1)-12)-3,45,6,1,b.accent);
    r(cx+s*((w>>1)-12)-2,50,5,1,b.accent+'97');
  }
}

function till(g,b,small){
  const {w,box:r}=g,x=w-(small?37:41),cx=(x+w)>>1;
  r(x,12,w-x,33,ink);
  const wood=mix(cedar,b.paint,.22);
  for(let i=x+1;i<w-1;i+=3){
    r(i,13,2,31,wood);r(i,13,1,31,oak);
  }
  r(cx-11,13,22,13,ink);
  r(cx-10,14,20,11,mix(b.paint,ink,.56));
  r(cx-8,25,16,1,b.accent);
  logo(g,b,cx,15);
  r(w-32,28,12,8,ink);r(w-31,29,10,5,'1b4355');
  r(w-30,30,6,1,ice);r(w-30,32,8,1,mint);
  r(w-27,36,3,2,alloy);r(w-30,37,9,1,ink);
  r(w-13,30,7,9,ink);r(w-12,31,5,4,steel);r(w-12,32,5,2,ice);
  r(x-1,38,w-x,13,ink);r(x,39,w-x-2,10,mix(wood,black,.52));
  r(x,38,w-x,2,lightOak);r(x+1,39,w-x-2,1,oak);
  for(let i=x+1;i<w-3;i+=4)r(i,41,2,8,wood);
  r(cx-12,41,23,7,b.paint);r(cx-11,41,21,7,mix(b.paint,ink,.44));
  g.text('PAY',cx-6,42,white);
  r(x+1,49,w-x-4,1,b.accent);
}
function island(g,x,w,b,n){
  const {box:r}=g;
  r(x-1,50,w+2,2,'18212d81');r(x,40,w,11,ink);
  r(x+1,41,w-2,8,cedar);
  r(x-1,40,w+2,2,lightOak);r(x,41,w,1,oak);
  r(x+2,43,w-4,6,mix(ink,alloy,.6));
  for(let i=3;i<w-7;i+=8){
    r(x+i,44,7,4,pigments[(i+n*3)%7]);
    r(x+i,44,7,1,mix(white,b.paint,.25));r(x+i+4,46,2,1,ice);
  }
  r(x+1,49,w-2,1,oak);
  const mid=x+(w>>1);
  if(n%3===0)shoe(g,mid-6,34,b.accent,white);
  else if(n%3===1)ball(g,mid,35,n%2,4);
  else for(let j=0;j<3;j++){
    const i=mid-9+j*7;
    r(i,33,5,7,alloy);r(i+1,32,3,2,ink);r(i+1,34,3,5,[mint,amber,ice][j]);r(i+1,36,3,2,b.paint);
  }
}
function openShop(n,small){
  const b=brands[n],w=small?213:267,g=raster(w,56),{box:r}=g;
  const span=small?55:67,left=(w-span)/2,right=left+span,checkout=w-(small?37:41);
  r(0,0,w,56,ink);
  const floor=mix(cedar,alloy,.22+(n%3)*.22);
  gradient(g,1,43,w-2,12,floor,mix(floor,lightOak,.43));
  for(let j=0;j<4;j++){
    r(1,45+3*j,w-2,1,'27172555');
    for(let i=2+(j%2)*9;i<w-1;i+=24){
      r(i,46+j*3,1,2,'301b2951');r(i+1,46+j*3,7,1,'ffeac03d');
    }
  }
  entry(g,b);
  const split=20+Math.floor((left-20)*.50)+[0,-1,1][n%3];
  fixture(g,20,split-20,b.zones[0],n,b);
  fixture(g,split,left-split,b.zones[1],n+1,b);
  if(small)fixture(g,right,checkout-right,b.zones[2],n+2,b);
  else {
    fixture(g,right,30,b.zones[2],n+2,b);
    fixture(g,right+30,checkout-right-30,b.zones[3],n+3,b);
  }
  showcase(g,b,n,span);
  island(g,small?36:31+n%3*13,small?26:30,b,n);
  if(!small&&n%3!==2)island(g,173+n%2*13,29,b,n+1);
  till(g,b,small);
  header(g,b);
  return g;
}

buildStore({
  id:'sporting-goods',title:'SPORTING GOODS STORE',suffix:'SPORTS',galleryName:'sporting-goods',
  bays:10,legacyBays:8,capacity:25,panels:[[3,32],[2,35]],brands,header,openShop
});
