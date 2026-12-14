'use strict'

// View east into the bay. Axes are feet along the deck and above the water.
// Project the two parallel lines of steel separately so the tower portals
// and saddle caps remain legible at a three to seven pixel leg width.
const px=ft=>Math.round(ft*.13)
const half=2100, anchor=3225.41, center=1245
const roadway=ft=>266.87-48.63*(ft/anchor)**2
const cable=ft=>{
  const d=Math.abs(ft)
  if(d<=half) return 276+470*(d/half)**2
  // Backstay sag approximated by the square of the span ratio.
  const t=(d-half)/(anchor-half)
  return 746-511*t-4*34*t*(1-t)
}

function draw(p,water=320) {
  const x=ft=>center+px(ft), y=ft=>water-px(ft)
  const l=x(-anchor), r=x(anchor)
  const red='c63920', vermilion='e14c26', flame='ff8552', shadow='782632', dark='4f3240'
  const amber='ffbc68', beacon='ff4831'
  function stripe(u,v,w,h,body,light,t=.3) {
    p.r(u,v,w,h,body)
    if(light) p.light(u,v,w,h,light,t)
  }

  // Concrete pedestals. Only the offshore southern pier has an oval fender.
  for(const d of [-1,1]) {
    const u=x(d*half), head=y(44)
    p.r(u-11,head,23,water-head,'655463')
    p.r(u-10,head,14,water-head,'a08576')
    p.r(u-11,head,23,1,'d8b7a3')
    if(d===1) {
      p.oval(u,water-2,14,2,'423c4d')
      p.r(u-13,water-3,26,1,'ae9686')
      p.r(u-12,water-2,11,1,'86776e')
      stripe(u+11,water-3,1,1,'f3d9b6','ffe9ac')
    }
    // Four upper struts and the lower cross bracing are set behind the legs.
    for(const [alt,h] of [[716,21],[617,22],[507,30],[377,30],[237,22],[156,20],[76,18]]) {
      const v=y(alt)-Math.floor(px(h)/2)
      p.r(u-5,v,11,px(h),shadow)
      p.r(u-5,v,11,px(h)-1,red)
      stripe(u-5,v,11,1,flame,'fb6a2d')
    }
    for(const [a,b] of [[237,156],[156,76]]) for(const s of [-1,1])
      p.line(u-s*4,y(a),u+s*4,y(b),s===1?vermilion:shadow)
  }

  // Finer and cooler far-side rope. At the middle of the span the cables
  // pass barely above the road. Suspenders are located on 50-foot stations.
  for(const behind of [true,false]) {
    const off=behind?5:-5
    for(let ft=-3200;ft<=3200;ft+=50) {
      if(Math.abs(ft)===half) continue
      const u=x(ft)+off, a=y(cable(ft)), b=y(roadway(ft))
      if(b>a) p.r(u,a,1,b-a,behind?'78334862':'893532cc')
    }
    for(let i=l;i<=r;i++) {
      const ft=(i-center)/.13, v=y(cable(ft)), u=i+off
      if(behind) p.r(u,v,1,1,'8c30338f')
      else {
        p.r(u,v,1,1,'9e3029')
        stripe(u,v-1,1,1,'ec6237','e66834')
        if((i-center)%26===0) stripe(u,v-1,1,1,'ffd09b','ffd494')
      }
    }
  }

  // The rise from the towers to midspan is just under three pixels.
  // W-shaped panels of the stiffening truss are 25 feet wide and deep.
  for(let i=l;i<=r;i++) {
    const ft=(i-center)/.13, v=y(roadway(ft))
    const panel=Math.abs((Math.abs(ft)/25)%2-1)
    stripe(i,v,1,1,vermilion,'9c3e30')
    p.r(i,v+1,1,3,'662d3bd5')
    p.r(i,v+1+Math.round(2*panel),1,1,'ee643a')
    stripe(i,v+4,1,1,shadow,'83362d')
    if(Math.abs(ft/25-Math.round(ft/25))<.15) p.r(i,v+1,1,3,'bc3b2a')
  }
  for(let ft=-3150;ft<=3150;ft+=150) {
    const u=x(ft),v=y(roadway(ft))
    p.r(u,v-4,1,4,'753738')
    stripe(u-1,v-4,2,1,'ffe2a1','ffcf80')
  }

  // Stepped flutes, recessed steel webs, sunlit arrises and saddle hoods.
  for(const d of [-1,1]) {
    const u=x(d*half)
    for(const s of [-1,1]) {
      const a=u+s*5
      for(let v=y(734);v<y(44);v++) {
        const w=v<y(617)?3:v<y(507)?4:v<y(377)?5:v<y(237)?6:7
        const start=a-Math.floor(w/2)
        p.r(start,v,w,1,s===1?shadow:'9a3029')
        stripe(start,v,1,1,flame,v<y(237)?'ff692f':'e84c23')
        stripe(start+1,v,1,1,vermilion,'ac351d')
        if(w>=4) stripe(start+w-2,v,1,1,red,'cd421e')
        if(w>=6) stripe(start+3,v,1,1,'f16738','ba331d')
      }
      stripe(a-2,y(746),5,2,shadow,'a42c19')
      stripe(a-2,y(746),4,1,vermilion,'ff9652')
      stripe(a,y(746),2,1,'bc2e25',beacon,.94)
      for(const alt of [716,617,507,377,237,156,76]) {
        stripe(a-1,y(alt),2,1,'eb6238','ff9e44')
      }
    }
    stripe(u-2,y(237),5,1,'af3029',d===1?'78ffa4':'ff5656')
  }

  // Art Deco side pylons over the rock at Lime Point and Fort Point.
  for(const a of [l,r]) {
    const v=y(roadway(anchor))
    p.r(a-6,v-8,13,water-v+8,'723941')
    p.r(a-5,v-8,9,water-v+8,'ba583d')
    for(let i=-5;i<=5;i+=4) stripe(a+i,v-9,2,water-v+9,'de6d46','a0522b')
    stripe(a-6,v-9,13,1,'fb9455',amber)
    p.r(a-3,v-11,7,2,red)
    p.r(a-3,v+5,7,water-v-5,dark)
    stripe(a-6,v,13,2,vermilion,amber)
  }
}
module.exports={draw,px,half,anchor,center,roadway,cable}
