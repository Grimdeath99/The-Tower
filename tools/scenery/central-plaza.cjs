'use strict'

const {px}=require('./hong-kong-scale.cjs')

// Wan Chai, viewed across the harbour. Heights from The Arup Journal
// 4/1993, pp. 16–21 and Central Plaza's Technical & Fitting-Out Guides.
// The projected breadth is estimated from the 2,200 m² floor plate.
// An equilateral plan with 50.6 m faces and 11.5 m clipped corners
// gives about 2,173 m² and a 62.1 m span across the two visible faces.
module.exports = function centralPlaza(p,cx,ground=320) {
  const {abs,round,floor,min,max}=Math
  const y=m=>ground-px(m)
  const w=px(50.6+11.5), l=-floor(w/2), r=l+w-1
  const base=y(30.5), shoulder=y(265.9), roof=y(309), seat=y(314), tip=y(373.9)
  const brass='e8b26a', gilt='fff0ac', silver='d2dbdc', shadow='524b55'
  const panes=['ffcd84','ffe4a0','e8f4fd','f9dbae','ffecbf']
  function bar(x,v,width,height,c,light,t=.32) {
    p.r(cx+x,v,width,height,c)
    if(light) p.light(cx+x,v,width,height,light,t)
  }
  const dot=(x,v,c,light,t)=>bar(x,v,1,1,c,light,t)

  // Open podium. The perimeter columns double their pitch below the
  // transfer structure. Draw each course from absolute elevations.
  bar(l,base,w,ground-base,'415865')
  for(let m=-27.6;m<28;m+=9.2) {
    const x=px(m)
    bar(x,base,px(2.8),ground-base,'8f9788')
    bar(x,base,1,ground-base,'d3c4a0')
    if(x+px(6.2)<=r)bar(x+px(3),y(17),px(3.2),px(10),'bca987','f5bc70',.47)
  }
  for(const z of [1.7,7,18.5,25])bar(l,y(z),w,1,brass,'ffc175')
  bar(l,base,w,y(25)-base,shadow)
  bar(l,base,w,1,gilt,'ffe1a1')

  // The gold curtain wall reflects a cool wedge of sky in one facet
  // and a broken band of neighbouring rooftops in the lower glazing.
  const gold='494554 65555a 896a5d ad825f c79865 e6b571 f4d294 fbe8bc'.split(' ')
  const pearl='36495e 536172 718391 919fa1 aeb9b6 c8d2cf e0e5d7 fff7d9'.split(' ')
  const corner=px(11.5/2)
  const plant=new Set([0,20,21,41,42])
  let z=30.5
  for(let i=0;i<63;i++) {
    const service=plant.has(i), lobby=i===40
    const bottom=y(z)
    z+=service?4.64:lobby?7:3.6
    const top=y(z),t=i/62
    for(let x=l;x<=r;x++) {
      const d=abs(x), q=(x-l)/(w-1), bay=floor(d/px(4.6))
      const seed=(bay*157+i*41+i*i*13+bay*i*7+(x<0?27:0))%101
      const cool=d<corner || d>=r-px(3.1)
      const mullion=d%px(4.6)===0
      const palette=cool?pearl:gold
      let a=x<0?4:2
      if(q>.17+t*.09 && q<.25+t*.1)a++
      if(q>.58+t*.13 && q<.78+t*.11)a+=2
      if(t<.28+(bay%3)*.07)a--
      if(mullion)a++
      if(cool)a=d<corner?3+(x<0?2:0):2
      const glow=(!service && !mullion && (seed<43 || lobby))?panes[seed%panes.length]:null
      bar(x,top,1,bottom-top,palette[min(7,max(0,a))],glow,.26+seed*.008)
      dot(x,top,palette[max(0,a-2)])
      if(service){
        dot(x,top,'9da4a0')
        dot(x,bottom-1,shadow)
      }
    }
  }
  // Ceramic-frit vertical inlays with neon behind them, divided at
  // the plant floors and at the double-height sky lobby.
  for(const dir of [-1,1]) {
    for(const m of [5.75,28.5]) {
      const x=dir*px(m)
      bar(x,shoulder,1,base-shoulder,dir<0?gilt:brass,'ebac56',.36)
    }
    for(let j=0;j<3;j++) {
      const x=dir*px(11.5+j*4.6)
      for(const [a,b] of [[37,100],[117,177],[199,265.9]]) {
        const top=y(b-j*3.6), end=y(a+(2-j)*3.6)
        bar(x,top,1,end-top,dir<0?'ffda8c':'ddaf71','ffd475',.24+j*.07)
      }
    }
  }

  // Glazed pyramid. The broad triangular sheets carry horizontal frit
  // and downslope mullions. Three gilded legs converge on the mast seat.
  for(let v=roof;v<=shoulder;v++) {
    const t=(v-roof)/(shoulder-roof)
    const d=round((w-1)*t/2)
    for(let x=-d;x<=d;x++) {
      const u=x/max(1,d)
      const centre=abs(u)<11.5/62.1
      const rib=abs(abs(u)-.62)<.05
      const stripe=(v-roof)%px(3.6)===0
      const value=(centre?5:x<0?4:2)+(rib?2:0)+(stripe?0:1)
      dot(x,v,(centre?pearl:gold)[min(7,value)],stripe?null:x<0?'c88133':'835536',.38)
    }
  }
  for(const to of [l,0,r]) {
    for(let v=seat;v<=shoulder;v++) {
      const x=round(to*(v-seat)/(shoulder-seat))
      if(to!==0)dot(x-Math.sign(to),v,brass,'f19b35')
      dot(x,v,gilt,'ffe087',.2)
    }
  }
  bar(l,shoulder,w,1,brass,'ffce73')
  bar(l,shoulder+1,w,1,shadow)

  // Alpha bytes 252 to 255 identify the four Lightime bands, top down.
  // The shader supplies colour from local game time.
  bar(0,tip,1,seat-tip,'655a60','efd094',.37)
  bar(-px(1.7),y(343),px(5),roof-y(343),'907768')
  bar(0,y(343),1,roof-y(343),brass,'ffdf96')
  for(let j=0;j<4;j++) {
    const v=y(341-6.7*j)
    bar(-px(1.7),v,px(5),px(4.6),'acc6c8','ffffff',(252+j)/255)
  }
  dot(0,tip,'dc6d58','ff5941',.16)
}
