'use strict'

const {px}=require('./hong-kong-scale.cjs')

// West Kowloon. 484 m to the parapet, with a near-square 57 m office plate.
// Project two faces towards the harbour and cut back their shared corner.
module.exports=function icc(p,cx,ground=320) {
  const {sin,cos,round:R,floor,abs,max,min}=Math
  const top=ground-px(484), height=ground-top
  const face=px(57*Math.cos(Math.PI/9)), side=px(57*Math.sin(Math.PI/9))
  const left=-floor((face+side)/2), right=left+face+side-1, seam=left+face-1
  const glass='203452 274765 335879 46769a 5793b4 75aec6 91bfd1 b2d3db d9e8e7 f3f2de'.split(' ')
  const lights='ffcf91 ffe9bb b8deed c8f2ff 94c9eb ffe3bd'.split(' ')
  const line=(i,j,w,h,body,glow,phase=.28)=>{
    p.r(cx+i,top+j,w,h,body)
    if(glow) p.light(cx+i,top+j,w,h,glow,phase)
  }
  const lamp=(i,j,col,level=.32)=>p.light(cx+i,top+j,1,1,col,level)
  function key(i,j) {
    let a=Math.imul(i+43,1327217885)^Math.imul(j+71,1597334677)
    a=Math.imul(a^(a>>>13),2971215073)
    return (a^(a>>>16))>>>0
  }

  // The deep corner notches open out towards the top. Horizontal courses
  // of silver glass overlap, with a strip of reflected sky on each lip.
  const belt=[10,58,77,132,185,238]
  for(let j=0;j<height;j++) {
    const t=j/height, notch=R(5-3*t), roof=j<10
    const l=left+R((1-t)*2), r=right-R(1-t), h=seam-R((1-t)*2)
    const f=floor(j*108/height), band=f!==floor((j-1)*108/height)
    const plant=belt.some(y=>j===y||j===y+1)
    for(let i=l;i<=r;i++) {
      const col=floor((i-left)/3), k=key(col,f)
      const inset=i<l+notch-1||i>=r-1 || (i>=h-notch+2 && i<=h+1)
      const returnWall=i>h+1
      const u=(i-l)/(h-l)
      const sky=sin(u*6.3-t*4.1)+.67*cos(t*7.7+u*3)
      let tone=5+R(sky)+(band?1:0)
      if(u>.3+.16*t && u<.48+.16*t) tone++
      if(t>.73+.09*sin(u*7)+.021*(key(col,9)%5)) tone-=2
      if(j<58 && i%3===0) tone--
      if(returnWall) tone=2+(band?1:0)+(i>r-5?1:0)
      if(inset) tone=1+(band?1:0)+(i<h?1:0)
      if(i===l+notch-1||i===h-notch+1||i===r-2) tone=band?8:7
      if(i===l||i===r) tone=i===l?4:0
      if(plant) tone=(returnWall||inset?0:2)+(j%2)
      if(roof) tone=(inset?1:returnWall?3:6)+(i%2===0?1:0)
      line(i,j,1,1,glass[max(0,min(9,tone))])
      if(roof) {
        if(!inset) lamp(i,j,j===0?'ecfdff':i%2===0?'a2ddee':'5482a4')
      } else if(plant) {
        if(i===l+notch-1||i===h-notch+1) lamp(i,j,'87cbdc')
      } else if(!band&&!inset&&i%3!==0 && k%100<(j<58?28:21)) {
        lamp(i,j,lights[k%lights.length],.24+(k%52)*.01)
      }
      if(i===l+notch-1||i===h-notch+1) lamp(i,j,roof?'f5fffa':'5c9dcb')
      // A series of original wave motifs on the white facade LEDs.
      if(j>15 && j<height-34 && !inset) {
        const d=abs((j-14*sin(4.6*u+1.9*t)+90)%73-36)
        if(d<=2 || (band && (d<6 || abs(d-11)<1.6)))
          lamp(i,j,d<1?'ffffff':d<2?'d7f4ff':d<6?'96d4fb':'659ec1',.92)
      }
    }
  }
  for(const i of [left+2,seam-2,right-1]) lamp(i,0,'ff7160',.18)

  // Curved canopies meet the plaza. The long glazed atrium sweeps into
  // the station on the right, with a narrow illuminated sill at the base.
  for(const sign of [-1,1]) {
    const span=sign===1?px(44):px(19)
    for(let a=0;a<=span;a++) {
      const u=a/span, i=sign===1?right+a:left-a
      const j=height-6-R((sign===1?35:23)*(1-Math.pow(u,.34))**1.25)
      line(i,j,1,height-j,glass[(sign===1?2:4)+(a%3===1?1:0)])
      line(i,j,1,2,'bbd6d5','afe5ed')
      if(a%3===0) line(i,j+2,1,height-j-2,'709ca9','84b7cc')
    }
  }
  line(left,height-10,face,10,'315677')
  for(let i=left+1;i<seam;i+=3) line(i,height-9,1,9,'bcd4d2','ffda93')
  line(left,height-10,face,1,'c0dae1','ffefcf')
}
