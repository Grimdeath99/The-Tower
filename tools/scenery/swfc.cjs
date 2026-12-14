'use strict'

// Shanghai World Financial Center, viewed across the Huangpu. Half a pixel
// per metre, with a slight turn to show the steel returns inside the opening.
// The two observation walks at 474 m and 439 m frame a genuine gap in the
// silhouette. Only opaque texels may replace the architecture behind them.
module.exports = function swfc(p, cx, ground = 320) {
  const { abs, sin, round, floor, min, max } = Math
  const top = ground - 246
  const sky100 = 9, sky97 = 26
  const pane = ['263f63','34557b','3c6790','497da6','5996bc',
    '73adcb','94c7da','b7d7e2','d1e4e9','eef4ef']
  const lamps = ['ffc57e','fff0c1','bbe9fa','ffdb95']
  const px = (x,y,day,night,threshold=.28) => {
    p.r(cx+x,top+y,1,1,day)
    if(night) p.light(cx+x,top+y,1,1,night,threshold)
  }
  // Soft arcs shave opposite corners from the square base, meeting along
  // one high diagonal. The three projected faces reflect different light.
  for(let y=0;y<246;y++) {
    const t = y/246
    const left = -18-round(4*t), right = 18+round(4*t)
    const split = -6*t
    const span = 18*(1-t)*(1-.36*t)
    const west = round(split-span), east = round(split+span)
    const floorId = floor((y-sky97)*97/220)
    const sill = floorId!==floor((y-sky97-1)*97/220)
    const belt = [8,17,31,45,59,73,87].includes(floorId)
    const slope = (y-sky100)/(sky97-sky100)
    const opening = y>sky100 && y<sky97
    const a = -13+round(6*slope), b = 13-round(7*slope)
    for(let x=left;x<=right;x++) {
      if(opening && x>=a && x<=b) continue
      const side = x<west ? -1 : x>east ? 1 : 0
      const edge = x===left || x===right
      const crease = x===west || x===east
      const joint = (x+24)%3===0
      const module = floor((x+24)/3)
      const key = ((floorId*19 + module*31 + floorId*module*3) & 127)
      // Silvery western face, a reflected cloud band crossing blue glass,
      // and the darker, more oblique return toward the financial district.
      const u = x + sin(y/48)*3 - t*7
      let shade = side===-1 ? 6 : side===1 ? 2 : 4
      shade += side===0 ? (u<-5 ? 2 : u<1 ? 1 : u>9 ? -1 : 0) : 0
      if(y+x*.46>45 && y+x*.46<56) shade++
      if(sill) shade--
      if(belt) shade--
      if(joint && !sill && !belt) shade++
      if(y>145 && y>170+sin(module*7)*22) shade--
      let glass = pane[min(9,max(0,shade))]
      let glow, level=.32
      // Keep the large steel braces behind the blue curtain wall.
      const diagonal = abs((y%58)-29)/29
      if(abs(abs(x-split)-19*diagonal)<.6 && !sill)
        glass=pane[min(9,max(0,shade+1))]
      if(!sill && !joint && !belt && y>sky97+4 && key<41) {
        glow=lamps[module%4]
        level=.17+key*.015
      }
      if(belt && sill) {
        glass=side===1?'365783':'719cb9'
        if(!joint) glow='487ac4'
      }
      if(crease) {
        glass=x===west ? 'f4f3e5':'cde3eb'
        glow=x===west ? 'a7eaff':'4d9df4'
        level=.19
      }
      if(edge) {
        glass=x===left ? 'cce0e7':'284569'
        glow=x===left ? '679afa':'3069ce'
      }
      // Exposed steel liner and shadow on the eastern inside wall.
      if(opening && (x===a-1 || x===b+1 || x===b+2)) {
        glass=x===a-1 ? 'f9f2d8' : x===b+1 ? '263959':'8eabc4'
        glow=x===a-1 ? 'e1faff' : x===b+1 ? '498adc':'9edbfd'
      }
      if(y===0 || y===sky100 || y===sky97) {
        glass=y===sky100 ? '354967':'e8f4f4'
        glow=y===sky97 ? 'd5fdff':'a0e3ff'
        level=.15
      } else if((y===sky100-2 || y===sky97+2) && abs(x)<15) {
        glass=joint ? '5a81a2':'cfdfdf'
        glow=joint ? '5287c2':'ffefbd'
      }
      px(x,y,glass,glow,level)
    }
  }
  for(const x of [-18,18]) px(x,0,'98566b','ff5760',.1)
}
