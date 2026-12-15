'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// East face of the 30-floor black glass pyramid. Preserve the actual base
// and rise, including the small cap from which the shader projects the beam.
module.exports=function luxor(p,cx,ground=320) {
  const {round,floor,abs,max,min}=Math
  const h=ft(350), w=ft(646), top=ground-h
  const stone='d69968',sun='ffe5a2',shade='8d5046',sky='216186',ink='302c48'
  const gold='ffb451',pearl='fff1b3'
  const glass='11162b 191f37 212a45 26354e 344961 475a77 596883 737e96 879ab1'.split(' ')
  const panes='e4af78 7188bd c2cff0 84739b f8d595'.split(' ')
  const bar=(i,y,a,b,c,light,t=.34)=>{
    p.r(cx+i,y,a,b,c)
    if(light) p.light(cx+i,y,a,b,light,t)
  }
  const dot=(i,y,c,g,t)=>bar(i,y,1,1,c,g,t)

  // Directional reflections and the dark image of the far ridgeline break
  // up the courses of curtain glass. The faint ribs converge on the beam.
  for(let j=0;j<h;j++) {
    const y=top+j,n=max(1,round(w*j/(h-1))),l=-floor(n/2),r=l+n-1
    const row=floor(30*j/h),sill=row!==floor(30*(j-1)/h)
    const edge=round(j*.53)
    for(let i=l;i<=r;i++) {
      const u=i+j*.35, col=floor((i+100)/4)
      const k=((col*107+row*193+col*row*71)^((row+col)*11))%113
      let a=i>edge?1:3
      if(i<edge && u<2 && u>-25) a++
      if(i<edge && abs(u-19)<3) a++
      if(j>66+abs(i%18)*.55+12*Math.sin(i*.048)) a--
      if(sill) a++
      if(i%4===0) a--
      if(k<9 && i%4!==0) a++
      if(i===edge) a=5
      const glow=j>8 && !sill && i%4!==0 && k<16 && i<edge && row%5!==0
      dot(i,y,glass[max(0,min(a,8))],glow?panes[k%5]:null,.3+k*.026)
    }
    // Warm lamps at the corners with a soft blue return in the glass.
    if(n>4) {
      dot(l+1,y,'303956','635376')
      dot(r-1,y,'161829','573c59')
    }
    dot(l,y,'8b8693',j%3?'e89e62':pearl)
    dot(r,y,'594452',j%3?'c16b40':gold)
  }
  bar(-2,top+2,5,1,'536783','79a6e2')
  bar(-1,top,3,2,'e6f5f4','f7ffff')

  // Recessed portico, two battered sandstone pylons and bronze doorways.
  bar(-52,ground-13,104,13,shade,'8e4942')
  for(let i=-49;i<=48;i+=4) {
    bar(i,ground-12,3,12,ink)
    bar(i,ground-11,1,10,'d5a676',gold)
    bar(i+1,ground-10,1,4,sky,'658bae')
  }
  for(const s of [-1,1]) {
    const u=s*35
    for(let v=0;v<17;v++) {
      const d=9+floor(v/6)
      bar(u-d,ground-17+v,2*d+1,1,v%3?stone:'b97555',v%3?'b1673e':'905141')
      bar(u+d-2,ground-17+v,3,1,shade,'683c3c')
    }
    bar(u-10,ground-18,21,2,sun,gold)
    bar(u-9,ground-16,19,1,sky,'3191b6')
    for(let d=-6;d<7;d+=3) bar(u+d,ground-14,1,6,'966146','e98b45')
  }
  bar(-26,ground-14,53,1,sun,pearl)
  bar(-26,ground-13,53,1,sky,'3283bb')

  // The head, striped nemes and projecting paws of the 110-foot sphinx.
  const face=ground-ft(110)
  const bands=[5,7,8,9,10,10,10,9,9,8,8,7,7,7,7,8,8,9,9,10]
  for(let y=0;y<bands.length;y++) {
    const d=bands[y]
    bar(-d,face+y,2*d+1,1,y%2?sky:stone,y%2?'236094':gold)
    dot(-d,face+y,sun,pearl)
    dot(d,face+y,shade,'955942')
  }
  bar(-2,face+1,5,5,'b57642','f6b548')
  bar(-1,face,3,3,sun,pearl)
  bar(-5,face+5,11,8,'e8ac73','ecab66')
  bar(-4,face+13,9,2,stone,gold)
  bar(-3,face+15,7,1,shade,'d1834c')
  bar(3,face+5,2,8,'b87b56','b96f40')
  for(const i of [-4,2]) {
    bar(i,face+7,3,1,shade,'8a493b')
    bar(i,face+8,3,1,sun,pearl)
    bar(i,face+9,3,1,ink)
  }
  bar(0,face+8,1,3,sun,pearl)
  bar(-1,face+11,3,1,shade,'bd6c45')
  bar(-2,face+13,5,1,'994d3f','974337')
  bar(-2,face+16,5,5,sky,'1b5686')
  for(let y=17;y<=21;y+=2) bar(-1,face+y,3,1,sun,gold)
  for(const s of [-1,1]) {
    const u=s*10
    bar(u-4,face+20,9,12,stone,'cb7947')
    bar(u-4,face+20,9,1,sun,gold)
    bar(u+2,face+21,3,9,shade,'955843')
    bar(u-6,face+25,13,6,'f0bd83','e9974b')
    for(let i=-4;i<=4;i+=3) bar(u+i,face+28,1,3,shade,'b16843')
  }
  bar(-6,face+22,13,11,ink)
  bar(-6,face+22,13,1,sun,pearl)
  for(let i=-4;i<=4;i+=2) bar(i,face+24,1,7,sky,i%4?'63aced':'abd6f3')

  // The illuminated roadside obelisk carries its name vertically.
  const ob=ground-ft(140),x=-58
  for(let y=0;y<ground-ob;y++) {
    const d=y<5?floor(y/2):y<27?3:4
    bar(x-d,ob+y,2*d+1,1,y<5?sun:stone,y<5?pearl:'ac683e')
    bar(x+d,ob+y,1,1,shade,'995135')
    dot(x-d,ob+y,sun,gold)
  }
  bar(x-2,ob+5,5,31,'4b3847','743443')
  for(const [j,c] of [...'LUXOR'].entries()) sign(p,cx+x,ob+6+j*6,c,sun,'fff18a')
  bar(x-6,ground-5,13,5,shade,'9b5743')
  bar(x-6,ground-5,13,1,sun,gold)
}
