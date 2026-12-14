'use strict'

// Midtown viewed west from Queens. The eastern ends of the long facades and
// the returns along the cross streets are shown together. Distances along
// 57th Street are opened up so the seven silhouettes survive at game scale.
module.exports = function row(p,ground=320) {
  const {round:R,sin,floor,min,max,sqrt,abs}=Math
  // Scale the heights against the 472 m roof of Central Park Tower.
  const {metres}=require('./midtown-scale.cjs')
  const top=m=>ground-metres(m)
  const ice='cffbff', gold='ffcb79', blue='77cfff'
  const lamps=['ffe8b7','ffd491','ffbc7b','ffedc8','a6e2fc']
  let rng=572185
  function random() {
    rng=(Math.imul(rng,1664525)+1013904223)|0
    return (rng>>>0)/4294967296
  }
  function line(x,y,w,day,night,level=.26) {
    p.r(x,y,w,1,day)
    if(night) p.light(x,y,w,1,night,level)
  }
  function beacon(x,y) {
    line(x,y,1,'c85254','ff7467',.13)
  }
  function light(x,y,w,h,odds=.36) {
    if(random()<odds) p.light(x,y,w,h,lamps[floor(random()*5)],.19+random()*.59)
  }

  // 432 Park. The open service floors separate the stacks of six-bay
  // concrete frames. The near face reads as square two-pixel panes and
  // the oblique face as six narrow returns with a much cooler reflection.
  function parkAvenue(x) {
    const y=top(426), pitch=42
    const glass=['344567','45617d','597897','7594ad','8fb2c4']
    for(let j=0;j<ground-y;j++) {
      const v=y+j, k=j%pitch
      const vent=k>=36
      line(x,v,25,vent?'273c55':'91a2ae')
      line(x,v,19,vent?'476078':'f3eddd')
      if(vent) {
        if(k===36 || k===41) {
          line(x,v,25,'899ba2',k===36?ice:'7098b3')
        } else {
          line(x+6,v,11,'365070',k===37?'698198':null)
          for(let i=0;i<19;i+=3) line(x+i,v,1,'cfdbd6',k===40?'c8e8ec':null)
          for(let i=20;i<25;i+=2) line(x+i,v,1,'96a2a3')
        }
        continue
      }
      if(k%3===0) continue
      const n=floor(j/3)
      for(let i=0;i<6;i++) {
        const u=x+1+i*3
        const hue=R(2+sin(n*.31+i*.22)+sin(i*1.1+n*.11))
        line(u,v,2,glass[hue])
        line(x+19+i,v,1,glass[i%2===0?0:1])
        if(k%3===1) {
          light(u,v,2,1,.29)
          if(i%2===0) light(x+19+i,v,1,1,.27)
        }
      }
    }
    line(x,y,25,'fcf9e9',ice)
    beacon(x,y)
    beacon(x+24,y)
  }

  // 53 West 53rd. A triangular, asymmetric dark glass envelope, with
  // diagonal steel members clipped to the sloping facets at both edges.
  function museum(x) {
    const y=top(320)
    for(let j=0;j<ground-y;j++) {
      const v=y+j
      const a=max(-22,-3-floor(j*.12))
      const b=min(19,1+floor(j*.22))
      const seam=R(-2+.056*j)
      for(let i=a;i<=b;i++) {
        let c=i<seam?'51657b':'263850'
        if(j%3===0) c=i<seam?'374f68':'1c2b43'
        if(i===a||i===seam) c='849fae'
        if(i===b) c='1c2b43'
        const braceA=(j+27)%91, braceB=(j+51)%97
        if(abs(i+(braceA-45)*.55)<.55 || abs(i-(braceB-48)*.51)<.51 ||
           abs(i-(j-49)*.63)<.55 || abs(i+(j-57)*.36)<.55)
          c=i<seam?'a3b3b8':'6e8aa3'
        line(x+i,v,1,c)
        if(j%3===1 && i%4===0 && i!==a && i!==b) light(x+i,v,1,1,.54)
        if(j<42 && i===a) p.light(x+i,v,1,1,'729fc6',.4)
      }
    }
    beacon(x-3,y)
  }

  // 111 West 57th. Gradually descending finials mark the south setbacks.
  // Glazed terra cotta flutes ripple down the bronze east wall. A needle
  // of warm light remains visible against a dark background at night.
  function steinway(x) {
    const y=top(435)
    const setbacks=[0,0,0,0,7,15,24,34,45,57,70,83,98,114,132,151]
    const clay=['6d544f','9f765d','c29670','e9c897','f7e1b4','fff4d7']
    for(let i=0;i<setbacks.length;i++) {
      const u=x-i,v=y+setbacks[i]
      for(let j=v;j<ground;j++) {
        const n=j-y, tier=j-v
        const step=i===15?Infinity:setbacks[i+1]-setbacks[i]
        const edge=tier<step+3
        const window=n%4<2
        const relief=R(1.35*sin(.087*n+i*.65))
        let c=clay[max(0,min(5,(i%3===0?2:4)+relief))]
        if(i===0) c='88614a'
        if(i%3===1 && window) c='51657b'
        if(i%3===2 && !window) c='b8af98'
        if(edge) c=window?'5b7c9f':'a7cdda'
        if(tier===0) c='fff1bd'
        if(n<31 && i%2) c='eac68c'
        line(u,j,1,c)
        if(n<44 && (n<14 || i%2===1 || n%5===1))
          p.light(u,j,1,1,[gold,'fff0bf','ffe4a6','b0774c'][i%4],.17)
        else if(i%3===1 && n%4===0) light(u,j,1,2,.56)
        if(tier<step && n<161) p.light(u,j,1,1,'f7c37a',.24)
      }
      if(i>3) {
        p.r(u,v-4,1,4,'dcc09e')
        p.light(u,v-4,1,4,'ffdd98',.23)
      }
    }
    beacon(x-2,y)
  }

  // One57. South-facing curved transitions step towards the pavement.
  // A staggered patchwork of cobalt panes wraps the eastern elevation.
  function one57(x) {
    const y=top(306)
    const shades=['233e65','325980','45769f','6098bb','7ab7d4','aed1db']
    const sections=[[0,0,17],[40,-4,4],[73,-9,5],[106,-14,5]]
    for(const [offset,dx,w] of sections) {
      const r=dx===0?10:w
      for(let j=0;j<w;j++) {
        const u=x+dx+j
        const arc=j<r ? r-R(sqrt(r*r-(r-j)**2)):0
        const v=y+offset+arc
        for(let k=v;k<ground;k++) {
          const n=k-y, layer=floor(n/3)
          const lightSide=dx<0 || j<6
          const cells=((j>>1)*35+floor((layer+(j>>1)%3)/3)*17)%11
          const tint=lightSide?(j%3===0?4:2):1+floor(cells*.32)
          const c=shades[k===v?5:n%3===1?max(0,tint-1):tint]
          line(u,k,1,c)
          if(n%3===2 && j%2===1) light(u,k,1,1,.42)
          if(k===v || (j===0 && k<v+22)) p.light(u,k,1,1,blue,.25)
        }
      }
    }
    beacon(x+16,y)
  }

  // Central Park Tower. A narrower upper shaft rises above a broad
  // cantilever. Stainless steel fins extend into the floodlit crown.
  function centralPark(x) {
    const y=top(472)
    const glass=['344567','40577b','5b7c9f','81a5c1','a7cdda','d9edf0']
    for(let j=0;j<ground-y;j++) {
      const v=y+j
      const left=j<34?4:j<122?1:0
      const right=j<81?25:j<241?31:23
      const fin=j<81?19:22
      const spandrel=j%4===0
      const floorBand=[19,36,82,112,151,192,226,242].some(h=>abs(h-j)<2)
      const glint=R(6+3*sin(j*.042))
      for(let i=left;i<=right;i++) {
        let shade=i<fin?3:1
        if(i>glint && i<glint+6) shade++
        if(i%3===1 && !spandrel) shade++
        if(spandrel) shade--
        if(floorBand) shade=max(0,shade-2)
        const rib=i===left||i===fin||i===25||i===right
        if(rib) shade=i===right?2:5
        if(j<15) shade=i%2?4:3
        let lit
        if(j<15 && (i%2===0||rib)) lit=i<fin?'f5f4e3':'accde2'
        if(j===0 || j===14 || j===81 || j===241) {
          shade=5
          lit=j<15?ice:'80bce8'
        }
        if(j>=15 && j<82 && i===fin) lit='a7daf8'
        line(x+i,v,1,glass[shade],lit)
        if(j>=16 && j%4===1 && i%3===2 && i>left+1 && !rib && !floorBand)
          light(x+i-1,v,2,1,.45)
      }
    }
    beacon(x+4,y)
    beacon(x+25,y)
  }

  // 220 Central Park South. Limestone end walls cut by grouped windows,
  // bronze Juliet rails, narrow terraces and a brighter upper lantern.
  function parkSouth(x) {
    const y=top(290)
    for(let j=0;j<ground-y;j++) {
      const inset=j<9?8:j<18?5:j<37?3:j<65?1:0
      const v=y+j
      line(x+inset,v,33-2*inset,'aa9689')
      line(x+inset,v,22-inset,'eedac1')
      line(x+inset,v,1,'fff1d2')
      if([0,9,18,37,65].includes(j)) {
        line(x+inset-1,v,35-inset*2,'fbe0bc',gold)
      } else {
        for(const i of [2,6,9,14,17,21,24,28]) {
          if(i<inset+1||i+3>33-inset) continue
          if(j%4===1 || j%4===2) {
            line(x+i,v,2,i<22?'586377':'453953')
            if(j%4===1) light(x+i,v,2,1,.46)
          }
          if(j%12===3 && i!==2 && i!==28) line(x+i-1,v,4,'837476')
        }
      }
    }
  }

  // The nearer Citicorp Center overlaps the lower corner of 432 Park.
  // East elevation of the pitched silvery roof, facing south on the left.
  function citicorp(x) {
    const y=top(279), w=33
    for(let i=0;i<w;i++) {
      const h=max(0,25-i)
      const u=x+i
      for(let j=h;j<ground-y;j++) {
        let c=j%3===1?'40577b':'c5d1ce'
        if(i>25) c=j%3===1?'263850':'778e9c'
        if(j<27) c=i>25?'849fae':j%3===1?'a3b3b8':'dce2dc'
        if(i===25||i===0) c='eef3df'
        line(u,y+j,1,c,j===h?ice:null)
        if(j>=27 && j%3===1 && i%4===2 && i<w-2)
          light(u-1,y+j,2,1,.57)
      }
    }
    beacon(x+25,y)
  }

  museum(1538)
  parkAvenue(1493)
  steinway(1580)
  one57(1609)
  centralPark(1638)
  parkSouth(1684)
  citicorp(1470)
}
