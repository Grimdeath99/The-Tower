'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Excalibur. Two 261 ft hotel towers seen obliquely from the castle court.
// Keep the castle roofs below the hotel parapets, even at their finials.
module.exports=function excalibur(p,cx,ground=320) {
  const {round,floor,max}=Math
  const top=ground-ft(261),h=ground-top
  const stone='eadabd',sun='fff4d6',shade='ac99a0',ink='553f57'
  const gold='ffca62',lamp='ffe5a7',amber='c06b35',slate='404876'
  const bar=(x,y,w,n,c,g,t=.34)=>{
    p.r(cx+x,top+y,w,n,c)
    if(g) p.light(cx+x,top+y,w,n,g,t)
  }

  // Comb-like parapets and paired lights in the vertical hotel bays.
  function wall(left,right,a,b,shadow) {
    for(let i=left;i<right;i++) {
      const col=i-left,y=round(a+(b-a)*col/(right-left))
      bar(i,y+2,1,h-y-2,shadow?'afa9b2':'ebdfcb')
      if(col%4<2) bar(i,y,1,2,shadow?'c0b9ba':sun,shadow?'7e6671':lamp)
      bar(i,y+2,1,1,shadow?'afa7b0':sun,shadow?'7e6671':'e4a77a')
      bar(i,y+4,1,1,shadow?'7f7990':'b7a89d','91584e')
      if(col%3===0) {
        bar(i,y+5,1,h-y-5,shadow?'c4bcbf':sun,shadow?'594555':'99615b')
        continue
      }
      for(let f=0;f<27;f++) {
        const j=y+5+round(f*(h-5)/27)
        if(j>=h-2) break
        const bay=floor(col/3),k=((27*bay+f*113+bay*f*19+left*left)^((bay+f)*31))%101
        bar(i,j,1,2,shadow?'4b516b':'7c7c8a',k<21?(k%3?lamp:'ffb976'):null,.34+k*.018)
        if(k>=21) bar(i,j+1,1,1,shadow?'777690':'9b9ba5')
      }
    }
  }
  function keep(x,y) {
    bar(x-4,y+2,9,h-y-2,shade)
    bar(x-3,y+2,6,h-y-2,stone,'9d5a48')
    bar(x-2,y+2,2,h-y-2,sun,'f5ba79')
    bar(x-5,y+2,11,3,stone,'db9160')
    bar(x-5,y+5,11,1,'987875','8f4340')
    for(let i=-5;i<=4;i+=3) bar(x+i,y,2,3,sun,lamp)
    for(let j=y+8;j<h-3;j+=6) {
      bar(x-2,j,1,3,ink)
      bar(x+1,j,1,3,ink)
    }
  }
  wall(-84,-47,6,1,true)
  wall(-47,-9,1,5,false)
  wall(-9,6,5,8,true)
  wall(6,47,5,1,false)
  wall(47,83,1,6,true)
  for(const [x,y] of [[-81,4],[-47,0],[-9,3],[7,4],[47,0],[80,4]]) keep(x,y)
  bar(-42,5,38,8,sun,'502541')
  bar(-42,13,38,1,'b09589','e4965b')
  sign(p,cx-24,top+7,'EXCALIBUR','a32438','ff5144')

  // Roof facets in shade, sunlight, ridge, and their coloured floodlights.
  const blue=['20285a','2152a1','5597d6','273db7','408bff','8ddfff']
  const red=['721e45','bf2139','ff5a49','a61141','ff2c38','ff9c62']
  const brass=['885031','daa33a','ffe581','b54926','ffab42','fff8a4']
  function turret(x,y,r,n,palette) {
    const [dark,body,edge,low,lit,shine]=palette,eave=y+n
    bar(x-r+1,eave,2*r-1,h-eave,'91778b','603352')
    bar(x-r+2,eave,r+1,h-eave,stone,'cf8253')
    bar(x-r+2,eave,max(1,r-3),h-eave,sun,'ffe0a2')
    for(let i=2-r;i<r-1;i+=3) bar(x+i,eave+3,1,4,ink,i===0?lamp:null)
    bar(x-r,eave,r*2+1,2,ink,'652949')
    bar(x-r,eave+1,r*2,1,stone,lamp)
    for(let j=0;j<n;j++) {
      const w=floor((r+.5)*j/n)
      bar(x-w,y+j,2*w+1,1,dark,low)
      bar(x-w,y+j,w+1,1,body,lit)
      if(w>1) bar(x-w+1,y+j,1,1,edge,shine)
      if(w>4) bar(x+2,y+j,1,1,body,lit)
    }
    bar(x,y-3,1,3,'b77b35',gold)
    bar(x+1,y-3,3,1,body,lit)
    bar(x,y-1,1,1,brass[2],lamp)
  }
  bar(-84,58,168,h-58,stone)
  for(const args of [[-65,36,6,17,red],[-44,30,7,22,blue],[-29,38,5,16,brass],
    [-13,25,7,21,red],[1,17,8,26,blue],[16,28,7,20,red],[32,33,6,16,blue],
    [50,29,6,19,red],[67,37,5,16,blue]]) turret(...args)
  for(const args of [[-77,45,5,15,blue],[-53,43,6,16,red],[-33,46,5,14,blue],
    [-20,39,7,18,red],[-7,36,5,16,brass],[6,33,6,19,red],[20,42,6,16,blue],
    [38,40,6,18,red],[59,45,5,14,blue],[77,42,5,16,red]]) turret(...args)

  // Battlement wall, pennants and recessed gate with lit portcullis.
  function curtain(left,right,y) {
    bar(left,y+2,right-left,h-y-2,'c7aa91','a15a44')
    for(let i=left;i<right-1;i+=4) bar(i,y,2,3,stone,lamp)
    bar(left,y+3,right-left,1,sun,gold)
    bar(left,y+4,right-left,1,shade,'6d334a')
    for(let i=left+2;i<right-2;i+=5) bar(i,y+6,1,3,ink,lamp)
  }
  curtain(-86,86,62)
  for(const [x,palette] of [[-68,brass],[-41,red],[-14,blue],[14,red],[45,blue],[69,brass]]) {
    turret(x,47,5,16,palette)
    bar(x-2,67,4,7,palette[1],palette[3])
    bar(x-1,68,2,2,gold,lamp)
  }
  curtain(-10,11,56)
  for(let i=0;i<3;i++) {
    const y=62+2*i,w=7-i
    bar(-w,y+2,w*2+1,h-y-2,[ink,gold,slate][i],[null,amber,null][i])
    bar(2-w,y,w*2-3,2,[ink,gold,slate][i],[null,lamp,null][i])
  }
  for(let i=-3;i<=3;i+=2) bar(i,69,1,5,'997460',gold)
  bar(-86,h-2,172,2,ink)
  for(let i=0;i<4;i++) bar(-5-2*i,h-4+i,11+4*i,1,i%2?stone:shade,i%2?lamp:null)
}
