'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Rio, looking west over the pool court. The roof elevations and storey
// counts follow CTBUH. Foreshorten the wings and close up the courtyard
// to keep the two hotels together in the off-Strip layer.
module.exports=function rio(p,cx,ground=320) {
  const {min,max,round,floor,abs,sqrt}=Math
  const masquerade=ground-ft(423),ipanema=ground-ft(242)
  const ink='191e42',cream='ffe1ae',pink='ff5baf'
  const blue='101a36 122953 173b69 195087 276ca2 3a85b5 63aacf 98d8e4'.split(' ')
  const red='421535 671438 9a1839 ba1b39 d3283d ec4949 ff796a ffa480'.split(' ')
  const suites='ffd184 ffeba9 ffb982 87cadc c590cc'.split(' ')
  function bar(x,y,w,h,body,glow,t=.33) {
    p.r(cx+x,y,w,h,body)
    if(glow) p.light(cx+x,y,w,h,glow,t)
  }

  // Script roof signs with a long rising stroke and a swept underline.
  function roofSign(x,y,body) {
    const strokes=[
      '    ####    #    ',
      ' ###   ##     ###',
      '#   #  #   # #  #',
      '   ####   #  #  #',
      '   #  ##  #   ## ',
      '  #    ######### ',
      '  #  ##         #'
    ]
    for(const [j,row] of strokes.entries()) for(let i=0;i<row.length;i++)
      if(row[i]==='#') bar(x+i-8,y+j,1,1,body,'ffebed',.24)
  }

  // Absolute floor bands stay aligned across all the returns. The LED
  // runs follow the curved boundary of the red glass, clear of the blue.
  function glass(left,right,y1,y2,top,floors,shade,edge) {
    for(let i=left;i<right;i++) {
      const x=i-left,u=x/(right-left-1),roof=round(y1+(y2-y1)*u)
      const stop=round(edge(u)),bay=floor(x/3)
      bar(i,roof,1,ground-roof,ink)
      for(let f=0;f<floors;f++) {
        const a=top+round((ground-top)*f/floors)
        const b=top+round((ground-top)*(f+1)/floors)
        if(b<=roof+1) continue
        const seed=(bay*173+f*97+bay*f*29+left*left)%103
        const ref=(x+f*.8)%31
        let tone=shade-(x%3===0?1:0)-(f>floors*.58?1:0)
        if(ref>8 && ref<16) tone++
        if(ref>11 && ref<14) tone++
        if(seed<16) tone++
        if(seed>89) tone--
        const tint=a<stop?red:blue
        const lit=seed<10 && x%3 && f>2
        const start=max(a,roof)
        bar(i,start,1,1,tint[max(0,tone-2)])
        bar(i,start+1,1,b-start-1,tint[min(7,max(0,tone))],
          lit?suites[seed%5]:null,.36+seed*.042)
      }
      const phase=(i+89)%3
      const neon=i<0?(i<-46?'ff2d76':'ff469f'):i<44?'ff343f':'ff2483'
      bar(i,roof,1,1,shade>=4?'ff9077':'b34055',pink)
      if(stop>roof+1) {
        if(!phase) bar(i,roof+1,1,stop-roof-1,shade>=4?'ff705f':'de3750',neon,.26)
        else p.light(cx+i,roof+1,1,stop-roof-1,phase===1?'74133f':'440e37',.36)
      }
    }
  }

  // Masquerade's terraced crown flares into a pair of concave shoulders.
  const m=masquerade
  const flare=u=>m+24+19*(1-sqrt(1-u*u))
  glass(-88,-81,m+14,m+14,m,42,3,()=>m+24)
  glass(-81,-62,m+14,m+12,m,42,5,flare)
  glass(-32,-12,m+12,m+14,m,42,3,u=>flare(1-u))
  glass(-12,-5,m+14,m+14,m,42,2,()=>m+24)
  glass(-62,-32,m+6,m+8,m,42,4,()=>ground)
  for(let j=0;j<4;j++) {
    const w=36-7*j,y=m+10-j*3
    bar(-47-w,y,2*w,4,'561032','611138')
    bar(-47-w,y,2*w,1,'ff7962','cd276b')
    for(let x=-47-w+w%3;x<-47+w;x+=3) bar(x,y+1,1,3,'d42745','ff479d')
  }
  bar(-58,m,23,10,'641137','680c36')
  bar(-58,m,23,1,'ffa07f',pink)
  for(const x of [-58,-36]) bar(x,m+1,1,9,'e13a53',pink)
  roofSign(-47,m+2,'ff8392')

  // Ipanema's three wings meet at a cream service core. Here the scarlet
  // glass curves down to the *outer* edges of the wings.
  const h=ipanema
  const arc=u=>h+9+51*sqrt(1-u*u)
  glass(0,32,h+8,h+9,h,20,4,u=>arc(max(0,(u-.21)/.79)))
  glass(32,41,h+9,h+8,h,20,3,()=>h+8)
  glass(43,83,h+9,h+8,h,20,3,u=>arc(min(1,(1-u)/.72)))
  glass(83,89,h+8,h+9,h,20,2,()=>h+61)
  bar(39,h+1,5,ground-h-1,'96829c','9c528f')
  bar(42,h,2,ground-h,'f1d0ae','f49bb6')
  glass(44,59,h+10,h+15,h,20,3,u=>arc(min(1,(1-u)/.6)))
  glass(59,68,h+15,h+14,h,20,5,()=>ground)
  bar(58,h+15,1,ground-h-15,'722440','941851')
  bar(59,h+15,1,ground-h-15,'ff907d','ff7dd1')
  bar(67,h+14,1,ground-h-14,'7c113b','941851')
  bar(68,h+10,1,ground-h-10,'511338','6b1748')
  bar(33,h+1,20,9,'f5ddca','86365e')
  bar(33,h,20,1,'fff4d8','ffbcc2')
  bar(33,h+1,2,9,'b28e9a')
  roofSign(43,h+2,'d51959')

  // Low casino concourse with rounded, illuminated entrance canopies.
  bar(-88,ground-12,177,12,ink)
  bar(-88,ground-12,177,3,'de9771','9a4252')
  bar(-88,ground-12,177,1,cream,'ffa657')
  for(let x=-87;x<87;x+=5) {
    bar(x,ground-9,1,9,'ad665c')
    bar(x+1,ground-8,3,6,'345072','663956')
    bar(x+1,ground-8,3,2,'edb779','ffb95e')
  }
  for(const x of [-61,-24,18,57]) {
    for(let j=0;j<4;j++) {
      const w=round(14*sqrt(1-(1-j/4)**2))+3
      bar(x-w,ground-16+j,2*w+1,1,j===0?cream:'eb8463','ff6559')
    }
    bar(x-17,ground-12,35,2,'aa4857','c21f63')
    for(let i=-16;i<=16;i+=4) bar(x+i,ground-12,1,1,'ffc580','ffe0a2')
    bar(x-17,ground-10,35,1,cream,'ffcb75')
    for(const dx of [-14,13]) bar(x+dx,ground-9,2,9,'f9c484','d38a4a')
  }
  bar(-14,ground-14,28,8,'582246','651039')
  sign(p,cx,ground-13,'CASINO',cream,'ffe48c')
}
