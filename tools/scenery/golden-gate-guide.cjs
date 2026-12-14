'use strict'

// Reuse the in-game geometry on a bare elevation to check both axes.
const assert=require('node:assert/strict')
const path=require('node:path')
const {Pixels,png}=require('./paint.cjs')
const {letter,enlarge}=require('./elevation.cjs')
const {draw,px,half,anchor,center,roadway,cable}=require('./golden-gate.cjs')
const profile=require('../../Data/backgrounds.json').profiles.find(p=>p.id==='san-francisco')
const [first,last,deck]=profile.bridge
const water=160, span=new Pixels(2560,water)
draw(span,water)
assert.deepEqual([first,last,deck],[center-px(anchor),center+px(anchor),320-px(roadway(0))])
assert.equal(2*px(half),546)
assert.equal(px(anchor)-px(half),146)
assert.equal(px(cable(half))-px(cable(0)),61)
assert.equal(px(cable(half)),97)
assert(!span.mask.some((v,i)=>v&&!span.base[i]))
for(let u=first;u<=last;u++) {
  const ft=(u-center)/.13, rise=px(roadway(ft))
  const traffic=deck+Math.floor(.8069+6.3219*(ft/anchor)**2)
  assert.equal(320-rise,traffic)
  assert(span.base[(water-rise)*span.width+u],'Road gap at '+u)
  assert(px(cable(ft))>=rise,'Cable below deck')
}
for(const s of [-1,1]) for(const leg of [-5,5])
  for(let v=water-px(746);v<water;v++)
    assert(span.base[v*span.width+center+s*px(half)+leg],'Gap in tower')
console.log('Verified four legs, cable heights, deck continuity and all 839 road columns.')

const plate=new Pixels(950,193)
const navy='122439', cyan='74d3eb', white='edf9fa', rule='58819b'
plate.r(0,0,plate.width,plate.height,navy)
plate.r(0,24,950,water-24,'adcddd')
const label=(x,y,s,c)=>letter(plate,x,y,s,c,2)
label(14,7,'SAN FRANCISCO / GOLDEN GATE BRIDGE',white)
label(807,7,'PIXEL SCALE / 2X',cyan)
const mid=plate.width/2, north=mid-px(half), south=mid+px(half)
const start=mid-px(anchor), end=mid+px(anchor), top=water-px(746)
for(const [a,b,t] of [[start,north,'1125 FT'],[north,south,'4200 FT'],[south,end,'1125 FT']]) {
  const x=(a+b)/2
  plate.r(a,39,b-a,1,rule)
  plate.r(x-39,33,78,12,'adcddd')
  for(const u of [a,b]) {
    plate.r(u,35,1,9,navy)
    for(let v=46;v<(u===north||u===south?top:129);v+=3) plate.r(u,v,1,1,rule)
  }
  label(x-t.length*4,34,t,navy)
}
function measure(x,lo,hi) {
  plate.r(x,lo,1,hi-lo,rule)
  for(const v of [lo,hi]) plate.r(x-3,v,7,1,navy)
}
measure(24,top,water-1)
measure(mid,top,water-px(cable(0)))
for(let u=24;u<south;u+=4) plate.r(u,top,2,1,rule)
label(66,76,'746 FT',navy)
label(mid+11,77,'470 FT',navy)
label(mid+11,90,'CABLE SAG',navy)
for(let v=0;v<water;v++) for(let u=0;u<plate.width;u++) {
  const pixel=span.base[v*span.width+center-mid+u]
  if(pixel) {
    const k=v*plate.width+u
    plate.base[k]=pixel
  }
}
plate.r(0,water,plate.width,2,rule)
label(14,173,'MARIN / LIME POINT',cyan)
label(400,173,'MAIN SPAN / 546 PX',white)
label(763,173,'FORT POINT / CITY SIDE',cyan)
png(path.join(__dirname,'../../docs/scenery-golden-gate.png'),[enlarge(plate,2)])
