'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Paris Las Vegas. The replica has a half-size 125 m square footprint,
// a restaurant in the first gallery and a viewing cage below the antenna.
module.exports=function eiffel(p,cx,ground=320) {
  const {round:R,floor,sqrt,abs,min}=Math
  const top=ground-ft(541), look=ground-ft(460)
  const upper=ground-ft(189), lower=ground-ft(110)
  const ink='643948',iron='8c493d',copper='d2814b',sun='ffcc84'
  const fire='ff8733',orange='ffb54e',gold='ffe696',white='fffadf'
  const bar=(x,y,w,h,c,g,t=.28)=>{
    p.r(cx+x,y,w,h,c)
    if(g) p.light(cx+x,y,w,h,g,t)
  }
  function strut(x,y,u,v,c,g) {
    const n=Math.max(abs(x-u),abs(y-v),1)
    for(let i=0;i<=n;i++) bar(R(x+(u-x)*i/n),R(y+(v-y)*i/n),1,1,c,g)
  }
  // Slim spine, expanding quadratically to splayed feet below the gallery.
  const radius=v=>R(1+5*v+20*v**3.25)
  const jamb=v=>R(1+3*v**2)
  const dist=y=>(y-look)/(ground-look-1)
  for(const s of [-1,1]) {
    const edge=(y,side)=>s*(radius(dist(y))+side*jamb(dist(y)))-(s>0?1:0)
    for(let y=look;y<ground;y++) {
      const v=dist(y),w=jamb(v),x=edge(y,0)
      bar(x-w,y,2*w+1,1,v>.54?ink:iron)
      bar(x-w,y,1,1,copper,s<0?gold:orange)
      bar(x+w,y,1,1,iron,fire)
      if((ground-y)%5===0 && y<ground-4) {
        strut(edge(y,-1),y,edge(y+4,1),y+4,sun,orange)
        if(y>upper) strut(edge(y,1),y,edge(y+4,-1),y+4,copper,fire)
      }
    }
    for(let y=look+5;y<lower-6;y+=7) {
      const end=min(y+7,lower)
      strut(edge(y,-1),y,edge(end,-1)*-1-1,end,iron,(y-look)%2?fire:null)
    }
  }
  // The pointed lattice arch is open over the casino entrance.
  for(let i=-19;i<=18;i++) {
    const rise=R(18*sqrt(1-((i+.5)/19)**2))
    const y=ground-8-rise
    for(let j=lower;j<y;j++) if((ground-j+i)%4===0 || (ground-j-i)%4===0)
      bar(i,j,1,1,iron)
    bar(i,y,1,2,ink,fire)
    bar(i,y+2,1,1,sun,gold)
  }
  for(const [v,w,h] of [[upper,14,5],[lower,22,8]]) {
    bar(-w,v-1,w*2,h+2,ink)
    bar(-w,v-1,w*2,1,sun,white)
    for(let i=-w+1;i<w-1;i+=3) {
      bar(i,v+1,2,h-2,'563447',i%2?'f98934':'ffce65')
      bar(i,v,1,h,copper,orange)
    }
    bar(-w,v+h,w*2,1,sun,gold)
  }
  // Restaurant beams and upper viewing deck, with red navigation lights.
  bar(-1,top,2,look-top,ink,fire)
  bar(-1,top,2,1,'c93742','ff3c45')
  bar(-2,top+9,4,look-top-9,copper,orange)
  bar(-3,look-8,6,5,ink,orange)
  bar(-5,look-5,10,7,iron)
  for(let x=-4;x<5;x+=2) bar(x,look-4,1,5,ink,white)
  for(const y of [look-5,look+1]) bar(-6,y,12,1,sun,gold)
  bar(-4,look+2,8,2,ink,fire)
  // Blue balloon marquee on the boulevard. 75 ft across, 150 ft overall.
  const bx=44,by=ground-ft(150),r=floor(ft(75)/2)
  bar(bx-2,by+r,5,ground-by-r,'45385b')
  bar(bx-1,by+r,1,ground-by-r,iron,'f83861')
  bar(bx-4,by+2*r,9,5,copper,fire)
  bar(bx-4,by+2*r+1,9,3,ink)
  for(let j=-r;j<=r;j++) {
    const half=R(sqrt(r*r-j*j)),v=by+j+r
    bar(bx-half,v,2*half+1,1,'304273','213baf')
    for(const k of [-1,-.82,-.5,0,.5,.82,1]) bar(bx+R(half*k),v,1,1,sun,gold)
  }
  bar(bx-11,by+r-4,23,9,'822450','ff3067')
  bar(bx-11,by+r-3,23,7,'343460','3b2793')
  sign(p,cx+bx,by+r-2,'PARIS',white,'fff4bf')
}
