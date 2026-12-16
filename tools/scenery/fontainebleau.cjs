'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Looking from 33 degrees east of south. The outer wall is a rounded nose
// tangent to a long flat wing. Offsets below are art pixels projected from
// the upper footprint (© OpenStreetMap contributors, way 134068318).
// Sources and approximate podium dimensions are in docs/BACKGROUNDS.md.
module.exports=function fontainebleau(p,cx,ground=320) {
  const {round,floor,min,max,sin,abs}=Math
  const top=ground-ft(735),occupied=ground-ft(707),deck=ground-ft(110)
  const left=cx-64,crown=occupied-top
  const profile=[
    [0,63],[.4,56],[2.6,47],[5.4,37.4],[9.7,29.3],[16.4,20.4],[24,12.9],
    [32.5,6.8],[41,3],[50.8,.6],[57,0],[74,.4],[128,2.1]
  ]
  const ice='eafaff',snow='fffdf6',cream='ffe2a8',ink='132239',teal='59bac7'
  const blue=('09172d 0c203b 0b2949 0b345c 103f70 114a80 14588f 206aa4 337eb0 '+
    '4f96c6 6fafd5 8ec7df aed9ea cbe8ee e7f5f6 fff4de').split(' ')
  const lights='ffd48d fff1cf fbb369 ffeac2 9fcaed b4dbf8 688fc8'.split(' ')
  const night='09132a 0b1936 0f2245 152e51 183766 244971 285780'.split(' ')
  const paint=(i,y,w,h,body,glow,phase=.33)=>{
    p.r(left+i,y,w,h,body)
    if(glow) p.light(left+i,y,w,h,glow,phase)
  }
  function hash(x,y) {
    let n=Math.imul(x+41,856871)^Math.imul(y+27,3631183)
    n=Math.imul(n^(n>>>16),4787327)
    return (n^(n>>>13))>>>0
  }
  const tone=i=>blue[min(15,max(0,round(i)))]
  const fascia=['19448c','2257a0','3978b2','5e9ecb','9fcfe3','d3eaf3']
  const neon=['245dd7','3173e8','5592ed','75b4f8','94c7ff','c4e7ff']
  function depth(i) {
    const j=profile.findIndex(v=>v[0]>i)
    const [a,u]=profile[j-1],[b,v]=profile[j]
    return u+(i-a)*(v-u)/(b-a)
  }
  // The roof and slab lines recede more steeply on the curved end.
  // Project each level independently to avoid accumulating rounding error.
  const bend=i=>depth(i)*.125+max(0,i-57)*.064
  const roof=i=>top+round(bend(i))
  const level=(i,f)=>occupied+round((deck-occupied)*f/58+bend(i)*(1-f/32))
  for(let i=0;i<128;i++) {
    const curve=i<57, sky=i<34
    const cap=roof(i)
    const bay=curve?floor((i-depth(i)*.44)/4):floor(i/4)
    const seam=curve?floor(i-depth(i)*.44)%4===0:i%4===0
    const ridge=top+74+round(5*sin(i*.14)+2*sin(i*.29))+hash(i,6)%3
    const street=top+143+hash(floor(i/11),2)%22
    const skyline=top+117+hash(floor(i/6),9)%18
    const taper=sin(.095*i+1)+.46*sin(.24*i)
    paint(i,cap,1,deck-cap,ink)

    // White morning sky in the return, cobalt glass on the other side of
    // the reflection line. The mountain ridge and lower skyline turn with it.
    for(let f=0;f<58;f++) {
      const y=level(i,f),h=level(i,f+1)-y,v=y-top
      const unit=hash(bay,f),pane=hash(i,f)
      let shade=sky?9+f*.245+sin(i*.18):5.3+taper+sin(.07*v-.02*i)
      if(!sky && i<55) shade+=max(0,2-(i-34)*.12)
      if(sky && y>=ridge) shade=4.3+1.4*sin(i*.31)+.46*sin(i*.8)
      if(!sky && y>=ridge+11) shade-=1.5
      if(y>=skyline) shade+=hash(floor(i/6),2)%4-2
      if(y>=street) shade=2+(hash(floor(i/7),4)%4)+.48*sin(f*.58)
      // Catch the muted crown and repeated amber lights of a reflected
      // building below the silver belt. Narrow it across the curved return.
      const edge=round(124+9*sin(i*.083)+floor(i/18)*2)
      const block=i>35 && i<103 && v>edge
      if(block) shade=3.5+sin(i*.18)+(f%6===0?2:0)+(v-edge<3?2:0)
      if(!sky && i>35 && i<39) shade-=1.7
      if(f<2) shade-=1.4
      if(seam) shade-=.75
      if(unit%23===1) shade++
      const rail=sky?2:1.35
      paint(i,y,1,1,tone(shade-rail),night[sky?3:1],.26)
      paint(i,y+1,1,h-1,tone(shade))

      // Warm double-height suites just below the cornice. Cluster the
      // smaller room lights by window bay and stagger their dusk thresholds.
      const suite=!sky && f>=1 && f<=3 && i>=49 && i<123
      if(suite && i%5!==0) {
        const lit=hash(floor(i/10),11)%5!==0 && pane%6!==0
        paint(i,y+1,1,h-1,lit?'9b8270':blue[1],lit?'cb7136':'233968')
        if(lit) paint(i,y+1,1,1,'f7c589',lights[pane%4],.21)
      } else if(!seam && unit%100<14 && f>3 && f!==30) {
        const glow=lights[(unit>>>8)%lights.length]
        p.light(left+i,y+1,1,pane%5===0?h-1:1,glow,.21+(unit%15)*.035)
      } else if(block && f%3===0 && i%4>0 && unit%3!==0) {
        paint(i,y+1,1,1,tone(shade+1),pane%3?'8c715c':'c49662',.47)
      } else if(y>=skyline && !seam && pane%10===0) {
        paint(i,y+1,1,1,tone(shade+3),pane%3?'739dc4':'f7bb7f',.42)
      }
    }

    // One continuous louvred service band. Keep the two sides aligned.
    const belt=level(i,30)
    paint(i,belt,1,4,sky?'8294a8':'253b58',sky?'4e6f99':'263d61')
    paint(i,belt+1,1,2,sky?(i%2?'e2e8ec':'b6c9d8'):(i%3?'6c88a5':'597896'),
      sky?'9aa8be':i%3?'486291':'364b75')
    paint(i,belt+3,1,1,sky?'38516d':'122b46')
    if(i===0 || i===127 || i===34) {
      paint(i,cap+crown,1,deck-cap-crown,i===34?'1e4568':'0f243f','1e3966')
    }

    // Nine-pixel wraparound crown. The letters below follow the roof.
    const light=curve?round(max(0,1-i/55)*5):0
    paint(i,cap,1,crown,fascia[light],neon[light],.24)
    paint(i,cap,1,1,'709fc3','6292f2')
    paint(i,cap+crown-2,1,1,'24496c','23376f')
    paint(i,cap+crown-1,1,1,'bccbd2','7d94b2')
    if(i<57 && i%4===0) paint(i,cap+1,1,6,tone(6+light),'3b71cd')
    if(i===34 || i===126) paint(i,cap,1,1,'eb776e','ff3e47')
  }
  const name='FONTAINEBLEAU'
  for(let j=0;j<name.length;j++) {
    const i=60+j*5
    sign(p,left+i,roof(i)+2,name[j],snow,'ffffff')
  }
  // The return catches the light at a grazing angle. The recessed windows
  // sit below the lit portion of the ribbon on this side of the crown.
  for(let i=1;i<57;i++) {
    const y=roof(i)
    if(i>11) paint(i,y+4,1,3,i%4?'305276':'537d99',i%4?'15274e':'356493')
    if(i>15 && i<44 && i%4!==0)
      paint(i,y+1,1,3,i%3?'b0d7f1':'8abbdc','aadfff')
  }
  for(let i=-5;i<=5;i++) {
    const h=round(abs(i)*.56)
    paint(i+9,roof(i+9)+3-h,1,2*h+1,snow,'ffffff')
  }

  // Set-back pool terrace, pale folded cladding and an inset glass entrance.
  // Compress the street frontage at both ends to keep the adjacent signs clear.
  paint(-8,deck,144,ground-deck,'536579')
  paint(-8,deck,144,2,'a6b6c7','607794')
  paint(-4,deck+1,88,2,teal,'2683b4')
  paint(83,deck-6,50,31,'697d94','313d5d')
  paint(83,deck-6,50,1,'cad8df','788caa')
  paint(117,deck-10,19,25,'929eab','3e547e')
  for(let j=0;j<3;j++) paint(119+j,deck-8+j*4,17-j,1,'48556a','232f52')
  for(let x=14;x<82;x+=9) {
    const y=deck-4-hash(x,2)%5
    paint(x,y,1,deck-y+2,'57453e','d99854')
    for(let s of [-1,1]) for(let i=0;i<4;i++) {
      paint(x+i*s,y-1+round((i-2)**2*.38),1,2,'35585a',i<2?'b38f4e':null)
      paint(x+i*s,y+round(i*i*.21),1,1,'204959')
    }
    paint(x,deck,1,1,cream,'fff4b1')
  }
  for(let i=-8;i<136;i++) {
    const y=deck+3+min(10,max(0,round((i-74)*.32)))
    const end=ground-12+min(3,max(0,round((i-90)*.18)))
    const bands=['ccd4de','bdc7d3','aebdcb']
    paint(i,y,1,end-y,bands[(i+8)%5===0?1:0],'536687')
    for(let j=y+2;j<end;j+=3) paint(i,j,1,1,bands[2],'425475')
    paint(i,y,1,1,'ebefee','8da2c7')
    paint(i,end,1,ground-end,'34435c')
    if(i>15 && i<94 && i%6!==0) {
      paint(i,ground-9,1,9,i%2?'495967':'61717e',i%7?'795537':'d79b5a')
      paint(i,ground-9,1,1,'8893a2','f6b77a')
    }
    paint(i,end,1,1,'677788','637189')
  }
  for(let j=0;j<name.length;j++) {
    sign(p,left+25+j*5,deck+7,name[j],'455878','fff5e3')
  }
  // Narrow monogram and gold lattice beside the entry, as seen from the Strip.
  paint(101,deck-2,1,12,ice,'fff8df')
  paint(102,deck-3,2,1,ice,'fff8df')
  paint(100,deck+3,7,1,ice,'fff8df')
  paint(104,deck,1,12,ice,'fff8df')
  paint(105,deck+11,2,1,ice,'fff8df')
  paint(107,deck+4,1,7,ice,'fff8df')
  paint(96,ground-18,18,18,ink)
  for(let j=0;j<9;j++) for(let i=0;i<17;i++) {
    if((i+j)%4===0 || (i-j)%4===0)
      paint(96+i,ground-18+j,1,1,'d6b780','ffdb8d')
  }
  paint(91,ground-19,25,1,'eee6d4','fff0c4')
  for(let i=97;i<113;i+=4) paint(i,ground-9,3,9,'b89873','feb34d')
  for(let i=19;i<94;i+=9) {
    const y=ground-9-hash(i,4)%5
    paint(i,y,1,ground-y,'60503d','f8ad4c')
    for(let j=0;j<13;j++) {
      const k=hash(j,i)
      paint(i+k%7-3,y+(k>>>8)%5-3,1,2,k%2?'375553':'526349',k%3?'c87d31':'ffe299')
    }
  }

  // The free-standing marquee has a white bow tie over a blue LED ribbon.
  paint(3,ground-53,13,53,'1f3458')
  paint(4,ground-52,10,46,'2758a4','2055bb')
  paint(14,ground-52,2,46,'142651','263b84')
  for(let j=0;j<35;j++) {
    const u=round(4+3.5*sin(j*.19))
    paint(4+u,ground-42+j,2,1,'6bc5e4','48a8ff')
    paint(8+round(3*sin(j*.19+1.15)),ground-42+j,1,1,'bbe6fb','b5f2ff')
  }
  for(let j=0;j<5;j++) for(const s of [-1,1])
    paint(9+j*s,ground-49-round(j*.75),1,1+2*round(j*.75),snow,'ffffff')
}
