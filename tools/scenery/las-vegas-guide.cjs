'use strict'

// Rebuild and compare the elevations at their native scale before enlarging.
const assert=require('node:assert/strict')
const path=require('node:path')
const {Pixels,png}=require('./paint.cjs')
const {letter,enlarge}=require('./elevation.cjs')
const {ft,strip,plateWidth}=require('./vegas-scale.cjs')
const {seed}=require('../../Data/backgrounds.json').profiles.find(p=>p.id==='las-vegas')
const far=new Pixels(plateWidth,320), mid=new Pixels(plateWidth,320)
require('./city.cjs')('las-vegas',far,mid,seed)

const width=1330
const navy='122439', cyan='74d3eb', white='edf9fa', rule='4a6a87'
// Module, name, diagram centre, centre on the painted plate, roof checks.
// The last two numbers delimit the exposed face between overlapping wings.
const south=[
  ['mandalay-bay','MANDALAY BAY',112,strip.mandalay,[[-66,480]],-82,24],
  ['luxor','LUXOR',308,strip.luxor,[[0,350]],-97,96],
  ['mgm-grand','MGM GRAND',510,strip.mgm,[[0,293]],-33,77],
  ['planet-hollywood','PLANET HOLLYWOOD',680,strip.hollywood,[[2,390]],-50,62],
  ['cosmopolitan','COSMOPOLITAN',842,strip.cosmo,[[-32,604],[30,604]],-63,63],
  ['paris-las-vegas','PARIS LAS VEGAS',1069,strip.paris,[[12,368]],-22,65],
  ['paris-eiffel','EIFFEL TOWER',970,strip.eiffel,[[0,541]],-31,55],
  ['caesars-palace','CAESARS PALACE',1221,strip.caesars,[[-46,365],[0,435],[54,350]],-81,81]
]
const north=[
  ['hard-rock','HARD ROCK',109,strip.guitar,[[0,660]],-64,66],
  ['venetian','VENETIAN / PALAZZO',314,strip.venetian,[[-32,475],[45,642]],-86,65],
  ['sphere','SPHERE',510,strip.sphere,[[0,366]],-77,77],
  ['wynn','WYNN',701,strip.wynn,[[-80,614]],-80,80],
  ['resorts-world','RESORTS WORLD',901,strip.resorts,[[86,674]],-106,105],
  ['fontainebleau','FONTAINEBLEAU',1098,strip.fontainebleau,[[-7,735]],-64,63],
  ['strat','THE STRAT',1245,strip.strat,[[0,1149]],-31,31]
]

const resorts=[
  ['excalibur','EXCALIBUR',132,strip.excalibur,[[-46,261],[46,261]],-63,51],
  ['new-york-new-york','NEW YORK-NEW YORK',368,strip.newYork,[[-40,529]],-99,99],
  ['rio','RIO LAS VEGAS',607,strip.rio,[[-47,423],[42,242]],-63,54],
  ['treasure-island','TREASURE ISLAND',826,strip.treasure,[[0,368]],-42,46],
  ['trump-international','TRUMP INTERNATIONAL',1020,strip.trump,[[10,622]],-38,37],
  ['sahara','SAHARA LAS VEGAS',1206,strip.sahara,[[-20,254],[10,254],[51,151]],-57,54]
]

