'use strict'

// Same generators as the game, isolated against a common elevation grid.
// Verify the raster extents before building the comparison plate.
const {Pixels,png}=require('./paint.cjs')
const {feet}=require('./midtown-scale.cjs')
const assert=require('node:assert/strict')
const path=require('node:path')
const width=336, street=314, scale=3
const plate=new Pixels(width,340)
const y=ft=>street-feet(ft)
const navy='122439', cyan='74d3eb', white='edf9fa', rule='58819b'
plate.r(0,0,width,340,navy)
plate.r(0,20,width,street-20,'adcddd')
for(let ft=0;ft<=1500;ft+=100) {
  const v=y(ft)
  plate.r(0,v,width,1,ft%500?'a6c7d8':'99bbcd')
  for(const x of [0,width-4]) plate.r(x,v,4,1,rule)
}

const {letter,enlarge}=require('./elevation.cjs')
const label=(...args)=>letter(plate,...args)
function guide(l,r,v) {
  for(let i=l;i<r;i+=3) plate.r(i,v,2,1,rule)
}
function tag(x,v,s) {
  const w=s.length*4+7
  plate.r(x,v-5,w,11,navy)
  label(x+4,v-2,s,white)
}
label(12,8,'NEW YORK / MIDTOWN',white)
label(245,8,'PIXEL SCALE / 3X',cyan)
const left=103, right=232
guide(44,left,y(1454))
guide(44,left,y(1250))
guide(44,right,y(1050))
guide(right,width-43,y(1046))
guide(right,width-43,y(783))
for(const ft of [1454,1250,1050]) tag(10,y(ft),ft+' FT')
tag(291,y(1046),'1046 FT')
tag(291,y(783),'783 FT')
for(const [file,x,height,shaft,name] of [
  ['empire-state',left,1454,135,'EMPIRE STATE BUILDING'],
  ['chrysler',right,1046.4,107.5,'CHRYSLER BUILDING']
]) {
  const tower=new Pixels(width,street)
  require('./'+file+'.cjs')(tower,x,street)
  const tip=Math.floor(tower.base.findIndex(Boolean)/width)
  assert.equal(tip,y(height))
  assert(!tower.mask.some((light,i)=>light&&!tower.base[i]))
  const row=y(500)*width
  const face=tower.base.slice(row,row+width)
  const l=face.findIndex(Boolean), w=face.filter(Boolean).length
  assert.equal(w,feet(shaft))
  console.log(name,street-tip,'px tall,',w,'px shaft')
  for(let i=0;i<tower.base.length;i++) if(tower.base[i]) plate.base[i]=tower.base[i]
  const v=y(500)
  for(const end of [l-3,l+w+2]) plate.r(end,v-3,1,7,navy)
  if(x===left) { guide(36,l-3,v); tag(10,v,w+' PX') }
  else { guide(l+w+3,295,v); tag(299,v,w+' PX') }
  label(x-2*name.length,325,name,white)
}
assert.equal(y(1046.4)-y(1050),1,'Insufficient precision to separate spire and deck')
const out=enlarge(plate,scale)
png(path.join(__dirname,'../../docs/scenery-midtown.png'),[out])
