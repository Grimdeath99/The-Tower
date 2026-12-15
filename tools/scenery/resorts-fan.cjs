'use strict'

// A folding fan against the harvest moon. Make one continuous silk panel
// with alternating shaded facets. The ribs turn about the same brass pin.
const {PI,cos,sin,abs,round:R,floor,max,min}=Math
const TAU=2*PI
const sky='170e29 300e2b 4f1029 731228 951928 b3252a d23c29 e65f32'.split(' ')
const gold='a04426 de792b ffa73d ffe390 fff5c8'.split(' ')
const silk='650c27 871023 b31324 d21c25 ef3025 fa4b2f ff7940'.split(' ')
function bloom(p,x,y,s,c) {
  for(let i=0;i<5;i++) {
    const a=TAU*i/5+s
    p.oval(R(x+cos(a)*s),R(y+sin(a)*s),s*.74,s*.74,c)
  }
  p.oval(x,y,s*.44,s*.44,'be441f')
  p.r(x,y,1,1,'fffcd7')
}
module.exports=function fan(p,t) {
  const phase=TAU*t
  for(let y=0;y<90;y++){
    const c=sky[min(7,floor(y/11))]
    if(y<88) p.r(0,y,102,1,c)
    p.r(102,y,19,1,c)
  }
  const moon=R(30+5*cos(phase))
  for(let y=-23;y<=23;y++) {
    const w=R(Math.sqrt(529-y*y))
    p.r(51-w,moon+y,2*w+1,1,gold[4-floor((y+23)/17)])
  }
  // Wisps of cloud drift out past the screen edges.
  for(let i=0;i<7;i++) {
    const x=R((31*i+t*140)%140)-20, y=8+i*8
    for(let j=0;j<3;j++) {
      let a=max(0,x+6*j-12), b=min(102,x+8*j+5)
      if(b>a)p.r(a,y+j*2,b-a,1,j===1?'e66d35':'ffa342')
    }
  }
  // The narrow end panel carries the same fabric and a trailing gold edge.
  for(let y=0;y<90;y++)for(let x=102;x<=120;x++){
    const q=(x-106)/5+2.1*sin(phase+y*.064)+.5*sin(y*.16-phase*2)
    p.r(x,y,1,1,abs(q)<.36?gold[4-R(abs(q)*10)]:silk[3+R(2*cos(q*2))])
  }
  const lean=.14*sin(phase)
  const open=.44+.98*(.5+.5*cos(phase*2))
  const ax=51+R(2*sin(phase)),ay=73+R(3*cos(phase*2))
  function pos(theta,r) {return [R(ax+r*sin(theta)),R(ay-r*cos(theta))]}
  const ribs=18
  // The painted branch and flowers follow the opening folds.
  function leaf(theta,r,d,c) {
    for(let i=-d;i<=d;i++){
      const [x,y]=pos(theta+i*.019,r+i)
      p.oval(x,y,1,1,c)
    }
  }
  for(let i=0;i<ribs;i++){
    const a=lean+open*(2*i/ribs-1), b=a+2*open/ribs
    const radius=49+((i%2)===0?1:0)
    const glint=R(1.3*cos(i*.52-phase*3))
    const strip=(lo,hi,c)=>p.poly([pos(a,lo),pos(b,lo),pos(b,hi),pos(a,hi)],c)
    strip(14,radius,silk[max(0,3+glint+(i%2?1:-1))])
    strip(44,46,silk[i%2?2:1])
    strip(19,22,silk[1])
    p.line(...pos(a,47),...pos(b,47),gold[2])
    p.line(...pos(a,radius),...pos(b,radius),gold[4])
    p.line(...pos(a,18),...pos(b,18),gold[2])
    p.line(...pos(a,2),...pos(a,43),i%2?'f68232':'911025')
    p.line(...pos(a,2),...pos(a,17),gold[i%2?3:1])
    const q=(a+b)*.5
    p.r(...pos(q,45),1,1,gold[4])
    for(let j=0;j<2;j++) {
      const along=q+open*(j*.05-.025)
      const [x,y]=pos(along,33+4*sin(4*along-phase))
      p.r(x,y,1,1,'ffdf82')
    }
  }
  for(const a of [lean-open,lean+open]){
    p.line(...pos(a,0),...pos(a,50),gold[4])
    p.line(...pos(a+.024,1),...pos(a+.024,49),gold[1])
  }
  let prev=pos(lean-open,25)
  for(let i=0;i<14;i++){
    const a=lean+open*(i/8-1), r=29+R(4*sin(i*.58))+i*.62
    const [x,y]=pos(a,r)
    p.line(...prev,x,y,'6b1326')
    if(i%3===0) leaf(a,r+3,2,'ffce57')
    if(i%3===1) bloom(p,x,y,open>.8?2:1,i%2?'fff1c8':'ffb339')
    prev=[x,y]
  }
  p.oval(ax,ay,3,3,gold[0]); p.oval(ax,ay,2,2,gold[4]);p.r(ax,ay,1,1,gold[2])
  // Ginkgo petals and tiny pinpricks of light.
  for(let i=0;i<59;i++){
    const side=i>=46
    const x=(side?106:4)+R((i*37)%(side?11:93)+3*sin(phase+i*14))
    const y=R((i*19+(1+i%2)*t*98)%98)-4
    if(!side&&y>=88) continue
    const k=R(2+2*sin(phase*3+i))
    if(i%4===0) {
      p.r(x,y,2,1,gold[3]);p.r(x+(k>1?1:-1),y-1,2,1,gold[2])
    } else {
      p.r(x,y,1,1,gold[k])
      if(k===4&&i%3===1){p.r(x-1,y,3,1,gold[3]);p.r(x,y-1,1,3,gold[4])}
    }
  }
  for(let i=0;i<3;i++)bloom(p,111+R(4*sin(phase+i*2)),R((11+i*33+t*99)%99)-5,2,'ffde81')
}
