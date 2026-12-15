'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Manhattan from the Strip. Heights above the sidewalk are in pixels.
// The hotel wings share the same approximate storey pitch, with different
// setbacks, mechanical floors and ornamental crowns above the guest rooms.
module.exports=function newYorkNewYork(p,cx,ground=320) {
  const {round,abs}=Math
  const ink='2c3249',ivory='ffefd0',gold='ffbe58',ice='b9f1ff'
  const stone=['e2ba92','ac7665','ffdfac','654d55']
  const brick=['bd6853','803f41','efa674','5c3944']
  const sand=['d79a6f','9d5a50','ffbd7f','603b46']
  const steel=['95aabc','586580','d6edf0','394056']
  const bronze=['996053','633e45','e48b59','472e3e']
  const block=(x,h,w,d,c,lit,t=.34)=>{
    p.r(cx+x,ground-h,w,d,c)
    if(lit) p.light(cx+x,ground-h,w,d,lit,t)
  }
  const line=(x,h,u,v,c)=>p.line(cx+x,ground-h,cx+u,ground-v,c)
  const poly=(pts,c)=>p.poly(pts.map(([x,h])=>[cx+x,ground-h]),c)
  const lamps=['ffc16f','ffe097','89d7ea','fff1c2','f49854']

  // Bright returns, recessed window bays and sporadic lit suites.
  function wing(x,w,stories,palette,style='rib') {
    const top=round(stories*2.8),end=x+w-1,shade=end-round(w*.26)
    const [wall,side,rim,dark]=palette
    block(x,top,w,top,dark)
    block(x+1,top-1,w-2,top-1,wall)
    block(shade,top-1,end-shade,top-1,side)
    for(let i=x+2;i<end-1;i+=3) {
      const shadow=i>=shade-1
      if(style==='rib') block(i,top-2,2,top-3,shadow?dark:side)
      for(let f=1;f<stories-3;f++) {
        const h=top-round(f*2.8)
        const k=(((i+137)*83+f*113+f*(i+132)*31)^((i+137+f)*9))%97
        const reflection=(i+f)%17
        const pane=style==='glass'?(reflection<5?'75a0ae':'46788f'):(k<38?'557087':'3e4e67')
        block(i,h,style==='glass'?3:2,2,shadow?ink:pane,
          k<23?lamps[k%5]:null,.27+k*.022)
        if(style==='brick') block(i,h-1,2,1,shadow?ink:dark)
      }
    }
    block(x+1,top-1,1,top-1,rim)
    block(x,top,w,1,rim,style==='glass'?'479baa':'dd7944')
    block(x,top-1,w,1,dark)
    block(shade-1,top-1,1,top-1,rim)
    return top
  }

  // The Century's pair of Art Deco crowns and the adjacent Ziggurat.
  wing(-23,37,37,sand)
  for(const x of [-21,0]) {
    const roof=wing(x,13,41,sand)
    block(x+1,roof+3,11,3,brick[1])
    block(x+3,roof+5,7,5,sand[0])
    block(x+4,roof+6,5,1,sand[2],gold)
    for(let i=x+2;i<x+13;i+=4) block(i,roof+3,1,11,sand[2],'f99e54')
  }
  for(let i=0;i<4;i++) wing(12+i*2,24-i*4,32+i*2,brick,'brick')
  wing(28,20,30,bronze)
  wing(-73,22,29,steel,'glass')
  wing(58,22,29,bronze)

  // Empire State. Broad limestone shoulders, recessed central shaft,
  // fan of crown uplights and a separately scaled mooring mast.
  const spire=ft(529)
  for(const [w,f] of [[37,30],[31,34],[25,42],[19,44],[13,45]]) wing(-40-(w-1)/2,w,f,stone)
  for(let i=-5;i<=4;i+=3) {
    const h=126-abs(i)
    block(-40+i,h,1,14,ivory,'ffbb58')
  }
  for(const x of [-47,-44,-41,-38,-35]) {
    block(x,111,2,80,stone[1])
    block(x-1,111,1,80,x<-38?stone[2]:stone[0])
    for(let f=0;f<28;f++) {
      const k=((f*73+(x+50)*(f*7+27))^(f*11+23))%89
      block(x,111-round(f*2.8),2,2,x<-38?'41516a':ink,k<18?lamps[k%5]:null,.3+k*.026)
    }
  }
  for(const [r,h,c,glow] of [[5,128,'c69067','de6342'],[4,131,'f3c58d',gold],
    [3,134,'ffdea1',ivory],[2,142,'bd9988','7dbdee'],[1,146,'99767a','85ddff']]) {
    block(-40-r,h,2*r+1,h-125,stone[3])
    block(-40-r,h,2*r,h-126,c,glow)
    block(-40-r,h,2*r+1,1,ivory,ivory)
  }
  block(-40,spire,1,spire-137,'86656a',ice)
  for(let h=spire;h>145;h-=4) block(-40,h,1,2,'ca5947','ff543b')

  // Chrysler's nested stainless-steel arches with dark triangular lights.
  const ch=50,roof=wing(ch-12,25,36,steel)
  wing(ch-9,19,40,steel)
  block(ch,139,1,29,'6c7d91',ice)
  for(let j=1;j<=6;j++) {
    const peak=134-4*j,span=j+3
    for(let i=-span;i<=span;i++) {
      const h=peak-round(8*(i/span)**2)
      block(ch+i,h,1,h-100,i<0?'ccdee1':'7e8da4')
      block(ch+i,h,1,1,'f1f8f3',ice)
      if(i%3===0) block(ch+i,h-1,1,2,ink)
    }
  }
  for(const i of [-1,1]) {
    block(ch+i*10,roof+5,1,7,steel[2],ice)
    block(ch+i*11-1,roof+2,3,2,ivory,ice)
    for(let j=1;j<=6;j+=3) block(ch+i*j,105+j,1,6+j,'54647c','4688be')
  }

  // The stepped New Yorker, 55 Water, Liberty Plaza, AT&T split pediment
  // and the gilded cupola of the Municipal Building.
  wing(-29,21,36,steel,'glass')
  wing(-9,21,31,bronze,'glass')
  wing(9,24,29,brick,'brick')
  wing(12,18,32,brick,'brick')
  wing(15,12,34,brick,'brick')
  const att=wing(66,24,26,sand)
  for(let i=0;i<10;i++) for(const x of [66+i,89-i]) {
    block(x,att+i,1,i+1,sand[0])
    block(x,att+i,1,1,sand[2],gold)
  }
  const hall=wing(-88,22,29,stone,'brick')
  for(let i=0;i<3;i++) {
    const h=hall+5*i+5
    block(-83+i,h,13-i*2,5,stone[1])
    for(let j=-82+i;j<-71-i;j+=3) block(j,h,1,4,stone[2],'e7af66')
    block(-83+i,h,13-i*2,1,ivory,gold)
  }
  poly([[-81,hall+15],[-77,hall+21],[-73,hall+15]],'6b9685')
  block(-77,hall+ft(80),1,6,'bf843d',gold)

  // Big Apple Coaster. Draw the lattice behind the rail, then the
  // cross ties and red double spine following the same smooth crests.
  const path=[[-97,21],[-64,ft(203)-2],[-20,ft(203)-ft(144)-2],[20,45],[57,22],[92,37]]
  for(let j=1;j<path.length;j++) {
    const [x0,h0]=path[j-1],[x1,h1]=path[j]
    for(let x=x0;x<x1;x++) {
      const t=(x-x0)/(x1-x0),h=round(h0+(h1-h0)*t*t*(3-2*t))
      if(x%7===0) {
        line(x,h,x-4,9,ink)
        line(x+1,h,x+5,9,'778290')
        block(x,h,1,h-8,'c3c4c0')
      }
      block(x,h+2,1,1,'ff6440','ff5535')
      block(x,h+1,1,2,x%3?'9d2334':'ee4334','ac2035')
      block(x,h-1,1,1,'591d38','f04246')
    }
  }

  // Low-rise promenade, marquee and harbour.
  block(-99,14,199,14,ink)
  for(let i=0;i<14;i++) {
    const x=i*14-98,h=16+(i*7)%11
    block(x,h,14,h,brick[1])
    block(x,h,13,h,([brick,stone,sand,bronze][i%4])[0])
    block(x,h,14,1,ivory,'fe9755')
    for(let u=x+2;u<x+13;u+=4) block(u,h-3,2,5,ink,i%3?gold:ice,.42)
    block(x+1,10,11,9,ink)
    block(x+1,10,11,2,i%2?'9a3434':'298686',i%2?'ff5232':'38b7b7')
    for(let u=x+2;u<x+13;u+=3) block(u,7,2,5,'586983',gold,.43)
  }
  block(-50,30,75,12,'af5036','ae2726')
  block(-49,29,73,10,gold,gold)
  block(-48,28,71,8,'652838')
  sign(p,cx-13,ground-27,'NEW YORK-NEW YORK',ivory,'ffeda8')

  // Brooklyn Bridge. Twin Gothic portals and a parabolic centre cable.
  const length=ft(300),rise=ft(50),start=4
  for(let i=0;i<length;i++) {
    const x=start+i,h=round(8+7*((i-45)/26)**2)
    const y=i<19?7+round(i*8/19):i>71?7+round((90-i)*8/19):h
    if(i%3===0) block(x,y,1,y-5,'423044')
    block(x,y,1,1,'ffe2a6',i%2?null:gold)
  }
  block(start,6,length,3,'4c3f4b')
  block(start,6,length,1,'d69d76','e78843')
  for(const x of [start+19,start+71]) {
    block(x-4,rise,9,rise,'aa7561')
    block(x-4,rise,9,1,ivory,gold)
    for(const i of [-2,2]) {
      block(x+i-1,11,3,7,ink)
      block(x+i,12,1,2,ink)
      block(x+i-2,12,1,11,'eac196','cd7542')
    }
  }

  // Statue of Liberty. Crown rays, tablet, copper folds and torch flame.
  const liberty=ft(150)
  block(-75,5,25,5,stone[1])
  block(-70,14,15,12,stone[0])
  block(-60,14,5,12,stone[1])
  block(-71,15,17,2,ivory,gold)
  for(let x=-68;x<-56;x+=3) block(x,11,1,4,ink)
  const mint='9cddbb',green='4ca391',patina='25636a'
  poly([[-70,15],[-67,31],[-62,34],[-57,29],[-56,15]],patina)
  poly([[-69,15],[-66,31],[-63,34],[-59,29],[-62,15]],green)
  for(let i=0;i<3;i++) for(let h=16;h<=28;h++) {
    const x=round((-68+i*3)*(28-h)/12+(-63+i)*(h-16)/12)
    block(x,h,1,1,mint,'43ac98')
  }
  block(-65,36,5,5,green)
  block(-64,35,3,3,mint,'54ad9d')
  for(let i=-2;i<=2;i++) line(-63,35,-63+3*i,40-2*abs(i),green)
  block(-66,37,8,1,mint,'6bc9a9')
  line(-61,24,-56,30,patina)
  line(-60,24,-55,30,green)
  line(-59,24,-54,30,mint)
  line(-66,29,-71,40,patina)
  line(-65,30,-70,40,green)
  for(let i=0;i<=10;i++) block(-64-round(i/2),30+i,1,1,mint,'55bfa0')
  block(-72,41,5,2,green,'54ad9d')
  block(-71,liberty-1,3,3,'f38b32','ff9427')
  block(-70,liberty,1,3,ivory,'fffaaf')
}
