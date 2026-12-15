'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Caesars Palace, three stepped hotel wings behind the portico and arena.
// The Skyscraper Center complex 581 gives the architectural roof heights.
// Widths are projected to present a compact Strip-facing elevation.
module.exports=function caesarsPalace(p,cx,ground=320) {
  const {min,abs,round:R}=Math
  const y=feet=>ground-ft(feet)
  const lit=(x,v,w,h,c,glow,t=.34)=>{
    p.r(cx+x,v,w,h,c)
    if(glow) p.light(cx+x,v,w,h,glow,t)
  }
  const ivory='fff9da',stone='ebd5b9',ochre='c39a7c',shade='957571'
  const gold='ffca70',peach='eda362',cool='9da5f2',blue='777ac9'
  const glass=['353d54','435979','5b7a91','7ba0b0','a1c0c5','bad1d0']
  const lamps=['ffc380','ffe099','c5ecff','ee9954','fff0b4']

  // Cornice, dentils, and a shaded moulding over the recessed glass.
  function ledge(x,v,w,c=gold) {
    lit(x-1,v,w+2,1,ivory,c)
    lit(x,v+1,w,1,ochre)
    for(let i=1;i<w;i+=3) lit(x+i,v+1,1,1,stone,c)
    lit(x,v+2,w,1,shade)
  }
  function gable(x,v,r,h) {
    for(let j=0;j<h;j++) {
      const w=R(r*j/(h-1))
      lit(x-w,v+j,2*w+1,1,j===h-1?ivory:ochre,j===h-1?gold:null)
      for(const s of [-1,1]) lit(x+s*w-1,v+j,3,1,ivory,gold)
    }
    lit(x-1,v+h-4,3,3,stone,peach)
    lit(x,v+h-4,1,2,ivory,'fff1c8')
  }

  // Group hotel bays in pairs between engaged piers. The shaded returns
  // have foreshortened windows and deeper blue glazing.
  function wing(x,v,bays,floors,side=false) {
    const pitch=side?5:7,w=bays*pitch+2
    const top=v+12,bottom=y(68)
    lit(x,v,w,bottom-v,side?'a88881':stone)
    for(let k=0;k<floors;k++) {
      const row=top+R(k*(bottom-top)/floors)
      const next=top+R((k+1)*(bottom-top)/floors)
      for(let j=0;j<bays;j++) {
        const u=x+j*pitch+2
        for(let z=0;z<pitch-2;z+=3) {
          const seed=Math.imul(u+z+101,2055389)^Math.imul(k+7,53879083)
          const d=(Math.imul(seed^(seed>>>11),3123921)>>>1)
          let a=side?0:1+(abs(j/bays-.68+.35*k/floors)<.23?1:0)
          if(d%13<4) a++
          const width=min(2,pitch-z-2)
          lit(u+z,row,width,next-row-1,glass[a])
          lit(u+z,row,width,1,glass[a+1])
          if(d%11<4) p.light(cx+u+z,row,width,1,lamps[d%5],.26+(d%17)*.026)
        }
      }
      if(k===3 || k===floors-5) lit(x,row,w,1,side?ochre:ivory,side?blue:cool)
    }
    for(let j=0;j<=bays;j++) {
      const u=x+j*pitch
      lit(u,v+3,2,bottom-v-3,side?shade:'c39e87')
      lit(u,v+3,1,bottom-v-3,side?'ceab98':ivory,side?'52508e':'8485be')
      lit(u-1,v+4,4,1,stone,blue)
    }
    for(let j=0;j<bays;j++) {
      const u=x+j*pitch+2
      lit(u,v+4,pitch-2,5,side?'5b5059':'7f7778','ac6662')
      lit(u+1,v+3,pitch-4,1,shade,'efa45b')
      lit(u+1,v+6,1,3,ochre,'fbb164')
    }
    ledge(x,v,w)
    ledge(x,v+9,w,side?blue:cool)
  }

  const augustus=y(365),octavius=y(350),palace=y(435)
  wing(-80,augustus+11,3,27,true)
  wing(-66,augustus+5,7,28)
  wing(-51,augustus,3,30)
  gable(-40,augustus,11,5)
  wing(64,octavius+12,3,25,true)
  wing(17,octavius+4,7,27)
  lit(41,octavius+1,2,3,ochre)
  wing(43,octavius,3,29)
  gable(54,octavius,11,5)

  // Recessed side bays flank the wide central sign and attic gallery.
  wing(-39,palace+17,3,29,true)
  wing(24,palace+17,3,29,true)
  wing(-29,palace+4,8,33)
  lit(-27,palace+1,55,3,stone,'9d7456')
  lit(-24,palace,49,1,ivory,gold)
  lit(-29,palace+4,59,8,ivory,'5b3444')
  sign(p,cx,palace+5,'CAESARS PALACE','ab2733','ff5238')
  ledge(-29,palace+12,59)

  // Low Forum galleries running behind the main entrance.
  const base=y(85)
  lit(-80,base,161,ground-base,'c79f85')
  for(let i=-78;i<78;i+=6) {
    lit(i,base+3,4,ground-base-3,'614751','9f5143')
    lit(i+1,base+4,2,ground-base-4,'815e55','dd863e')
    lit(i-1,base+4,1,ground-base-4,stone,peach)
  }
  ledge(-80,base,161)
  ledge(-80,base+12,161)

  // The Colosseum: tiers of arches curve away at both ends.
  for(let i=-31;i<=31;i++) {
    const d=abs(i)/31,t=R(5*d*d),u=i-50,v=ground-38-t
    lit(u,v,1,ground-v,d>.78?'bd9280':'ecd0b3')
    lit(u,v,1,2,ivory,gold)
    lit(u,v+2,1,1,shade)
    for(let j=0;j<3;j++) {
      const row=v+5+11*j
      const k=R(Math.asin(i/32)*19)%4
      if(abs(k)===1 || abs(k)===3) {
        lit(u,row+1,1,6,'794b42','b65c39')
        lit(u,row,1,1,stone,'efb076')
      } else if(abs(k)===2) {
        lit(u,row,1,7,'553847','ffd68a')
      } else lit(u,row,1,7,stone,'ee9955')
      lit(u,row+7,1,1,ivory,gold)
      lit(u,row+8,1,1,shade)
    }
  }

  // Entry temple. Paired fluted columns, sculpted tympanum, gold doors.
  const front=ground-28
  lit(-23,front,66,28,'4a3e50')
  for(let i=-20;i<42;i+=6) {
    lit(i,front+4,3,23,'795258','a1513e')
    lit(i,front+13,3,13,'93634d',gold)
  }
  for(const i of [-23,-17,-10,-3,5,13,21,28,35,40]) {
    lit(i,front+3,4,23,ochre,'ae6e51')
    lit(i,front+3,2,23,ivory,'ffdc8d')
    for(const k of [3,24]) lit(i-1,front+k,6,2,stone,gold)
  }
  gable(10,front-12,34,12)
  for(const s of [-1,1]) {
    for(let i=1;i<=5;i++) {
      const h=7-i,u=10+s*4*i
      lit(u-1,front-h-1,3,h,shade,'ad6845')
      lit(u-1,front-h,3,h-1,stone,'ebb174')
      lit(u,front-h-1,1,1,ivory,'fff6bc')
    }
    lit(10+s,front-8,1,6,stone,'ffde95')
  }
  ledge(-24,front,69)
  lit(-25,ground-3,71,3,'b9998c')
  lit(-25,ground-3,71,1,ivory,'ffcc74')
  lit(-26,ground-1,73,1,stone,'bc7641')
}
