'use strict'

// Alcatraz from west of the Gate, looking east. North is on the left.
// Continue the foundations below the far waterline, like the city quay.
module.exports = function alcatraz(p,cx,waterline) {
  const left=Math.round(cx)-46, top=Math.round(waterline)-21
  const rect=(x,y,w,h,c)=>p.r(left+x,top+y,w,h,c)
  const line=(x,y,u,v,c)=>p.line(left+x,top+y,left+u,top+v,c)
  const lamp=(x,y,c,t)=>p.light(left+x,top+y,1,1,c,t)
  const white='fff4dc', cement='d8ccb4', shade='a49e97', iron='51586a'
  const rock='6a7074', shale='89877c', sand='baa786', pine='385958'

  // Broken shoreline, the sheer cut below the western gardens and the
  // parade ground descending to the low southern point.
  p.r(left,waterline,92,p.height-waterline,'45566a')
  const ridge=[ [0,20],[5,18],[12,16],[17,13],[25,12],[32,11],[55,10],
    [66,11],[69,13],[75,14],[76,16],[81,16],[87,19],[91,20] ]
  for(let i=1;i<ridge.length;i++) {
    const [u,v]=ridge[i-1], [end,h]=ridge[i]
    for(let x=u;x<=end;x++) {
      const y=Math.round(v+(x-u)*(h-v)/(end-u))
      rect(x,y,1,21-y,rock)
      rect(x,y,1,Math.min(21-y,1+x%3),x%7<3?sand:shale)
    }
  }
  for(const [x,y,w] of [[4,19,3],[16,18,4],[22,17,5],[29,14,7],
    [36,15,4],[44,14,6],[52,16,6],[62,15,4],[70,16,3],[78,18,5]]) {
    line(x,y,x+w,y,sand)
    line(x+1,y+1,x+w-2,Math.min(19,y+3),shale)
    line(x+w,y+1,x+w-2,20,iron)
  }
  for(const [x,w] of [[1,5],[11,8],[23,4],[31,8],[42,12],[61,9],[80,10]])
    rect(x,20,w,1,'425465')

  // Water tank and its open, cross-braced legs over the recreation yard.
  for(const x of [22,27])rect(x,7,1,6,iron)
  line(22,8,27,12,shade)
  line(27,8,22,12,shade)
  rect(21,4,8,4,shade)
  rect(22,3,6,1,iron)
  rect(22,4,5,3,cement)
  rect(23,4,2,3,white)
  rect(22,5,3,1,'ae6b58')
  rect(26,5,1,1,'ae6b58')
  rect(22,8,6,1,iron)

  // Cellhouse, skylights, dining annex and pale yard wall.
  rect(26,10,9,3,cement)
  rect(26,10,8,1,white)
  rect(32,7,29,6,cement)
  rect(56,7,5,6,shade)
  rect(31,6,30,1,iron)
  rect(32,7,24,1,white)
  for(const x of [35,42,49])rect(x,5,5,1,shade)
  for(let x=33;x<56;x+=2) {
    rect(x,8,1,4,white)
    rect(x+1,8,1,3,'65717a')
    rect(x+1,9,1,1,'afb8b6')
  }
  for(const x of [57,59])rect(x,8,1,3,iron)
  rect(31,12,25,1,'8d816d')
  rect(35,13,16,1,sand)
  for(const x of [34,42,44,52,59])lamp(x,10,'ffdd9e',.42)

  // The small dark lantern room and white tapered shaft stand clear of
  // the south end of the cellhouse. Reserve the brightest light for the lens.
  rect(63,8,5,5,shade)
  rect(64,3,3,10,cement)
  rect(64,4,1,9,white)
  rect(65,7,1,1,iron)
  rect(63,3,5,1,iron)
  rect(64,1,3,2,'334655')
  rect(65,0,1,1,iron)
  rect(65,2,1,1,'fffcd7')
  lamp(65,2,'fffbe1',.12)

  // Industry buildings hugging the northwestern tip.
  for(const [x,y,w] of [[7,14,14],[14,12,7]]) {
    rect(x,y,w,4,cement)
    rect(x,y,w,1,white)
    rect(x+w-2,y,2,4,shade)
    for(let j=x+1;j<x+w-2;j+=2)rect(j,y+1,1,2,iron)
  }
  lamp(8,15,'ffcd88',.55)
  // Wind-pruned Monterey cypress crowns, with glimpses of dry grass below.
  for(const [x,y,w] of [[18,11,4],[24,12,3],[29,9,4],[48,12,3],
    [54,11,5],[61,10,3],[68,9,5],[72,10,4],[76,13,5],[81,15,3]]) {
    rect(x+1,y+2,1,3,iron)
    rect(x,y+1,w,2,pine)
    rect(x-1,y+1,w,1,'577264')
    rect(x,y,w-1,1,'7f8e65')
  }
  // Short landing and pilings at the edge of the rock.
  rect(82,17,9,1,cement)
  for(const x of [83,86,89])rect(x,18,1,3,iron)
  rect(89,16,1,1,white)
  lamp(89,16,'ffd296',.33)
}
