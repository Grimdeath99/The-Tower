'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// 735 ft to the white parapet, 707 ft to the last occupied level. Project
// the bowed glass face and the short return separately from the podium.
module.exports=function fontainebleau(p,cx,ground=320) {
  const {round:R,floor,sin,max,min,abs}=Math
  const top=ground-ft(735),crown=ft(735)-ft(707),deck=ground-ft(88)
  const blue='102142 112e55 113c6c 164b82 175d99 226eae 3486bd 51a1ce 73bddf 9ad3e6'.split(' ')
  const lamp='8ab1e0 e1d0b1 ffeac7 498dc5 f8c082 83b9de 76a1ce'.split(' ')
  const bar=(x,y,w,h,body,glow,phase=.33)=>{
    p.r(x,y,w,h,body)
    if(glow) p.light(x,y,w,h,glow,phase)
  }
  function key(x,y) {
    let m=Math.imul(x+219,230897)^Math.imul(y+64,539449)
    m=Math.imul(m^(m>>>15),4275113)
    return (m^(m>>>16))>>>0
  }
  // Subtle step in the roof behind the end of the broad convex wall.
  // Reflected sky and the mountain silhouettes bend in the glass.
  for(let i=0;i<129;i++) {
    const x=cx-64+i,side=i<25,u=(i-25)/103
    const bend=side?R(3-3*i/24):R(6*u*u)
    const y0=top+bend,step=side?2:4
    const tint=side?2+R(1.3*sin(i*.27)):R(4.5-2*sin(u*6.5)+.9*sin(u*23))
    const mountain=R(124+9*sin(i*.1)+3*sin(i*.42))+key(floor(i/5),4)%4
    const mirror=mountain+10+key(floor(i/7),61)%24
    // Ribbon windows with narrow metal shadow rails on each storey.
    const level=f=>y0+crown+R(f*(deck-top-crown)/61)
    for(let f=0;f<61;f++) {
      const y=level(f),v=y-y0,h=level(f+1)-y,unit=key(floor(i/step),f)
      const reflection=abs(i-83+v*.11)
      let a=tint+(reflection<9?2:reflection<14?1:0)
      if(i%step===0 || unit%11===1) a--
      if(v>mountain) a-=2
      if(v>mirror) a--
      if(f<2) a--
      a=max(0,min(9,a))
      const seam=f%4===0
      bar(x,y,1,h,blue[a])
      bar(x,y,1,1,blue[max(0,a-(seam?3:1))])
      if(seam) p.light(x,y,1,1,side?'12214b':'143667',.31)
      if(i%step!==0 && unit%100<18)
        p.light(x,y+1,1,unit%8===0?h-1:1,lamp[(unit>>>8)%lamp.length],.22+(unit%13)*.04)
    }
    // Silver cap sits over the continuous deep blue sign panel.
    bar(x,y0,1,crown,blue[side?1:2])
    bar(x,y0,1,2,side?'9eafbf':'e1edf0',side?'648ec6':'afdefd')
    bar(x,y0+crown-1,1,1,'4c8cb4','3f8df5')
    if(i===0||i===24||i===128) bar(x,y0+2,1,deck-y0-2,'152647','24519a')
    if(i===1||i===25||i===127) bar(x,y0,1,1,'e27871','ff5356')
  }
  sign(p,cx-8,top+4,'FONTAINEBLEAU','effaff','eefaff')

  // Slender joined lower-case fb on the return, lettered on the pixel grid.
  const strokes=[
    [[0,23],[2,24],[4,23],[5,21],[5,4],[6,2],[8,1],[10,1],[11,2]],
    [[5,10],[13,10]],
    [[12,2],[12,17],[14,19],[17,19],[19,17],[19,12],[17,10],[14,10]],
  ]
  for(const path of strokes) for(let j=1;j<path.length;j++) {
    const [x,y]=path[j-1],[u,v]=path[j],n=max(abs(u-x),abs(v-y))
    for(let k=0;k<=n;k++)
      bar(cx-62+R(x+(u-x)*k/n),top+10+R(y+(v-y)*k/n),2,1,'ecfaff','e1fbff')
  }

  // Silver entrance with a curved ribbed canopy above the glass doors.
  bar(cx-69,deck,139,ground-deck,'193353')
  for(let i=-68;i<=64;i+=4) {
    const x=cx+i
    bar(x,deck+1,3,ground-deck-1,i%12?'326398':'1b4a81')
    bar(x,deck+5,3,2,'629bb3','6bc2eb')
    bar(x,ground-7,3,7,'625a61','f7bd83')
    bar(x,ground-7,1,7,'b6977d','fff0b0')
  }
  bar(cx-69,deck,139,1,'d2e7ee','afdeef')
  bar(cx-69,deck+8,139,1,'9ac6db','7ec2fc')
  for(let i=-60;i<=60;i++) {
    const y=deck+3+R(7*i*i/3600),x=cx+i
    bar(x,y,1,10,i%3?'b0c1cd':'e9ece7',i%3?'4875a6':'b9d1da')
    bar(x,y+10,1,1,'faf5e0','ffda94')
    bar(x,y+11,1,1,'857468','aa6631')
  }
  bar(cx-31,deck+5,63,9,'132e52')
  sign(p,cx,deck+7,'FONTAINEBLEAU','eec997','ffdf9a')
}
