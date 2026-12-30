// Run node tools/draw-computer-store.cjs from the project root.
'use strict';
const {raster}=require('./room-motion-raster.cjs');
const {ink,black,white,silver,ice,steel,alloy,red,cyan,amber,mint,mix,gradient,logo,entry,buildStore}=require('./shop-sprites.cjs');

// The marks use white and one accent. Center each 9-row silhouette on a
// 13-pixel badge so the same art fits the checkout, fascia and night panel.
const brands=[
  ['QUASAR','1868c0','59f9ff','....#....../....#...o../...###.o.../..#####..../###########/..#####..../.o.###...../o...#....../....#......'],
  ['TRACE','187778','aff955','........ooo/....#####o./...##....../..##..ooo../###...o.o../..##..ooo../...##....../....#####o./........ooo'],
  ['STACK','7a3dba','ffab56','....###..../..#######../###########/..#######../oo..###..oo/..ooooooo../##..ooo..##/..#######../....###....'],
  ['MOSAIC','a73067','ffcb64','###.###.ooo/###.###.ooo/###.###.ooo/.........../ooo.###.###/ooo.###.###/ooo.###.###/.........../....ooo....'],
  ['WARP','254487','ff7994','##.....##../.##...##.../..##.##..oo/...###..oo./....#..oo../...###..oo./..##.##..oo/.##...##.../##.....##..'],
  ['SOCKET','944027','6df9da','..##...##../..##...##../..##...##../###########/##oo...oo##/.#########./...#####.../....###..../....###....'],
  ['RASTER','2c5681','ff7865','#######..../##....##.../##....###../########.../#####....../##.###...../##..###..oo/##...###.oo/##....##.oo'],
  ['LYNX','136744','ffc555','##.......##/###.....###/###########/.#########./.oo.###.oo./.oo.###.oo./..###.###../...#####.../.....o.....'],
  ['BITLAB','304899','acf742','...#####.../...#...#.../...#...#.../..##...##../..#..o..#../.##.ooo.##./.#ooooooo#./##ooooooo##/###########'],
  ['CORELINE','ac3846','76eeff','...#####.../.###...###./.##.....##./##..ooo..##/##..ooo..##/##..ooo..##/.##.....##./.###...###./...#####...'],
  ['NIMBUS','217499','fce089','.....###...../....#####..../...#######.../.####...####./###...o...###/##...ooo...##/####..o..####/..##..o..##../......o......'],
  ['SWITCH','466028','b8f56d','......##.../......###../##########./......###../...o..##.../..oo......./.oooooooooo/..oo......./...o.......'],
  ['TUNDRA','3a5db2','6cffed','...#......./..###...#../..###..###./.#####.###./.#.o.#####./##ooo.###.#/##.o..##.##/#.....#...#/###########'],
  ['BEACON','6736aa','ff9582','.....o...../..o..o..o../...o...o.../.....#...../..######.../...#####.../...##.##.../..##...##../.##.....##.'],
  ['FORGE','98354a','ffca53','...##...o../..##...oo../..##..ooo../..##.ooo.../.###oo..##./###########/####ooo####/.#########./...#####...'],
  ['CLUSTER','066774','fc85b5','....###..../....###..../....###..../.....o...../..ooooooo../..o.....o../.###...###./.###...###./.###...###.'],
  ['GLIDE','205da7','8fffbf','###########/.#########./..##...##../...##.##.../....###..../oo...#...oo/.oo.....oo./..ooooooo../....ooo....'],
  ['FLUX','5f4396','ffc731','..###..../.##....../##..ooo../##.oo..oo/.###...oo/..oo.###./..ooo..##/......##./....###..'],
  ['QUILL','315f72','fcbd49','......#####/.....######/....###..##/...###..##../..###..##.../.###..##..../.##..oo...../##.oo......./#.o.........'],
  ['AURORA','3a4b99','f784f6','.....#...../...#####.../..##...##../.##..o..##./##..ooo..##/##.oo.oo.##/##oo...oo##/##o.....o##/###.....###']
].map(([name,paint,accent,art])=>{
  const mark=art.split('/').map(row=>row.padStart((13+row.length)>>1,'.').padEnd(13,'.'));
  return {name,paint,accent,mark};
});