function stripSection(title,ground,skyline) {
  const plate=new Pixels(width,ground+36)
  plate.r(0,0,width,plate.height,navy)
  letter(plate,16,8,title,white,2)
  const legend='30 PX / 100 FT    -    2X'
  letter(plate,width-8*legend.length-16,8,legend,cyan,2)
  plate.r(0,26,width,ground-26,'cbdce5')
  for(let m=0;m<=(ground-30)/.3;m+=50) {
    const v=ground-ft(m)
    plate.r(0,v,width,1,m%100?'bfd4e0':'a9c5d5')
    if(m%100===0 && m>0) {
      letter(plate,5,v-2,String(m),rule)
      letter(plate,width-16,v-2,String(m),rule)
    }
  }
  function centre(x,v,s,c,size=1) { letter(plate,x-2*s.length*size,v,s,c,size) }
  for(const [file,name,cx,worldX,roofs,left,right] of skyline) {
    const resort=new Pixels(width,ground)
    require('./'+file+'.cjs')(resort,cx,ground)
    const tip=Math.floor(resort.base.findIndex(Boolean)/width)
    assert.equal(ground-tip,ft(Math.max(...roofs.map(r=>r[1]))))
    assert(!resort.mask.some((light,k)=>light&&!resort.base[k]))
    if(file==='fontainebleau') {
      // Check the projected width both above and below the mechanical level.
      for(const row of [42,102,148]) {
        const start=(tip+row)*width
        assert.equal(resort.base.slice(start,start+width).filter(Boolean).length,ft(427))
      }
      // At the high point, the first window mullion starts at the 707 ft datum.
      const firstWindow=(ground-ft(707))*width+cx-7
      assert.equal(resort.mask[firstWindow-width]>>>24,Math.round(255*.33))
      assert.equal(resort.mask[firstWindow]>>>24,Math.round(255*.26))
      assert(!resort.mask.some(v=>(v>>>24)>=242),'Unexpected LED show tag')
    }
    if(file==='trump-international') {
      // The stepped 276 × 116 ft outline projects to about 76 px at 45 degrees.
      const slab=(tip+14)*width
      assert.equal(resort.base.slice(slab,slab+width).filter(Boolean).length,76)
      assert(!resort.mask.some(v=>(v>>>24)>=242),'Unexpected display tag in gold glass')
    }
    if(file==='luxor') {
      assert.equal(resort.base.slice(-width).filter(Boolean).length,ft(646))
      assert.equal(mid.mask[(mid.height-ft(350))*mid.width+strip.luxor],resort.mask[tip*width+cx])
    }
    if(file==='hard-rock') {
      // The six strings must run uninterrupted all the way to the bridge.
      const bridge=Math.round(ft(660)*30/42)
      for(let y=0;y<=bridge;y++) for(let dx=-10;dx<=10;dx+=4) {
        const k=(tip+y)*width+cx+dx
        assert.equal(resort.mask[k]>>>24,246,'Missing guitar string')
        assert.equal(mid.mask[(mid.height-ft(660)+y)*mid.width+worldX+dx],resort.mask[k])
      }
      for(let tag=242;tag<=248;tag++) assert(resort.mask.some(v=>v>>>24===tag))
    }
    if(file==='sphere') {
      const row=(ground-ft(366)+77)*width
      assert.equal(resort.base.slice(row,row+width).filter(Boolean).length,ft(516))
      const pixels=resort.mask.filter(v=>(v>>>24)===250).length
      assert(pixels>12000)
      assert.equal(mid.mask.filter(v=>(v>>>24)===250).length,pixels)
    }
    if(file==='resorts-world') {
      // Check the physical spans of the exposed LED walls independently of
      // the reflected and podium pixels. Each column follows the bowed glass.
      for(const [x0,w,h,src] of [[-100,ft(340),ft(294),0],[86,ft(64),ft(300),ft(340)]]) {
        let count=0
        for(let i=0;i<w;i++) {
          const seen=new Set()
          for(let v=tip;v<ground-43;v++) {
            const m=resort.mask[v*width+cx+x0+i]
            if((m>>>24)!==249) continue
            assert.equal(m&255,src+i)
            const y=(m>>>8)&255
            assert(y<h&&!seen.has(y))
            seen.add(y)
            count++
          }
          assert(seen.size>h*.64)
        }
        assert.equal(count,src?w*h:w*h-26*30)
      }
    }
    if(file==='strat') {
      assert.equal(resort.base.slice(-width).filter(Boolean).length,ft(210))
      const deck=(ground-ft(866)-1)*width
      assert.equal(resort.base.slice(deck,deck+width).filter(Boolean).length,ft(160))
    }
    // Overlaps around the Sphere and the sides of each hotel are intentional.
    // All other facade pixels need to survive in both the light and day plates.
    for(let k=0;k<resort.base.length;k++) {
      if(!resort.base[k]) continue
      const x=k%width,v=Math.floor(k/width)
      plate.base[k]=resort.base[k]
      if(x<cx+left || x>cx+right || v>=ground-6) continue
      // The SAHARA pylon stands in front of the bottom right corner.
      if(file==='fontainebleau' && ((v>=ground-51 && x>=cx+59) || (v>=ground-18 && x>=cx+52))) continue
      if(file==='paris-eiffel' && v>=ground-43 && x<cx+32) continue
      if(v>=ground-ft(366) && ['venetian','wynn'].includes(file) && Math.abs(worldX+x-cx-strip.sphere)<=77) continue
      const dest=(v-ground+mid.height)*mid.width+worldX+x-cx
      assert.equal(mid.base[dest],resort.base[k],name+' facade obscured at '+(x-cx)+', '+(ground-v))
      assert.equal(mid.mask[dest],resort.mask[k],name+' light obscured')
    }
    const heights=new Set()
    for(const [offset,height] of roofs) {
      const top=ground-ft(height)
      const index=resort.base.findIndex((v,i)=>v && i%width===cx+offset)
      assert.equal(Math.floor(index/width),top,name+' roof at '+offset)
      const crown=(mid.height-ft(height))*mid.width+worldX+offset
      assert.equal(mid.base[crown],resort.base[index],name+' roof covered')
      assert.equal(mid.mask[crown],resort.mask[index],name+' crown light covered')
      console.log(name,offset,height,'ft',ground-top,'px')
      if(heights.has(height)) continue
      heights.add(height)
      const matching=roofs.filter(r=>r[1]===height).map(r=>r[0])
      const x=cx+Math.round((matching[0]+matching.at(-1))*.5)
      const y=file==='caesars-palace'&&offset?top-20:top-16
      // Keep the low Blanca label clear of the taller adjacent tower.
      const labelX=file==='sahara' && height===151?x+12:x
      plate.r(labelX-16,y,33,11,navy)
      centre(labelX,y+3,height+' FT',white)
      if(matching.length>1) {
        plate.r(cx+matching[0],top-3,matching.at(-1)-matching[0]+1,1,rule)
        for(const dx of matching) plate.r(cx+dx,top-3,1,3,rule)
        plate.r(x,y+11,1,2,rule)
      } else plate.r(x,y+11,1,top-y-11,rule)
    }
    const labelX=file==='paris-eiffel'?cx-9:file==='paris-las-vegas'?cx+9:cx
    centre(labelX,ground+7,name,white,2)
    centre(labelX,ground+23,[...heights].map(h=>ft(h)).join(' / ')+' PX',cyan)
  }
  return enlarge(plate,2)
}
png(path.join(__dirname,'../../docs/scenery-las-vegas-scale.png'),[
  stripSection('LAS VEGAS   /   SOUTH AND CENTRAL STRIP',244,south),
  stripSection('LAS VEGAS   /   NORTH STRIP',400,north),
  stripSection('LAS VEGAS   /   RESORTS FROM SOUTH TO NORTH',218,resorts)
])
