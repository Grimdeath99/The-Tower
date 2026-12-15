'use strict'

const {ft,sign}=require('./vegas-scale.cjs')

// Oblique Strip elevation of the four-wing hotel. The far arm of the
// cross is hidden behind the near one. Wing spans are projected widths.
module.exports=function mgmGrand(p,cx,ground=320) {
  const {round,floor,max,min}=Math
  const roof=ground-ft(280),crown=ground-ft(293)
  const trim='a3e1bc',neon='59ff90',jade='228572',ink='153145'
  const gold='ffca6c',ivory='fff9d6'
  const glass='0e2d38 0f4142 11534b 136758 178265 209975 35b38b 64c8a4 90e1bb'.split(' ')
  const lamps='87d2c7 b5ecc7 f9c781 ffeec3 96c4b8'.split(' ')
  const bar=(i,y,a,b,c,light,t=.34)=>{
    p.r(cx+i,y,a,b,c)
    if(light) p.light(cx+i,y,a,b,light,t)
  }

  // Continuous spandrels, sunlit glass and narrow, darker return walls.
  // The perspective shift is limited to a few pixels across a wing.
  function face(left,right,y1,y2,shade) {
    for(let i=left;i<right;i++) {
      const x=i-left,y=round(y1+(y2-y1)*x/(right-left)),bay=floor(x/3)
      bar(i,y,1,ground-y,ink)
      for(let f=0;f<30;f++) {
        const sill=round(ft(280)*f/30),a=y+sill,b=y+round(ft(280)*(f+1)/30)
        const k=((bay*199+f*113+bay*f*23+left*left)^((bay+f)*9))%101
        const u=(x+sill*.28)%43
        let tone=shade-(f>19?1:0)-(x%3===0?1:0)
        if(u>8 && u<17) tone++
        if(u>11 && u<14) tone++
        if(k<12) tone++
        if(k>91 || x<2) tone--
        const lit=x%3 && k<19 && f>1 && shade>=3
        bar(i,a,1,1,glass[max(0,tone-2)],shade>=4?'085347':'0b393b')
        bar(i,a+1,1,b-a-1,glass[min(8,max(0,tone))],lit?lamps[k%5]:null,.28+.024*k)
      }
      bar(i,y,1,1,trim,neon)
      bar(i,y+1,1,1,jade,'1aa45e')
      if(i===left || i===right-1) bar(i,y,1,ground-y,shade>=4?trim:jade,shade>=4?neon:'239568')
    }
  }
  face(-78,-70,roof+4,roof+2,3)
  face(-70,-9,roof+2,roof+7,5)
  face(-9,69,roof+6,roof+1,4)
  face(69,78,roof+1,roof+4,2)
  face(-27,37,roof+3,roof,5)
  face(37,54,roof,roof+3,2)

  // Penthouse and illuminated name on the leading wing.
  bar(-18,crown+2,49,6,'175349','114337')
  bar(-16,crown,45,2,jade,'27a964')
  bar(-16,crown,45,1,trim,neon)
  bar(-16,crown+2,45,8,'155348','0e4137')
  bar(-16,crown+10,45,1,trim,neon)
  // Give the two Ms room for diagonals at the native pixel size.
  for(const x of [-13,-3]) {
    bar(x,crown+3,1,5,ivory,'fff3b2',.26)
    bar(x+4,crown+3,1,5,ivory,'fff3b2',.26)
    for(let i=1;i<=3;i++) bar(x+i,crown+(i===2?5:4),1,1,ivory,'fff3b2',.26)
  }
  sign(p,cx-6,crown+3,'G',ivory,'fff3b2')
  sign(p,cx+16,crown+3,'GRAND',ivory,'fff3b2')

  // Glazed casino with stepped brass bands and the projecting porte cochère.
  bar(-78,ground-14,156,14,ink)
  bar(-78,ground-14,156,1,trim,neon)
  bar(-78,ground-12,156,1,jade,'25ae7b')
  bar(-78,ground-10,156,1,'c49959',gold)
  for(let i=-77;i<77;i+=5) {
    bar(i,ground-9,1,9,'b28e5e','c77c42')
    bar(i+1,ground-8,3,7,'27646b','398277')
    bar(i+1,ground-8,3,2,'91bc99','ffc678')
    bar(i+2,ground-6,1,5,ink)
  }
  for(let j=0;j<3;j++) {
    const w=33+4*j
    bar(-w,ground-16+j*3,2*w,3,ink)
    bar(-w,ground-16+j*3,2*w,1,'deb978',gold)
    bar(1-w,ground-15+j*3,2*w-2,1,jade,'1c9a6d')
  }
  for(const x of [-36,-32,31,35]) bar(x,ground-9,2,9,'ead193','e5a564')

  // The 45-foot bronze lion and 25-foot stepped pedestal at the corner.
  const base=ground-ft(25)
  for(let j=0;j<ground-base;j++) {
    const w=15+floor(j/2)
    bar(-w,base+j,2*w+1,1,j%2?'82523d':'e6ac61',j%2?'71353a':'fb9237')
  }
  bar(-15,base,31,1,ivory,'ffe8a6')
  const lion=[
    '    .+*++**+.            ',
    '   .+@*#@@*+*.           ',
    '   +#@@@*+@#+*.          ',
    '   *@.#*@*#*#++.         ',
    '  .@*@@+*+#+#*#.         ',
    '  #.@*#@+#*+#*+#.        ',
    '  .@**#*#+*#++#+***++.   ',
    '   .##@*+*#+#*@@@@@**+.  ',
    '   .*@+#+#++*@**+*+@@*+  ',
    '    #*#+#*#***+++#*@*+#. ',
    '    .*#+#**+#+++#*@*++#. ',
    '   .+*#**+######++**+#.  ',
    ' .+@@+@@*+.  .+@**##**+. ',
    ' ***#***##.  +**++######.',
  ]
  const bronze={'.':['492e30','6b382e'],'#':['874328','b15124'],
    '+':['ce742d','ee8522'],'*':['f7b348','ffbe41'],'@':['ffed96','fff6a6']}
  for(const [j,row] of lion.entries()) for(const [i,t] of [...row].entries()) {
    if(t!==' ') bar(i-12,base-ft(45)+j,1,1,...bronze[t])
  }
}
