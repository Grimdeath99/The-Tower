'use strict'

const {ft}=require('./vegas-scale.cjs')

// Fashion Show Drive, looking obliquely across the pool deck. A 45-degree
// projection of the stepped footprint leaves a ~28 px central face. The
// height is measured to the top of the silver crown, including its parapet.
module.exports=function trumpInternational(p,cx,ground=320) {
  const {round,floor,abs,min,max,sin}=Math
  const top=ground-ft(622), deck=ground-ft(79)
  const ink='292438',pearl='fff8e4',gold='ffd36e',hot='fffac9',slate='726776'
  const pane='482b2c 60372a 7a4126 955322 ad6825 c57e2b df962e ecae3b f9c64e ffda70 ffe897 fff4c1'.split(' ')
  const rails='947255 af8e67 c89e6d d8ad78 e9c791 ffdea0 ffeab6 fff4d6'.split(' ')
  const afterDark='5b3730 73402c 894729 a85a2c be7132 d99343 f3ac55 ffd77a'.split(' ')
  const windows='ffd16e fff1b9 f59749 f9c379 9dc5e4 fff4d4'.split(' ')
  const bar=(x,y,w,h,body,glow,phase=.33)=>{
    p.r(cx+x,y,w,h,body)
    if(glow) p.light(cx+x,y,w,h,glow,phase)
  }
  function seed(bay,level) {
    let n=Math.imul(bay+73,86257)^Math.imul(level+15,69667)
    n=Math.imul(n^(n>>>8),0x45d9f3b)
    return (n^(n>>>13))>>>0
  }

  // Far flank, narrow end returns, two recessed bays on either side of
  // the center. All 58 upper levels share the same horizontal slab lines.
  // start, end (exclusive), crown step, glass brightness, trim colour
  const faces=[
    [-38,-35,3,2,'8b8691'],[-35,-24,2,4,'a9a8b1'],[-24,-22,3,1,'7c7382'],
    [-22,-19,2,5,'bcb6b1'],[-19,-13,2,7,'e5dbce'],[-13,-11,2,2,'a89d9a'],
    [-11,-5,1,6,'e2dacf'],[-5,-4,1,3,'b0a7a4'],[-4,24,0,8,'e8e6e2'],
    [24,31,1,6,'d5d2d3'],[31,38,2,7,'e5dfd9']
  ]
  const bottom=top+11, level=f=>bottom+round((deck-bottom)*f/58)
  for(const [a,b,step,tone,trim] of faces) {
    const side=a< -19
    bar(a,top+step,b-a,11-step,trim,side?'565165':'858597')
    bar(a,top+step,b-a,1,side?'d6c6b6':pearl,side?'958178':'dcd2b3')
    bar(a,bottom-1,b-a,1,slate,'ae752f')
    for(let x=a;x<b;x++) {
      const col=x-a, pitch=side?2:3
      const rib=col%pitch===0, bay=a+floor(col/pitch)
      const reflection=round(4*sin((x+38)*.17))+seed(x>>2,4)%6
      for(let f=0;f<58;f++) {
        const y=level(f),n=seed(bay,f)
        // The pale desert sky and the darker reflected city break at a
        // stepped horizon. Broad streaks follow the facets of the glass.
        const streak=sin(.22*x+.044*f)+.52*sin(.44*x-.09*f)
        const cloud=abs(f-17-reflection*.42)<3 || abs(f-29+streak*2)<2
        let k=tone+round(streak)-(rib?1:0)+(cloud?2:0)
        if(f<12) k-=round((12-f)/4)
        if(f>37+reflection) k-=3
        if(f>=52) k+=2
        if(n%31<3) k++
        if(x< -19 && f<10) k=max(k,1)
        const t=max(0,min(7,k-2))
        const sparkle=(n%103<17 || f>34 && n%29<4) && !rib
        const glow=side?afterDark[max(0,t-2)]:afterDark[t]
        bar(x,y,1,1,rails[t],glow,.26)
        bar(x,y+1,1,level(f+1)-y-1,pane[min(11,max(0,k))],
          sparkle?windows[(n>>>12)%windows.length]:null,.24+(n%15)*.032)
        if(x===a) bar(x,y+1,1,level(f+1)-y-1,pane[max(0,t-1)],'6a3a29')
      }
    }
  }

  // Serif channel letters on the brushed silver crown, lit from dusk.
  const letters=[
    ['11111','10101','00100','00100','00100','00100','01110'],
    ['1110','1001','1001','1110','1010','1001','1001'],
    ['1001','1001','1001','1001','1001','1001','0110'],
    ['10001','11011','10101','10101','10001','10001','10001'],
    ['1110','1001','1001','1110','1000','1000','1100']
  ]
  let pen=-3
  for(const glyph of letters) {
    for(const [j,row] of glyph.entries()) for(let i=0;i<row.length;i++)
      if(row[i]==='1') bar(pen+i,top+2+j,1,1,'573022','fff4b1',.21)
    pen+=glyph[0].length+1
  }
  bar(-33,top+4,7,1,'704327',hot)
  bar(-30,top+5,1,4,'704327',hot)
  bar(-31,top+9,3,1,'704327',hot)

  // Palm-lined pool terrace above the low, white-framed podium.
  for(const [x,h] of [[-33,11],[-26,13],[-18,10],[-9,12],[0,11],[9,13],[18,10],[27,12],[35,11]]) {
    const y=deck-h
    bar(x,y,1,h,'663f35','ffc974')
    for(const s of [-1,1]) for(let i=0;i<=4;i++) {
      const v=y+round((i-2)**2*.44)-2
      bar(x+i*s,v,1,2,i<3?'456047':'324b44',i<3?'937432':null)
      bar(x+i*s,y+round(i*i*.18),1,1,'344b42',i<2?'deb35b':null)
    }
    bar(x,y-3,1,3,'72804b','a78f41')
    bar(x-1,deck-1,3,1,pearl,hot)
  }
  bar(-45,deck,91,ground-deck,ink)
  bar(-45,deck,91,3,pearl,'edd4a1')
  bar(-45,deck,23,3,'c9bdaf','947556')
  for(let x=-44;x<45;x+=6) {
    const side=x< -20
    bar(x,deck+3,5,11,side?'785443':'a66734',side?'6d4634':'b26524')
    bar(x+1,deck+3,2,11,side?'aa744b':'dfa049',side?'a3612b':gold)
    bar(x,deck+8,5,1,'5c433d','84352a')
    bar(x-1,deck+2,1,16,side?'cdbfac':pearl,side?'a67645':hot)
    bar(x,deck+16,4,8,'795543',x%4?'b47534':'9b4a1c')
    bar(x+1,deck+16,2,6,'be8d5b',gold)
  }
  bar(-45,deck+14,91,2,pearl,'ffcb71')
  bar(-16,ground-11,49,4,'c3a78a','dc812d')
  bar(-16,ground-11,49,1,pearl,hot)
  for(const x of [-14,-8,24,30]) bar(x,ground-7,2,7,'ebd0ab','ffdc83')
  for(let i=-13;i<32;i+=3) bar(i,ground-9,1,1,ink,hot)
}
