'use strict'

// Two koi chase each other's wakes around a floating lotus. u runs from
// the nose towards the fork of the tail, v across the fish in art pixels.
module.exports=function draw(p,t) {
  const {sin,cos,PI,round:R,abs,hypot}=Math
  const tau=2*PI,a=t*tau
  const green=['041b35','042940','03394a','034654','065762','097278','118881']
  for(let y=0;y<90;y++) for(let x=0;x<121;x++) {
    const r=hypot((x<102?x-50:x-111)*.86,y-44)
    const wave=sin(x*.14+y*.11-a)+sin(.29*y-.08*x+2*a)+.65*cos(r*.48-a*3)
    const band=R(2.4+.68*wave+1.15*cos((r-22)*.13)+.6*sin(.09*x+.06*y))
    p.r(x,y,1,1,green[Math.max(0,Math.min(6,band))])
  }
  function ring(x,y,r,phase,colour) {
    for(let i=0;i<2;i++) for(let j=0;j<r*1.65;j++) {
      const b=phase+PI*i+j/(2*r)
      p.r(x+r*cos(b),y+.86*r*sin(b),1,1,colour)
    }
  }
  for(let i=0;i<9;i++) {
    const x=10+i*43%81,y=7+i*29%76,q=(3*t+i*.34)%1
    ring(x,y,2+9*q,a+i,q<.35?'45cabe':q<.7?'208f90':'0c5d73')
  }
  for(let i=0;i<78;i++) {
    const x=4+i*59%93+sin(a+i),y=1+i*31%86+cos(2*a+i*.6)
    const h=cos(i*3.1+a*3)
    if(h>.91) p.r(x-1,y,3,1,'4ebfa8')
    if(h>.98) p.r(x,y-1,1,3,'b8ffe6')
    else p.r(x,y,1,1,h>.4?'5fd7b2':'19818b')
  }

  function koi(second,smallY) {
    const small=smallY!==undefined,scale=small?.46:1
    const angle=a+PI*second,beat=a*7+second*2.7
    function at(u,v) {
      const s=u/52
      const flex=s*s*6*sin(beat-u*.12)
      if(small) return [111+scale*(v+flex)+1.2*sin(2*a-u*.06),smallY+scale*u]
      const b=angle+(19-u)/30
      const r=v+flex+1.4*sin(a*2+second)
      return [50.5+(32+r)*cos(b),43.5+(26+r)*sin(b)]
    }
    const path=(points,c)=>p.poly(points.map(([u,v])=>at(u,v)),c)
    const line=(u,v,w,z,c)=>p.line(...at(u,v),...at(w,z),c)
    const oval=(u,v,r,c)=>p.oval(...at(u,v),r*scale,r*scale,c)
    const low=second?'e45313':'ee3020',red=second?'ff9412':'ff4b1f'
    const gold=second?'ffe85b':'ff9b37',ivory='fffbdc',white='ffffff'
    // Dappled shadow below the belly.
    for(let u=3;u<=40;u+=2) {
      const [x,y]=at(u,0),radius=scale*(u<12?5+u*.36:12-u*.24)
      p.oval(x+scale,y+3*scale,radius,radius,'032638')
    }
    // Flared caudal lobes with their own wave, and paired pectoral fins.
    for(const k of [-1,1]) {
      const spread=7+1.8*k*sin(beat+.4)
      path([[37,0],[44,k*3],[49,k*spread],[55,k*(spread+1)],[52,k*3],[48,0]],'81b9b8')
      path([[39,0],[48,k*(spread-2)],[54,k*(spread+1)],[50,k*3],[47,0]],ivory)
      line(42,k,51,k*(spread-1),gold)
      line(43,0,49,k*2,red)
      const d=k*(13+2*cos(beat+.9*k))
      path([[10,k*5],[14,d],[18,d],[23,k*6]],'8bbab7')
      path([[11,k*5],[14,d],[17,d],[21,k*6]],ivory)
      line(12,k*6,16,d-k,gold)
      path([[25,k*4],[30,k*9],[32,k*8],[31,k*2]],ivory)
    }
    // Paint from tail to head. The transverse strokes keep the markings
    // attached to the curved spine even on the smallest side display.
    for(let u=42;u>=0;u-=.45) {
      const w=u<8?Math.sqrt(1-((u-8)/8)**2)*7.5+.8:
        u<16?8.3:8.3-6.5*(u-16)/26
      for(let v=-w;v<=w;v+=.49) {
        const side=abs(v)/w
        let c=side>.84?'97c3c4':side>.59?'ffe6be':ivory
        const pattern=second?
          (u<10+2*cos(v*.7)||u>14+v*.45&&u<28+2*sin(v*.9)||u>33):
          ((u-6)**2+(v+.6)**2<24||u>12+1.7*sin(v)&&u<21-v*.52||u>25+v*.8&&u<32+cos(v)||u>37)
        if(pattern&&side<.92) c=side>.69?low:side<.22?gold:red
        if(u>12&&u<34&&side<.53&&R(u)%4===1&&R(v+u*.25)%3===0) c=pattern?gold:white
        p.r(...at(u,v),1,1,c)
      }
    }
    for(const k of [-1,1]) {
      line(2,4*k,-1,6*k,'ffe59b')
      oval(5,k*6,1.8,gold)
      oval(5,k*6,1.2,'361735')
      if(!small) p.r(...at(4,k*6),1,1,white)
      line(9,k*6,11,k*4,second?'b94818':'cc8a76')
    }
    line(16,0,22,-1,white)
    line(22,-1,30,0,second?'fff29e':'ffd392')
    line(30,0,36,0,ivory)
    if(!small) {
      const [x,y]=at(48,0)
      for(let i=0;i<2;i++) {
        const q=(t*7+.5*i)%1
        ring(x,y,3+6*q,angle+q,q<.5?'a2f5cf':'42c9c4')
      }
    }
  }
  koi(0)
  koi(1)

  function pad(x,y,r) {
    p.oval(x,y+1,r,r*.79,'023d45')
    p.oval(x,y,r,r*.79,'68c56f')
    p.oval(x,y+1,r-1,r*.7,'18835f')
    p.poly([[x,y],[x+r,y-3],[x+r,y+1]],'034654')
    p.line(x-r+2,y-2,x-1,y,'4bbf7c')
  }
  pad(6,6,9)
  pad(15,13,5)
  pad(94,82,7)
  pad(86,76,5)
  const cy=43+sin(a)
  pad(47,cy+1,9)
  pad(56,cy+3,6)
  for(const k of [-1,1]) {
    p.poly([[51,cy+4],[51+k*9,cy-2],[51+k*7,cy+3],[51,cy+5]],'f34f74')
    p.poly([[51,cy+4],[51+k*6,cy-6],[51+k*5,cy+1]],'ff94b1')
    p.line(51+k*8,cy-2,51+k*4,cy,'ffced1')
    p.poly([[51,cy+4],[51+k*2,cy-7],[51+k*3,cy-1]],'fff1da')
  }
  p.oval(51,cy+1,3,2,'ffd256')
  p.line(49,cy,52,cy,'ffffab')

  for(let i=0;i<20;i++) {
    const x=105+i*7%14,y=90*((i*.37+1-t)%1)
    p.oval(x,y,i%3===0?1:0,1,'2bb4aa')
    p.r(x,y-1,1,1,'acffe1')
  }
  for(let i=0;i<2;i++) koi(i,91-120*((t+i*.5)%1))
}
