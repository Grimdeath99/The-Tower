'use strict'

// Ten-second fireworks score. Each cue launches on both displays, with a
// smaller falling fountain on the thin return wall. Time wraps per shell so
// sparks still in flight at the end of the show finish over the opening cue.
const colours = [
  '3b174a 7a184e cc165d ff3d80 ff7c9f ffbbc1 fff0db',
  '173168 175e9e 009dec 1bdaff 6afcf1 c1ffe8 efffff',
  '571c47 a23846 e8663c ffa739 ffda52 ffea90 fff7db',
  '382164 5838b2 9556f7 c87eff eaabff ffdfff ffffff',
  '123d5f 106778 14aa9b 13e7b5 76ffb0 caffca f8fff5'
].map(ramp=>ramp.split(' '))

// Burst time, centre, spread, shell colour and inner stars.
const score = [
  [-.60,26,26,24,0,2], [.17,75,32,20,1,3], [1.12,47,19,21,2,0],
  [2.05,19,35,18,4,1], [2.46,80,22,22,3,2], [3.52,49,32,27,0,1],
  [4.58,20,20,17,1,2], [5.15,78,33,22,2,0], [6.00,46,25,24,3,4],
  [6.99,19,35,17,2,3], [7.56,80,20,20,0,2], [8.44,54,30,26,4,1]
]
const {round,cos,sin,PI,min,max,pow}=Math
const tau=2*PI
const dusk='090e33 101340 16154d 22195d 301c69 482174 672678 9e357a e46179 fda673'.split(' ')

function strip(p) {
  // Backlit skyline. Dark silhouettes pin the camera while shells rise.
  for(let x=0;x<102;x+=3) {
    const h=(x*11+x*x)%9
    p.r(x,70-h,3,13+h,'4a2465')
    p.r(x,71-h,2,1,'bc5d9c')
  }
  const ink='090d2b',gold='ffcc6d',rose='ff4e97',ice='67e8ff'
  function hotel(x,y,w,c) {
    p.r(x,y,w,84-y,ink)
    p.r(x,y,w,1,c)
    p.r(x,y,1,82-y,'513c81')
    for(let i=2;i<w-1;i+=2) for(let j=y+2;j<81;j+=3)
      if((j+2*i)%7<5) p.r(x+i,j,1,1,(i*j)%5===0?gold:c)
  }
  hotel(0,64,6,gold)
  hotel(17,61,9,ice)
  hotel(23,66,8,rose)
  hotel(31,70,6,gold)
  hotel(51,62,7,rose)
  hotel(55,60,6,ice)
  hotel(76,67,7,gold)
  hotel(95,65,7,rose)
  // Luxor and its shaft of blue light.
  p.r(11,43,1,25,'5d61c9')
  p.r(11,58,1,10,ice)
  p.poly([[11,67],[27,82],[-4,82]],ink)
  p.line(0,78,11,67,gold)
  p.line(11,67,25,81,rose)
  p.line(11,67,9,80,'6b52c2')
  // Paris replica with taper, platforms and an open arch.
  p.r(42,49,1,16,gold)
  for(const d of [-1,1]) {
    p.line(42,56,42+d*3,71,gold)
    p.line(42+d*3,71,42+d*8,81,gold)
    p.line(42,74,42+d*6,78,'ff8860')
  }
  p.r(40,61,5,1,rose)
  p.r(38,70,9,1,gold)
  p.r(37,74,11,1,gold)
  // Observation wheel and the STRAT.
  p.line(67,80,70,65,ice)
  p.line(73,80,70,65,ice)
  for(let i=0;i<64;i++) {
    const a=tau*i/64
    p.r(70+10*cos(a),65+10*sin(a),1,1,i%4?'946bea':ice)
  }
  p.r(88,43,1,12,ice)
  p.r(88,42,1,1,rose)
  p.r(87,53,3,28,ink)
  p.r(88,53,1,28,ice)
  p.line(88,63,84,81,gold)
  p.line(88,63,92,81,gold)
  p.r(85,51,7,4,ink)
  p.r(84,52,9,1,rose)
  p.r(85,54,7,1,gold)
  // Secondary rooftop launch pad on the narrow wall.
  hotel(102,69,5,rose)
  hotel(106,74,9,gold)
  hotel(115,66,6,ice)
  p.r(0,81,121,9,ink)
  for(let x=0;x<121;x+=3) {
    p.r(x,81,2,1,x%2?rose:gold)
    p.r(x,83,x%4,1,x%2?'398fcc':'a64b78')
    p.r(x,85,2,1,x%5?'562050':'e45480')
  }
}

module.exports = function draw(p,t) {
  for(let j=0;j<10;j++) p.r(0,8*j,121,8,dusk[j])
  p.r(0,80,121,10,'140f36')
  for(let i=0;i<66;i++) {
    const phase=tau*t+17*i
    p.r(i*53%121,(i*i+17*i+7)%61,1,1,sin(phase)>.84?'afbae6':'605eb3')
  }
  for(const [cue,x,y,radius,hue,core] of score) {
    const age=(10*t-cue+11)%10-1
    if(age>2.65) continue
    const main=colours[hue],inner=colours[core]
    // Clip sparks at the join and at the flanks of the smaller panel.
    function dot(side,u,v,c) {
      const i=round(u)
      if((i>=102)===side) p.r(i,v,1,1,c)
    }
    for(const side of [false,true]) {
      const cx=side?111:x,cy=side?y-8:y
      // The coast phase shortens the trail as the shell approaches apogee.
      for(let j=18;j>=0;j--) {
        const dt=j*.016-age
        if(dt<0||dt>1) continue
        const u=cx+dt*(side?0:(x<50?13:-13))
        const v=cy+(79-cy)*(.32*dt+.68*dt*dt)
        dot(side,u,v,j<2?'fffbd1':main[5-round(j/4)])
        if(j%4===0) dot(side,u+sin(j)*2,v+2,inner[2])
      }
      if(age<0) continue
      const count=side?14:round(radius*1.6)
      for(let i=0;i<count;i++) {
        const a=tau*i/count+x
        const speed=radius*(.86+.14*sin(23*i+x))
        const life=2.1+.44*cos(13*i+y)
        const reach=dt=>speed*(1-pow(.22,dt))
        // Staggered ballistic trails, cooling from white tips to embers.
        for(let j=12;j>=0;j--) {
          const dt=age-j*.036
          if(dt<0||dt>life) continue
          const c=round(6-4.1*age/life-.31*j)
          if(c<0||j>6&&(i+j)%3===0) continue
          const r=reach(dt)
          const u=cx+cos(a)*r*(side ? .40 : 1)
          const v=cy+sin(a)*r*(side ? .55 : 1)+dt*dt*(side?10:4)
          dot(side,u,v,main[c])
          if(!j&&i%4===0) {
            dot(side,u,v,inner[min(6,c+1)])
            dot(side,u,v+1,main[max(0,c-1)])
          }
        }
        if(i%2||age>1.55) continue
        for(let j=4;j>=0;j--) {
          const dt=age-.1-.04*j
          if(dt<0) continue
          const r=.53*reach(dt)
          dot(side,cx+cos(a+.2)*r*(side ? .42 : 1),cy+sin(a+.2)*r+4*dt*dt,inner[round(6-2.7*age-.4*j)])
        }
      }
    }
  }
  strip(p)
}
