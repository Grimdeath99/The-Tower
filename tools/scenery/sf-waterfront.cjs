'use strict'

// Distant San Francisco, viewed from the Pacific. Draw the city all the way
// through the waterline so a slight vertical camera shift won't expose sky.
module.exports = function sanFranciscoWaterfront(p,seed) {
  const {round:R,abs,floor,sin,cos,min,max} = Math
  const bottom=320,shore=297
  let state=(seed|0)^0x933d4ab1
  function rand() {
    state=(Math.imul(state,1664525)+1013904223)|0
    return (state>>>0)/4294967296
  }
  const int=(a,b)=>a+floor(rand()*(b-a+1))
  const pick=a=>a[int(0,a.length-1)]
  const lamp=()=>pick(['f6d69d','ffe6ba','efac72','c9e5e9'])
  const lit=(x,y,w,h,day,night,threshold=.33)=>{
    p.r(x,y,w,h,day)
    p.light(x,y,w,h,night,threshold)
  }
  const beacon=(x,y)=>lit(x,y,1,1,'c47666','ff9984',.16)

  // A low saddle behind the south tower leaves a pale gap in the skyline.
  // The distant Sutro mast stands on a second, more distant ridge.
  const contour=[
    [1425,297],[1431,288],[1440,282],[1448,269],[1461,260],[1474,251],
    [1485,250],[1501,257],[1524,263],[1546,264],[1580,258],[1615,266],
    [1659,263],[1698,262],[1747,255],[1785,248],[1820,236],[1844,242],
    [1885,257],[1912,265],[1958,253],[1996,242],[2042,246],[2084,259],
    [2129,249],[2157,242],[2179,245],[2200,251],[2238,246],[2271,238],
    [2319,249],[2385,265],[2428,249],[2490,243],[2526,252],[2560,259]
  ]
  const ridge=[]
  for(let i=1;i<contour.length;i++) {
    const [u,v]=contour[i-1],[a,b]=contour[i]
    for(let x=u;x<a;x++) {
      const t=(x-u)/(a-u)
      const y=R(v+t*(b-v)+sin(x*.17)+.7*cos(x*.39))
      ridge[x]=y
      p.r(x,y,1,bottom-y,x>2040?'8da5a2':'91a49c')
      p.r(x,y+3,1,bottom-y-3,'839699')
      if(x%3===0) p.r(x,y+1,1,int(2,5),'aec0a6')
    }
  }
  function cypress(x,y,r,near=false) {
    // Broad, wind-pruned crowns, in cool greens to recede into the haze.
    const shade=near?'486876':'65858a',leaf=near?'60836e':'7a9a85'
    p.r(x,y-r,1,r+1,shade)
    p.oval(x+1,y-r,r,1+floor(r*.35),shade)
    p.oval(x-1,y-r-1,r-1,1,leaf)
    if(r>2) p.oval(x+1,y-r-2,r-2,1,leaf)
    p.r(x+1-r,y-r-2,2,1,near?'9ea77b':'a1b390')
  }
  for(let x=1442;x<2560;x+=int(2,7)) {
    if((x>1550&&x<1788)||(x>1471&&x<1490)) continue
    cypress(x,ridge[x]+2,int(2,4))
  }

  // Small office blocks behind the best-known towers. Many local facades
  // are warm stone against a blue-grey curtain wall, with a bright cornice.
  const slate=['647795','8197ac','a9bacc','ced7db']
  const stone=['787f8f','a29995','cebfaf','e6d9c2']
  const jade=['58778e','7295a1','91b8bd','c3d8d1']
  const pearl=['70849b','97a7b3','c2cacc','f1e7d4']
  function office(x,y,w,c,kind=0) {
    const h=bottom-y,corner=x+R(w*.66)
    p.r(x,y,w,h,c[1])
    p.r(x,y,corner-x,h,c[2])
    if(kind===1) p.r(x+2,y,2,h,c[3])
    for(let j=y+2;j<shore;j+=3) {
      if(!kind) {
        p.r(x,j,w,1,c[1])
        p.r(corner,j,x+w-corner,1,c[0])
      }
      const bank=rand()*.45+.12
      for(let i=x+1;i<x+w-1;i+=3) {
        if(kind) p.r(i,j,1,2,i<corner?c[1]:c[0])
        else if(rand()<.2) p.r(i,j,2,1,c[3])
        if(rand()<bank) p.light(i,j,1,1,lamp(),.27+.54*rand())
      }
    }
    if(kind===2) for(let u=x+2;u<x+w-2;u+=3) p.r(u,y,1,h,c[3])
    p.r(x+w-1,y,1,h,c[0])
    p.r(x,y,w,1,c[3])
    if(w>12) p.r(x+2,y-2,w-5,2,c[1])
  }
  for(const [x,y,w,c,k] of [
    [1501,250,10,pearl,1],[1514,248,8,stone,1],[1556,238,12,slate],
    [1566,224,14,pearl,2],[1580,241,10,slate,1],[1607,225,12,jade],
    [1623,229,13,pearl,1],[1634,219,11,slate],[1653,229,12,stone],
    [1660,217,14,slate],[1678,229,13,jade],[1692,221,11,pearl,1],
    [1707,231,20,slate],[1732,227,10,jade],[1749,243,13,pearl,2],
    [1771,241,16,slate,1],[1825,220,10,pearl,1],[1857,233,12,stone],
    [1895,244,10,pearl],[1923,235,10,stone,1],[1958,228,13,slate,1]
  ]) office(x,y,w,c,k)

  // Coit Tower's fluted concrete column and open lantern on Telegraph Hill.
  const coit=1480
  p.r(coit-3,233,7,20,'998f87')
  p.r(coit-3,233,5,20,'e4d7b8')
  p.r(coit-2,233,1,20,'ffedc8')
  p.r(coit,233,1,20,'c7baa4')
  p.r(coit-4,229,9,6,'ddd5bf')
  for(let u=-3;u<=3;u+=2) lit(coit+u,230,1,4,'5e6876','ffe5a7')
  lit(coit-4,228,9,1,'fff1d2','ffda9d')
  p.r(coit-6,249,13,4,'dfcaaf')
  for(let x=1461;x<1500;x+=3) cypress(x,ridge[x]+2,int(2,4))

  for(let i=0;i<20;i++) {
    const x=1453+(i*19)%48,y=ridge[x]+4+(i*7)%11
    cypress(x,y,2+i%3)
  }

  // Transamerica. A pale quartz pyramid with an unbroken white shaft
  // above the office windows and two squared-off service wings.
  for(let j=204;j<=shore;j++) {
    const w=R((j-204)*.139)
    const x=1598
    p.r(x-w,j,w*2+1,1,'8c9dad')
    p.r(x-w,j,w+1,1,'f0e2c7')
    p.r(x+w,j,1,1,'6f8198')
    if(j<230) lit(x-w,j,1,1,'fff7d7','ffdeac',.26)
    else if(j%2===0) {
      for(let i=x-w+1;i<x+w;i+=2) {
        p.r(i,j,1,1,'748696')
        if(rand()<.41) p.light(i,j,1,1,lamp(),.27+.48*rand())
      }
    }
  }
  beacon(1598,203)
  for(const x of [1590,1604]) {
    p.r(x,230,3,44,'98a6ac')
    p.r(x,230,1,44,'eee5d3')
    p.r(x,230,3,1,'f9eed1')
    for(let j=231;j<249;j+=3) lit(x+1,j,1,1,'8a989c','d5bc8e',.38)
  }
  // 555 California: narrow facets and bronze window returns in the granite.
  for(let i=0;i<17;i++) {
    const x=1613+i,y=214+((i%3===0)?0:2)+(i>=14?4:0)
    p.r(x,y,1,bottom-y,['b68e87','967877','816976'][i%3])
    for(let j=219;j<shore;j+=3) if(j>=y && i%3 && rand()<.35) p.light(x,j,1,1,lamp(),rand()*.48+.25)
  }
  // Pelli Clarke's rounded glass tower, with a wave of light on the crown.
  for(let j=184;j<=shore;j++) {
    const x=1650,w=j===184?4:R(10-4*((j-269)/85)**2)
    p.r(x-w,j,2*w+1,1,'809ab0')
    p.r(x-w,j,w+1,1,j%2?'abc4d3':'90adc2')
    p.r(x+1,j,w-1,1,j%2?'95aebf':'738ca8')
    p.r(x-R(w*.55),j,2,1,j%2?'d4e2e3':'b1c6cc')
    p.r(x+w,j,1,1,'6f8198')
    p.r(x+R(w*.6),j,1,1,'a2becc')
    for(let i=1-w;i<w;i++) {
      if(j<197) {
        const c=j<190+R(2*sin(i*.52))?'a6efff':'539ae4'
        lit(x+i,j,1,1,j%3===0?'a1b7c8':'c5d5d9',j%3===0?'5274ba':c)
      } else if(j%2===0&&i%2===0&&rand()<.4) p.light(x+i,j,1,1,lamp(),.29+.48*rand())
    }
  }
  lit(1646,184,9,1,'e8ece0','c0edff')
  // 181 Fremont, exposed diagonal braces and sloping crown.
  office(1676,219,12,jade)
  p.poly([[1676,220],[1687,207],[1687,220]],'7898a3')
  p.line(1676,220,1687,207,'c7ded5')
  p.r(1687,206,1,14,'708497')
  beacon(1687,205)
  for(let i=0;i<3;i++) {
    const v=219+21*i
    p.line(1676,v,1687,v+21,'c4d6ce')
    p.line(1687,v,1676,v+21,'9fb9c2')
  }
  // A closer glass and stone street wall interrupts the office grid.
  for(const [x,y,w,c,k] of [
    [1561,247,11,stone,2],[1576,234,11,slate],[1581,262,13,pearl,1],
    [1607,251,10,pearl,2],[1610,262,15,stone,1],[1628,239,14,slate,1],
    [1639,253,9,pearl],[1654,245,13,jade,1],[1670,257,17,stone,1],
    [1689,243,12,slate],[1700,239,11,jade,2],[1712,256,17,stone,1],
    [1742,247,15,stone,2]
  ]) office(x,y,w,c,k)

  // Sutro Tower across the southern ridges. White bands alternate with
  // aviation orange, and the arms flare out above the waist of the frame.
  const sutro=2161
  for(const d of [-1,0,1]) {
    const x=sutro+d*6
    p.r(x,195,1,13,'b27d6f')
    for(let i=197;i<207;i+=4) p.r(x,i,1,2,'e9e3ce')
    beacon(x,195)
    for(let i=0;i<36;i++) {
      const w=2+R(abs(i-18)*.22)
      p.r(sutro+d*w,207+i,1,1,i%10<5?'ad7b70':'dfddcd')
    }
  }
  for(const [w,y] of [[7,207],[5,215],[3,225],[5,235]]) {
    p.r(sutro-w,y,w*2+1,2,'9f786f')
    p.r(sutro-w,y,2*w+1,1,'e1cfc1')
  }

  // Italianate row houses. Projecting window bays, cornices and parapets
  // follow short, stair-stepped streets with intermittent breaks for trees.
  const wash=['d3bcab','d9cdb6','c8c0b9','c4ccc1','dcc0ac','d1c7bb']
  const walls=['d9b095','debca0','eeceab','cdc4b1','be9f91','abc1bc','cda994','e5d6ba']
  function house(x,y,w,back) {
    const wall=pick(back?wash:walls)
    const shade=back?'9da1a1':'8e8386'
    const trim=back?'dbd7c7':'f5dabe'
    const pane=back?'8b959f':'626f82'
    const side=w>6?2:1,at=x+w-side
    const cap=pick(back?['969b9e','a5958a']:['a17466','837578','a87d70','8b7b76'])
    p.r(x,y,w,bottom-y,wall)
    p.r(at,y,side,bottom-y,shade)
    p.r(x,y,w,1,cap)
    p.r(x,y+1,w-side,1,trim)
    if(rand()<.18 && w>5) {
      p.poly([[x,y],[x+(w>>1),y-3],[x+w-1,y]],cap)
      p.r(x+2,y,2,1,trim)
    } else if(rand()<.46) p.r(x+w-3,y-2,2,2,shade)
    const bay=w>6 && rand()<.68
    for(let v=y+3;v<shore-1;v+=back?4:5) {
      if(bay) {
        p.r(x+1,v-1,5,4,trim)
        p.r(x+1,v+2,5,1,shade)
      }
      for(let u=x+1;u<at;u+=2) {
        const h=back?1:2
        p.r(u,v,1,h,pane)
        if(rand()<(back ? .26 : .37)) p.light(u,v,1,h,lamp(),.29+rand()*.5)
      }
    }
  }
  for(let n=0;n<3;n++) {
    for(let x=1432+n*4;x<2560;) {
      const w=int(5,9),u=x+(w>>1)
      if(u>=2560) break
      const level=ridge[u]+n*13+int(-3,4)
      // Let the white Coit lantern and the lip of Pioneer Park stand clear.
      const park=n===0 && (abs(u-coit)<18 || abs(u-sutro)<18)
      const gap=(u>1872&&u<1938) || (u>2200&&u<2284)
      if(!park&&level<shore-2) {
        if(rand()<(gap ? .62 : .17)) cypress(x+3,level+6,int(2,5))
        else house(x,level,w,n===0 || abs(u-1539)<22)
      }
      x+=w+int(0,1)
    }
  }

  // A ribbon of lower, closer cypress and eucalyptus along the Presidio.
  // Leave the rest of the coast built up with low waterfront sheds.
  for(let x=1425;x<2560;x++) {
    const v=R(290+2*cos(x*.061)+sin(x*.15))
    p.r(x,v,1,bottom-v,'7f8e84')
    p.r(x,v+2,1,3,'718985')
    if(x>1430 && x%4===0) cypress(x,v+1,int(2,4),true)
  }
  for(let x=1436;x<2560;x+=int(12,21)) {
    if(abs(x-1539)<32 || x>1788&&x<1850 || x>1950&&x<2060) continue
    const w=int(10,18),v=int(285,290)
    p.r(x,v,w,shore-v,'c5afa0')
    p.r(x,v,w,1,'906e65')
    p.r(x+1,v+1,w-2,1,'e9cfb0')
    for(let u=x+2;u<x+w-1;u+=3) {
      p.r(u,v+3,2,3,'727b84')
      if(rand()<.45) p.light(u,v+3,1,2,lamp(),.36)
    }
  }
  p.r(1425,shore-2,1135,2,'757b84')
  p.r(1425,shore-3,1135,1,'b1a69a')
  for(let x=1432;x<2560;x+=int(5,14)) {
    lit(x,shore-3,1,1,'f1cc98',lamp(),.24)
    if(rand()<.28) p.r(x,shore-2,1,2,'4d6270')
  }
}

