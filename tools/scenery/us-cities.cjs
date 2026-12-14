'use strict'

// Panoramas use compressed sight lines. Keep attached pieces (bridge anchors,
// crown lights, balconies) on the same parallax plane as their parent building.
module.exports = function usCities(id,far,mid,seed) {
  const {sin,cos,PI,round:R,floor,min,max,abs} = Math
  const B = 320, p = mid
  let s = seed >>> 0
  function roll() {
    s = (Math.imul(s,1664525) + 1013904223) >>> 0
    return s / 4294967296
  }
  const pick = a => a[floor(roll()*a.length)]
  const lamp = () => pick(['ffe8b7','ffd491','ffbc7b','ffedc8','a6e2fc'])
  const gold = 'ffcb79', blue = '77cfff', red = 'ff7467', ice = 'cffbff'
  // Corner shadow, shaded panes, reflected sky, sunny panes, edge of a fin.
  const basalt = '1c2b43 263850 374f68 51657b 849fae'.split(' ')
  const slate = '344567 4d6688 6e8aa3 93afbf c7d7da'.split(' ')
  const teal = '2b5069 426d84 598fa0 79b9bf c6e7dc'.split(' ')
  const steel = '40577b 5b7c9f 81a5c1 a7cdda d9edf0'.split(' ')
  const warm = '453953 774e58 ac7062 d49271 f6c497'.split(' ')
  const stone = '544e5e 837476 b19f90 d1bda7 fbe0bc'.split(' ')
  const silver = '4a5d71 778e9c a3b3b8 c5d1ce eef3df'.split(' ')
  const sand = '754f61 b07c67 d6a16d f2c783 fff1bd'.split(' ')
  const amber = '743d4d a65648 c8834e f3b156 ffe7a1'.split(' ')

  function lit(q,x,y,w,h,day,night,threshold=.26) {
    q.r(x,y,w,h,day)
    q.light(x,y,w,h,night,threshold)
  }
  const beacon = (q,x,y) => lit(q,x,y,2,1,'c85254',red,.13)
  function aerial(q,x,y,foot,colour='687381') {
    q.r(x,y,1,foot-y,colour)
    q.r(x-1,y+R((foot-y)*.4),3,R((foot-y)*.6),colour)
    for (let j=y+8;j<foot;j+=11) lit(q,x,j,1,3,'d9d4c8','ffbb93')
    beacon(q,x,y)
  }
  function thread(q,x,y,u,v,day,night,step=1) {
    const n=max(1,abs(u-x),abs(v-y))
    for (let i=0;i<=n;i+=step) lit(q,x+(u-x)*i/n,y+(v-y)*i/n,1,1,day,night)
  }

  // One floor of a freeform curtain wall. The corner line is offset to show
  // two elevations and the window reflections retreat as the floor rises.
  function row(q,x,y,w,c,n,kind='glass') {
    const turn=R(w*.66)
    const gap=kind==='ribs'?3:4
    const glare=R((w*.18)*(1+sin(y*.026)))
    q.r(x,y,w,1,c[1])
    q.r(x,y,turn,1,c[kind==='brick'?3:2])
    if(kind==='glass' && n%3) {
      q.r(x+glare,y,max(1,turn-glare),1,c[3])
      q.r(x+turn+1,y,w-turn-1,1,c[0])
    }
    const group=roll()
    for(let i=2;i<w-2;i+=gap) {
      const face=i<turn
      const pane=kind==='brick'? n%4<2 : kind==='ribs'? n%3!==0 : n%3===1
      if(kind==='ribs') q.r(x+i-1,y,1,1,c[face?4:2])
      if(pane) {
        if(kind!=='glass'||roll()<.24) q.r(x+i,y,gap-2,1,c[face?1:0])
        if(roll()<group*.50+.15) q.light(x+i,y,gap-2,1,lamp(),.19+roll()*.6)
      }
    }
    q.r(x,y,1,1,c[3])
    q.r(x+turn,y,1,1,c[4])
    q.r(x+w-1,y,1,1,c[0])
  }
  function slab(q,x,y,w,c,kind='glass',end=B) {
    for(let j=y;j<end;j++) row(q,x,j,w,c,j-y,kind)
    q.r(x,y,w,1,c[4])
    q.r(x,y+1,w,1,c[1])
  }
  function companions(list) {
    for(const [x,y,w,c,type] of list) {
      const step=x%5
      if(step===2) slab(far,x+4,y-15,w-9,c,'ribs')
      if(step===3) slab(far,x+R(w*.18),y-6,w>>1,c,type)
      if(step===4) {
        far.r(x+4,y-8,w-15,8,c[2])
        far.r(x+6,y-16,1,16,c[1])
      }
      slab(far,x,y,w,c,type)
      if(step===1) {
        for(let j=y+8;j<B;j+=11) far.r(x,j,w,2,c[3])
        far.r(x+w-4,y,4,B-y,c[1])
      }
      if(y<168) beacon(far,x+w-2,y-1)
    }
  }
  function wheel(x,y,r,num,c) {
    for(const d of [-1,1]) {
      for(let i=-1;i<=1;i++) p.line(x+i,y,x+i+d*R(r*.67),B,'debda4')
      thread(p,x,y,x+d*R(r*.67),B,'826880',c)
    }
    for(let i=0;i<num;i++) {
      const a=i*2*PI/num
      p.line(x,y,x+R(r*cos(a)),y+R(r*sin(a)),'8e8493')
    }
    for(let i=0;i<r*8;i++) {
      const a=i*PI/(4*r)
      for(const d of [-2,0]) lit(p,x+(r+d)*cos(a),y+(r+d)*sin(a),1,1,'fff2dc',d?blue:c)
    }
    for(let i=0;i<num;i++) {
      const a=i*2*PI/num,u=x+R(r*cos(a)),v=y+R(r*sin(a))
      p.oval(u,v,3,3,'73587a')
      lit(p,u-2,v-2,5,3,'f1dfd1',i%3?c:ice,.93)
      p.r(u-1,v-1,3,2,'645679')
    }
    p.oval(x,y,6,6,'544b76')
    lit(p,x-3,y-3,7,7,'fad0b0',ice)
  }

  // West from Long Island City. Lower Manhattan is off the southern end.
  function manhattan() {
    const {feet}=require('./midtown-scale.cjs')
    companions([[762,142,24,teal],[802,171,45,stone,'ribs'],[860,145,32,slate],
      [932,114,25,steel],[961,120,23,slate],[985,172,26,stone,'brick'],
      [1065,129,33,slate,'ribs'],[1110,174,28,stone],[1140,144,36,steel],
      [1188,198,25,silver,'ribs'],[1255,189,35,slate],[1321,151,43,steel,'ribs'],
      [1378,122,22,teal],[1438,124,39,slate],[1505,111,26,steel],
      [1579,170,33,slate,'ribs'],[1628,142,33,teal],[1689,161,28,steel],
      [1723,139,41,slate],[1795,171,32,warm,'brick'],
      [1037,214,34,teal],[1006,229,18,slate,'brick'],[1226,240,31,steel]])
    // Madison Square clock tower and its neighboring narrow blue shard.
    slab(p,829,87,20,steel)
    for(let j=87;j<194;j++) p.r(830,j,R(16*(194-j)/107),1,'a2c6d6')
    slab(p,882,182,29,stone,'ribs')
    p.poly([[881,182],[896,150],[911,182]],'617b7c')
    p.poly([[881,182],[896,150],[898,182]],'b1a184')
    p.oval(894,194,7,7,'665458')
    p.oval(894,194,5,5,'ffe4ae')
    p.light(891,191,7,7,gold,.3)
    p.line(894,194,894,190,'3f3852')
    p.line(894,194,897,195,'3f3852')
    require('./empire-state.cjs')(p,1029,B)
    // American Copper. The two leaning volumes meet at the skybridge.
    for(const d of [-1,1]) {
      const y=d<0?157:181
      for(let j=y;j<B;j++) {
        const a=1101+d*(18+R(abs(j-223)*.15))-14
        row(p,a,j,29,warm,j-y,'ribs')
        p.r(a+(d>0?0:19),j,10,1,teal[j%4?2:1])
        if(j%4===0) p.light(a+(d>0?0:19)+2,j,6,1,ice,.4)
      }
    }
    slab(p,1084,220,35,teal,'glass',230)
    lit(p,1084,229,35,1,'c7c7ab',gold)
    // UN glass slab framed by narrow white stone end walls.
    slab(p,1148,163,53,teal)
    for(const u of [1148,1198]) p.r(u,163,4,157,'ddd6b9')
    for(const j of [182,214,247,276]) p.r(1152,j,46,3,'3e6c77')
    require('./chrysler.cjs')(p,1232,B)
    // One Vanderbilt's interlocking tapering blades and exposed crown.
    aerial(p,1307,B-feet(1401),79)
    for(const [u,y,w] of [[1280,102,39],[1290,77,25],[1300,70,12]]) {
      for(let j=y;j<B;j++) {
        const a=R((j-y)*.022)
        row(p,u-a,j,w+a,steel,j-y)
        if(j<110) {
          lit(p,u-a,j,1,1,'cce6ef',blue)
          lit(p,u+w-1,j,1,1,'8bb9cf',blue)
        }
      }
      lit(p,u,y,w,1,'dde4d8',ice)
    }
    // Bronze setbacks and brass diamond bracing at 270 Park Avenue.
    for(const [w,y] of [[24,B-feet(1388)],[32,86],[41,138],[50,200]]) {
      const u=1412-(w>>1)
      slab(p,u,y,w,basalt,'ribs')
      lit(p,u,y,w,2,'ab866b',gold)
      for(let i=0;i<2;i++) for(const d of [-1,1]) {
        const v=1412+(d*w>>1),h=R(w*.8)
        thread(p,i?v:1412,y+2+i*h,i?1412:v,y+2+(i+1)*h,'b69577','f4b474')
      }
    }
    require('./billionaires-row.cjs')(p,B)
    // Rooftop tanks and brick apartment rows on the East River.
    for(let u=752;u<1790;u+=19+floor(roll()*12)) {
      const w=20+floor(roll()*19)
      // Preserve the clock face, lower limestone terraces and Chrysler's wheel frieze.
      const yMin = u<906 && u+w>882 ? 225
        : u<1054 && u+w>1004 ? 290
        : u<1256 && u+w>1209 ? 270
        : u>976 && u<1134 ? 243 : 201
      const y=yMin+floor(roll()*Math.min(42,299-yMin))
      slab(p,u,y,w,pick([warm,stone,slate]),'brick')
      if(u%3===0) {
        for(let j=y+16;j<B;j+=12) p.r(u,j,w,1,'84685f')
        p.r(u+3,y,2,B-y,'b69582')
      } else if(u%3===1) {
        p.r(u,y-3,w,2,'4b4552')
        p.r(u,y-1,w,1,'d3afa1')
      }
      if(roll()<.43) {
        p.r(u+4,y-10,8,7,'6f514d')
        p.r(u+5,y-10,2,7,'c48e69')
        p.poly([[u+3,y-10],[u+8,y-14],[u+13,y-10]],'4b4352')
        for(const v of [u+4,u+11]) p.r(v,y-3,1,3,'4b4352')
      }
    }
  }

  // Lake Michigan, looking west. The open park at the south end gives way
  // to the Loop, the river, Navy Pier and finally the Gold Coast.
  function chicago() {
    companions([[760,179,35,slate],[828,174,40,stone],[889,146,34,teal],
      [939,131,32,slate],[984,149,27,steel],[1063,144,31,steel],
      [1105,132,27,slate],[1177,156,33,stone],[1213,109,23,slate],
      [1253,157,31,steel],[1330,128,26,teal],[1383,152,32,slate],
      [1440,126,37,steel],[1515,117,33,silver],[1567,142,24,steel],
      [1620,117,36,stone,'ribs'],[1671,149,38,teal],[1733,167,47,slate]])
    // One Museum Park's curving blue glass and white crescent.
    for(let j=138;j<B;j++) {
      const w=min(41,9+R(Math.sqrt(j-138)*6))
      row(p,818-w,j,w,steel,j)
      p.r(818-w,j,3,1,'c9d6d3')
    }
    // Willis: black bundled tubes stepping down at different floors,
    // interrupted by the paired dark bands of mechanical levels.
    for(const [u,y,w] of [[997,162,20],[1044,119,19],[1011,78,35],[1004,202,18],[1038,215,22]]) {
      slab(p,u,y,w,basalt)
      for(let j=y+1;j<B;j+=3) {
        p.r(u,j,1,3,'8196a6')
        p.r(u+w-2,j,2,3,'202d42')
      }
      if(w>30) p.r(u+17,y,2,B-y,'182a3e')
      for(const j of [89,127,170,214,258]) if(j>y) {
        p.r(u,j,w,5,'1c2336')
        p.r(u,j+2,w,1,'40526b')
      }
    }
    for(const x of [1019,1037]) {
      aerial(p,x,x<1024?26:31,78)
      p.r(x-3,73,7,5,'353f52')
    }
    // Aon Center with closely spaced white columns.
    slab(p,1126,112,40,silver,'ribs')
    for(let i=1127;i<1166;i+=3) p.r(i,114,1,206,'dae2d6')
    slab(p,1126,110,40,silver,'glass',118)
    // Two Prudential Plaza's diamond crown.
    slab(p,1093,163,28,slate,'ribs')
    p.poly([[1093,163],[1107,136],[1121,163]],'6e8aa3')
    p.poly([[1093,163],[1107,136],[1107,163]],'aeccd2')
    aerial(p,1107,111,138)
    for(const d of [-1,1]) thread(p,1107,136,1107+d*14,163,'e8e4cf',ice)
    // Aqua's undulating white balcony edges.
    slab(p,1176,170,29,teal)
    for(let j=171;j<B;j+=3) {
      const a=R(3*sin(j*.19)),b=R(4*cos(j*.12))
      p.r(1174+a,j,24-a+b,1,'cbdad7')
      p.r(1198+b,j,10-b,1,'90b0b6')
      for(let i=1178;i<1202;i+=4) if(roll()<.4) p.light(i,j+1,2,1,lamp(),.45)
    }
    // The St. Regis has three alternating glass frustums in each stack.
    for(const [u,y,a] of [[1220,189,0],[1240,148,1],[1260,100,0]]) {
      for(let j=y;j<B;j++) {
        const d=R((1+cos((j-100)*PI/49+a*PI))*2)
        row(p,u+d,j,27-2*d,d<2?teal:steel,j)
        p.light(u+d,j,1,1,'62accb',.42)
        if(j>=124&&j<=127) p.r(u+d,j,27-2*d,1,'344b64')
      }
    }
    // Trump International Hotel: successive rounded, offset setbacks.
    aerial(p,1327,71,112)
    for(const [u,y,w] of [[1315,112,23],[1306,154,33],[1305,214,46]]) {
      slab(p,u,y,w,steel)
      p.r(u+3,y,4,B-y,'aacbd3')
      lit(p,u,y,w,1,'c8dae0',ice)
    }
    // Stacked scalloped balconies of the two Marina City towers.
    for(const x of [1313,1341]) {
      p.r(x-6,205,12,8,'ae9788')
      slab(p,x-11,210,22,slate)
      for(let j=212;j<310;j+=5) for(let d=-2;d<=2;d++) {
        const u=x+d*5
        p.r(u-2,j,5,1,'d9c9b3')
        p.r(u-1,j+1,3,1,'b6aa9e')
        if(roll()<.45) p.light(u-1,j+2,2,1,lamp(),.45)
      }
    }
    // Lake Point Tower's dark rounded lobes and rooftop restaurant.
    slab(p,1416,169,22,slate)
    for(const u of [1401,1423]) {
      slab(p,u,176,26,basalt)
      p.r(u+5,176,3,144,'55697b')
    }
    // John Hancock's tapered walls and five massive X braces.
    const h=1496
    for(let j=111;j<B;j++) {
      const w=12+R((j-111)*.062)
      row(p,h-w,j,2*w+1,basalt,j)
      for(const d of [-1,1]) p.r(h+d*w-1,j,3,1,'243448')
    }
    for(let i=0;i<5;i++) {
      const v=111+41*i,w=12+R(i*2.54)
      p.r(h-w,v,2*w+1,3,'17263b')
      for(const d of [-1,1]) {
        p.line(h-d*w,v,h+d*(w+2),v+41,'9baab0')
        p.line(h-d*w,v+1,h+d*(w+2),v+42,'19273a')
      }
    }
    for(const d of [-1,1]) aerial(p,h+d*7,53,111)
    lit(p,h-12,112,25,2,'647d91',red)
    // The historic Michigan Avenue cliff, set back from the lakefront.
    for(const [x,y,w,c] of [[807,226,38,stone],[839,245,30,warm],[879,215,35,stone],
      [907,230,21,slate],[930,192,42,warm],[959,215,27,stone],[995,243,29,stone],
      [1032,208,27,warm],[1059,220,35,stone],[1097,213,23,slate],[1120,236,48,stone]]) {
      slab(p,x+2,y-5,w-6,c,'ribs')
      slab(p,x,y,w,c,'brick')
      lit(p,x-1,y,w+2,1,c[4],gold)
    }
    // Navy Pier's Centennial Wheel, sheds and lighthouse-red cupolas.
    wheel(1385,242,40,42,'7eceff')
    for(let i=0;i<9;i++) {
      const u=1292+i*19
      p.poly([[u,279],[u+9,272],[u+19,279]],'527083')
      p.r(u,279,19,41,'bd936d')
      for(let j=281;j<B-6;j+=10) for(let x=u+2;x<u+18;x+=5)lit(p,x,j,3,7,'35465c',gold,.45)
      p.r(u,289,19,2,'735855')
    }
    for(const u of [1292,1463]) {
      p.r(u-6,263,13,57,'d1a883')
      p.oval(u,263,6,6,'914249')
      p.r(u,252,1,9,'7a4f54')
      lit(p,u-3,268,7,4,'5e4d58',gold)
    }
  }

  // West across the valley, south Strip at left. The distant STRAT is
  // intentionally smaller in projection than a foreground hotel would be.
  function vegas() {
    const pink='ff6299',violet='b389ff'
    function hotel(x,y,w,c,trim,kind='ribs') {
      slab(far,x,y,w,c,kind)
      lit(far,x,y,w,2,c[4],trim)
      for(const u of [x,x+w-2]) lit(far,u,y,2,B-y,c[3],trim)
    }
    function wing(x,y,w,c,curve) {
      // Sweeping bronze hotel ribbons arc across the north Strip.
      for(let i=0;i<w;i++) {
        const h=R(curve*sin(PI*i/w)),u=x+i
        const stripe=abs(i/w-.3)<.12
        for(let j=y+h;j<B;j++) {
          const n=j-y-h
          const a=(i<w*.6?2:1)+(stripe?1:0)
          far.r(u,j,1,1,n%5?c[a]:c[4])
          if(n%5===0) far.light(u,j,1,1,i%12?'db8049':gold,.31)
          if(n%5===2&&roll()<.38) far.light(u,j,1,1,lamp(),.54)
        }
        lit(far,u,y+h,1,3,c[4],gold)
      }
    }
    // Mandalay gold glass, Luxor's dark pyramid, then the blue towers
    // and off-axis facades of CityCenter.
    hotel(661,160,91,amber,gold)
    hotel(750,188,42,amber,gold)
    for(let i=0;i<130;i++) {
      const w=R(i*.83)
      p.r(785-w,190+i,w*2+1,1,i%3?'383655':'5e5272')
      p.r(785-w,190+i,w+R(i*.27),1,i%3?'64527a':'90738a')
      if(i%4===0) for(let d=-w+2;d<w;d+=4) if(roll()<.44) p.light(785+d,190+i,2,1,lamp(),.43)
      lit(p,785-w,190+i,1,1,'f7c581',gold)
      lit(p,785+w,190+i,1,1,'cb8666','ff8542')
    }
    lit(p,784,188,3,3,'fff8c7',ice)
    hotel(835,138,54,slate,violet,'glass')
    hotel(877,153,49,teal,blue,'glass')
    hotel(912,111,46,steel,ice,'glass')
    hotel(956,124,39,steel,blue,'glass')
    for(let j=178;j<B;j++) {
      const d=R((j-178)*.12)
      row(far,860-d,j,25,steel,j)
      row(far,889+d,j,27,teal,j)
    }
    // Bellagio's curved cream wings with a raised central pavilion.
    for(let i=-66;i<=66;i++) {
      const u=955+i,v=182+R(13*sin(abs(i)*PI/82))
      p.r(u,v,1,B-v,sand[3])
      for(let j=v+8;j<B;j+=5) {
        p.r(u,j,1,3,i%4?'946763':'bd8b69')
        if(i%4&&roll()<.55) p.light(u,j,1,2,lamp(),.38)
      }
      lit(p,u,v,1,2,sand[4],gold)
      lit(p,u,v+5,1,1,sand[2],'f2914b')
    }
    for(const [x,v,w] of [[889,181,13],[946,164,18],[1006,182,14]]) {
      slab(p,x,v,w,sand,'ribs')
      p.poly([[x-1,v],[x+w/2,v-7],[x+w+1,v]],'967161')
      lit(p,x-1,v,w+2,2,sand[4],gold)
    }
    // Paris hotel with mansard roof, then the Eiffel replica in front.
    hotel(1053,168,77,stone,pink)
    far.r(1053,152,77,18,'504b6b')
    for(let x=1056;x<1130;x+=8) {
      far.poly([[x-2,163],[x+1,157],[x+4,163]],'c49b81')
      lit(far,x,162,3,4,'edb58a',gold)
    }
    lit(far,1053,152,77,1,'ffdaa4',pink)
    const tx=1032
    const radius=y=>R(2+47*((y-109)/211)**2.65)
    const width=y=>2+floor((y-109)/23)
    for(const d of [-1,1]) {
      for(let j=109;j<B;j++) {
        const w=width(j),u=tx+d*radius(j)
        p.r(u-(w>>1),j,w,1,'864353')
        lit(p,u-(w>>1),j,1,1,'ffc580',gold)
        lit(p,u+(w>>1),j,1,1,'b15a42','ee7d29')
        if(j%6===0&&j<314) p.line(u-(w>>1),j,tx+d*radius(j+6)+(w>>1),j+6,'ef9853')
      }
      for(let j=129;j<239;j+=12) {
        const a=tx+d*radius(j),b=tx-d*radius(j+12)
        p.line(a,j,b,j+12,'ad6043')
        thread(p,a,j,b,j+12,'f1a353','ff9b37',3)
      }
    }
    for(let i=-30;i<=30;i++) {
      const y=275+R((i/30)**2*20)
      lit(p,tx+i,y,1,3,'b15733',gold)
    }
    for(const [v,w] of [[111,12],[226,28],[262,50]]) {
      p.r(tx-w/2,v,w,7,'924553')
      lit(p,tx-w/2,v,w,2,'ffc275',gold)
      lit(p,tx-w/2,v+5,w,1,'f5ae5d','ffa040')
    }
    aerial(p,tx,97,111)
    // Paris balloon with copper ribs and blue enamel.
    p.r(1089,235,5,85,'653d66')
    p.oval(1091,224,20,22,'3d3f85')
    for(let j=-20;j<=20;j++) {
      const r=Math.sqrt(400-j*j)
      for(const i of [-.9,-.6,0,.6,.9]) lit(p,1091+r*i,224+j,1,1,'e8a063',gold)
    }
    for(const v of [216,232]) lit(p,1072,v,39,2,'e97580',pink)
    // Caesars' marble arcades, behind the High Roller.
    for(const [x,v,w] of [[1128,180,51],[1179,164,58],[1237,199,62]]) {
      hotel(x,v,w,stone,gold,'brick')
      for(let u=x;u<x+w;u+=7) far.r(u,v,2,320-v,'f3dcc3')
      lit(far,x-1,v,w+2,3,'f9d6a5',gold)
      lit(far,x-1,v+12,w+2,2,'ffe0b9','ff9552')
    }
    wheel(1207,208,87,28,pink)
    // Venetian and Palazzo towers with a brick campanile.
    hotel(1301,159,62,sand,gold)
    hotel(1360,135,81,stone,'fff0bc')
    hotel(1382,126,37,stone,'ffcc7b')
    slab(p,1310,214,21,warm,'ribs')
    p.r(1308,195,25,20,'f2d3ab')
    for(let i=1310;i<1331;i+=5) lit(p,i,197,3,14,'75575a',gold)
    p.poly([[1306,195],[1320,162],[1334,195]],'57958c')
    p.poly([[1306,195],[1320,162],[1321,195]],'90ba9e')
    lit(p,1320,158,1,7,'deb879',gold)
    wing(1451,121,102,warm,-13)
    wing(1555,99,88,amber,12)
    hotel(1624,161,56,slate,pink)
    // The Sphere is a globe of individually addressable LED tiles. Draw
    // an original aurora flowing across the curved display, with a dark rim.
    const palette=['352250','4d3b88','584dc2','357ede','57dce0','eee58d','feac6e','ff6989','c33b93']
    for(let y=-61;y<=61;y++) {
      const r=R(Math.sqrt(61*61-y*y))
      for(let x=-r;x<=r;x++) {
        const z=Math.sqrt(max(0,61*61-x*x-y*y))
        const f=.47+.23*sin(.069*x+.052*z)+.27*cos(y*.092+.046*z)
        const i=R(f*8)
        const c=palette[z<11?0:z<22?max(1,i-3):i]
        const u=1410+x,v=252+y
        p.r(u,v,1,1,(x+2*y)%4===0?'57395b':c)
        if((x+y)%3!==0) p.light(u,v,1,1,c,.92)
      }
    }
    // STRAT observation pod and antenna at the far north end.
    aerial(p,1734,62,107)
    for(let y=116;y<B;y++) {
      const w=R(5+11*((y-116)/204)**3)
      p.r(1734-w,y,2*w,1,'9e7e80')
      p.r(1734-w,y,w,1,'ffdeb3')
      lit(p,1735,y,1,1,'a46369',pink)
    }
    for(const [v,w] of [[96,10],[101,19],[106,29],[111,38],[116,32],[121,24],[126,15]]) {
      p.r(1734-(w>>1),v,w,5,'704b69')
      lit(p,1734-(w>>1),v,w,2,'fbc39f',v%2?pink:gold)
    }
    // Streetfront fountain jets and lit marquees.
    for(let i=-12;i<=12;i+=2) {
      const v=R(274-24*(.55+.45*cos(i*.78)))
      thread(p,950+4*i,298,950+5*i,v,'fff6d8',ice)
      thread(p,949+4*i,298,949+5*i,v+5,'b4dde3',blue,3)
    }
    for(const [u,w,c] of [[829,49,blue],[1032,52,pink],[1109,49,gold],[1283,79,pink],[1503,113,gold],[1671,74,blue]]) {
      p.r(u,268,w,52,'704561')
      for(let j=0;j<4;j++) lit(p,u,268+j*5,w,2,'f19476',j%2?c:'ffdd99',.95)
      for(let i=2;i<w;i+=4) lit(p,u+i,266,2,2,'ffedc8',ice)
      for(let i=3;i<w-3;i+=8) {
        lit(p,u+i,288,5,23,'896070',c,.57)
        p.r(u+i+1,290,3,21,'412f4e')
      }
    }
  }

  if(id==='new-york') manhattan()
  if(id==='chicago') chicago()
  if(id==='las-vegas') vegas()
}

