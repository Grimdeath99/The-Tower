'use strict'

// Lotte World Tower. A steel lantern rises 50 m above the upper occupied
// storey. Its opening continues below as a single folded seam in silver glass.
// Draw each light with the corresponding pane so parallax never separates them.
module.exports = function lotte(p, cx, ground = 320) {
  const { abs, round, floor, max } = Math
  const apex = ground - 300
  const shoulder = apex + 27
  const daylight = ['415373','5e7896','7296b4','92b4ca','a9c5d5',
    'c7d7df','dce5e8','f5edda']
  const dark = ['132046','1d3260','21427c','2f5c99','416eaa',
    '6998cd','90b9ef','c2eaff']
  const suite = ['eaaf65','ffdc95','fff2cb','adcff1']
  const px = (x,y,c,e,t=.34) => {
    p.r(cx+x,y,1,1,c)
    if(e) p.light(cx+x,y,1,1,e,t)
  }

  // The convex envelope is widest near the plaza. The projected seam and
  // the colder east facade converge towards the split in the crown.
  const half = t => round(8 + 22*t - 5*t*t)
  for(let y=shoulder; y<ground; y++) {
    const row=y-apex, t=row/300
    const width=half(t), seam=round(t*3), floorIndex=round((y-shoulder)*123/273)
    const belt = [12,35,62,86,99,116].includes(floorIndex)
    const sill = floorIndex!==round((y-shoulder-1)*123/273)
    const elevator = y-shoulder<9
    for(let i=-width; i<=width; i++) {
      const u=(i+width)/(2*width)
      const off=abs(i-seam)
      const mullion=off%3===0
      const strip=floor(off/3)
      // Broad, sloping reflections down the rounded face. Stepped values
      // retain a small pixel palette even on the sunlit left edge.
      let shade=u<.10 ? 2 : u<.24 ? 4 : u<.44 ? 5 : u<.57 ? 3 :
        u<.71 ? 2 : u<.88 ? 1 : 2
      if(u>.12+t*.28 && u<.24+t*.28) shade++
      if(u>.90-.26*t && u<.96-.26*t) shade++
      if(sill) shade--
      if(belt) shade=1
      if(elevator) shade=sill ? 1 : 3
      if(mullion && !belt) shade++
      if(y>ground-55+abs(i)*.45) shade--
      shade=max(0,shade)
      const bank=(floorIndex*47+strip*31+(i>0?17:0)+floorIndex*strip*13)%101
      let glass=daylight[shade], light=dark[shade], threshold=.46
      if(!mullion && !sill && !belt && (bank<32 || elevator)) {
        light=suite[(bank+floorIndex)%4]
        threshold=.23+(bank%7)*.075
      }
      if(belt && sill && i<seam && bank%3) light='d4935c'
      if(abs(i)===width-1) {
        glass=i<0?'ffefdb':'c3e1ef'
        light=i<0?'ffce84':'7ad4ff'
        threshold=.21
      }
      if(abs(i)===width) {
        glass=i<0?'839cb1':'455976'
        light=i<0?'9c664d':'2463b1'
      }
      if(off===1) {
        glass=i<seam?'f7efe0':'8da3b4'
        light=i<seam?'ffd598':'4771c1'
        threshold=.24
      }
      if(i===seam) {
        glass='445276'
        light='172d56'
      }
      px(i,y,glass,light,threshold)
    }
  }

  // Two independent flared blades, with a transparent split against the
  // mountains. The exposed triangular steelwork becomes an illuminated crown.
  for(let j=0;j<27;j++) {
    const y=apex+j, width=half(j/300)
    const gap=j<6 ? 4 : j<17 ? 3 : j<24 ? 2 : 1
    for(const dir of [-1,1]) {
      const lean=dir===1 ? 2 : 0
      for(let d=gap;d<=width;d++) {
        const bevel=lean+round((width-d)*.61)
        if(j<bevel) continue
        const rib=(j+d)%8===0 || (j-d)%8===0
        let paint=dir<0?'9ab4c7':'6785a6'
        let glow=dir<0?'ae653f':'475cb6'
        if(rib) {
          paint='e5e9e9'
          glow='ffbc74'
        }
        if(d===gap || d===width || j===bevel) {
          paint=d===gap?'587395':'fbf0d9'
          glow=d===gap?'ffd693':dir<0?'ffeebe':'8ee7ff'
        }
        px(dir*d,y,paint,glow,.19)
      }
    }
  }
  // 541 m sky bridge between the two spires.
  p.r(cx-4,apex+8,9,2,'596d8c')
  p.light(cx-4,apex+8,9,1,'ffe8b6',.21)
  for(const [x,y] of [[-8,apex],[8,apex+2]]) {
    px(x,y-1,'7e929c','f8d99a')
    px(x,y-2,'ce5961','ff5052',.17)
  }
}

