'use strict'

// Original city plates for Vertical District. Distances are in art pixels, measured
// from the top left. The two planes meet the waterfront at 320. A smaller building
// painted over a larger one also obscures its lights in the companion mask.
const profiles = {
  // Cool shade, reflected sky, sunlit stone, evening accent, second accent.
  // Widths and height limits apply to back blocks, middle blocks and street fronts.
  tokyo: ['435581 98b6cc f3d9bb ff89ba 74e8ec', [10,23,125], [15,39,89], [11,25,42]],
  dubai: ['386682 7ac3cd f5d8b0 f8ddb0 7cfff2', [11,22,93], [14,31,77], [18,37,29]],
  hawaii:['346879 89bfbb ffe1b4 ffb785 a7fff3', [13,20,19], [14,28,21], [11,22,12]],
  osaka: ['584f82 93abbf e8c0aa ff89d8 77ebfd', [14,33,89], [16,39,77], [11,23,42]],
  seoul: ['455d82 99bccf f6dfd0 f7bb9c 95ebef', [10,25,112], [15,37,95], [11,26,47]],
  'abu-dhabi':['477683 9ccecb fbe8bf eebb78 81ecde', [15,28,104], [26,46,74], [24,43,27]],
  'new-york':['374565 859dae f0c398 ffbc7d 98dded', [10,25,155], [16,36,116], [14,32,49]],
  shanghai:['4f5c80 8db2c9 eed6bc f477cc 6ae9f6', [13,25,126], [15,44,86], [19,37,35]],
  'hong-kong':['2f536b 85b4b6 dcc4a5 ff857b 76ebcb', [8,17,144], [10,23,125], [11,24,46]],
  beijing:['525c72 9fadb3 e7c6a9 f76345 ffc953', [16,37,85], [26,51,70], [26,44,28]],
  'las-vegas':['674977 af98b2 f5c189 ff65a3 ffd456', [16,29,53], [28,59,69], [18,32,25]],
  'san-francisco':['596380 93b6c1 f3ccaf ff9770 b7e2db', [12,26,93], [15,39,68], [10,21,30]],
  chicago:['344b68 89afc4 edcaaa ffa754 b0e7f2', [11,28,132], [17,36,108], [13,37,34]]
}

function mix(a,b,u) {
  let m = 0
  for (let i=0; i<6; i+=2) {
    const x = parseInt(a.slice(i,i+2),16)
    m = m*256 + Math.round(x + (parseInt(b.slice(i,i+2),16)-x)*u)
  }
  return m.toString(16).padStart(6,'0')
}

