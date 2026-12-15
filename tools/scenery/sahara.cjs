'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// A three-quarter view from the boulevard. Heights are measured from grade.
// Keep the two high roofs level, even though the hotel wings turn away.
module.exports=function sahara(p,cx,ground=320) {
  const {round,abs}=Math
  const roof=ground-ft(254), low=ground-ft(151)
  const pearl='fff4dc',ivory='e7d3bd',stone='b59a8f',slate='7c6d77',ink='302b40'
  const gold='ffbb54',honey='e98a39',white='fff4bf',rose='df90a3'
  const glass=['365574','456689','6184a0','89a6b6','a0c3ce']
  const lights=['ffca74','fff2ce','ffad65','8ec4f3','f9c0a3']
  const bar=(x,y,w,h,c,glow,t=.33)=>{
    p.r(cx+x,y,w,h,c)
    if(glow) p.light(cx+x,y,w,h,glow,t)
  }
  function window(x,y,w,bay,row,c) {
    const k=((bay*53+row*79+(row+7)*(bay+1)*31)^((row+bay)*41))%107
    bar(x,y,w,1,c,k<27?lights[k%5]:null,.24+.018*k)
  }

  // Rear block, shallow returns and projecting end walls. The spaced letters
  // on the roof stand proud of a dark louvre band.
  bar(-9,roof+6,53,ground-roof-6,stone)
  bar(-8,roof+7,49,ground-roof-7,ivory,'693e4a')
  bar(-8,roof+6,50,2,slate,'ad7055')
  bar(-9,roof+5,51,1,pearl,'f9964c')
  for(let j=0;j<24;j++) {
    const y=roof+9+round(j*2.35)
    for(let i=0;i<16;i++) {
      const x=-7+i*3
      bar(x,y,2,2,i%5?'c7ada0':'d7bbaa')
      window(x,y,2,i,j,i%4===0?'786773':'51536a')
      bar(x,y+1,2,1,i%4?'f0d7bc':'dfc3ad')
    }
  }
  for(const x of [6,41]) {
    bar(x,roof+4,3,ground-roof-4,slate,'93545a')
    bar(x,roof+3,2,ground-roof-3,pearl,'d99175')
    bar(x+2,roof+5,1,ground-roof-5,stone)
  }
  for(let i=0;i<6;i++) sign(p,cx+11+i*5,roof,'SAHARA'[i],'784430',white)

  // The shorter wing turns out from the hotel beside the garage.
  bar(43,low+3,18,ground-low-3,slate)
  bar(45,low,15,ground-low,ivory,'996977')
  bar(45,low,15,1,pearl,white)
  for(let j=0;j<14;j++) {
    const y=low+3+j*2
    for(let i=0;i<4;i++) window(46+3*i,y,2,i+3,j+7,glass[0])
  }
  bar(58,low+1,2,ground-low-1,pearl,rose)
  bar(60,low+2,4,ground-low-2,stone)
  bar(61,low+3,1,ground-low-3,slate,'794762')

  // Projecting tower with two reflective blue window walls and a pale
  // central spine. The two sides pick up different parts of the sky.
  bar(-42,roof+5,47,ground-roof-5,slate)
  bar(-40,roof+3,41,ground-roof-3,pearl,'ba7b77')
  bar(-25,roof,11,4,slate)
  bar(-25,roof,10,3,stone)
  bar(-41,roof+2,43,3,ivory,'ba7851')
  bar(-41,roof+2,43,1,pearl,white)
  bar(-40,roof+5,41,2,ink,honey)
  bar(-27,roof+7,14,ground-roof-7,'d5b39f','754459')
  for(let j=0;j<23;j++) {
    const y=roof+7+round(j*2.48)
    for(const side of [-1,1]) {
      const edge=side<0?-39:-13
      bar(edge,y,13,2,glass[1])
      for(let i=0;i<6;i++) {
        const k=i===1||i===4?1:0
        const shade=Math.max(0,Math.min(4,3+side-k-(j>>3)-(j>12-i?1:0)))
        window(edge+i*2,y,2,i+(side+1)*4,j+1,glass[shade])
      }
      bar(edge,y+1,13,1,side<0?'728ba1':'91aebd')
      for(const i of [3,5]) window(-20+side*i,y,2,i,j+(side+2),ink)
    }
  }
  bar(-21,roof+7,3,ground-roof-7,ivory,'af6473')
  for(const x of [-40,-27,-13,0,3]) bar(x,roof+6,1,ground-roof-6,
    x===3?stone:pearl,x===3?'9d4674':'dd987f')

  // Low casino frontage, diamond-patterned piers and a shallow vaulted
  // porte cochere with amber ribs and a strip of blue light under the lip.
  bar(-64,ground-18,129,18,slate)
  bar(-63,ground-17,127,17,ivory,'754154')
  bar(-63,ground-18,127,1,pearl,white)
  for(let x=-62;x<64;x+=8) {
    bar(x,ground-15,6,15,ink)
    bar(x,ground-14,5,11,glass[1],x%3?'b86843':'568eda')
    bar(x+1,ground-13,1,10,glass[3],white)
    bar(x+3,ground-14,1,14,ink)
  }
  for(let i=-40;i<=40;i++) {
    const y=ground-23+round(i*i/320)
    bar(i+3,y,1,8,'9e5e3a','9a4921')
    bar(i+3,y,1,1,pearl,white)
    bar(i+3,y+1,1,2,'785241',honey)
    bar(i+3,y+3,1,1,glass[2],'60bfd0')
    bar(i+3,y+4,1,1,ivory,gold)
    bar(i+3,y+5+round(abs(i%13-6)*.36),1,1,'dfab6e','ffae35')
  }
  for(const x of [-34,-23,-10,17,30,40]) {
    bar(x,ground-14,3,14,ink)
    for(let j=0;j<14;j++) bar(x+abs((j%4)-2),ground-14+j,1,1,ivory,gold)
  }
  bar(-11,ground-28,29,7,'a97856','97562f')
  bar(-12,ground-22,31,1,pearl,gold)
  sign(p,cx+3,ground-27,'SAHARA',pearl,white)
  bar(3,ground-16,1,4,pearl,white)
  bar(1,ground-13,5,1,pearl,gold)
  bar(2,ground-12,3,1,pearl,white)

  // Freestanding boulevard pylon. The illuminated double curl is hand-set
  // so its two ends remain distinct at a single pixel per stroke.
  bar(-57,ground-51,15,51,stone,'9e6d5e')
  bar(-55,ground-51,13,51,pearl,'df9764')
  bar(-53,ground-11,9,11,ink)
  bar(-56,ground-48,14,30,ink)
  for(const x of [-55,-43]) bar(x,ground-47,1,28,ivory,gold)
  for(const dy of [47,20]) bar(-55,ground-dy,13,1,ivory,gold)
  for(const [x,y] of [[-2,-10],[-1,-10],[0,-10],[1,-10],[2,-9],[3,-8],[3,-7],[3,-6],
      [2,-5],[1,-5],[0,-6],[-3,-9],[-4,-8],[-4,-7],[-4,-6],[-4,-5],[-3,-4],
      [-3,-3],[-2,-2],[-2,-1],[-1,0],[-1,-7],[-2,-6],[-2,-5],[-1,-4],[-1,-3],[0,-2],[0,-1],[1,0]])
    for(const s of [-1,1]) bar(-49+x*s,ground-33+y*s,1,1,'f7c788',white)
  for(const [x,h] of [[-38,25],[-22,19],[27,23],[50,29],[59,20]]) {
    const y=ground-h
    bar(x,y,2,h,'623f42')
    for(let j=2;j<h;j+=3) bar(x,y+j,1,1,ivory,honey)
    for(const s of [-1,1]) for(let j=0;j<6;j++) {
      const v=y+round((j-3)**2*.36)-3
      bar(x+s*j,v,1,2,'305755')
      bar(x+s*j,v,1,1,j<4?'81a957':'5b804e')
      bar(x+s*j,y+round(j*j*.12),1,2,'244650')
    }
    bar(x,y-5,1,5,'46694e')
  }
}
