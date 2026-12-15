'use strict'

const {ft}=require('./vegas-scale.cjs')

// Severud/Populous: 516 ft outside diameter, 366 ft above the plaza.
// The LED surface ends at the lower hoop, above the glazed entrance.
module.exports=function sphere(p,cx,ground=320) {
  const {abs,asin,atan2,cos,floor,max,min,round:R,sin,sqrt}=Math
  const r=floor(ft(516)/2),top=ground-ft(366),cy=top+r
  const led=250/255 // Reserved atlas alpha identifies the animated surface.
  const night=[
    '0b102b 101641 161e5d 202979 29388c 3e4da9 5464bb 8285cf b6b5ec f0eaff',
    '0b102b 101641 1d205d 3e278e 6733ac 9344c5 c455d0 f282cb ffa5d8 ffe2f7',
    '0b102b 101641 161e5d 153785 145da7 108cba 13baca 35ead9 83fadd cefefa'
  ].map(row=>row.split(' '))
  const day=[
    '192037 1c2847 233358 2a3c6b 354b83 485e99 6175b0 8a95c7 c1c1e0 f0f0f3',
    '192037 1c2847 2c335c 4d4078 69508e 8857a1 ad65b4 d589bf fba6ce fce1ec',
    '192037 1c2847 233358 234778 255e8f 247e9d 329faf 57c5c6 8ddfd4 d9f7e9'
  ].map(row=>row.split(' '))
  const stars=[[-29,-7],[38,16],[47,-45],[-35,-53]]
  function hash(x,y) {
    let m=Math.imul(x+109,129461)^Math.imul(y+101,360163)
    m=Math.imul(m^(m>>>16),33111599)
    return (m^(m>>>15))>>>0
  }
  // The aurora follows longitude and latitude so the folds compress as
  // they wrap over the horizon. Two palettes share one set of pixel steps.
  function sky(x,y,z) {
    const u=atan2(x,z),v=asin(y/r)
    let hue=0
    let value=1.6+.7*sin(u*3+v*5)+.6*sin(v*9-u*4)
    for(let i=0;i<2;i++) {
      const a=u+v*.27+i*1.7
      const edge=(i?-.12:-.51)+.23*sin(a*3.8-.6)+.049*sin(a*10)
      const distance=edge-v
      const curtain=.76+.12*cos(16*a)+.08*cos(65*a)+.04*sin(155*a)
      const strength=distance<0?max(0,1+distance*14):1/(1+distance*4.8)
      const lit=1.3+(i?9:7.7)*strength*curtain
      if(lit>value) {
        value=lit
        hue=i+1
      }
    }
    value*=.53+.47*z/r
    // Discrete stars and a two-by-two LED halftone in the darker folds.
    for(const [sx,sy] of stars) {
      const step=abs(sx-x)+abs(sy-y)
      if(step<=1) return [0,step?7:9]
    }
    const sparkle=hash(x,y)
    if(sparkle%191===0) {
      value=6+sparkle%4
      hue=0
    } else if((x+y)&1) value-=.42
    return [hue,max(0,min(9,R(value)))]
  }
  for(let y=top;y<ground;y++) {
    const dy=y-cy, span=r*r-dy*dy
    const half=floor(sqrt(span))-max(0,y-ground+10)
    for(let i=-half;i<=half;i++) {
      const x=cx+i,z=sqrt(span-i*i),edge=half-abs(i)
      const sill=ground-9-R(3*i*i/(r*r)),d=y-sill
      if(d<0) {
        if(z*z<2*r) {
          p.r(x,y,1,1,dy<-30?'7286a4':'263552')
        } else {
          const [h,t]=sky(i,dy,z)
          p.r(x,y,1,1,day[h][t])
          p.light(x,y,1,1,night[h][t],led)
        }
      } else {
        const col=abs(i)%6
        if(d===0) {
          p.r(x,y,1,1,'7589a4')
          p.light(x,y,1,1,'54669e')
        } else if(d===1||edge===0||y===ground-1) {
          p.r(x,y,1,1,'202539')
        } else if(d===2) {
          p.r(x,y,1,1,'b7c7d4')
          p.light(x,y,1,1,'a2daef')
        } else if(col===0||col===1) {
          p.r(x,y,1,1,col?'778698':'384560')
        } else {
          const entrance=abs(i)<23
          p.r(x,y,1,1,entrance?'a38879':'405b76')
          p.light(x,y,1,1,entrance?(col===2?'cf7943':'ffd792'):'5173a1')
        }
      }
    }
  }
}
