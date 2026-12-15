'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// From the beach, two of the three wings are visible. A dark reflection
// of the right wing folds into the gold glass on the foreshortened left.
module.exports=function mandalayBay(p,cx,ground=320) {
  const {min,max,round,floor,abs}=Math
  const top=ground-ft(480)
  const gold='ffcb67',ivory='fff3c9',peach='ef9964',cream='ffe5b6'
  const shadow='68403b',ink='322f45',silver='b0a5a0'
  const glass='604039 764634 955435 b36c39 c38945 d5a352 e4b561 f2c777 f8d78e ffe4ac fff0cd'.split(' ')
  const lamps='fff9d8 fdd594 f6b576 97badd ebac6a'.split(' ')
  const bar=(i,y,w,h,c,g,t=.34)=>{
    p.r(cx+i,y,w,h,c)
    if(g) p.light(cx+i,y,w,h,g,t)
  }

  // The white parapet follows the shallow scallop at the central joint.
  for(let x=-81;x<=80;x++) {
    const cap=x<-73?round((-73-x)*.35):x<-64?0:x<-17?round((x+64)*.34)
      :x<6?16+round((x+17)*.16):x<75?20-round((x-6)*.035):18+round((x-74)*.34)
    const y=top+cap,edge=x<-73 || x>=75, dark=x>=-73 && x<-63 || x>=75
    const roof=dark?'8d8790':edge?'ffe1a3':x<6?'c9bfb7':'f3eadc'
    bar(x,y,1,ground-y,ink)
    bar(x,y,1,10,roof,dark?'633b40':x<6?'b26944':'ffcf75')
    bar(x,y,1,1,dark?silver:ivory,'fff1be')
    bar(x,y+9,1,1,shadow,peach)
    const left=x<6, pitch=left?6:9, u=left?x+64:x-6
    const rib=u%pitch, bay=floor((x+81)/pitch)
    const skyline=ground-23-abs((x+85)%18-9)*.6-round(2*Math.cos(x*.17))
    for(let f=0;f<43;f++) {
      const a=y+10+round((ground-y-10)*f/43),b=y+10+round((ground-y-10)*(f+1)/43)
      const k=((bay*61+f*97+bay*f*53+x*x%5)^((bay+f)*41))%113
      const reflected=x>=-45 && x<-15 && a>top+29+round((-15-x)*.65)
      let level=dark?3:edge?7:left?5:6
      if(reflected) level-=4
      if(a>skyline) level-=2
      if(f>8 && f<31) level++
      if(x>4 && x<21 || x<-50 && x>-60) level++
      if(x%3===0) level--
      if(k<9) level++
      level=max(1,min(10,level))
      const lamp=k<15 && f>1 && f<37
      bar(x,a,1,1,glass[max(level-2,0)],left?'5b3535':'774335')
      bar(x,a+1,1,b-a-1,glass[level],lamp?lamps[k%5]:null,.25+.031*k)
      if(f>4 && f<38 && rib>=0 && rib<2 && !edge && x>=-63) {
        bar(x,a,1,b-a,reflected?(rib?'503b40':'ac885e'):(rib?'8f7a72':'ddd0b6'),
          rib?'9b5231':'e29946')
      }
    }
    if([-81,-73,-64,5,74,80].includes(x)) bar(x,y+10,1,ground-y-10,
      dark?'b67842':cream,x===-73||x===74?ivory:gold)
  }
  // Set a wider M so its diagonal strokes read against the pale nameplate.
  for(const x of [18,22]) bar(x,top+22,1,5,ink,'582f3a')
  for(const x of [19,20,21]) bar(x,top+(x===20?24:23),1,1,ink,'582f3a')
  sign(p,cx+45,top+22,'ANDALAY BAY',ink,'582f3a')

  // Recessed lobby glazing under the two-storey colonnade.
  bar(-81,ground-17,162,17,ink)
  bar(-81,ground-17,162,1,cream,gold)
  bar(-81,ground-16,162,1,'b68a65','c46639')
  for(let x=-80;x<80;x+=8) {
    bar(x,ground-15,2,15,'e0b988','e5853c')
    bar(x+1,ground-14,1,14,shadow,'8b4536')
    bar(x+3,ground-14,4,10,'516273','556380')
    bar(x+3,ground-14,3,2,'e6b778','ffcb64')
    bar(x+5,ground-11,1,7,ink)
  }
  bar(-43,ground-10,86,10,'a47661','8d4a39')
  for(let x=-40;x<41;x+=6) {
    bar(x,ground-9,4,9,ink)
    bar(x,ground-8,3,7,'547286','e59e61')
    bar(x+2,ground-8,1,7,ink)
  }
  bar(-45,ground-11,90,2,cream,ivory)
  bar(-47,ground-9,94,1,'ce9969',gold)
  for(let j=0;j<7;j++) bar(-9-j*2,ground-18+j,19+j*4,1,j%2?'48988e':'71bda7','32868c')
  bar(-24,ground-11,49,1,ivory,gold)
  bar(-13,ground-8,27,8,ink)
  for(let x=-11;x<=11;x+=4) bar(x,ground-8,2,8,cream,ivory)

  // Fan palms break up the straight lines of the podium.
  for(const [x,h] of [[-71,21],[-55,16],[-26,18],[29,15],[53,23],[67,17]]) {
    const y=ground-h
    bar(x,y,2,h,shadow)
    bar(x,y,1,h,'ba7b54','8c4a34')
    for(const s of [-1,1]) {
      for(let j=0;j<8;j++) {
        const yy=y-3+round((j-4)*(j-4)*.17)
        bar(x+s*j,yy,1,2,j<6?'386860':'285457')
        bar(x+s*j,yy,1,1,j<5?'93ad58':'59865b')
        bar(x+s*round(j*.7),y+round(j*j*.09),1,2,j<4?'335a50':'224249')
      }
    }
    bar(x,y-5,1,6,'618b5c')
    bar(x-1,y-1,3,2,'234950')
  }
}
