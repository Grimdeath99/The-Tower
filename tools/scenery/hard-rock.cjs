'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Finished design, Strip elevation. The Skyscraper Center, complex 6483.
// Both roofs share a datum. The resort wing is foreshortened behind the guitar.
module.exports=function hardRock(p,cx,ground=320) {
  const {round:R,floor,min,max,abs,sin}=Math
  const h=ft(660),roof=ground-h,west=ground-ft(335)
  const water='9be9ff',ice='edffff',silver='a4bfd0',steel='536888',ink='122646'
  const gold='ffbd66',amber='ff9263',aqua='4cf7ff',pink='fc55be'
  // Light-map tags are read only inside the guitar by district.gdshader.
  // Leave ordinary hotel windows on their normal dusk schedule. The RGB
  // channels retain the steady facade colours for reduced motion.
  const strip=248/255, rim=247/255, string=246/255, halo=245/255,
    pane=244/255, fret=243/255, canopy=242/255
  const lamps=['ffc677','ffe7bb','8dcfff','ed9679','ffcc8d','849cee']
  const bar=(x,y,w,height,c,glow,t=.33)=>{
    p.r(cx+x,y,w,height,c)
    if(glow) p.light(cx+x,y,w,height,glow,t)
  }
  function seed(bay,row) {
    const n=Math.imul(bay+203,7019983)^Math.imul(row+1,2589457)
    return Math.imul(n^(n>>>9),4954639)>>>1
  }

  // Re-clad West Tower with horizontal silver bands and a stepped crown.
  function resort(x,w,dy,dark) {
    const y=west+dy
    bar(x,y,w,ground-y,dark?steel:silver)
    const glass=dark?['233553','314569','405474']:['385b7e','577e9c','678fa9']
    for(let i=0;i<27;i++) {
      const row=y+6+3*i
      bar(x,row,w,1,dark?'556380':'b2cad6',i%5===0?'476298':null)
      for(let j=1;j<w-1;j+=3) {
        const d=seed(j+x,i),glow=d%9<2?lamps[d%6]:null
        bar(x+j,row+1,min(3,w-1-j),2,glass[d%3])
        if(glow) p.light(cx+x+j,row+1,min(2,w-1-j),1,glow,.32+(d%17)*.021)
      }
    }
    bar(x,y,w,1,ice,'95deff')
    bar(x,y+3,w,2,dark?'415071':steel,'5855bf')
    bar(x,y,1,ground-y,dark?steel:silver,'8b89d8')
  }
  resort(-76,18,8,true)
  resort(-60,68,4,false)
  resort(-67,15,0,false)

  // Reflective glazing and programmable horizontal strips. Work exclusively
  // in local coordinates so changing the atlas layout cannot change a bay.
  const glass='102246 113461 174680 185ba1 2474b9 328aca 50abde 80d3ed b3edfc'.split(' ')
  const leds='226dd9 338afe 47ceff 7cf6ff 49c5ff 4d80ff 6a5afc 9b56e7 e44ae5 ff61b8 e64ed5 9e44da 683fdf 483dd4 2850dd'.split(' ')
  // Projected half-widths keyed by distance below the neck. Two contours
  // on the treble shoulder carve out the curved, single-cutaway silhouette.
  function contour(keys,v) {
    for(let i=1;i<keys.length;i++) {
      const [a,u]=keys[i-1],[b,w]=keys[i]
      if(v<=b) return R(u+(w-u)*(v-a)/(b-a))
    }
    return keys[keys.length-1][1]
  }
  const bass=[[0,14],[19,14],[24,24],[28,34],[34,42],[41,47],[49,50],
    [58,51],[66,49],[78,43],[85,41],[92,42],[99,46],[115,58],
    [125,63],[137,66],[146,66],[156,64],[166,59],[177,48],[185,30],[198,25]]
  const treble=[[0,14],[34,14],[43,15],[48,17],[52,20],[54,25],[55,30]]
  const horn=[[36,42],[39,46],[44,49],[52,51],[60,51],[67,49],[80,42],
    [87,41],[95,43],[102,48],[116,59],[126,64],[136,66],[146,66],
    [156,64],[166,59],[177,48],[185,30],[198,25]]
  const notch=[[36,39],[39,38],[45,37],[50,35],[53,32],[55,29]]
  const pitch=h/42
  for(let v=0;v<h;v++) {
    const row=floor(v/pitch),phase=v-Math.ceil(row*pitch)
    const left=-contour(bass,v),right=v<55?contour(treble,v):contour(horn,v)
    const y=roof+v
    const span=(a,b)=>{
      for(let x=a;x<=b;x++) {
        const d=seed(floor((x+1)/4),row),edge=min(x-a,b-x)
        const reflect=abs(x+33-.22*v+6*sin(v*.05)),haze=x+v*.16
        const stripe=abs(x)>13 && (x+80)%4===0
        let tone=4+(x<0?1:0)-(v>117?1:0)-(v>161?1:0)
        if(reflect<9 || (haze>34 && haze<42)) tone++
        if(reflect<4 || (haze>37 && haze<39)) tone++
        if(stripe || d%17<2) tone--
        if(edge<6) tone-=2
        let c=glass[min(8,max(0,tone))],light='000000',t=pane
        if(phase===0) {
          const u=floor(row*.63+3.1*sin(x*.047+row*.11)+15)%leds.length
          c=glass[max(0,tone-2)]
          light=leds[u]; t=strip
        } else if(phase===1 && !stripe && d%11<3 && edge>2) {
          light=lamps[d%6]
          t=.35+.021*(d%15)
        }
        if(edge===0 || v===0) {c=ink;light='2656da';t=rim}
        else if(edge===1 || v===1) {c=x<0?ice:water;light=x<0?aqua:'cc86ff';t=rim}
        bar(x,y,1,1,c,light,t)
      }
    }
    span(left,right)
    if(v>=36 && v<55) span(contour(notch,v),contour(horn,v))
  }

  // The actual strings are light strips. Dark backing under the neck,
  // then six independent silver rails over the open glass to the bridge.
  const bridge=roof+R(pitch*30)
  bar(-11,roof,23,85,ink,'1b235e',halo)
  for(let j=1;j<=18;j++) bar(-11,roof+R(j*pitch),23,1,steel,'616fcd',fret)
  for(const s of [-1,1]) {
    bar(11*s,roof,1,86,silver,'649bff',rim)
    bar(12*s,roof,1,86,steel,'395cd5',rim)
  }
  for(const y of [roof+86,roof+116,bridge]) {
    bar(-14,y,29,5,ink,'213383',halo)
    bar(-14,y,29,1,water,'72b9ff',fret)
    bar(-14,y+3,29,1,steel,'5571cc',fret)
  }
  for(const x of [-10,-6,-2,2,6,10]) {
    bar(x+1,roof,1,bridge-roof+2,'214374','4349cb',halo)
    bar(x,roof,1,bridge-roof+3,ice,'ffe4ff',string)
    bar(x-1,bridge+1,3,2,silver,'ff98da',string)
    bar(x,bridge+1,1,1,ice,'ffffff',string)
  }

  // Street-front exhibition space, entrance canopy and bronze doors.
  for(let i=-78;i<=78;i++) {
    const y=ground-16-R(6*sin(i*.046)**2)
    bar(i,y,1,ground-y,ink)
    bar(i,y,1,1,ice,aqua,canopy)
    bar(i,y+2,1,1,'3973af','5057de',canopy)
    bar(i,y+4,1,1,silver,pink,canopy)
    if(i%5!==0) {
      bar(i,y+5,1,ground-6-y,i%3===0?'2f5985':'4678a3','353e90')
      bar(i,ground-9,1,7,'957e79',i%3===0?amber:gold)
    } else bar(i,y+5,1,ground-5-y,steel,'5776ba')
  }
  for(const s of [-1,1]) {
    for(let i=0;i<5;i++) {
      const w=2*i+1
      bar(47*s-i,ground-16+i*2,w,1,water,'53e6ff',canopy)
    }
  }
  bar(-31,ground-18,63,18,ink)
  bar(-27,ground-19,55,1,silver,pink)
  bar(-24,ground-21,49,2,steel,'5645ab')
  bar(-22,ground-22,45,1,water,'99dfff',canopy)
  sign(p,cx,ground-17,'HARD ROCK','fff0b0','fff49b')
  bar(-34,ground-11,69,2,silver,'ee519e',canopy)
  bar(-34,ground-10,69,1,ice,'ffe4a9')
  for(let i=-29;i<=29;i+=5) {
    bar(i,ground-9,1,9,steel,'4a66a1')
    bar(i+1,ground-9,3,8,'8f8996','995c48')
    bar(i+1,ground-8,3,4,'dcc4a1',gold)
    bar(i+2,ground-5,1,4,ink)
  }
}