function fascia(g,b){
  const {w,box:r,line}=g,cx=w>>1,txt=b.name+' COMPUTERS',edge=cx-2*txt.length-12;
  const dark=mix(ink,b.paint,.24);
  r(0,0,w,12,black);gradient(g,1,1,w-2,9,b.paint,dark);
  r(1,1,w-2,1,mix(b.paint,white,.6));
  // Etched traces run from each end of the gantry into the nameplate.
  for(const s of [-1,1]){
    const p=x=>s<0?x:w-1-x;
    for(let i=0;i<3;i++){
      const x=6+i*7,y=3+2*i,c=[silver,b.accent,b.paint][i];
      line(p(x),y,p(x+21),y,c);line(p(x+21),y,p(x+23),y+2,c);
      line(p(x+23),y+2,p(edge-4),y+2,c);
      r(p(x)-1,y-1,3,3,ink);r(p(x),y,1,1,b.accent);
    }
    for(let i=0;i<2;i++){
      const a=s<0?8+31*i:w-29-31*i;
      r(a-1,9,23,2,alloy);r(a,10,21,1,white);
    }
    for(let k=0;k<3;k++)r(p(edge-6-k*3),3,1,5,white);
  }
  r(edge,1,w-2*edge,10,dark);
  r(edge+1,11,w-2*edge-2,1,b.accent);
  logo(g,b,edge+8,1);g.text(txt,edge+19,3,white);
}

const inks=[cyan,'ee74ff','93ff6b',amber,'ff7e9d','609dff'];
const snow='e8f4fd', pearl='aabcd5', slate='273551';
function wallpaper(g,x,y,w,h,k,b){
  const {box:r,line,oval}=g;
  const accent=inks[(k+2)%6],sky=mix('162048',b.paint,.42);
  gradient(g,x,y,w,h,sky,mix(accent,b.paint,.45));
  const mid=x+(w>>1),foot=y+h-1;
  for(let i=0;i<w/3;i++)r(x+(i*11+3)%w,y+(i*i+3*k)%Math.floor(h*.8),1,1,ice+'ba');
  switch(k%5){
    case 0: { // a sun behind the mountains
      oval(mid,y+6,5,5,'ffd35f');r(mid-5,y+6,11,1,'ff9661');
      r(mid-4,y+8,9,1,'ff685d');
      for(let j=0;j<w;j++){
        const a=3+Math.round(4*Math.abs(Math.sin(j*.16+.8)));
        r(x+j,foot-a,1,a+1,j<w/2?'6442a0':'b65994');
        const d=1+Math.round(5*Math.abs(Math.sin(j*.113-1.6)));
        r(x+j,foot-d,1,d+1,sky);
      }
      break;
    }
    case 1:
      oval(mid,y+7,6,6,b.accent);oval(mid-1,y+8,5,5,mix(b.paint,ink,.2));
      line(mid-10,y+11,mid+11,y+4,white);line(mid-8,y+11,mid+8,y+6,accent);
      r(mid+8,y+1,1,3,ice);r(mid+7,y+2,3,1,ice);break;
    case 2:
      for(let j=0;j<w;j++){
        const z=4+Math.round(2*Math.cos(j*.22));
        r(x+j,foot-z-4,1,4,mix(mint,b.paint,.44));
        r(x+j,foot-z-1,1,3,mint);r(x+j,foot-z+1,1,z,slate);
      }
      break;
    case 3: // dusk skyline with lit windows
      for(let i=0;i<w-3;i+=4){
        const h0=3+((i*5+k)%10);
        r(x+i,foot-h0,4,h0+1,sky);r(x+i+1,foot-h0-1,1,2,sky);
        for(let j=2;j<h0;j+=3)r(x+i+1,foot-j,2,1,j===5?amber:ice);
      }
      break;
    default: { // uncluttered desktop with two windows
      for(const i of [0,1]){
        const left=mid-9+i*6,top=y+1+i*3;
        r(left,top,13,9,ink);r(left+1,top+1,11,7,snow);r(left+1,top+1,11,2,accent);
        r(left+2,top+4,4,3,b.paint);r(left+7,top+4,4,1,steel);r(left+7,top+6,3,1,steel);
      }
    }
  }
  r(x,foot,w,1,black);for(let i=-2;i<=2;i++)r(mid+i*3,foot-1,2,2,inks[i+3]);
}

