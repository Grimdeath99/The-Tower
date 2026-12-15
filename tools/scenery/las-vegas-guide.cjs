'use strict'

// Rebuild and compare the elevations at their native scale before enlarging.
const assert=require('node:assert/strict')
const path=require('node:path')
const {Pixels,png}=require('./paint.cjs')
const {letter,enlarge}=require('./elevation.cjs')
const {ft}=require('./vegas-scale.cjs')
const {seed}=require('../../Data/backgrounds.json').profiles.find(p=>p.id==='las-vegas')
const far=new Pixels(2560,320), mid=new Pixels(2560,320)
require('./city.cjs')('las-vegas',far,mid,seed)

const width=1330
const navy='122439', cyan='74d3eb', white='edf9fa', rule='4a6a87'
// Module, name, diagram centre, centre on the painted plate, roof checks.
// The last two numbers delimit the exposed face between overlapping wings.
const south=[
  ['mandalay-bay','MANDALAY BAY',112,436,[[-66,480]],-82,24],
  ['luxor','LUXOR',308,558,[[0,350]],-97,96],
  ['mgm-grand','MGM GRAND',510,689,[[0,293]],-33,77],
  ['planet-hollywood','PLANET HOLLYWOOD',680,817,[[2,390]],-50,62],
  ['cosmopolitan','COSMOPOLITAN',842,943,[[-32,604],[30,604]],-63,63],
  ['paris-las-vegas','PARIS LAS VEGAS',1069,1121,[[12,368]],-22,65],
  ['paris-eiffel','EIFFEL TOWER',970,1041,[[0,541]],-31,55],
  ['caesars-palace','CAESARS PALACE',1221,1268,[[-46,365],[0,435],[54,350]],-81,81]
]
const north=[
  ['hard-rock','HARD ROCK',109,1414,[[0,660]],-64,66],
  ['venetian','VENETIAN / PALAZZO',314,1567,[[-32,475],[45,642]],-86,65],
  ['sphere','SPHERE',510,1633,[[0,366]],-77,77],
  ['wynn','WYNN',701,1713,[[-80,614]],-80,80],
  ['resorts-world','RESORTS WORLD',901,1913,[[86,674]],-106,105],
  ['fontainebleau','FONTAINEBLEAU',1098,2072,[[-39,735]],-52,69],
  ['strat','THE STRAT',1245,2178,[[0,1149]],-31,31]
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
    if(file==='luxor') {
      assert.equal(resort.base.slice(-width).filter(Boolean).length,ft(646))
      assert.equal(mid.mask[(mid.height-ft(350))*mid.width+558],resort.mask[tip*width+cx])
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
      if(file==='paris-eiffel' && v>=ground-43 && x<cx+32) continue
      if(v>=ground-ft(366) && ['venetian','wynn'].includes(file) && Math.abs(worldX+x-cx-1633)<=77) continue
      const dest=(v-ground+mid.height)*mid.width+worldX+x-cx
      assert.equal(mid.base[dest],resort.base[k],name+' facade obscured')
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
      const x=cx+(file==='cosmopolitan'?0:offset)
      const y=file==='caesars-palace'&&offset?top-20:top-16
      plate.r(x-16,y,33,11,navy)
      centre(x,y+3,height+' FT',white)
      if(file==='cosmopolitan') {
        plate.r(x-32,top-3,63,1,rule)
        for(const dx of [-32,30]) plate.r(x+dx,top-3,1,3,rule)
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
  stripSection('LAS VEGAS   /   NORTH STRIP',400,north)
])
