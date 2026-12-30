// Run node tools/draw-fashion.cjs from the project root.
'use strict';
const {raster}=require('./room-motion-raster.cjs');
const {ink,black,white,silver,ice,steel,alloy,red,cyan,amber,mint,mix,gradient,logo,entry,buildStore}=require('./shop-sprites.cjs');
const {stores,plan}=require('./fashion-layout.cjs');
const brands=require('./fashion-brands.cjs');
const wood='b47249', oak='e8b277', pine='754238', linen='ffefd0', plum='3c243e', sand='db9966';
const navy='213364', jean='416d9e', chalk='eee8e0', gold='ffca63', coral='ff6575', sea='28c6b0';
const threads=[coral,linen,navy,'ff9644',sea,jean,'b494f7',gold,'d4859f','92d57b','66d9fb','a84961'];
function color(n,b){
  return n%7===1?b.accent:n%7===4?b.paint:threads[n%threads.length];
}
const shade=(c,k=.42)=>mix(c,ink,k), highlight=(c,k=.4)=>mix(c,white,k);
function header(g,b,store){
  const {w,box:r,line}=g,mid=w>>1,txt=b.name+' '+store.suffix,left=mid-2*txt.length-11;
  const dark=mix(ink,b.paint,.41);
  r(0,0,w,12,black);gradient(g,1,1,w-2,9,b.paint,dark);
  r(1,1,w-2,1,highlight(b.paint));r(2,10,w-4,1,mix(b.paint,ink,.5));
  // Each family has its own trim on both the open and shuttered store.
  for(const s of [-1,1]){
    const pos=u=>s<0?u:w-u-1;
    const bar=(x,y,n,h,c)=>r(s<0?x:w-x-n,y,n,h,c);
    if(store.family==='shoes'){
      for(let j=0;j<8;j++){
        for(let i=0;i<4;i++)bar(4+j+i*6,j+2,4,1,[b.accent,white,dark,b.accent][i]);
        bar(39+j,2+j,Math.max(1,left-42-j),1,dark);
      }
    }else if(store.family==='kids'){
      for(let i=0;i<left-10;i+=9){
        const c=[b.accent,ice,coral,gold][i/9%4];
        bar(4+i,2,7,5,c);bar(5+i,7,5,1,c);bar(6+i,8,3,1,c);
        bar(4+i,3,7,1,white+'a5');
      }
    }else if(store.family==='clothing'){
      for(let i=3;i<left-5;i+=4)bar(i,3,2,1,b.accent);
      bar(4,8,left-8,1,highlight(b.paint));
      for(let i=9;i<left-6;i+=18){
        line(pos(i-3),6,pos(i),3,b.accent);line(pos(i),3,pos(i+3),6,b.accent);
        bar(i-3,6,7,1,linen);
      }
    }else{
      for(let i=5;i<left-4;i+=5)bar(i,5,3,1,b.accent);
      for(const i of [6,left-6]){
        bar(i-2,3,5,5,dark);bar(i-1,4,3,3,linen);bar(i,5,1,1,b.paint);
      }
    }
    bar(5,10,Math.min(24,left-10),1,white);
    bar(left-2,2,1,8,b.accent);
  }
  r(left,1,w-2*left,10,dark);r(left+2,11,w-2*left-4,1,b.accent);
  logo(g,b,left+8,1);g.text(txt,left+18,3,white);
}
function register(g,b,x,modern){
  const {box:r,w}=g,mid=w-23,trim=modern?steel:wood;
  r(x,12,42,35,ink);
  for(let i=1;i<40;i+=4){
    r(x+i,13,3,30,shade(trim,.36));r(x+i,13,1,30,trim);
  }
  r(mid-10,13,21,13,ink);r(mid-9,14,19,11,shade(b.paint,.62));
  logo(g,b,mid,15);r(mid-8,25,17,1,b.accent);
  // Register screen faces the room and the terminal sits at the counter edge.
  r(x+4,28,12,8,ink);r(x+5,29,10,5,'193854');
  r(x+6,30,8,1,mint);r(x+6,32,5,1,ice);
  r(x+9,36,3,2,alloy);r(x+5,37,11,1,ink);
  r(x+30,30,7,9,ink);r(x+31,31,5,4,steel);r(x+31,32,4,1,ice);
  r(x,38,41,13,ink);r(x+1,39,39,10,trim);r(x,38,41,2,modern?chalk:linen);
  r(x+2,40,37,1,shade(trim));r(x+1,49,39,1,b.accent);
  for(let u=0;u<7;u++)r(x+4+5*u,41,2,8,shade(trim,.55));
  r(x+10,41,21,8,shade(b.paint,.54));g.text('PAY',x+15,42,white);
}
function wall(g,x,w,label,b,warm){
  const {box:r}=g,cx=x+(w>>1),frame=warm?wood:steel;
  r(x,12,w,33,ink);r(x+1,13,w-2,31,frame);
  gradient(g,x+2,20,w-4,22,highlight(frame,.66),shade(frame,.34));
  r(x+1,12,w-2,8,shade(b.paint,.52));r(x+2,19,w-4,1,b.accent);
  if(w>=4*label.length+2)g.text(label,cx-2*label.length,13,white);
  else {r(cx-5,15,11,1,b.accent);r(cx-2,14,5,3,white);}
  r(x+3,20,w-6,1,white);r(x+1,42,w-2,1,frame);
}
function folded(g,x,y,w,c){
  const r=g.box;r(x,y+1,w,3,shade(c,.67));r(x+1,y,w-2,3,c);
  r(x+2,y,w-4,1,highlight(c));r(x+w-4,y+1,2,1,shade(c));
}
function clothesRail(g,x,w,n,b,kids){
  const {box:r}=g,mode=n%4,mid=x+(w>>1);
  wall(g,x,w,(kids?['TEES','DENIM','SETS','KNITS']:['TOPS','DENIM','COATS','KNITS'])[mode],b,true);
  if(mode===3){
    for(let j=0;j<2;j++){
      const count=Math.floor((w-3)/12),cx=mid-count*6;
      for(let i=0;i<count;i++)for(let k=0;k<2;k++)
        folded(g,cx+i*12,22+10*j+4*k,11,color(n+i+k+j*3,b));
      r(x+1,30+10*j,w-2,2,wood);r(x+2,30+10*j,w-4,1,linen);
    }
    return;
  }
  r(x+3,22,w-6,2,pine);r(x+3,22,w-6,1,linen);
  const step=mode===2?7:6,count=Math.max(1,Math.floor((w-5)/step)),start=mid-Math.floor((step*count)/2);
  for(let i=0;i<count;i++){
    const u=start+i*step,c=mode===1?[jean,navy,'578cbd','acbccc'][i%4]:color(n*3+i,b);
    const length=mode===1?14:mode===2?13:kids?8:10;
    r(u+2,22,1,4,ink);r(u+1,25,4,1,ink);
    r(u,26,step-1,length,shade(c,.72));r(u+1,26,step-3,length-1,c);
    r(u+1,26,1,length-2,highlight(c));r(u+2,27,step-3,1,shade(c,.25));
    if(mode===1){r(u+1,27,3,2,shade(c));r(u+2,29,1,10,shade(c,.64));}
    else if(mode===2){r(u+3,26,1,11,shade(c));for(let j=0;j<3;j++)r(u+4,29+j*3,1,1,linen);}
    else if(i%2===0){r(u,30,step-2,1,white);r(u,32,step-2,1,white);}
    if(kids&&mode===0)r(u+1,36,4,3,shade(c));
  }
}
// Dress forms on steel stands. Hem, sleeve, lapel and skirt shapes vary by outfit.
function outfit(g,cx,floor,n,b,kids){
  const {box:r,line}=g,mode=n%5;
  const tee=kids?[coral,'ffe453','6debdf','ff8bc1','a3b5ff'][mode]:color(n+1,b);
  const pants=[navy,jean,plum,wood,'3a634f'][mode];
  const y=floor-(kids?20:25),w=kids?4:5;
  r(cx-1,y,3,3,oak);r(cx,y+1,1,floor-y,steel);r(cx-5,floor-1,11,1,ink);
  const bottom=y+(kids?10:12);
  for(const side of [-1,1]){
    const leg=cx+(side===1?1:-w);
    if(mode!==1&&mode!==3){
      const size=kids?5:10;
      r(leg,bottom,w,size,ink);r(leg+1,bottom,w-2,size-1,pants);
      r(leg+1,bottom+1,1,size-3,highlight(pants,.27));r(leg,bottom+size-2,w,1,silver);
    }
    const sleeve=cx+side*w;
    r(sleeve-2,y+4,5,mode===4?11:5,shade(tee,.62));
    r(sleeve-1,y+4,3,mode===4?10:4,tee);r(sleeve-1,y+4,3,1,highlight(tee));
  }
  r(cx-w,y+3,w*2+1,bottom-y-1,ink);r(cx-w+1,y+2,w*2-1,bottom-y-1,tee);
  r(cx-2,y+2,5,2,oak);r(cx-1,y+4,3,1,linen);
  r(cx-w+1,y+4,1,bottom-y-3,highlight(tee));r(cx+w-1,y+4,1,bottom-y-3,shade(tee));
  if(mode===1||mode===3){
    const len=kids?6:mode===1?9:6;
    for(let i=0;i<len;i++){
      const k=w+(i>>1),c=mode===1?tee:pants;
      r(cx-k,bottom+i,2*k+1,1,shade(c));
      r(cx-k+1,bottom+i,2*k-1,1,c);r(cx-2,bottom+i,2,1,highlight(c,.27));
      r(cx+2,bottom+i,1,1,shade(c,.24));
    }
    r(cx-w,bottom-1,2*w+1,2,plum);r(cx-1,bottom-1,3,2,gold);
  }
  if(kids){
    // Knit cap and pompom pinned above each small outfit.
    const hat=color(n+4,b);
    r(cx-3,y-3,7,3,shade(hat));r(cx-2,y-4,5,3,hat);
    r(cx-4,y-1,9,2,white);r(cx-2,y-3,1,2,highlight(hat));
    r(cx-1,y-6,3,2,linen);
  }
  if(mode===4){
    r(cx-2,y+4,5,7,linen);line(cx-3,y+3,cx,y+8,pants);line(cx+3,y+3,cx,y+8,pants);
    r(cx,y+9,1,3,shade(tee));r(cx-1,y+4,2,1,red);
  }else if(kids){
    if(mode===0||mode===2){
      r(cx-3,y+7,7,5,jean);for(const d of [-3,2])r(cx+d,y+3,2,6,jean);
      r(cx-2,y+8,5,1,ice);r(cx-1,y+9,3,2,navy);
    }else{r(cx-2,y+6,5,3,linen);r(cx-1,y+5,3,5,linen);}
  }else if(mode===2){
    for(let i=0;i<3;i++)r(cx-w+1,y+6+i*2,w*2-1,1,linen);
  }else r(cx+1,y+5,2,2,highlight(tee,.7));
}

