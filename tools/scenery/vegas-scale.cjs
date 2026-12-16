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
// Horizontal anchors in the extended Las Vegas plate. The outer 32 pixels at
// each end are reserved for the shader's reflected background extension.
const plateWidth=2624
const strip={
  mandalay:115, luxor:237, excalibur:398, newYork:549, mgm:682, hollywood:810,
  cosmo:936, rio:1063, eiffel:1150, paris:1230, caesars:1377, guitar:1523,
  treasure:1644, venetian:1777, sphere:1843, wynn:1923, encore:1935,
  trump:2042, resorts:2187, fontainebleau:2357, sahara:2473, strat:2559
}
module.exports={ft,sign,strip,plateWidth}
