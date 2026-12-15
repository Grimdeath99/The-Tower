'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// The Venetian complex. Heights from The Skyscraper Center, complex 511.
// Keep the 35- and 53-storey wings on one grid. The oblique projections
// and intermediate setbacks approximate their appearance along the Strip.
module.exports=function venetian(p,cx,ground=320) {
  const {abs,round:R,min}=Math
  const y=feet=>ground-ft(feet)
  const lit=(x,v,w,h,c,glow,t=.33)=>{
    p.r(cx+x,v,w,h,c)
    if(glow) p.light(cx+x,v,w,h,glow,t)
  }
  const ivory='fff0cf',gold='ffbe69',cream='efd5ad',brick='ab5b41'
  const lamps=['ffc36c','ffe3a2','f29253','ffebc5','ffb36b','adc6d2']
  const pane=['272737','343446','494556','655464','805e5c','a67a65','ca9d76']
  function hash(x,k) {
    let v=Math.imul(x+137,465701)^Math.imul(k+7,52788391)
    return (Math.imul(v^(v>>>13),73856093)>>>5)
  }

  // Warm glass behind limestone piers. Each bay is independently lit,
  // with continuous gilded ledges at the penthouses and the podium.
  function suites(x,top,w,rows,side=false) {
    const bottom=y(66), pitch=(bottom-top)/rows
    lit(x,top,w,bottom-top,side?'946960':'be9574')
    for(let i=0;i<rows;i++) {
      const row=top+R(i*pitch),next=top+R((i+1)*pitch)
      const band=i===3 || i===rows-4
      for(let j=0;j<w;j+=side?2:3) {
        const d=hash(x+j,i),u=j/w
        const flare=abs(u-.19-.5*i/rows)<.14
        let a=side?0:1+(flare?1:0)+(u>.73?0:1)
        if(d%13<3) a++
        const width=min(side?2:3,w-j)
        const height=min(2,next-row-1)
        lit(x+j,row,width,height,pane[a])
        lit(x+j,row,width,1,pane[a+1])
        if(d%12<5) p.light(cx+x+j,row,min(side?1:2,width),1,lamps[d%lamps.length],.24+(d%17)*.028)
        if(d%7===0) lit(x+j,next-1,width,1,side?'805c58':'dab284')
      }
      if(band) lit(x,row,w,1,side?'cf976d':cream,side?'a55f41':'ea9a52')
    }
    for(const i of [0,w-2]) {
      lit(x+i,top,2,bottom-top,side?'976357':'ba8b66')
      lit(x+i,top,1,bottom-top,side?'d09a6d':cream,side?'915439':'ba7544')
    }
  }

  // The Palazzo's central lift spine rises above two stepped hotel wings.
  const pal=y(642)
  for(const [x,off,w,slant] of [[-5,16,24,true],[16,8,25,false],[62,15,23,true],[43,8,24,false],[30,0,31,false]]) {
    const v=pal+off
    suites(x,v+12,w,48,slant)
    lit(x,v,w,12,slant?'a1725e':'ceb389')
    lit(x,v,w,1,ivory,'ffde95')
    lit(x,v+3,w,2,'876159','c88550')
    lit(x,v+6,w,2,slant?'986848':cream,'fdb760')
    lit(x-1,v+10,w+2,2,ivory,gold)
    for(let j=x+2;j<x+w-1;j+=4) lit(j,v+1,1,8,slant?'c49168':ivory,'e99856')
  }
  lit(30,pal+2,31,8,'e8c99a')
  sign(p,cx+45,pal+3,'PALAZZO','543738','fff8cd')
  for(const x of [30,59]) {
    lit(x,pal,2,y(66)-pal,'bb845f')
    lit(x,pal,1,y(66)-pal,cream,'f0a553')
  }

  // The Venetian faces the street with paired long dark window courses.
  // Arcaded rooftop loggias and recessed vertical service bays split its wings.
  const top=y(475)
  for(const [x,off,w,side] of [[-84,11,22,true],[-6,8,25,true],[-69,5,39,false],[-36,5,35,false]]) {
    const v=top+off
    suites(x,v+13,w,29,side)
    lit(x,v,w,13,side?'aa7858':'dabb92')
    lit(x-1,v,w+2,2,ivory,'ffdb8d')
    for(let j=x+2;j<x+w-2;j+=4) {
      lit(j,v+3,2,6,'6f5147','cd7539')
      lit(j-1,v+5,1,4,cream,'fac271')
    }
    lit(x-1,v+9,w+2,1,ivory,'fff1aa')
    lit(x,v+11,w,1,'83605a')
    lit(x,v+12,w,1,'e8c89f',gold)
  }
  for(const x of [-70,-35,-6]) {
    const v=top+(x===-35?0:3)
    lit(x,v,7,y(65)-v,'9b7259')
    lit(x,v,5,y(65)-v,cream,'c3793a')
    lit(x+1,v+2,2,y(65)-v-2,'b28d6b','99512f')
    for(let i=v+5;i<y(65);i+=7) lit(x+1,i,2,2,'72504c','f8b461')
    lit(x-1,v,8,2,ivory,gold)
  }
  lit(-51,top+1,38,10,'bd8d69')
  lit(-50,top+2,36,8,'f7dcaf')
  sign(p,cx-32,top+3,'VENETIAN','693939','fff8c6')
  lit(-53,top+11,42,1,ivory,gold)

  // Set-back shops bridge the two hotels. Gold-lit arched entrances, a
  // blue-green cupola and broad balustrades frame the block on the north.
  const base=y(85)
  lit(-86,y(66),173,ground-y(66),'ad735a')
  for(let i=-85;i<84;i+=5) lit(i,base+9,3,ground-base-9,'664559','e78d48')
  lit(13,base,73,ground-base,'dab189')
  lit(15,base-3,69,4,'a66c54')
  for(let v=base+3;v<ground-2;v+=10) {
      const h=min(8,ground-v)
    lit(13,v-2,73,2,cream,'f6ad54')
    for(let i=16;i<84;i+=7) {
      lit(i,v,3,h,'584457','e89d59')
      lit(i-1,v+2,5,h-2,'604250','b45b35')
      lit(i-2,v,1,h,ivory,'ffda89')
    }
  }
  const dome=base-17
  p.oval(cx+51,dome+9,12,11,'498582')
  p.oval(cx+47,dome+8,7,10,'7bad9c')
  lit(50,dome-6,2,6,'ba8552',gold)
  for(let j=0;j<9;j++) lit(51-R(.04*j*j),dome-2+j,1,1,'bdc999','75b18a')
  lit(39,dome+7,25,11,'d19c7e')
  lit(38,dome+7,27,1,'f6d19f','ffe398')
  for(let x=41;x<64;x+=4) lit(x,dome+9,2,7,'76514a','ffca74')
  lit(37,dome+16,29,2,ivory,gold)

  // Doge's Palace, two arcade scales below a pink diamond-patterned wall.
  const palace=y(116)
  lit(-56,palace,77,ground-palace,'d8a580')
  for(let k=0;k<12;k++) for(let i=0;i<77;i++)
    if((i+k)%4===0 || (i-k)%4===0) lit(i-56,k+palace,1,1,'f7ddbc')
  for(let i=-54;i<20;i+=4) {
    lit(i,palace-2,2,3,ivory,gold)
    lit(i,palace-3,1,1,cream,'fff1ae')
  }
  for(let i=-51;i<18;i+=12) {
    lit(i,palace+3,3,7,'785050','ffb26a')
    lit(i+1,palace+2,1,2,'68434b','ffdc95')
    lit(i-1,palace+10,5,1,ivory,gold)
  }
  for(const [v,spacing,n] of [[palace+12,4,18],[palace+21,8,9]]) {
    lit(-56,v,77,2,ivory,'fff4bc')
    for(let j=0;j<n;j++) {
      const u=-54+j*spacing
      lit(u,v+2,spacing-1,spacing+1,'67404a','ae5830')
      lit(u,v+2,spacing-1,1,'9c7158',gold)
      lit(u,v+2,1,spacing+2,cream,'ffd481')
      lit(u+1,v+2,1,2,ivory,'fff4bc')
      lit(u+spacing-2,v+2,1,2,ivory,'fff4bc')
    }
  }
  // Campanile: recessed terracotta shaft, five belfry openings, verdigris roof.
  const t=y(315),u=-71
  lit(u-6,t+29,13,ground-t-29,brick)
  lit(u+3,t+29,4,ground-t-29,'773f42')
  for(let j=-5;j<3;j+=2) lit(u+j,t+34,1,ground-t-34,'cd7950','ab4925')
  lit(u-6,t+29,1,ground-t-29,'e18b5d','e97e38')
  lit(u-7,t+19,15,13,'eece9e','db7843')
  for(let j=-6;j<=6;j+=3) lit(u+j,t+23,2,6,'694143','ffca76')
  lit(u-8,t+19,17,1,ivory,'ffeca7')
  lit(u-8,t+30,17,2,ivory,gold)
  lit(u-2,t+20,5,2,'b38a50',gold)
  for(let i=0;i<=15;i++) {
    const w=R(7*i/15)
    lit(u-w,t+3+i,2*w+1,1,'3d6767','286267')
    lit(u-w,t+3+i,w+1,1,'74a28b','568f7d')
    lit(u-w,t+3+i,1,1,'9bb399','a7bd76')
  }
  lit(u,t,1,5,'ffd67a','fffbb0')
  lit(u-1,t+1,3,1,'d49a50','ffce7e')
  lit(u-7,ground-13,15,13,cream)
  lit(u-3,ground-11,6,11,'68444a',gold)
}