function shoe(g,x,y,c,n){
  const {box:r}=g; // toe points right
  const high=n%3===0?2:0;
  r(x,y+1-high,6,5+high,ink);r(x+1,y+1-high,4,4+high,c);
  r(x+4,y+2,4,4,ink);r(x+6,y+3,4,3,ink);
  r(x+4,y+3,3,2,c);r(x+6,y+4,4,1,c);
  r(x,y+5,10,1,white);r(x+3,y+1,2,1,linen);r(x+2,y+3,2,1,shade(c));
}
function shoeWall(g,x,w,n,b){
  const {box:r}=g;
  wall(g,x,w,['RUN','BOOTS','COURT','HI TOP'][n%4],b,false);
  const count=Math.floor((w-3)/12),mid=x+(w>>1);
  for(let j=0;j<2;j++){
    const y=22+j*10;
    for(let i=0;i<count;i++){
      const left=mid-count*6+1+12*i,c=color(n*2+i+j,b);
      if(j===1&&n%4===3){
        r(left,y+1,10,7,ink);r(left+1,y+2,8,5,c);
        r(left,y+1,10,2,linen);r(left+2,y+4,3,1,white);
      }else shoe(g,left,y+1,c,n+2);
      r(left-1,y+7,12,2,slate);r(left-1,y+7,12,1,white);r(left+7,y+8,2,1,b.accent);
    }
  }
}
// Enlarged cutaway of the featured model, with laces, tread and heel stitching.
function shoePoster(g,cx,n,b){
  const {box:r,line}=g,x=cx-16,mode=n%4,c=mode===2?sand:color(n+2,b);
  const trim=mode===2?pine:shade(b.paint,.2),y=mode===1?17:mode===2?16:21;
  r(x+1,y+1,12,37-y,ink);r(x+2,y+1,10,34-y,c);r(x+2,y,9,2,ink);
  r(x+2,y+2,10,2,trim);r(x+2,y+2,8,1,highlight(c));
  for(let i=0;i<17;i++){
    const top=25+Math.floor(i*.47);
    r(x+11+i,top-2,2,38-top,ink);r(x+11+i,top-1,2,36-top,c);
  }
  r(x+22,30,7,7,ink);r(x+28,31,3,6,ink);r(x+30,33,2,3,ink);
  r(x+22,31,6,4,c);r(x+28,32,2,3,c);r(x+26,32,3,1,highlight(c));
  for(let i=0;i<4;i++){
    r(x+12+i*3,24+i*2,3,2,white);r(x+12+i*3,26+i*2,1,1,ink);
  }
  r(x+2,30,4,5,trim);r(x+2,27,2,4,shade(c,.36));r(x+4,33,5,2,trim);
  if(mode===2){
    r(x+2,19,10,2,pine);r(x+4,22,6,4,wood);r(x+5,23,4,2,gold);
  }else if(mode===1){
    g.oval(x+7,25,3,3,trim);r(x+6,23,2,5,white);r(x+5,24,4,2,white);
  }
  if(mode%2===0){
    for(let i=0;i<3;i++){line(x+8+i*3,33,x+11+i*3,28+i,trim);line(x+9+i*3,33,x+12+i*3,28+i,b.accent);}
  }else{
    for(let i=0;i<10;i++)r(x+8+i,28+Math.floor(i*.4),2,2,i>5?b.accent:trim);
  }
  r(x,35,32,3,ink);r(x+1,35,30,2,mode===2?oak:white);r(x+25,34,6,1,white);
  r(x+4,36,7,1,trim);r(x+13,36,4,1,b.accent);
  for(let i=0;i<7;i++)r(x+1+i*4,38,3,1,ink);
}
function bag(g,cx,base,n,b,big=false){
  const {box:r}=g,style=n%3,c=color(n,b),d=shade(c,.52),w=big?9:5;
  const h=style===0? (big?16:9):(big?12:7),x=cx-w,y=base-h;
  if(style===0){
    // Wheeled case and telescoping handle.
    for(const s of [-1,1]){
      r(cx+s*3-1,y-6,2,7,silver);r(cx+s*3,y-5,1,5,ink);
      r(cx+s*(w-2)-1,base-1,2,2,ink);
    }
    r(cx-4,y-6,9,2,ink);r(cx-3,y-6,7,1,steel);
    r(x+1,y,2*w-1,h,ink);r(x,y+1,2*w+1,h-2,ink);
    r(x+1,y+1,2*w-1,h-2,c);r(x+2,y+1,2*w-3,1,highlight(c));
    for(let i=x+3;i<cx+w-1;i+=3)r(i,y+3,1,h-5,d);
    r(cx-2,y+3,4,2,ink);r(cx-1,y+3,2,1,linen);
    if(big){
      for(const i of [1,h-4]){
        r(x+1,y+i,2,3,alloy);r(cx+w-2,y+i,2,3,alloy);
        r(x+1,y+i+1,1,1,white);r(cx+w-2,y+i+1,1,1,white);
      }
      r(cx+3,y-2,1,5,shade(wood));r(cx+2,y+2,4,5,linen);
      r(cx+3,y+3,2,1,red);r(cx+3,y+5,2,1,wood);
      if(n%2===0){r(cx-5,y+7,4,4,ice);r(cx-4,y+8,2,2,navy);}
    }
  }else{
    const hh=big?6:3;
    r(cx-3,y-hh,7,2,ink);r(cx-3,y-hh+1,1,hh,ink);r(cx+3,y-hh+1,1,hh,ink);
    r(x+1,y,2*w-1,h,ink);r(x,y+2,2*w+1,h-2,ink);
    r(x+1,y+1,2*w-1,h-2,c);r(x+2,y+1,1,h-2,highlight(c));
    if(style===1){
      r(x+1,y+2,2*w-1,3,d);r(cx-1,y+4,3,2,gold);
      r(cx+w-2,y+1,1,h-2,shade(c,.28));
    }else{
      for(const s of [-1,1])r(cx+s*3-1,y,2,h-1,shade(wood));
      r(cx-1,y+2,3,2,linen);
    }
  }
}
function bagWall(g,x,w,n,b){
  const r=g.box,cx=x+(w>>1),count=Math.floor((w-3)/13);
  wall(g,x,w,['CASES','TOTES','PACKS'][n%3],b,true);
  for(let i=0;i<count;i++){
    const p=cx-Math.floor((count-1)*6.5)+13*i;
    bag(g,p,40,n+i,b);
    if((n+i)%3!==0){r(p-5,23,11,4,ink);r(p-4,24,9,2,color(n+3+i,b));r(p-6,27,12,1,linen);}
  }
  r(x+1,41,w-2,1,linen);
}
const slate='344b68';
function display(g,p,n){
  const {box:r,oval,line}=g,{family:f,middle:x,span:w,b}=p,cx=x+(w>>1);
  const kids=f==='kids',shoes=f==='shoes',luggage=f==='bags';
  const compact=w===39;
  const tone=shade(b.paint,.36);
  // Raised display bay. Use a separate backing for each department.
  gradient(g,x+1,12,w-2,31,shade(b.paint,.58),highlight(b.paint,.22));
  if(shoes){
    for(let j=0;j<26;j++)for(const s of [-1,1]){
      const u=cx+s*(w/2-3-(j>>1));
      r(u-1,13+j,2,1,b.accent+'80');r(u-3*s,13+j,1,1,white+'85');
    }
    shoePoster(g,cx,n,b);
  }else if(luggage){
    // Framed travel print behind the leather and hard-shell cases.
    gradient(g,x+2,14,w-4,26,mix(steel,b.paint,.42),mix(linen,b.accent,.35));
    oval(cx+(n%2?7:-7),22,5,5,linen);
    for(let i=2;i<w-2;i++){
      const h=7+Math.round(7*Math.abs(Math.sin(i*.14+n)));
      r(x+i,40-h,1,h,tone);
      const h2=3+Math.round(6*Math.abs(Math.sin(i*.18+n+2)));
      r(x+i,40-h2,1,h2,shade(b.paint,.68));
    }
    if(n%3===0){
      // A low skyline in the distance.
      for(let j=0;j<w-7;j+=5){
        const h=7+(j*7+n)%13;
        r(x+2+j,40-h,5,h,shade(tone,.34));r(x+3+j,38-h,1,3,tone);
        for(let k=0;k<3;k++)r(x+3+j,42-h+3*k,2,1,k===1?amber:ice);
      }
    }else if(n%3===1){
      // Airliner and a fine contrail.
      const px=cx-13;
      r(x+3,21,px-x-2,1,ice);r(px,19,10,2,white);
      r(px,17,2,3,white);r(px+4,18,3,4,white);
      r(px+3,16,2,2,white);r(px+3,21,2,2,white);
    }else{
      for(let i=0;i<3;i++){const u=cx-13+9*i;
        line(u-2,17+i,u,19+i,linen);line(u,19+i,u+2,17+i,linen);}
    }
    const offset=n%2?-1:1;
    bag(g,cx-7*offset,40,3*n,b,true);
    bag(g,cx+(compact?10:13)*offset,40,3*n+1+n%2,b,!compact);
  }else{
    const arch=kids?highlight(b.paint,.68):highlight(b.paint,.39);
    for(let j=0;j<24;j++){
      const d=Math.max(0,6-j);
      r(x+4+d,14+j,w-8-2*d,1,arch);
    }
    const positions=kids?[-10,10]:[-20,0,20];
    if(kids){
      for(let i=0;i<5;i++){
        const s=cx+(i-2)*(compact?7:10),y=14+(i%2);
        r(s-3,y,7,2,color(i+n,b));r(s-2,y+2,5,2,color(i+n,b));r(s-1,y+4,3,1,color(i+n,b));
      }
    }else{
      for(const s of [-1,1]){
        const a=cx+s*(compact?13:27);
        r(a,12,1,5,ink);r(a-2,16,5,2,gold);r(a-3,18,7,1,linen);
        for(let i=0;i<12;i++)r(a-3-(i>>2),19+i,7+2*(i>>2),1,'fff4b530');
      }
    }
    if(kids&&!compact){
      // Two painted blocks on either side of the window.
      for(const s of [-1,1]){
        const a=cx+s*20-3;r(a,32,8,8,plum);r(a+1,33,6,6,s<0?sea:coral);
        g.text('ABCDEFGH'[(n+(s<0?0:1))%8],a+2,34,linen);
      }
    }
    if(compact)outfit(g,cx,40,n,b,kids);
    else positions.forEach((v,i)=>outfit(g,cx+v,40,n+i,b,kids));
  }
  r(x+2,41,w-4,9,ink);r(x+3,41,w-6,2,shoes?white:linen);r(x+4,43,w-8,6,tone);
  const sign=(shoes?['RUN','HI TOP','TRAIL','COURT']:kids?['PLAY','MINI','SETS','TOTS']:
    luggage?['TRAVEL','CABIN','TOTES','TOUR']:['EDIT','DENIM','NEW','STYLE'])[n%4];
  g.text(sign,cx-2*sign.length,44,white);
  for(const s of [-1,1])r(cx+s*((w>>1)-7),45,2,2,b.accent);
}