function tower(g,x,y,h,c,light){
  const {box:r}=g;
  r(x,y,12,h,black);r(x+1,y+1,10,h-2,light?pearl:alloy);
  r(x+1,y+2,9,h-3,ink);r(x+1,y+1,1,h-2,c);
  for(let i=0;i<Math.floor((h-2)/7);i++){
    const t=y+2+i*7;
    r(x+4,t,4,6,c);r(x+3,t+1,6,4,c);r(x+4,t+1,4,4,slate);
    r(x+5,t+2,2,2,white);r(x+4,t+1,1,1,c);
  }
  r(x+3,y+h-2,5,1,steel);r(x+9,y+h-2,1,1,mint);
}
function laptop(g,x,y,c,dark){
  const {box:r}=g;
  r(x,y,14,9,black);r(x+1,y+1,12,7,dark?slate:c);
  r(x+1,y+6,12,2,mix(c,ink,.5));
  r(x+3,y+3,4,3,c);r(x+6,y+2,5,3,snow);r(x+6,y+2,5,1,steel);
  r(x-1,y+9,16,2,ink);r(x-1,y+9,16,1,snow);r(x+5,y+9,4,1,steel);
}
function keys(g,x,y,n){
  g.box(x,y,21,5,ink);
  for(let row=0;row<2;row++)for(let k=0;k<10;k++)
    g.box(x+1+k*2,y+row*2+1,1,1,inks[(n+Math.floor(k/3)+row)%6]);
  g.box(x+7,y+3,7,1,snow);
}
function productWall(g,x,w,kind,n,b){
  const {box:r,text}=g,mid=x+(w>>1),color=inks[n%6],trim=mix(ink,b.paint,.42);
  r(x,12,w,33,ink);gradient(g,x+1,13,w-2,30,steel,slate);
  r(x+1,13,w-2,7,trim);r(x+1,19,w-2,1,b.accent);
  const title=['PCS','LAPTOP','GEAR','PARTS'][kind];
  text(title,mid-2*title.length,14,white);
  r(x+1,20,w-2,1,ice);
  if(kind===0){
    const count=Math.floor((w-2)/13);
    for(let i=0;i<count;i++)tower(g,mid-Math.floor((count*13-1)/2)+i*13,22,19,inks[(i*2+n)%6],i%2);
  }else if(kind===1){
    const count=w>33?2:1;
    for(let row=0;row<2;row++)for(let i=0;i<count;i++)
      laptop(g,mid-7+(count===1?0:i*16-8),21+row*11,inks[(i+n+2*row)%6],row);
  }else if(kind===2){
    for(let i=-1;i<=1;i++){
      const left=mid+i*Math.floor(w/3)-3;
      r(left,23,7,5,black);r(left+1,23,5,6,pearl);r(left+2,24,3,6,alloy);
      for(const s of [-1,1]){
        r(left+2+s*3,26,3,5,ink);r(left+3+s*3,27,1,3,i===0?white:b.accent);
      }
    }
    r(x+1,31,w-2,2,snow);
    keys(g,mid-10,34,n);
  }else{
    for(let row=0;row<2;row++){
      const count=Math.floor((w-2)/8);
      for(let i=0;i<count;i++){
        const X=mid-count*4+i*8,Y=22+11*row;
        r(X,Y,7,9,black);r(X+1,Y+1,5,7,mix(slate,color,.22));
        r(X+1,Y+1,5,2,inks[(n+i+row)%6]);r(X+2,Y+4,3,2,snow);
      }
    }
  }
  r(x+1,42,w-2,2,pearl);r(x+5,43,w-10,1,skyBlue);
}

const skyBlue='69dff2';
function workstation(g,b,n,small){
  const {box:r}=g,cx=g.w>>1,w=small?65:77,x=cx-(w>>1);
  const tone=mix(b.paint,ink,.68);
  gradient(g,x+1,12,w-2,32,tone,mix(tone,b.accent,.35));
  for(let i=0;i<w-3;i+=4)r(x+1+i,13,1,28,ink+'5a');
  r(x+2,12,w-4,1,b.accent);r(x+2,13,1,26,b.paint);
  r(x+w-4,13,1,26,b.paint);
  const side=n%2?1:-1, mode=n%4;
  function monitor(mx,y,width,variant){
    const L=mx-(width>>1);
    r(mx-2,y+16,5,6,black);r(mx-1,y+17,3,5,pearl);r(mx-6,y+21,13,1,silver);
    r(L-1,y-1,width+2,20,black);r(L,y,width,18,steel);
    wallpaper(g,L+1,y+1,width-2,16,variant,b);
    r(L,y+17,width,1,snow);r(mx,y+17,2,1,ink);
  }
  if(mode===1){
    const span=small?15:17;
    monitor(cx-span,16,2*span-4,n);monitor(cx+span,16,2*span-4,n+2);
  }else if(mode===2){
    monitor(cx,16,small?30:37,n);
    for(const s of [-1,1])tower(g,cx+s*(small?23:27)-6,16,23,s<0?cyan:b.accent,true);
  }else{
    const shift=mode===0?7:0;
    monitor(cx-side*shift,16,small?39:49,n);
    if(mode===0)tower(g,cx+side*(small?24:29)-6,16,23,b.accent,n%3);
    else for(const s of [-1,1]){
      const l=cx+s*(small?25:31)-3;
      r(l-1,24,9,15,black);r(l,25,7,13,slate);
      for(const y of [28,34]){g.oval(l+3,y,2,2,b.accent);g.oval(l+3,y,1,1,black);}
    }
  }
  // The keyboard, mouse, cabinet and trim are the front face of the demo desk.
  const table=x+3;
  r(table,39,w-6,12,ink);r(table+1,40,w-8,9,tone);
  r(table,39,w-6,2,snow);r(table+1,41,w-8,1,steel);
  for(let i=0;i<3;i++){
    r(table+3+i*3,44,1,4,b.paint);r(x+w-7-i*3,44,1,4,b.paint);
  }
  r(table+2,49,w-10,1,b.accent);
  keys(g,cx-12,36,n);r(cx+10,37,5,3,black);r(cx+11,37,3,2,snow);
  const name=['PRO PC','DUAL','CUSTOM','STUDIO'][mode];
  g.text(name,cx-2*name.length,43,white);
}

