'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Chelsea and Boulevard share a 604 ft architectural top. Compress the
// space between their projected elevations so both fit on the Strip.
module.exports=function cosmopolitan(p,cx,ground=320) {
  const top=ground-ft(604),pool=ground-ft(76)
  const {floor,round:R}=Math
  const bar=(x,y,w,h,body,glow,phase=.33)=>{
    p.r(x,y,w,h,body)
    if(glow) p.light(x,y,w,h,glow,phase)
  }
  const l=cx-63
  const glass='142342 203457 28486e 305784 436e9d 568bb6 77aed2 91cddf'.split(' ')
  const rail='3e5776 587499 758eac 8facbf abc8d5 c1ddea dff0ef'.split(' ')
  const rooms='e6a483 ffb468 ffefbb fddba0 729ac8 b1cfe0 9675c4'.split(' ')
  function block(x,y) {
    let m=Math.imul(x+72,228697)^Math.imul(y+32,117667)
    m=Math.imul(m^(m>>>15),315716189)
    return (m^(m>>>16))>>>0
  }

  // Alternate projecting balcony slabs with recessed vertical strips of
  // uninterrupted glass. Each array entry is one bay seen in projection.
  function tower(left,bays,east) {
    const w=bays.reduce((sum,n)=>sum+Math.abs(n),0)
    const right=left+w-1
    const roof=ground-ft(east?549:593)
    const floors=east?44:47
    const tier=f=>roof+R(f*(pool-roof)/floors)
    bar(left,top,w,pool-top,'192641')
    let start=0
    for(let b=0;b<bays.length;b++) {
      const wide=Math.abs(bays[b]),balcony=bays[b]>0
      const end=b===bays.length-1, step=end?2:4
      for(let j=0;j<wide;j++) {
        const u=start+j,x=left+u,groove=j===0||j===wide-1
        const shade=end?1:!balcony?4:b%3===0?2:3
        for(let f=0;f<floors;f++) {
          const y=tier(f),v=y-roof,h=tier(f+1)-y
          const cell=block(floor(j/step)+start,f)
          const flash=(u+floor(v*.17)+(east?24:0))%40
          let tone=shade+(flash<11?2:flash<16?1:0)
          if(!end && f>floors*.58+R(3*Math.sin(u/7))+block(floor(u/7),63)%6) tone--
          if(j%step===0||cell%9===1) tone--
          tone=Math.max(0,tone)
          bar(x,y,1,h,glass[tone])
          if(balcony) {
            bar(x,y,1,1,rail[groove?6:tone])
            if(f%8===0) p.light(x,y,1,1,end?'344567':'46649c',.48)
          } else if(f%2===1) bar(x,y,1,1,glass[Math.max(0,tone-2)])
          if(!groove&&j%step&&cell%100<21) {
            const light=rooms[(cell>>>10)%rooms.length]
            p.light(x,y+1,1,cell%7?1:h-1,light,.22+(cell%13)*.04)
          }
        }
      }
      if(balcony) {
        const x=left+start
        bar(x,roof,1,pool-roof,end?'7491ab':'a1c9de',end?'5c6286':'5776b8')
        bar(x+wide-1,roof,1,pool-roof,'233757')
      }
      start+=wide
    }

    // Broad shadow lines beneath the penthouse terraces. Keep the two
    // buildings' mechanical floors and projecting corner suites staggered.
    for(const f of east?[4,30]:[6,34]) {
      const y=tier(f)
      bar(left,y-1,w,2,'192b48')
      bar(left,y+1,w-9,1,'93b2d1','6864bb')
      bar(right-7,y+1,7,1,'4c6895')
      for(let x=left+2;x<right-9;x+=5)
        bar(x,y,3,1,'41638e',(x-left)%3?'38456e':'ccbaab')
    }
    if(!east) {
      const y=tier(6)
      for(let j=0;j<6;j++) {
        bar(left,tier(j),32,1,'bad3dd')
        bar(left+40,tier(j),12,1,'bccfe0')
      }
      bar(left+32,roof,1,y-roof,'dce9ef','7f8bdc')
    }
    // Dark louvred penthouses, slim parapet strips and corner markers.
    for(let y=top+1;y<roof;y+=2) bar(left,y,w,1,'29395a')
    bar(right-7,top+1,7,roof-top-1,'182138')
    bar(left,top,w,1,'a2c2d3','b7c9ed')
    bar(left,roof-1,w,1,'5978ac','8777ff')
    for(const x of [left,right-8,right]) {
      bar(x,top,1,pool-top,'788ea9','6274b1')
      bar(x,top,1,1,'f28476','ff453f')
    }
    if(east) sign(p,left+25,top+6,'COSMOPOLITAN','eff3ff','fffbfe')
  }
  tower(l+1,[10,-6,16,-7,14,9],false)
  tower(cx+4,[13,-6,16,-4,11,9],true)

  // Four-storey glass podium, open pool deck and LED blades to the Strip.
  bar(l,pool,127,ground-pool,'20334f')
  for(let i=0;i<31;i++) {
    const x=l+2+i*4
    bar(x,pool+3,3,ground-pool-3,i%5<2?'476284':'324262')
    bar(x,pool+12,3,2,i%5?'866b68':'524669',i%5?'ffaf6e':'925fc6')
    bar(x,pool+17,3,5,i%3?'b69777':'74596f',i%3?'ffdfa3':'e58690')
  }
  bar(l,pool,127,1,'b6dde7','68dcfe')
  bar(l,pool+2,127,1,'8088af','846dff')
  bar(l,pool+10,127,1,'a2a3c7','8266c4')
  bar(l,ground-8,127,1,'c0b9cb','ffcda3')
  for(const x of [l+8,l+91,l+105,l+119]) {
    const y=pool-6
    bar(x-4,y,9,24,'20203f')
    bar(x-3,y+1,7,22,'5d3b80','6a34a6')
    for(let i=0;i<7;i++) {
      const step=R(5*Math.sin(i/3+(x-l)/13))
      bar(x-3+i,y+9+step,1,4,'bd679e','e856c5')
      bar(x-3+i,y+7+step,1,1,'f3bbd1','fff4e8')
      bar(x-3+i,y+13+step,1,3,'716eb0','754ff8')
    }
    bar(x-4,y,9,1,'dfa3d2','ffc4f6')
    bar(x+4,y,1,24,'b6adc7','edb4fa')
  }
  bar(cx-41,pool+5,57,9,'272039')
  sign(p,cx-13,pool+7,'THE CHELSEA','fff6ff','ffeaef')
}