function island(g,x,w,f,n,b){
  const r=g.box,cx=x+(w>>1);
  if(f==='shoes'){
    // Padded try-on bench with a sample pair, shoe box and metal legs.
    const leather=shade(b.paint,.16);
    r(x,50,w,2,'08132268');
    for(const a of [x+2,x+w-5]){r(a,45,3,6,ink);r(a+1,46,1,4,silver);}
    r(x,41,w,6,ink);r(x+1,42,w-2,3,leather);r(x+1,41,w-2,1,highlight(b.paint));
    for(let i=3;i<w-2;i+=5)r(x+i,43,1,1,b.accent);
    r(x+3,35,12,6,ink);r(x+4,36,10,4,b.paint);r(x+3,35,12,1,white);r(x+6,37,5,1,ice);
    shoe(g,x+w-12,35,b.accent,n);
    return;
  }
  r(x,50,w,2,'08132268');r(x,39,w,2,linen);r(x+1,41,w-2,10,ink);
  r(x+2,41,w-4,9,wood);r(x+3,42,w-6,7,shade(wood,.63));
  if(f==='bags'){
    bag(g,cx-7,39,n%2+1,b);bag(g,cx+6,39,n+2,b);
    for(let i=0;i<2;i++){
      const left=cx-10+11*i;
      r(left,43,9,5,color(n+i+3,b));r(left+1,43,1,5,oak);r(left+4,44,2,2,linen);
    }
  }else{
    for(let j=0;j<2;j++){
      const left=cx+j*11-11;
      for(let i=0;i<2+(j+n)%2;i++)folded(g,left,35-i*3,11,color(n+i+j*4,b));
      folded(g,left,44,11,color(n+3+j,b));
    }
    if(f==='kids'){
      const u=cx-8;
      g.oval(u-3,28,2,2,oak);g.oval(u+3,28,2,2,oak);g.oval(u,30,4,3,sand);
      r(u-2,29,1,2,ink);r(u+2,29,1,2,ink);r(u-1,31,3,2,linen);r(u,31,1,1,ink);
    }
  }
  r(x+3,49,w-6,1,b.accent);r(cx-3,40,7,3,white);r(cx-2,41,5,1,red);
}

