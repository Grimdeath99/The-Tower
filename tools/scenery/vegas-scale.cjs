'use strict'

// A common orthographic grid, rounded at absolute elevations rather than
// cumulatively for each storey. Project visible wing lengths before rounding.
const ft=feet=>Math.round(feet*.30)
const {letter}=require('./elevation.cjs')

// Mark only the strokes in the light atlas so the sign can sit on any facade.
function sign(p,cx,y,text,body,glow) {
  letter({ r(x,v,w,h,c) {
    p.r(x,v,w,h,c)
    if(glow) p.light(x,v,w,h,glow,.26)
  } },Math.round(cx-text.length*2+1),Math.round(y),text,body)
}
module.exports={ft,sign}