module.exports = function city(id,far,mid,seed) {
  const [colours, behind, middle, front] = profiles[id]
  const [shade,sky,sun,neon,ice] = colours.split(' ')
  const ink = mix(shade,'162139',.25)
  const {round: R, sin, cos, PI, abs, max, min} = Math
  const W = mid.width, B = 320
  let state = 0x96a20fd3
  for (const c of id + '/' + seed) state = Math.imul(state ^ c.charCodeAt(0),16777619)
  function random() {
    state = Math.imul(state,1664525) + 1013904223 | 0
    return (state >>> 0) / 4294967296
  }
  const int = (a,b) => a + Math.floor(random()*(b-a+1))
  const pick = a => a[int(0,a.length-1)]
  const lamp = () => pick(['ffe4a0','ffd18e','fff2cb','ffbb82','a3d8e9'])
  const distant = x => mix(x,sky,.43)
  const tropical = id === 'hawaii'
  const desert = id === 'dubai' || id === 'abu-dhabi'
  // The strait has its own distant city, islands and moving inner water.
  // Skip generic waterfront blocks and the continuous quay across the bay.
  if(id==='san-francisco') {
    require('./sf-waterfront.cjs')(far,seed)
    require('./alcatraz.cjs')(far,1357,297)
    require('./golden-gate-shore.cjs')(mid,seed)
    require('./golden-gate.cjs').draw(mid)
    return
  }
  const commercial = ['tokyo','osaka','las-vegas','hong-kong'].includes(id)

  function beacon(p,x,y) {
    p.r(x,y,2,1,'cd6e66')
    p.light(x,y,2,1,'ff7865',.12)
  }

  // Flat roof machinery, rooftop tanks, aerials and lift houses.
  function rooftop(p,x,y,w,c,rim) {
    const core = int(3,max(4,R(w*.4)))
    const u = min(W-3,max(0,x + int(1,w-core-1)))
    const h = int(2,7)
    p.r(u,y-h,core,h,c)
    p.r(u,y-h,max(1,R(core/3)),h,rim)
    p.r(u-1,y-h-1,core+1,1,rim)
    if (random()<.45) {
      const t = u+1, h2 = int(5,14)
      p.r(t,y-h-h2,1,h2,c)
      if (random()<.6) p.r(t-2,y-h-h2+2,5,1,c)
      if (h2>10) beacon(p,t,y-h-h2)
    }
    if (id==='new-york' && w>17 && random()<.45) {
      const t = x+w-9
      p.r(t,y-10,7,6,c)
      p.r(t,y-10,2,6,rim)
      p.r(t+1,y-4,1,4,c)
      p.r(t+5,y-4,1,4,c)
      p.poly([[t-1,y-10],[t+3,y-13],[t+7,y-10]],c)
    }
  }

  // A facade is a stack of spandrels, tinted panes and projecting sunshades.
  // The mask's alpha stores the dusk threshold for a bank of rooms.
  function block(p,x,b,w,h,style='glass',paint,roof=true) {
    const farAway = p===far
    const light = farAway ? distant(sun) : sun
    const dark = farAway ? distant(shade) : shade
    const body = paint || mix(sky,light,random()*.85)
    const tone = farAway ? distant(body) : body
    const y = b-h, turn = x+R(w*(.48+random()*.32))
    const wall = mix(tone,dark,.31), side = mix(tone,dark,.73)
    const rail = mix(tone,light,.57)
    const glass = mix(dark,sky,.26), pane = mix(tone,sky,.37)
    const gap = style==='brick' || style==='home' ? 4 : farAway ? 3 : int(3,5)
    const step = farAway ? 3 : style==='home' ? 6 : int(4,6)
    const dh = step>4 ? 2 : 1, dw = max(1,gap-2)
    const start = random()*.44+.12
    const lit = lamp()
    p.r(x,y,w,h,side)
    p.r(x,y,turn-x,h,wall)
    p.r(x,y,1,h,tone)
    p.r(turn,y,1,h,dark)
    for (let j=y+2; j<b-dh; j+=step) {
      const band = random()
      if (style==='glass' || style==='fins') {
        // The reflected sky and neighboring blocks break up the gridded facade.
        const streak = band<.13 ? rail : band<.25 ? wall : pane
        const base = R(turn - (turn-x-2)*((j-y)/h))
        p.r(x+1,j,turn-x-1,step-1,streak)
        p.r(base,j,turn-base,step-1,wall)
        p.r(turn+1,j,x+w-turn-1,step-1,band<.2 ? side : glass)
      } else if (style==='home') {
        p.r(x,j,w,step-2,side)
        p.r(x,j+step-2,w,1,tone)
        p.r(x-1,j+step-2,turn-x,1,rail)
      }
      const floor = start+random()*.27
      for (let i=x+2; i<x+w-gap+1; i+=gap) {
        const window = i<turn ? glass : mix(side,dark,.8)
        if (style==='brick' || style==='home') {
          p.r(i,j,dw,dh+1,random()<.23 ? side : window)
          if (style==='brick') p.r(i-1,j-1,dw+1,1,tone)
          if (random()<.13) p.r(i,j,dw,1,rail)
        } else {
          if (random()<.24) p.r(i,j,dw,dh,random()<.45 ? window : rail)
          p.r(i-1,j,1,step-1,i<turn ? tone : side)
        }
        if (random()<(farAway ? .30 : style==='home' ? .35 : .46))
          p.light(i,j,dw,dh,random()<.82 ? lit : lamp(),floor+random()*.15)
      }
    }
    if (style==='fins') {
      for (let i=x+1; i<x+w-1; i+=gap) p.r(i,y-2,1,h+2,i<turn ? rail : wall)
      p.r(x,y+R(h*.51),w,2,side)
    }
    p.r(x,y,w,1,tone)
    p.r(x,y,turn-x,1,rail)
    if (roof && w>9) rooftop(p,x,y,w,side,rail)
    if (h>85) beacon(p,x+w-2,y-1)
  }

  function plaque(p,x,y,w,h,accent) {
    p.r(x-1,y-1,w+2,h+2,ink)
    p.r(x,y,w,h,mix(accent,shade,.42))
    const n = Math.floor((h-2)/4)
    for (let i=0; i<n; i++) {
      const k = y+1+i*4
      p.r(x+1,k,w-2,1,'ffeac9')
      p.r(x+1,k+2,w-2,1,'ffeac9')
      p.r(x+int(1,w-2),k+1,1,1,'ffeac9')
      p.light(x+1,k,w-2,1,accent,.92)
      p.light(x+1,k+2,w-2,1,accent,.97)
    }
  }

  // A separate height envelope for each plane leaves sight lines for the hand-
  // drawn landmarks. The outer districts have their own secondary clusters.
  function district(p,range,depth) {
    const [narrow,wide,limit] = range
    let x = -4
    while (x<W) {
      const w = int(narrow,wide), t = x+R(w/2), d = abs(t-1040)
      const wave = .65 + .22*sin(t*.022+depth*4) + .13*cos(t*.047+state%11)
      let h = R(limit * (.42+random()*.68) * wave)
      const skip = tropical && (random()<.5 || (t>1240 && t<1910)) ||
        desert && depth!==2 && random()<.32
      if (skip) { x+=w; continue }
      if (d<67 && depth!==2) h = R(h*(.5+.5*d/67))
      if (id==='chicago' && t>1080 && t<1220) h=R(h*.28)
      if (id==='shanghai' && t>957 && t<1003) h=R(h*.34)
      if (depth===2 && ((id==='tokyo' && abs(t-1023)<66) || (id==='shanghai' && abs(t-974)<61))) h=min(h,12)
      h = max(7,h)
      if (depth===2) {
        h=min(h,27)
        if((tropical && x<1018 && x+w>912) || (id==='osaka' && x<1150 && x+w>940)) {
          x+=w;continue
        }
      }
      if(id==='dubai') h=min(h,[48,28,21][depth])
      if(id==='abu-dhabi') h=min(h,[53,29,20][depth])
      if(id==='las-vegas') {
        if(depth===2) { x+=w;continue }
        h=min(h,depth===0?54:24)
      }
      if(id==='hong-kong') {
        if((depth===2 && t>884 && t<1828)||(t>1509 && t<1576)) { x+=w;continue }
        h=min(h,[93,64,21][depth])
      }
      if(id==='beijing') h=min(h,[84,51,24][depth])
      if(id==='osaka') h=min(h,[72,36,19][depth])
      if(id==='tokyo' && depth===2 && t>720 && t<1580)h=min(h,12)
      if(id==='tokyo' && t>720 && t<914)h=min(h,[74,58,27][depth])
      if(id==='shanghai' && t>1090 && t<1280)h=min(h,[88,55,26][depth])
      let style = depth===2 ? pick(['brick','home','home','glass']) : pick(['glass','fins','glass','home'])
      if (desert) style = depth===2 ? 'brick' : pick(['glass','fins'])
      if (tropical) style = 'home'
      const wall = depth===2 && !desert ? pick(['cd8664','7a685b','9eaca5',sky,'925e61','695574','d09781']) : undefined
      block(p,x,B,w,h,style,wall,!tropical)
      if (depth===2 && commercial && h>14 && random()<.68)
        plaque(p,x+2,B-h+1,int(5,8),min(h-3,int(9,24)),pick([neon,ice]))
      x += w-int(0,R(w*.2))
    }
  }

  function palm(p,x,y,h) {
    const leaf = pick(['317265','42816b','327b78'])
    p.line(x,y,x-3,y-h,'896958')
    p.line(x+1,y,x-2,y-h,'c89062')
    for (let i=-3;i<=3;i++) {
      for(let l=0;l<=10;l++) {
        const u=x-3+R(i*l*.37), v=y-h+R(l*(abs(i)-2)*.34-4*sin(l*.31))
        p.r(u,v,1,2,leaf)
        if(l<8) p.r(u,v-1,1,1,'96ad65')
      }
    }
  }

  function skytree(p,x) {
    for(let i=0;i<189;i++){
      const y=131+i, d=R(2+12*(i/189)**2)
      p.r(x-d,y,2*d+1,1,'819ab6')
      p.r(x-d,y,d+1,1,'bbcbdb')
      p.r(x-d,y,1,1,'e8e4de')
      p.r(x+d,y,1,1,'6f8da7')
      if(i%4===0) p.r(x-d,y,2*d,1,'9fb2c4')
    }
    p.r(x-1,86,3,46,'859fb9')
    p.r(x-2,108,5,28,'a5b8cc')
    p.r(x,81,1,60,'d4dfe2')
    beacon(p,x,80)
    for (const [y,w,h] of [[149,13,7],[187,23,11]]) {
      for(let j=0;j<h;j++){
        const d=(w>>1)-R(j*(w<18 ? .28 : .46))
        p.r(x-d,y+j,2*d+1,1,j<2?'f2eadc':j%3?'738cac':'becfd8')
        if(j===3||j===6) p.light(x-d,y+j,2*d,1,'a2e3ff',.31)
      }
    }
  }
  function tokyo() {
    skytree(far,1512)
    const p = far, cx = 1023
    for(let i=-90;i<=90;i++) {
      const y=257+R(abs(i)*.56)+int(-2,2)
      p.r(cx+i,y,1,B-y,'819492')
      p.r(cx+i,y+int(5,13),1,B-y,'688589')
    }
    p.r(cx-55,279,110,16,'928480')
    p.r(cx-55,279,110,2,'bd9677')
    block(mid,952,B,31,115,'glass','9ab9d4')
    block(mid,960,B,29,97,'glass','c8c0bf')
    block(mid,1000,B,25,71,'home')
    block(mid,1080,B,17,103,'fins')
    block(mid,1102,B,25,118,'glass')
    require('./tokyo-tower.cjs')(mid,cx,298)
  }

  function seoul() {
    const p=far
    for(let i=-136;i<=136;i++) {
      const y=149+R(.60*abs(i)+3*sin(i*.14)+4*sin(i*.052))+int(-2,2)
      p.r(1020+i,y,1,B-y,'809e9d')
      p.r(1020+i,y+10+R(6*sin(i*.20)),1,B-y,'749298')
      p.r(1020+i,y+30+R(8*sin(i*.15)),1,B-y,'6a8796')
      p.r(1020+i,y+72+R(15*sin(i*.07)),1,B-y,'627f93')
    }
    for(let i=0;i<96;i++) {
      const dx=int(-123,123), y=173+R(.65*abs(dx))+int(0,57)
      block(p,1016+dx,y,int(6,14),int(6,12),'home','c7bbc3',false)
    }
    const {namsan,sixtyThree}=require('./seoul.cjs')
    namsan(p,1020,150)
    for (const x of [788,875,924,1115,1194,1513,1827]) {
      const h=int(96,145)
      block(mid,x,B,26,h,'fins','bfd4da')
      block(mid,x+21,B,16,h-18,'glass')
    }
    sixtyThree(mid,974,B)
    require('./lotte.cjs')(mid,1067,B)
  }

  function shanghai() {
    // The Bund view. Keep the three neighbouring towers on one plane to
    // preserve their overlap and the view through the bridge in the SWFC.
    require('./swfc.cjs')(mid,1013,B)
    require('./shanghai-tower.cjs')(mid,1066,B)
    require('./jin-mao.cjs')(mid,1038,B)
    require('./pearl.cjs')(mid,971,B)
  }


  district(far,behind,0)
  district(mid,middle,1)
  const waterfront = require('./waterfronts.cjs')
  if(['tokyo','seoul','shanghai'].includes(id)) {
    waterfront(id,far,mid)
    if(id==='tokyo') tokyo()
    if(id==='seoul') seoul()
    if(id==='shanghai') shanghai()
  } else if(['new-york','chicago','las-vegas'].includes(id)){
    require('./us-cities.cjs')(id,far,mid,seed)
  } else if(tropical || desert) {
    require('./gulf-island.cjs')(id,far,mid,seed)
  } else {
    require('./east-cities.cjs')(id,far,mid,seed)
  }
  district(mid,front,2)
  if(tropical || desert) for(let x=15;x<W;x+=int(14,47)){
    if(tropical && ((x>900 && x<1031) || (x>1240 && x<1910))) continue
    palm(mid,x,B,tropical?int(20,40):int(12,21))
  }
  mid.r(0,315,W,5,mix(shade,sky,.25))
  mid.r(0,315,W,1,sun)
  for(let x=0;x<W;x+=int(6,23)) {
    mid.r(x,314,2,2,sky)
    mid.light(x,314,2,1,lamp(),.25)
  }
  waterfront.shore(id,mid)
  // The STRAT's mast extends 25 rows above the normal city plate.
  if(id==='las-vegas') {
    mid.padTop(32)
    require('./strat.cjs')(mid,require('./vegas-scale.cjs').strip.strat,mid.height)
  }
}
