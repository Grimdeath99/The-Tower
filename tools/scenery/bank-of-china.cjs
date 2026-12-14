'use strict'

// Bank of China Tower, Central. BOCHK gives 315 m for the glazed structure
// and 367.4 m to the tip. Pei Cobb Freed's square module is 52 m on a side.
const {px}=require('./hong-kong-scale.cjs')
module.exports=function bankOfChina(p,cx,ground=320) {
  const {min,max,abs,round:R,cos,sin,PI}=Math
  // Project the four corners of the square in a three-quarter harbour view.
  // Distances, including the antenna elevation, are always in metres.
  const side=52, yaw=21*PI/180
  const spread=side*(cos(yaw)+sin(yaw)), face=side*cos(yaw)
  const left=-spread/2, right=spread/2, seam=left+face, back=-seam
  const X=x=>cx-px(spread/2)+px(x-left)
  const Y=h=>ground-px(h)
  const stroke=px(1.3)
  const apex=315, tip=367.4
  const braces=[]
  const edge=(x,h,u,v)=>braces.push([x,h,u,v])
  const ink='243d5b',silver='daf2ee',ice='d3faff'

  // Facets are painted before the exposed aluminium braces so that glass
  // never punctures the illuminated diagonals at the junctions.
  const glass=['1b3657','244567','29577b','34678c','467b9e','5b94b0',
    '73abc3','92bfce','b1d6dd','d0e7e4']
  const dark=['111f3d','122849','16365a','16426c','19537d','2b71a3']
  const lamp=['cf9156','f0c17b','aed3eb','7ebae1','8bc3cd']
  const roof=Y(apex)
  const period=px(4.1)
  const split=X(seam)
  // Four prism shoulders step in the same 52 m rhythm as the diagonal bays.
  // Intermediate roof breaks and the offset of the second mast are estimated.
  const crown=apex-side, shoulder=crown-side, flank=shoulder-side
  const foot=flank-side*2.5
  const notch=crown-side/2
  const a=Y(crown),b=Y(shoulder),c=Y(flank),f=Y(foot),step=Y(notch)
  const l=X(left),r=X(right)-1,k=X(back)
  const lerp=(i,i0,i1,v,w)=>R(v+(i-i0)*(w-v)/(i1-i0))
  for(let y=roof;y<f;y++) {
    const start=y<a?lerp(y,roof,a,split,k):y<step?k:y<b?lerp(y,step,b,k,l):l
    const end=y<b?split:y<c?lerp(y,b,c,split,r):r
    for(let x=start;x<=end;x++) {
      const row=f-y
      const col=x-l
      const sideWall=x>split
      const bay=sideWall?(x-split)/(r-split):(x-l)/(split-l)
      const tier=(f-y)/px(side)
      const h=tier%1
      const fold=bay<min(h,1-h)?0:bay>max(h,1-h)?2:1
      const key=((row*157+col*71+row*col*19)%109+col*7)%113
      // The angled upper cut exposes brighter glass on the diagonal plane.
      let value=(sideWall?1:3)+[0,2,1][fold]
      if(y<b) value=x<k ? 6 : (x-k)/(split-k)<(y-a)/(b-a) ? 2 : 5
      if(y<a) value=x<split-(split-k)*.28?6:3
      if(y<c && sideWall) value+=2
      if(y>Y(71)) value--
      if(col%px(5.2)===0) value--
      if(row%period===0) value--
      if(bay>.16 && bay<.31 && !sideWall) value++
      if(key<6) value++
      if(y<b && y>=step && x<=k) value=4+(x===k?2:row%period)
      const tint=max(0,min(value,glass.length-1))
      p.r(x,y,stroke,stroke,glass[tint])
      if(row%period===0 && key<24 && col%px(6.7)!==0) {
        p.light(x,y,stroke,stroke,lamp[key%lamp.length],.26+key*.012)
      } else {
        p.light(x,y,stroke,stroke,dark[max(0,min(tint-(y>=b?3:2),5))],.36)
      }
    }
  }

  // The granite lobby and its dark colonnade sit below the main braces.
  p.r(l,f,px(spread),px(foot),'536775')
  p.r(l,f,px(face),px(foot),'908e89')
  for(let u=0;u<spread-4;u+=6.5) {
    const x=X(left+u+1)
    p.r(x,Y(23),px(4.2),px(23),'344d66')
    p.light(x,Y(20),px(3.2),px(17),'efbf86',.42)
  }
  p.r(l,Y(10),px(spread),px(2.3),'c0b49a')
  p.r(l,Y(3),px(spread),px(3),'6b7b87')

  // Assemble the large diamonds without horizontal outlines between storeys.
  // The narrow face loses its last two half-bays where the right prism ends.
  for(let i=0;i<3;i++) {
    const h=foot+i*side
    edge(left,h,seam,h+side)
    edge(seam,h,left,h+side)
    if(i<2) {
      edge(seam,h,right,h+side)
      edge(right,h,seam,h+side)
    }
  }
  const corner=foot+3*side
  edge(left,corner,seam,notch)
  edge(left,shoulder,seam,corner)
  edge(back,notch,seam,crown)
  edge(back,crown,seam,apex)
  edge(back,crown,seam,shoulder)
  edge(right,flank,seam,shoulder)
  edge(seam,foot+2*side,right,flank)
  edge(left,shoulder,back,notch)
  edge(back,notch,back,crown)
  edge(left,foot,left,shoulder)
  edge(seam,foot,seam,apex)
  edge(right,foot,right,flank)

  function path(coords,outline) {
    const [u,h,v,k]=coords
    const x0=min(r,X(u)),x1=min(r,X(v)),y0=Y(h),y1=Y(k)
    const n=max(abs(x1-x0),abs(y1-y0))
    for(let i=0;i<=n;i++) {
      const x=lerp(i,0,n,x0,x1),y=lerp(i,0,n,y0,y1)
      if(outline) {
        // Keep the outside corners within the 52 m square's projection.
        if(x<r && (x<split || y>=c)) p.r(x+stroke,y,stroke,stroke,ink)
      } else {
        const vertical=x1===x0
        p.r(x,y,stroke,stroke,vertical?'abcdd6':silver)
        p.light(x,y,stroke,stroke,vertical?'76caed':ice,.21)
      }
    }
  }
  for(const z of braces) path(z,true)
  for(const z of braces) path(z,false)

  // Two slim steel masts emerge through the final roof cut. The lower
  // mounting point is inset down the slope. Neither extends above 367.4 m.
  for(const [u,h] of [[seam-7,apex-12],[seam,apex]]) {
    const x=X(u),y=Y(h+tip-apex),e=Y(h)
    p.r(x,y,stroke,e-y,ink)
    p.light(x,y,stroke,e-y,'95d5ed',.33)
    const collar=Y(h+14)
    p.r(x-stroke,collar,stroke,e-collar,'d4e5e0')
    p.light(x-stroke,collar,stroke,e-collar,'8cbad3',.35)
    p.r(x,y,stroke,stroke,'ae585d')
    p.light(x,y,stroke,stroke,'ff746f',.09)
  }
}