function table(g,x,w,n,b){
  const {box:r}=g,m=x+(w>>1),t=mix(b.paint,ink,.66);
  r(x,50,w,2,'08122275');r(x,39,w,12,ink);r(x+1,40,w-2,9,pearl);
  r(x+2,42,w-4,6,t);r(x,39,w,2,white);r(x+1,41,w-2,1,b.paint);
  for(let i=0;i<3;i++){
    const p=m-10+8*i;
    r(p,44,5,3,steel);r(p,44,5,1,inks[(i+n)%6]);r(p+2,46,2,1,ice);
  }
  r(x+4,49,w-8,1,b.accent);
  if(n%3===0){
    keys(g,m-10,35,n);r(m-8,29,17,5,ink);r(m-7,30,15,3,b.accent);
    r(m-4,31,9,1,slate);r(m-1,34,2,1,alloy);
  }else if(n%3===1&&w>=34){
    laptop(g,m-15,29,cyan,0);laptop(g,m+1,29,b.accent,1);
  }else{
    laptop(g,m-7,29,inks[n%6],0);
    for(const s of [-1,1]){
      r(m+11*s-2,35,5,4,ink);r(m+11*s-1,35,3,3,silver);
    }
  }
}

function checkout(g,b){
  const {w,box:r}=g,x=w-45,c=w-23;
  r(x,12,45,33,ink);
  const trim=mix(ink,b.paint,.48);
  for(let i=1;i<44;i+=3)r(x+i,13,2,29,trim);
  r(c-10,13,21,13,black);r(c-9,14,19,11,mix(ink,b.paint,.19));
  logo(g,b,c,15);
  for(const left of [x+3,x+23]){
    r(left,28,11,8,ink);r(left+1,29,9,5,alloy);
    r(left+2,30,7,1,ice);r(left+2,32,5,1,mint);
    r(left+4,35,3,3,steel);r(left+2,37,7,1,ink);
  }
  r(x,38,44,13,ink);r(x+1,39,42,11,pearl);
  r(x+3,41,38,8,trim);r(x+1,38,42,2,snow);
  r(c-11,41,23,8,ink);g.text('PAY',c-5,42,white);
  r(x+4,49,36,1,b.accent);
}
function openShop(n,small){
  const b=brands[n],w=small?213:267,g=raster(w,56),{box:r}=g;
  const left=(w-(small?65:77))/2,right=w-left,stop=w-45;
  r(0,0,w,56,ink);
  gradient(g,1,43,w-2,12,mix(slate,b.paint,.24),mix(silver,b.paint,.24));
  for(let j=0;j<3;j++){
    r(1,46+j*4,w-2,1,'09142a66');
    for(let i=20+j*12;i<w-3;i+=24)r(i,43+j*4,1,4,'09142a61');
  }
  entry(g,b);
  if(small)productWall(g,20,left-20,n%4,n,b);
  else{
    const split=56+n%3;
    productWall(g,20,split-20,n%4,n,b);
    productWall(g,split,left-split,(n+1)%4,n+2,b);
  }
  productWall(g,right,stop-right,(n+2)%4,n+3,b);
  workstation(g,b,n,small);
  table(g,small?30:27+(n%3)*13,small?34:37,n+1,b);
  if(!small&&n%4!==1)table(g,177+(n%2)*5,35,n+2,b);
  checkout(g,b);fascia(g,b);
  return g;
}

buildStore({
  id:'computer-store',title:'COMPUTER STORE',suffix:'COMPUTERS',galleryName:'computer',
  bays:10,legacyBays:8,capacity:25,panels:[[3,32],[2,35]],brands,header:fascia,openShop
});
