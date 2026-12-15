'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// The STRAT. 210 ft base and 160 ft pod diameters per Stratosphere's
// 2014 fact sheet. CPP, Wind Engineering for the Las Vegas Stratosphere
// Tower, gives the observation level and the Big Shot mast elevations.
module.exports=function strat(p,cx,ground=352) {
  const {round:R,abs,floor}=Math
  const y=feet=>ground-ft(feet)
  const bar=(x,v,w,h,c,glow,t=.33)=>{
    p.r(cx+x,v,w,h,c)
    if(glow) p.light(cx+x,v,w,h,glow,t)
  }
  const ivory='fff9ed',pearl='ece8e1',mist='c4c6ce',slate='7c8192',shadow='525970'
  const ice='d9faff',cyan='4adfff',azure='2499f4',ink='162c49',red='f44046'
  const base=(ft(210)-1)/2, half=ft(160)/2
  const pod=y(771),ring=y(778),deck=y(866),mast=y(921),top=y(1149)

  // Central hexagonal core and two visible splayed legs. Each support
  // has a lit face, exposed return, narrow reveal and horizontal pour lines.
  const neck=ft(500),join=ft(260)
  const glow=['384381','4c5ea7','6479ca','7d90de','90aeed','9cc8ff']
  for(let i=1;i<=ground-ring;i++) {
    const v=ground-i
    const radius=i<=join?R(14+(base-14)*(1-i/join)**1.25):
      i<=neck?R(9+5*((neck-i)/(neck-join))**1.7):
      R(9+8*((i-neck)/(ground-ring-neck))**2.5)
    const w=i<=join?8:i<=neck?R(8-3*(i-join)/(neck-join)):5
    const seam=i%12===0
    const light=glow[floor(5*(abs(i-neck)/neck)**.75)]
    bar(-6,v,13,1,shadow)
    bar(-5,v,3,1,seam?slate:mist,'364571')
    bar(-2,v,5,1,seam?mist:pearl,'4c60a1')
    bar(3,v,2,1,seam?shadow:slate)
    for(const x of [-radius,radius-w+1]) {
      const left=x<0
      bar(x,v,w,1,shadow)
      bar(x,v,w-2,1,left?pearl:mist,left?light:'485394')
      bar(x,v,1,1,seam?mist:ivory,left?'9ccaff':light)
      bar(x+w-2,v,1,1,seam?shadow:slate)
      if(seam) bar(x+1,v,w-3,1,left?mist:'acaebd')
    }
  }

  // Architectural ring beam at 778 ft, 16 ft deep. The flared support
  // apron sits below the sloping dark-glass dining and observation floors.
  function band(v,w,h,c,glow) {
    bar(-w,v,2*w,h,c,glow)
    bar(-w,v,2,h,slate)
    bar(1-w,v,1,h,ivory,'8795ca')
    bar(w-3,v,3,h,shadow)
    bar(w-2,v,1,h,mist,'5e6da5')
  }
  band(ring,19,pod-ring,shadow,'495698')
  band(ring-ft(16),19,ft(16),mist,'6574b5')
  band(ring-ft(16),19,1,pearl,'a9c5ff')
  for(let j=0;j<5;j++) band(ring-6-j,19+floor(j/2),1,j===4?ivory:mist,j===4?ice:'7e94ce')

  // Project the curved curtain wall onto narrower bays at both edges.
  const glass=['1b324c','29486b','396080','56839b','699ab4','a5c9d1']
  const lamps=['ffc786','ffe2b6','82cefa','e79566','fff6d0']
  function windows(v,w,h,k) {
    for(let i=0;i<2*w;i++) {
      const x=i-w,u=(x+.5)/w
      const angle=Math.asin(u)*9
      const bay=floor(angle),t=angle-bay
      const d=(bay+19)*29+k*43
      const a=abs(u)>.85?0:abs(u+.44)<.19?3:abs(u-.73)<.12?2:1
      bar(x,v,1,h,ink)
      if(t<.28) continue
      bar(x,v,1,h-1,glass[a+d%2])
      bar(x,v,1,1,glass[a+2])
      if(d%7<=3) p.light(cx+x,v+1,1,h-2,lamps[d%5],.26+(d%17)*.021)
    }
  }
  band(mast+5,half,deck+4-mast-5,pearl,'6a7ebe')
  band(deck+4,half-1,5,pearl,'6a7ebe')
  band(deck+9,half-2,ring-10-deck-9,pearl,'6a7ebe')
  windows(ring-14,half-3,4,0)
  band(ring-15,half-2,1,ivory,ice)
  band(deck+9,half-1,1,mist,azure)
  windows(deck+4,half-1,5,1)
  band(deck+3,half,1,mist,azure)
  windows(deck-1,half-1,4,2)
  band(deck-2,half,1,ivory,cyan)
  windows(deck-7,half,5,3)
  band(deck-9,half,2,pearl,ice)
  band(deck-11,half-2,2,slate,'466da6')

  // Parapet, roof services and two offset projecting platforms.
  for(let i=0;i<5;i++) band(mast+4-i,18-i*3,1,i%2?mist:pearl,i%2?'495a88':ice)
  for(let x=-22;x<=22;x+=3) bar(x,deck-12,1,3,slate,'b9c9eb')
  bar(-22,deck-12,44,1,ivory,'889fd8')
  bar(23,deck+1,5,1,slate,cyan)
  bar(23,deck,5,1,'2b7399',azure)
  for(let i=0;i<17;i++) {
    const row=mast+R((16-i)*.32)
    bar(-30+i,row,1,2,'496766','2fa7a7')
    bar(-30+i,row,1,1,'99ba6d','aff67b')
  }
  bar(-20,mast-1,5,3,'779043','53ac63')
  bar(-20,mast-2,5,1,'c0d45d','d6ff84')

  // Big Shot lattice, 10 ft square. The carriage stops below the
  // narrower open truss above the 1,040 ft level.
  for(let v=top;v<mast;v++) {
    const j=mast-v,w=v<y(1101)?1:2
    bar(-w,v,1,1,ivory,'afb7d9')
    bar(w,v,1,1,shadow,'4b5892')
    const brace=w-abs(j%(4*w)-2*w)
    bar(brace,v,1,1,mist,'6577a8')
    if(v>=y(1040)) bar(-1,v,2,1,j%5===0?slate:'bd5c5a','b94a68')
    if(j%4===0) bar(-w,v,2*w+1,1,slate,'7289c3')
    if(j%12===0) bar(-w,v,2*w+1,1,'a94545','ec5b77')
  }
  for(const height of [949,989,1029,1069,1101,1125]) {
    const w=height<1101?3:2
    bar(-w,y(height),2*w+1,1,pearl,'9ba2c3')
  }
  bar(-1,top,3,1,red,'ff3533',.21)
  bar(0,top,1,1,'ffc1ac','ffe1a3',.21)
  const car=y(960)
  bar(-4,car,9,3,ink)
  bar(-4,car,9,1,red,'ff415c')
  for(let i=-3;i<=3;i+=2) bar(i,car+1,1,2,'e6b046','ffcc68')

  // Blue entrance sign, glass lobby and a low silver canopy.
  const gate=ground-16
  bar(-24,gate,49,16,ink)
  bar(-24,gate,49,1,ivory,ice)
  bar(-23,gate+1,47,7,'24557c','122e72')
  sign(p,cx,gate+2,'THE STRAT','d5fbff',cyan)
  bar(-26,gate+8,53,2,slate,'233866')
  bar(-26,gate+8,53,1,pearl,azure)
  for(let x=-23;x<23;x+=4) {
    bar(x,gate+10,1,6,mist,'496db2')
    bar(x+1,gate+10,2,5,'537392','b37145')
    bar(x+1,gate+10,2,2,'acada7','ffd795')
  }
}
