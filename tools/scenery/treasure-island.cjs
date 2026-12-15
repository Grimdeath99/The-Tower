'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Treasure Island, 368 ft. The two visible arms of the Y frame Sirens' Cove.
// Draw the horizontal ribbons of glass at their projected bay positions.
module.exports=function treasureIsland(p,cx,ground=320) {
  const {round,floor,min,max}=Math
  const top=ground-ft(368),h=ground-top
  const cream='fff1cc',sand='efc887',bronze='a16048',ink='382c40'
  const gold='ffca62',lamp='ffe5a7',amber='da742d'
  const glass='503048 664152 805250 9a5c4d b17051 c58555 d69d68 eebc7a'.split(' ')
  const lights='ffb85d fff1b9 f9d49b e9aa87 d8e5e3'.split(' ')
  const bar=(x,y,w,n,c,g,t=.34)=>{
    p.r(cx+x,top+y,w,n,c)
    if(g) p.light(cx+x,top+y,w,n,g,t)
  }
  const line=(x,y,u,v,c)=>p.line(cx+x,top+y,cx+u,top+v,c)

  function wing(left,right,inner,outer,shade) {
    for(let i=left;i<right;i++) {
      const col=i-left,bay=floor(col/3),t=col/(right-left-1)
      const y=round((i<0?outer:inner)+(i<0?1:-1)*t*(inner-outer))
      bar(i,y,1,h-y,bronze)
      bar(i,y,1,1,cream,lamp)
      bar(i,y+1,1,1,'c39061',amber)
      bar(i,y+2,1,2,sand,gold)
      bar(i,y+4,1,2,cream,'f9aa4a')
      for(let f=0;f<34;f++) {
        const a=y+6+round(f*(h-6)/36),b=y+6+round((f+1)*(h-6)/36)
        if(b>h) break
        const k=((f*131+bay*83+bay*f*19+left*left)^((bay+f)*37))%101
        const streak=(col+floor(f/2))%37
        let tone=shade-(col%3===0?1:0)-(f>20?1:0)+(k%8===0?1:0)
        if(streak<9) tone++
        if(streak<4) tone++
        if(k>91 || col<2) tone--
        const lit=col%3!==0 && k<22
        bar(i,a,1,b-a-1,glass[max(0,min(7,tone))],lit?lights[k%5]:null,.36+.019*k)
        bar(i,b-1,1,1,shade>=3?'f5ce94':'d2a06f',shade>=3?'8c4324':'62312a')
      }
    }
  }
  wing(-68,-7,7,2,4)
  wing(7,68,7,2,2)
  // Recessed core and the buff end caps with illuminated cornices.
  function cap(x,y,w) {
    bar(x,y+2,w,h-y-2,'ab755c','77372c')
    bar(x+1,y+1,w-2,h-y-1,sand,'c7622a')
    bar(x+2,y,w-4,h-y,cream,'ffa743')
    bar(x+3,y+8,w-6,h-y-8,'c28551','b94a21')
    bar(x+3,y+8,1,h-y-8,bronze)
    for(let j=y+9;j<h;j+=3) bar(x+4,j,w-7,1,'e7b471','f98929')
    bar(x+1,y+5,w-2,1,bronze,'bd5725')
    bar(x,y+6,w,2,sand,gold)
    bar(x,y+6,w,1,cream,lamp)
  }
  cap(-76,1,10)
  cap(66,1,10)
  cap(-7,4,14)
  bar(-31,5,62,7,cream,'532235')
  bar(-31,12,62,1,bronze,gold)
  bar(-14,3,28,2,sand,'fd982e')
  bar(-10,2,20,2,cream,lamp)
  bar(-6,0,12,2,cream,gold)
  sign(p,cx-1,top+6,'TREASURE ISLAND','ba2631','ff392b')

  // Low waterfront shops, sunlit plaster, clay tiles and arcades.
  const plaster=['e5b081','bd7c5a','ffa96c','e9c69d']
  for(let i=0;i<10;i++) {
    const x=-75+15*i,y=86+(i*7)%9
    bar(x,y,15,h-y,plaster[i%4],'83402d')
    bar(x,y,15,2,'813b39')
    bar(x+1,y-2,13,2,'b85b39','b4521c')
    bar(x+3,y-3,9,1,'ed9651',gold)
    for(let j=2;j<14;j+=4) {
      bar(x+j,y+3,2,4,ink,j%3?lamp:null)
      bar(x+j-1,y+7,4,1,bronze)
      bar(x+j-1,y+10,3,h-y-10,ink)
      bar(x+j,y+10,1,4,cream,amber)
    }
  }
  // Rocks and tropical foliage along the waterline.
  for(let i=0;i<45;i++) {
    const x=-73+round(i*146/44),y=100-((i*37)%7)
    const rock=['78505a','604155','946051','bb7f54'][i%4]
    bar(x-2,y,5,h-y,rock)
    bar(x-1,y-1,3,1,'e6a56a',amber)
  }
  function palm(x,y,lean) {
    line(x-lean,103,x,y,'6f3f42')
    line(x-lean+1,103,x+1,y,'b07445')
    for(const dir of [-1,1]) {
      for(let j=0;j<3;j++) {
        const r=4+j*2,u=x+dir*r,v=y-6+j*4
        line(x,y,u-dir*2,v,'185458')
        line(x,y+1,u-dir*2,v+1,'18384a')
        line(u-dir*2,v,u,v+3,'185458')
        line(x,y-1,u-dir*2,v-1,'5b904f')
      }
    }
    bar(x-1,y,3,1,bronze,amber)
  }
  for(const [x,y,d] of [[-67,83,-4],[-54,90,3],[-44,79,-3],[-34,86,3],
    [23,83,-3],[35,92,3],[57,82,2],[67,87,-3]]) palm(x,y,d)
  // Scarlet TI roadside pylon.
  bar(35,83,4,20,ink)
  bar(36,83,1,19,sand,gold)
  bar(28,71,18,19,ink)
  bar(29,72,16,17,'a31b39','b71026')
  bar(30,73,14,15,'cf2135','e8222e')
  bar(31,76,8,2,cream,lamp)
  bar(34,78,2,8,cream,lamp)
  bar(40,79,2,7,cream,lamp)
  bar(40,75,2,2,cream,lamp)

  bar(-76,104,152,6,'164b60','0d3659')
  bar(-74,105,148,3,'238793','007193')
  for(let i=0;i<54;i++) {
    const x=-74+(i*61)%142,y=105+(i*13)%5
    bar(x,y,2+i%4,1,i%3?'51bbad':'1a697c',i%5?'2b929d':gold)
  }
  // Galleon, bowsprit, furled canvas and rigging silhouetted against the hotel.
  const deck=97
  line(-33,deck,-45,90,ink)
  line(-43,91,-22,73,ink)
  line(-35,deck,-6,61,ink)
  line(-6,61,12,72,ink)
  line(12,72,23,95,ink)
  for(const [x,y,n] of [[-22,72,2],[-6,61,3],[12,73,2]]) {
    line(x-8,deck,x,y+5,ink)
    line(x+8,deck,x,y+5,ink)
    bar(x-1,y,2,deck-y,ink)
    bar(x,y,1,deck-y,'ba8758')
    bar(x+1,y,6,4,ink)
    bar(x+6,y+1,2,2,ink)
    bar(x+2,y+1,2,2,cream,lamp)
    for(let j=0;j<n;j++) {
      const r=4+2*j,v=y+6+8*j
      bar(x-r,v,2*r+1,1,ink)
      bar(x-r+1,v+1,2*r-1,1,cream,lamp)
      bar(x-r+2,v+2,2*r-3,1,'c68a59','9e4929')
    }
  }
  bar(8,92,13,7,ink)
  bar(8,92,13,1,sand,gold)
  for(let x=10;x<21;x+=3) bar(x,94,2,2,cream,lamp)
  for(let j=0;j<9;j++) {
    const x=-37+floor(1.7*j)
    bar(x,deck+j,21-x-floor(j/2),1,j%3===0?bronze:ink,j%3===0?amber:null)
  }
  for(let x=-28;x<19;x+=4) bar(x,101,2,1,gold,lamp)
}
