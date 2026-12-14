'use strict'

// Reuse the game's actual sprites, with no foreshortening or foreground.
const assert=require('node:assert/strict')
const path=require('node:path')
const {Pixels,png}=require('./paint.cjs')
const {px}=require('./hong-kong-scale.cjs')
const {letter,enlarge}=require('./elevation.cjs')
const width=500,ground=328
const navy='122439', cyan='74d3eb', white='edf9fa', rule='58819b'
const plate=new Pixels(width,ground+30)
plate.r(0,0,width,plate.height,navy)
letter(plate,12,8,'HONG KONG / VICTORIA HARBOUR',white)
letter(plate,389,8,'60 PIXELS / 100 M    3X',cyan)
plate.r(0,21,width,ground-21,'adcddd')
for(let m=0;m<=500;m+=50) {
  const v=ground-px(m)
  plate.r(0,v,width,1,m%100?'a6c7d8':'95bacc')
  if(m%100===0 && m>0) {
    letter(plate,5,v-2,m+'',rule)
    letter(plate,width-16,v-2,m+'',rule)
  }
}
function centre(x,v,s,c) { letter(plate,x-2*s.length,v,s,c) }
const far=new Pixels(2560,320), mid=new Pixels(2560,320)
const {seed}=require('../../Data/backgrounds.json').profiles.find(p=>p.id==='hong-kong')
require('./city.cjs')('hong-kong',far,mid,seed)
const skyline=[
  ['central-plaza','CENTRAL PLAZA',373.9,37,979],
  ['bank-of-china','BANK OF CHINA TOWER',367.4,40,1121],
  ['two-ifc','TWO IFC',412,34,1343],
  ['icc','INTERNATIONAL COMMERCE CENTRE',484,43,1624]
]
for(const [i,[file,name,height,breadth,worldX]] of skyline.entries()) {
  const tower=new Pixels(width,ground), cx=70+120*i
  require('./'+file+'.cjs')(tower,cx,ground)
  const tip=Math.floor(tower.base.findIndex(Boolean)/width)
  assert.equal(ground-tip,px(height))
  assert(!tower.mask.some((light,j)=>light&&!tower.base[j]))
  const row=width*(ground-px(150))
  assert.equal(tower.base.slice(row,row+width).filter(Boolean).length,breadth)
  // Require every pixel above the podium district, including the crowns,
  // to survive compositing on the game's middle layer.
  for(let v=tip;v<=ground-px(150);v++) {
    for(let x=cx-25;x<=cx+25;x++) {
      const k=v*width+x
      if(!tower.base[k]) continue
      const dest=(v-ground+mid.height)*mid.width+worldX+x-cx
      assert.equal(mid.base[dest],tower.base[k],name+' facade obscured')
      assert.equal(mid.mask[dest],tower.mask[k],name+' light obscured')
    }
  }
  console.log(name,ground-tip,'px tall,',breadth,'px at 150 m')
  for(let k=0;k<tower.base.length;k++) if(tower.base[k]) plate.base[k]=tower.base[k]
  const text=height+' M'
  const half=2*text.length+4
  plate.r(cx-half,tip-15,half*2-1,11,navy)
  centre(cx,tip-12,text,white)
  for(let x=cx-35;x<=cx+35;x+=3) if(!tower.base[tip*width+x]) plate.r(x,tip,1,1,rule)
  centre(cx,ground+7,name,white)
  centre(cx,ground+18,(ground-tip)+' PX',cyan)
}
// Verify that the final composited plate still has precisely four 3x3
// clock bands. Ordinary sign pulses must never be treated as clock pixels.
const bands=[[],[],[],[]]
for(let j=0;j<mid.mask.length;j++) {
  const a=mid.mask[j]>>>24
  if(a>=252) bands[a-252].push(j)
}
for(const [n,pixels] of bands.entries()) {
  assert.equal(pixels.length,9)
  assert.equal(Math.floor(pixels[0]/mid.width),320-px(341-6.7*n))
}
png(path.join(__dirname,'../../docs/scenery-hong-kong-scale.png'),[enlarge(plate,3)])
