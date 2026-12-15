'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// The Strip's two bronze crescents. Architectural tops are 614 and 631 ft.
// The projected chord, return and curvature are estimated for this oblique
// view. Enclos's Wynn curtain wall units span two guestroom levels.
module.exports=function wynn(p,cx,ground=320,encore=false) {
  const {round:R,abs,min,max,sin,floor}=Math
  const width=encore?137:161, l=cx-floor(width/2), r=l+width-1
  const H=ft(encore?631:614),top=ground-H
  const glass=(encore
    ? '291e31 392331 512b34 63323b 803e3a 9a513f b26345 c87a52 eca96d'
    : '2c1e30 392332 4f2c32 663936 804139 9a553d b3734b d89a60 eab275').split(' ')
  const bronze='935242 c17142 e6a355 f6c77e ffe2a3'.split(' ')
  const warm='de6931 ec8d37 f78f3b ffbb5e ffd581'.split(' ')
  const rooms='ffc975 eca663 ffdfa9 b57647 ffecbf 99575a'.split(' ')
  const bar=(x,y,w,h,body,glow,phase=.33)=>{
    p.r(x,y,w,h,body)
    if(glow) p.light(x,y,w,h,glow,phase)
  }
  function key(x,y) {
    let k=Math.imul(x+817,451343)^Math.imul(y+109,697211)
    k=Math.imul(k^(k>>>13),1120231013)
    return (k^(k>>>16))>>>0
  }

  // Follow the curved face with the gold rails, reveals and window lights.
  // The ribbed end cap sits in front of the projecting rounded return.
  const cap=ft(60),levels=encore?24:22
  for(let i=0;i<width;i++) {
    const x=encore?r-i:l+i
    const u=i/(width-1),side=i>=width-cap, nose=i<5
    const bend=R((encore?9:12)*sin(u*2.85)+3.5*u)
    const head=top+bend
    const railGap=(H-ft(41)-bend*.7)/levels
    // Soft reflected sky, alternating with dark folds on the curved glass.
    const glow=sin(10*u-1.6)+.47*sin(23*u-.5)
    const edge=i===width-cap || i===width-cap-2 || i===width-1 || i===0
    const flank=side?(i-width+cap)/cap:0
    const cast=R(5+1.6*glow)-(encore?1:0)
    const roofline=R(H*(.63+.14*sin(16*u)+.038*sin(37*u)))+key(floor(i/6),3)%8
    const step=nose?1:side?2:4, pane=floor(i/step)
    for(let y=head;y<ground;y++) {
      const v=y-head,f=floor(v/railGap),mid=floor(2*v/railGap),unit=key(pane,mid)
      const band=v-R(f*railGap)
      let a=cast
      if(v>roofline) a-=2
      if(v>H*.82) a--
      if(abs(u-.4-v*.0011)<.05) a++
      if(i%step===0 || unit%23<3) a--
      if(side) a=flank<.18?1:flank<.58?3:flank<.78?2:4
      if(nose) a=i===3?4:2
      if(edge) a=0
      if(v<ft(48)) a=side?2:3+(glow>.3?1:0)
      const rail=v===0 || (v>=ft(48) && (band===0 || (v===R((f+1)*railGap))))
      const tone=max(0,min(4,R(2+glow*1.35)-(side?1:0)))
      if(rail&&!edge) {
        bar(x,y,1,1,bronze[tone],warm[tone],.26)
      } else {
        p.r(x,y,1,1,glass[max(0,min(8,a))])
        if(!edge && !side && v>=ft(53) && v<H-ft(62) &&
          i%step>0 && unit%100<18 && v-R(mid*railGap/2)===1)
          p.light(x,y,1,1,rooms[(unit>>>8)%rooms.length],.22+(unit%13)*.04)
      }
    }
    if(edge || i===width-3 || i===width-cap+2)
      bar(x,head,1,ground-head,edge?'563032':'e79b5a',edge?'984021':'ed9341')
    if(i===1||i===width-cap-1) bar(x,head,1,1,'f78664','ff5141')
  }

  // Tiny hand-lettered name on the unbroken bronze crown.
  if(encore) {
    sign(p,r-18,top+9,'ENCORE','fff1cd','fff7d1')
  } else {
    const x0=l+8,y0=top+6
    const script=[
      [[0,2],[4,0],[4,2],[2,8],[4,7],[7,3],[7,8],[12,1]],
      [[11,5],[11,8],[15,5],[12,12],[10,12],[14,9],[17,5]],
      [[17,5],[16,8],[20,5],[20,8],[23,5],[22,8],[26,5],[26,8],[30,7]],
    ]
    for(const path of script) for(let j=1;j<path.length;j++) {
      const [x,y]=path[j-1],[u,v]=path[j],n=max(abs(x-u),abs(y-v))
      for(let k=0;k<=n;k++)
        bar(x0+R(x+(u-x)*k/n),y0+R(y+(v-y)*k/n),1,1,'fff1d2','fffce7',.18)
    }
  }

  // The low cream podium, warm colonnades and terracotta-tiled roofs.
  const deck=ground-ft(78)
  bar(l,deck,width,ground-deck,'ad7861')
  for(let x=l+3;x<r-6;x+=8) {
    bar(x,deck+4,6,ground-deck-6,'644051')
    bar(x+1,deck+5,4,2,'d6a165','ffd895')
    bar(x+1,deck+10,4,10,'473241','b05433')
    bar(x-1,deck+3,1,ground-deck-4,'f7daa7','dca059')
  }
  bar(l,deck,width,2,'f7daa8','ffce7b')
  bar(l,deck+8,width,1,'f3bc75','ff873f')
  for(const x of [l+15,r-16]) {
    for(let i=0;i<5;i++) bar(x-11-i,deck+i-5,23+i*2,1,i%2?'954640':'b75947')
    bar(x-15,deck-1,31,1,'ffcb8c','fff1c1')
  }
  const off=encore?cx:cx-12
  for(let i=-35;i<=35;i++) {
    const w=R(18*(1-i*i/1225))+key(i,3)%6
    bar(off+i,ground-w,1,w,'385544')
    bar(off+i,ground-w,1,3,'68804c','724b2e')
  }
  if(!encore) {
    bar(off-12,ground-18,24,16,'63868a')
    for(let i=-11;i<12;i+=3) bar(off+i,ground-18,1,16,'b9c9b4','4d9dce')
    bar(off-13,ground-19,26,2,'f7ddbc','ffdd91')
    bar(off-30,ground-4,56,4,'5e8a94','2d7294')
  }
}
