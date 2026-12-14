'use strict'

// Near headlands, side pylons and approach viaducts share the bridge plane.
// The far shore and the water behind the towers move independently.
const {center,anchor,px}=require('./golden-gate.cjs')
module.exports=function headlands(p,seed) {
  const {sin,cos,round:R,floor,min,max}=Math
  const north=center-px(anchor),south=center+px(anchor)
  const rand=()=>((seed=Math.imul(seed,1664525)+1013904223)>>>0)/4294967296
  function rock(profile) {
    for(let i=1;i<profile.length;i++) {
      const [x0,h0]=profile[i-1],[x1,h1]=profile[i]
      for(let x=x0;x<x1;x++) {
        const h=R(h0+(h1-h0)*(x-x0)/(x1-x0)+1.4*sin(x*.164)+rand()*1.5)
        const top=320-h
        const turf=max(1,R(h*(.16+.1*sin(x*.075)+.06*cos(x*.18))))
        for(let v=top;v<320;v++) {
          const u=x+v*.49, turn=sin(.047*u)+.65*cos(u*.14)+.51*sin(.32*u+.07*v)
          const light=turn+.6*rand()+.32*sin(x*.09+v*.19)
          const col=v<top+turf?['394f4a','657048','83924e','adac5d','cfb569']:
            ['374556','545458','716055','967253','be895a']
          const k=max(0,min(4,floor(1.75+light)))
          p.r(x,v,1,1,col[k])
        }
        if(h>12 && rand()<.17) {
          const r=1+R(rand()*3)
          p.oval(x,top,r,2,'304f49')
          p.oval(x-1,top-1,r-1,1,'62743f')
        }
        if(rand()<.4) p.r(x,317+floor(rand()*3),2+rand()*5,1,'434757')
        if(rand()<.22) p.r(x,319,1+rand()*5,1,'a2c6bb')
      }
    }
  }
  // Ochre chert, dry grass and dark pockets of coastal scrub. The shelf at
  // Lime Point runs right out under the north end of the suspension deck.
  rock([[0,29],[109,61],[250,47],[383,90],[470,79],[544,122],[603,91],
    [665,134],[713,111],[768,109],[810,82],[840,65],[872,39],[898,18],
    [932,8],[954,4],[967,2]])
  rock([[1641,2],[1657,10],[1681,8],[1701,13],[1713,19],[1745,35],
    [1804,60],[1936,71],[1990,36],[2090,46],[2120,29],[2210,39],[2379,28],[2560,32]])
  for(let i=0;i<38;i++) {
    const x=644+floor(rand()*171), v=281+floor(rand()*33)
    p.line(x,v,x+R(rand()*15),v-4,'745447')
  }
  function light(u,v,w,c='ffcc86') {
    p.r(u,v,w,1,'ffe2a0')
    p.light(u,v,w,1,c,.32)
  }
  // Small white fog station on the north point.
  p.r(935,309,20,7,'e1c8a9')
  p.r(948,309,7,7,'9e8980')
  p.r(934,308,22,2,'7e4235')
  p.r(938,307,14,1,'b95535')
  for(let i=937;i<954;i+=4) p.r(i,311,2,3,'434758')
  p.r(952,304,1,5,'586378')
  light(952,304,1)
  // The red brick walls of Fort Point are tucked under the 318-foot arch.
  const a=south+6, b=south+px(318)
  p.r(a,306,b-a,11,'854334')
  p.r(a,305,b-a,2,'c08762')
  p.r(a,315,b-a,2,'493840')
  for(let i=a+1;i<b-2;i+=4) for(let j=308;j<315;j+=3) {
    p.r(i,j,2,2,'412d33')
    if(rand()<.18) p.light(i,j,1,1,'ffa85f',.37)
  }
  p.r(a+12,301,3,5,'eee1c8')
  p.r(a+11,300,5,2,'433b4a')
  light(a+13,300,1)
  for(const [u,end] of [[north-102,north],[south,south+151]]) {
    for(let i=u;i<=end;i++) {
      const v=292+R(.025*(i>north?i-south:north-i))
      if(i>south && i<b) {
        const t=(i-south)/(b-south)
        const arch=v+6+R(13*(2*t-1)**2)
        p.r(i,arch,1,3,'842d28')
        p.r(i,arch,1,1,'ff6c38')
        if((i-south)%4===0) p.r(i,v+3,1,arch-v-3,'91352d')
      } else if((i-u)%21<4) p.r(i,v+3,1,320-v-3,'86412e')
      p.r(i,v,1,4,'682f37')
      p.r(i,v,1,1,'f26b3e')
      if(i%13===0) light(i,v,1)
    }
  }
  // South approach pylon and a dark grove on the lip of the Presidio.
  p.r(b,286,9,32,'873634')
  for(const u of [b,b+6]) p.r(u,285,3,32,'c35539')
  p.r(b-1,285,11,2,'f37445')
  for(let x=1736;x<1858;x+=4) {
    const v=320-min(56,32+R(.34*(x-1736)))
    p.r(x,v-6,2,11,'584844')
    p.oval(x,v-7,5,4,'223f40')
    p.oval(x-2,v-10,4,2,'405943')
  }
}
