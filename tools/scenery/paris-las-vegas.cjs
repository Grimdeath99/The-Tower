'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Original 34-storey Paris hotel seen across the Strip. The nearest wing
// projects towards the viewer, with two recessed wings behind the pavilion.
module.exports=function parisLasVegas(p,cx,ground=320) {
  const {round,floor,max}=Math
  const h=ft(368),top=ground-h
  const stone='eac7a4',sun='fff1cc',tan='c99b84',shade='956f6d',ink='28243e'
  const gold='ffca62',pearl='fff2bb',amber='e99743',blush='cd7048'
  const slate='22365b',blue='345782',sky='668bb1',night='304585'
  const glass=['393149','524556','66555e','826e72','a78f88']
  const lamps=['a8c6f1','edb477','ffd389','ffeac0','ffbd64']
  const bar=(i,y,w,n,c,g,t=.34)=>{
    p.r(cx+i,top+y,w,n,c)
    if(g) p.light(cx+i,top+y,w,n,g,t)
  }
  const dot=(i,y,c,g)=>bar(i,y,1,1,c,g)
  function cornice(x,y,w) {
    bar(x,y,w,1,sun,pearl)
    bar(x,y+1,w,1,tan,blush)
    for(let i=1;i<w-1;i+=3) dot(x+i,y+1,stone,gold)
    bar(x,y+2,w,1,shade,'754042')
  }

  // Steep blue slate roofs, zinc ridges and small arched dormers.
  function mansard(x,y,w,n,name=false) {
    for(let j=0;j<n;j++) {
      const step=round(4*(1-j/(n-1))**2),u=x+step,b=w-2*step
      bar(u,y+j,b,1,j===0?sky:j%3?slate:blue,j===0?'7b99df':'1b2b61')
      if(j>0) {
        bar(u,y+j,2,1,sky,'496bb5')
        bar(u+b-3,y+j,3,1,ink,'182047')
        dot(u+b-4,y+j,blue,night)
      }
    }
    if(name) {
      bar(x+4,y+2,w-8,8,ink,'1b2457')
      sign(p,cx+x+floor(w/2),top+y+3,'PARIS',sun,pearl)
      bar(x+5,y+9,w-10,1,tan,amber)
    } else {
      const count=max(1,floor((w-4)/8))
      for(let i=0;i<count;i++) {
        const u=x+floor((i+.5)*w/count)
        bar(u-2,y+n-4,5,4,stone,amber)
        bar(u-1,y+n-5,3,1,sun,pearl)
        bar(u-1,y+n-3,3,3,ink)
        bar(u,y+n-4,1,4,sky,'83b8f6')
      }
    }
    cornice(x,y+n,w)
  }

  // Paired recessed windows between light limestone piers. The cream
  // spandrels pick up warm uplight at dusk, even in the unoccupied rooms.
  function wing(x,y,w,n,floors,side=false,name=false) {
    const bottom=h-13,a=y+n+3
    bar(x,a,w,bottom-a,side?tan:stone,side?'a34d3a':'ca693b')
    for(let i=0;i<w-2;i+=6) {
      const u=x+i
      bar(u,a,1,bottom-a,side?stone:sun,side?amber:gold)
      bar(u+1,a,1,bottom-a,side?shade:tan,'8a4136')
      for(let f=0;f<floors;f++) {
        const v=a+round(f*(bottom-a)/floors),next=a+round((f+1)*(bottom-a)/floors)
        for(const z of [2,4]) {
          if(i+z>=w-1) continue
          const mix=((u+80)*613+z*541+f*113)^((u+80)*f*73+z*43)
          const k=mix%103,tone=(side?0:1)+(k%5<2?1:0)+(f<6?1:0)
          bar(u+z,v,1,max(1,next-v-1),glass[tone],k<25?lamps[k%5]:null,.24+k*.019)
        }
      }
    }
    bar(x+w-2,a,2,bottom-a,shade,'85403c')
    bar(x+w-2,a,1,bottom-a,sun,gold)
    for(const f of [3,floors-4]) {
      const v=a+round(f*(bottom-a)/floors)
      bar(x,v-1,w,1,side?stone:sun,side?amber:gold)
    }
    mansard(x,y,w,n,name)
  }
  wing(-61,21,121,7,24)
  wing(-66,16,19,10,24)
  wing(48,16,18,10,24)
  wing(-14,12,22,10,25,true)
  wing(-4,0,33,12,28,false,true)

  // The Strip-facing podium has arched galleries and a centre entrance
  // under a smaller mansard. Let the street-level stonework read at 1x.
  const deck=h-17
  bar(-67,deck,134,17,tan,'ae5333')
  cornice(-67,deck,134)
  for(let i=-66;i<64;i+=7) {
    bar(i,deck+3,1,14,sun,gold)
    bar(i+2,deck+6,4,11,ink)
    bar(i+3,deck+5,2,1,ink)
    bar(i+3,deck+6,2,10,blue,'4482c6')
    bar(i+2,deck+10,4,1,stone,amber)
    bar(i+1,deck+11,5,2,'a14349','e34347')
    bar(i+2,deck+13,4,1,shade,gold)
  }
  bar(-2,deck-1,29,18,stone,blush)
  mansard(-3,deck-8,31,7)
  for(let x=0;x<=24;x+=6) {
    bar(x-1,deck+3,3,14,shade,'763639')
    bar(x-1,deck+3,2,14,sun,pearl)
    bar(x-2,deck+3,5,1,tan,gold)
  }
  for(let i=-5;i<=5;i++) {
    const v=deck+10-round(Math.sqrt(25-i*i))
    bar(12+i,v-2,1,3,sun,gold)
    bar(12+i,v,1,h-v,ink)
    if(i%2===0) bar(12+i,v+2,1,h-v-2,blue,'764d8c')
  }
  bar(11,deck+2,3,3,stone,pearl)
  bar(3,h-6,19,2,'92364d','ce3b45')
  bar(2,h-4,21,1,sun,pearl)
}