function draw(id,n,compact){
  const p=plan(id,n,compact),{width:w,family:f,middle,span,till,b}=p;
  const g=raster(w,56),r=g.box,right=middle+span,shoes=f==='shoes';
  r(0,0,w,56,ink);
  const c=shoes?steel:f==='kids'?'ddab96':wood;
  gradient(g,1,43,w-2,12,shade(c,.49),mix(c,linen,.39));
  for(let i=0;i<3;i++){
    r(1,46+i*4,w-2,1,'19172e61');
    for(let k=4+(i%2)*12;k<w-2;k+=25){
      r(k,43+i*4,1,4,'1810205a');r(k+2,44+i*4,6,1,'fff4e93d');
    }
  }
  entry(g,b);
  function bay(x,width,k){
    if(f==='bags')bagWall(g,x,width,k,b);
    else if(shoes)shoeWall(g,x,width,k,b);
    else clothesRail(g,x,width,k,b,f==='kids');
  }
  if(middle-20>=54){
    const split=20+Math.floor((middle-20)/2)+n%5-2;
    bay(20,split-20,n);bay(split,middle-split,n+1);
  }else bay(20,middle-20,n);
  if(till-right>=54&&n%3!==0){
    bay(right,28,n+2);bay(right+28,till-right-28,n+3);
  }else bay(right,till-right,n+2);
  display(g,p,n);
  p.tables.forEach(([x,width],i)=>island(g,x,width,f,n+3*i,b));
  register(g,b,till,shoes);header(g,b,stores[id]);
  return g;
}

for(const [id,store] of Object.entries(stores)){
  buildStore({id,...store,brands:brands[store.family],legacyBays:6,capacity:store.bays===10?25:20,
    panels:[store.bays===10?[3,32]:[2,35],[2,25]],galleryName:store.family,
    header:(g,b)=>header(g,b,store),openShop:(n,compact)=>draw(id,n,compact)});
}
