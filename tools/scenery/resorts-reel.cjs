'use strict'

// One frame holds both screens, side by side, so a dropped frame or a
// change in game speed cannot let the two sides drift out of step.
const {Pixels}=require('./paint.cjs')
const shows=[require('./resorts-fan.cjs'),require('./resorts-koi.cjs'),require('./resorts-fireworks.cjs')]
module.exports=function reel() {
  const w=121,h=90,columns=20,frames=120
  const p=new Pixels(columns*w,shows.length*frames/columns*h)
  const panel=new Pixels(w,h)
  for(let f=0;f<shows.length*frames;f++) {
    panel.base.fill(0)
    shows[Math.floor(f/frames)](panel,(f%frames)/frames)
    const offset=Math.floor(f/columns)*h*p.width+(f%columns)*w
    for(let y=0;y<h;y++) {
      const row=panel.base.subarray(w*y,w*(y+1))
      if(row.some((v,x)=>(x>=102||y<88)&&v>>>24!==255)) throw Error('Unpainted LED in frame '+f)
      p.base.set(row,offset+y*p.width)
    }
  }
  return p
}
