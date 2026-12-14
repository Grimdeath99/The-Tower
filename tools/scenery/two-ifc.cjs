'use strict'

const {px}=require('./hong-kong-scale.cjs')

// Two International Finance Centre. Looking south across Victoria Harbour.
// Arup's roof elevation of +420 mPD includes the 8 m up to the entrance.
// The tower itself measures 412 m, with a square plan from 57 m to 39 m.
module.exports=function twoIFC(p,cx,ground=320) {
  const {abs,round,floor,max,min,sin}=Math
  const H=px(412), roof=px(407), offices=px(387.6)
  const base=56.96, top=39.148
  // Approximate step levels read from L. Kamoy's METU elevation study.
  // Round the full section at each level, preserving small paired setbacks.
  const steps=[245,300,305,340,350,375,380,390,395,405].map(m=>px(m-8))
  const widths=Array.from({length:steps.length+1},(_,i)=>px(base-(base-top)*i/steps.length))
  const pane='203755 304d70 3e6389 567fa2 739ab4 8eb6cb accedc cedee1 e7edeb fff8e9'.split(' ')
  const suite='ffd995 fff2ca a9d9f9 d6efff f5f6e8'.split(' ')
  const ink=(x,h,c,glow,threshold=.31)=>{
    p.r(cx+x,ground-h,1,1,c)
    if(glow) p.light(cx+x,ground-h,1,1,glow,threshold)
  }

  // The refuge floors and two-storey plant rooms form three dark bands.
  // A 4.17 m office rhythm alternates two and three rows on this grid.
  const levels=Array.from({length:94},(_,i)=>px(387.6-i*4.17))
  const belts=[67,55,33].map(f=>levels[88-f])
  const paired=px(12), seam=px(5), module=px(5)
  let step=steps.length, storey=0
  for(let h=roof;h>0;h--) {
    while(step>0 && h<steps[step-1]) step--
    while(storey<levels.length-1 && h<levels[storey]) storey++
    const w=widths[step], left=-floor(w/2),right=left+w-1
    const sill=h===levels[storey]
    const belt=belts.find(v=>h<=v && h>v-px(3*4.17))
    const crown=h>offices
    const shoulder=steps.includes(h+1)
    for(let i=left;i<=right;i++) {
      const t=(i-left)/(w-1), dist=min(i-left,right-i)
      const fin=abs(i)===paired
      const rib=abs(i)%module===0
      const stack=floor((i+px(base/2))/module)
      const bank=Math.imul(137*stack+storey,0x45d9f3b)
      const key=(Math.imul(bank^(bank>>>16),0x45d9f3b)>>>17)&127
      // Neighbouring glazing bays reflect strips of open sky, clouds and
      // the darker skyline. A bright corner turns into the cooler return.
      let shade=t<.09?2:t<.19?4:t<.34?6:t<.57?4:t<.71?3:t<.91?2:1
      if(i>-paired && i<seam && h>offices*.36) shade++
      if(abs(i-seam*sin(h/px(45))+seam)<px(4)) shade++
      if(abs(h-px(337)+i*.46)<px(8) || abs(h-px(213)-i*.33)<px(6)) shade++
      if(h<px(82)+px(17)*sin(stack*2)) shade--
      if(rib) shade+=2
      if(sill) shade--
      if(key<13 && !rib) shade--
      let c=pane[max(0,min(8,shade))], glow, onset=.36
      if(!sill && !rib && key<52) {
        glow=suite[(key+stack)%suite.length]
        onset=.18+.078*(key%8)
      }
      if(fin) {
        c=pane[i<0?(sill?6:8):(sill?4:6)]
        glow=i<0?'457995':'285474'
      }
      if(belt) {
        const k=belt-h, trim=k===0 || k===px(3*4.17)-1
        c=trim ? pane[t<.72?5:3] : pane[(rib?1:0)+(k%2?0:1)]
        glow=trim ? (k===0?'88cbea':'326a9d') : undefined
        if(k===px(4.17) && key<36 && !rib) glow='ffe7aa'
      }
      if(dist===1) c=pane[i<0?6:4]
      if(dist===0) {
        c=pane[i<0?8:1]
        glow=i<0?'619bc5':'295779'
      }
      if(shoulder && dist<px(4)) {
        c=pane[8]
        glow='b0eaff'
        onset=.19
      }
      if(crown) {
        // A darker grille between the finials preserves the scalloped rim.
        // Only the centre of the roof reaches the highest steel platform.
        if(h>roof-round(px(9)*abs(t-.5)*2)) continue
        c=pane[rib?5:h%2?2:3]
        glow=rib?'658fab':'254e7c'
        onset=.21
      }
      ink(i,h,c,glow,onset)
    }
  }

  // Pairs of progressively shorter silver fins flank the central blade.
  // Each panel glows along its folded edge. Leave sky in the slots above
  // the roof, with each fin rooted directly in the glass wall below.
  for(const [offset,height,foot,width] of [
    [19,393,375,3.3],[15,400,381,3.6],[10,407,384,4],
    [5,410,387,4],[0,412,389,5]
  ]) {
    for(const dir of offset?[-1,1]:[1]) {
      const x=dir*px(offset), tip=min(H,px(height)), bottom=px(foot)
      for(let h=bottom;h<=tip;h++) {
        const f=(h-bottom)/(tip-bottom)
        const n=max(1,round(px(width)*min(1,(1-f)*4+.4)))
        for(let j=0;j<n;j++) {
          const a=x+j-floor(n/2)+(dir>0 && offset && n%2===0?1:0)
          const face=j===0, bright=face || h===tip
          const c=bright?pane[f<.19?7:9]:pane[dir<0?5:3]
          const lamp=bright?(f<.23?'8ccee6':'efffff'):(f<.36?'467199':'86cae5')
          ink(a,h,c,lamp,.13+abs(offset)*.004)
        }
      }
    }
  }
}
