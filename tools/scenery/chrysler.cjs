'use strict'

const {feet}=require('./midtown-scale.cjs')

// Face parallel to Lexington Avenue. The broad face is 107 ft 6 in wide,
// with the long straight shaft continuing down to the auto ornament band.
module.exports = function chrysler(p,cx,ground=320) {
  const {round:R,abs,sqrt}=Math
  const y=ft=>ground-feet(ft)
  function bar(x,v,w,h,body,glow,t=.28) {
    p.r(cx+x,v,w,h,body)
    if(glow) p.light(cx+x,v,w,h,glow,t)
  }
  const dot=(x,v,body,glow)=>bar(x,v,1,1,body,glow)
  const ice='c6e8ff', ivory='fff9df', ink='344564'
  const lamps=['f9bf79','ffe4a3','ffe5b8','c5e1ed','ffdf92']
  const shaft=107.5, tip=y(1046.4)
  // Index the upper levels to the 71st-floor gallery. Intermediate
  // elevations are approximations based on the typical 10 ft 11 in pitch.
  const level=n=>783+(n-71)*(10+11/12)
  const eagle=y(level(61)), frieze=y(level(31))
  for(const [top,bottom,width] of [
    [17,1,200.2],[19,17,175],[24,19,155],[27,24,139],
    [31,27,117],[58,31,shaft],[61,58,100]
  ]) {
    const v=y(level(top)), end=bottom===1?ground:y(level(bottom))
    const w=feet(width), l=-Math.floor(w/2), h=end-v
    bar(l,v,w,h,'c9bdae')
    bar(l,v,1,h,'706d78')
    bar(l+w-1,v,1,h,'505873')
    for(let i=1;i<w-2;i+=3) {
      const centre=Math.abs(i-w/2)<4
      const x=l+i, tint=i>w-6
      bar(x,v,1,h,tint?'b0aaa1':centre?'fff0cd':'f0e2c5')
      bar(x+1,v,2,h,tint?'776f75':centre?'6e7581':'999c9b')
      for(let j=top;j>bottom;j--) {
        const a=y(level(j)), b=j===2?end:y(level(j-1))
        const k=(i*17+j*31+j*i*3+j*j*7)%107
        bar(x+1,a+1,2,b-a-1,tint?'354160':k<35?'6b7b89':'44546c',
          k<43?lamps[k%lamps.length]:null,.32+k*.009)
        if(k%7===1) dot(x+1,a+1,'99a8af')
      }
    }
    for(const x of [l+1,l+w-2]) bar(x,v,1,h,'e3d8c3')
    bar(l,v,w,1,'f6ebcf')
  }

  // Banded chevrons, wheels and two winged radiator caps on the podium.
  for(let i=-11;i<=11;i++) {
    bar(i,frieze,1,4,'5f5960')
    dot(i,frieze+abs(i%4-2)%3,'e1cba3')
  }
  for(let x=-8;x<=8;x+=4) {
    bar(x-1,frieze+1,3,2,'a4a9a9','acc6e4')
    dot(x,frieze+2,'464e68')
  }
  for(const d of [-1,1]) for(let i=0;i<5;i++) {
    const v=frieze-(i>>1)
    bar(d*(9+i),v,1,3,'495267')
    dot(d*(9+i),v,'f5eddb',ice)
  }

  // The structural spire extends into the crown. Only the length above
  // the 925-foot roof is exposed as a needle.
  const roof=y(925)
  bar(0,tip,1,roof-tip,'405878','cfe8ff')
  bar(-1,roof-7,1,9,'e4e6d9','fff8d8')
  dot(0,tip,'aa5758','ff855b')
  // Seven overlapping Nirosta arches. Trace each shell and cut triangular
  // windows into it before drawing the next one over its lower edge.
  const metal=['4a6385','7c94a7','b6cbce','e4e9de','fff1ce']
  const arches=[
    // Crest in feet, radius, rise and window axes in pixels
    [925,2,4,[0]], [898,3,4,[-1,1]], [870,4,5,[-2,2]],
    [842,5,6,[-3,0,3]], [814,7,7,[-4,0,4]],
    [785,8,7,[-6,-2,2,6]], [755,9,8,[-7,-4,0,4,7]]
  ]
  for(const [ft,r,rise,axes] of arches) {
    const arc=x=>y(ft)+R(rise*(1-sqrt(1-(x/r)**2)))
    for(let x=-r;x<=r;x++) {
      const v=arc(x), u=x/r
      const tone=u<-.8?1:u<-.55?3:u<-.15?4:u<.27?2:u<.52?3:1
      bar(x,v,1,eagle-v,metal[tone],'314a74')
      dot(x,v,'506683','6486ae')
      dot(x,v+1,'fff6dd',ivory)
      if(x) {
        const prev=arc(x-Math.sign(x))
        if(v-prev>1) bar(x,prev+2,1,v-prev,metal[3],ice)
      }
    }
    for(const x of axes) {
      const v=arc(x)+2
      const foot=x-(abs(x)>3?Math.sign(x):0)
      dot(x,v,ink,ivory)
      dot(x,v+1,'263d5a','122547')
      dot(foot,v+2,ink,'122547')
      if(r>=4) {
        dot(foot-1,v+2,'5e7891',ice)
        dot(foot+1,v+2,'51648a',ice)
      }
    }
  }
  // The first set of tall windows below the shell follows the lowest arc.
  for(let i=-6;i<=6;i+=3) {
    const v=y(755)+6+R(3*(i/6)**2)
    bar(i-1,v,2,eagle-v,'405372')
    bar(i-1,v,1,eagle-v,'a3aeb1','fae0aa')
    dot(i,v-1,'dde2d8',ivory)
  }
  bar(-9,eagle,19,1,'f6f1dc','f7e6bd')
  // Eagles sit outside the wall. Their steel beaks turn down at the tips.
  for(const d of [-1,1]) {
    for(let i=0;i<6;i++) {
      const x=(7+i)*d,v=eagle-1-R(i*.5)
      bar(x,v,1,4-(i>>1),'354866')
      dot(x,v+1,'8c9fae','6993bf')
      dot(x,v,'fff1d2',ivory)
    }
    dot(11*d,eagle-2,'25334f')
    dot(13*d,eagle-3,'42587a',ice)
    dot(13*d,eagle-2,'405879')
  }
}
