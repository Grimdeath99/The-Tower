'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Strip-facing corner of the original Aladdin hotel (now Planet Hollywood).
// The taller blue Elara tower belongs to a separate building behind it.
module.exports=function planetHollywood(p,cx,ground=320) {
  const {floor,round,abs,max,min}=Math
  const top=ground-ft(390),ink='28233d',glass='373451',gold='ffd36e',ivory='fff9d9'
  const cream='fff0cf',sand='e4b390',slate='827186',rose='df6384',blue='76e4ff'
  const lamps='ffefbd b79d92 74aad2 e8a466 e1c4bc'.split(' ')
  const bar=(i,y,w,h,c,g,t=.34)=>{
    p.r(cx+i,top+y,w,h,c)
    if(g) p.light(cx+i,top+y,w,h,g,t)
  }
  const dot=(i,y,c,g,t)=>bar(i,y,1,1,c,g,t)

  // The Strip corner faces the viewer, with two recessed end bays.
  for(const s of [-1,1]) {
    const stone=s<0?'f8dbc1':'d7b6ac',shade=s<0?'bb8c82':'957885'
    const light=s<0?'c58262':'966267'
    for(let i=0;i<60;i++) {
      const x=s*i,side=i>=38,y=6+round(i*.25)+(side?2:0)
      const lower=21+round(i*.21),wing=i>=22
      bar(x,y,1,117-y,stone,light)
      bar(x,y,1,1,cream,gold)
      bar(x,y+1,1,1,shade,'754048')
      // Round-headed windows at the crown and dark rooftop glazing.
      if(side) {
        bar(x,y+2,1,5,i%5?glass:shade)
        if(i%3) bar(x,y+8,1,lower-y-8,ink)
      } else {
        const rib=i%6
        if(rib===1 || rib===3) bar(x,y+5,1,lower-y-5,ink)
        if(rib===2) bar(x,y+4,1,lower-y-4,glass)
        if(rib===4) bar(x,y+5,1,lower-y-5,shade,light)
      }
      if(i<11) bar(x,lower-2,1,2,stone,gold)
      bar(x,lower,1,1,cream,ivory)
      bar(x,lower+1,1,1,shade,'97524f')
      const sill=81+round(i*.035)
      for(let f=0;f<21;f++) {
        const a=lower+2+round(f*(sill-lower-2)/21)
        const b=lower+2+round((f+1)*(sill-lower-2)/21)
        const bay=floor(i/3),k=((f*113+bay*61+f*bay*19+s*13+17)^(bay*23))%103
        const lit=k<19?lamps[k%5]:null,t=.25+k*.024
        if(i<7) {
          bar(x,a,1,b-a,i===0 || i%3===0?ink:(s>0?glass:'464868'))
          if(i%3 && k<19) bar(x,a+1,1,1,glass,lit,t)
        } else if(i%7===1 || i%7===2 || i%7===4) {
          bar(x,a,1,b-a,glass)
          bar(x,a,1,max(1,b-a-1),k<24?'635a6b':ink,lit,t)
        } else if(i%7===5 || wing && i%4===0) {
          bar(x,a,1,b-a,shade,'965356')
        }
      }
      bar(x,sill,1,1,cream,gold)
      if(i%4<2) for(let j=0;j<4;j++) bar(x,sill+2+j*3,1,2,glass,j%2?'c68352':null)
    }

    // Low wings run diagonally towards the Strip, ending in rounded bays.
    for(let i=27;i<67;i++) {
      const x=s*i,u=i-27,end=i>=54
      const y=end?39+round((i-60)**2*.037):53-round(u*.4)
      const cut=end?55:66-round(u*.37)
      const side=i>62 || i<30
      bar(x,y,1,117-y,side?shade:stone,side?'80434e':light)
      bar(x,y,1,1,cream,gold)
      bar(x,y+1,1,1,sand,'ad6956')
      if(u%4!==0 && !side) {
        const v=y+3+(u%4===2?0:1)
        bar(x,v,1,cut-v,u%4===2?ink:glass)
      }
      bar(x,cut,1,1,cream,gold)
      bar(x,cut+1,1,1,shade,'b15d4d')
      for(let j=0;j<11 && cut+3+j*3<93;j++) {
        if(u%4<2 && !side) bar(x,cut+3+j*3,1,2,glass,(j+floor(u/4)*3+s)%5?'603c50':ivory)
      }
    }
    bar(s*51-5,25,11,7,s>0?'ad746f':'cc9382','9d394d')
    sign(p,cx+s*51,top+26,'PH',ivory,'fff3cc')
  }

  // Separate white channel letters climb each face of the roofline.
  const letters={p:'065564',l:'444443',a:'021757',n:'065555',e:'025743',t:'272223',
    h:'446555',o:'025552',y:'055312',w:'055575',d:'113553'}
  for(const [name,x] of [['planet',-27],['hollywood',2]]) {
    for(const [i,c] of [...name].entries()) {
      const u=x+i*4,y=round((abs(u+1)-3)*.25)
      for(let j=0;j<6;j++) for(let k=0;k<3;k++) {
        if(letters[c][j]&(4>>k)) {
          bar(u+k,y+j,1,7-j,'774756','a95241')
          dot(u+k,y+j,ivory,'fffbdc')
        }
      }
    }
  }

  // Cobalt LED wall, a sweep of circular pixels and the round PH marquee.
  bar(-67,91,134,26,ink)
  bar(-67,91,134,1,'90c3fc',blue)
  for(let i=-66;i<=65;i++) for(let j=0;j<17;j++) {
    const d=round(Math.hypot(abs(i)-38,j-6))
    const n=(d+floor((i+67)/13))%10
    const stripe=n===1 || n===2,lit=i%2===0 && j%2===0
    dot(i,92+j,stripe?'506ab1':'293e78',lit?(stripe?blue:'637af5'):(stripe?'3246a7':'20257c'))
  }
  bar(-67,109,134,1,'a2c2e4',blue)
  for(let x=-66;x<=62;x+=5) {
    bar(x,111,3,6,'664860','97517d')
    bar(x,111,3,2,cream,ivory)
    bar(x+1,113,1,4,ink)
  }
  for(const x of [-47,47]) {
    bar(x-12,96,24,10,ink,'422056')
    bar(x-12,96,24,1,rose,'ff518e')
    bar(x-12,105,24,1,rose,'ff518e')
    sign(p,cx+x,top+98,x<0?'LIVE':'SHOPS',cream,ivory)
  }
  for(let j=-13;j<=13;j++) for(let i=-13;i<=13;i++) {
    const d=Math.hypot(i,j)
    if(d<=13) dot(i,97+j,d>11.8?ink:d>10.5?ivory:d>9?rose:ink,
      d>11.8?'39216a':d>10.5?'ffdbef':d>9?'fd429e':'56228b')
  }
  // Lowercase ph monogram in the projecting sign.
  bar(-7,93,2,12,ivory,'fff6ff')
  bar(-5,93,4,2,ivory,'fff6ff')
  bar(-5,99,4,2,ivory,'fff6ff')
  bar(-2,94,2,6,ivory,'fff6ff')
  bar(1,89,2,12,ivory,'fff6ff')
  bar(3,93,4,2,ivory,'fff6ff')
  bar(6,94,2,7,ivory,'fff6ff')
}
