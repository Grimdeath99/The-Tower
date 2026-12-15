'use strict'

const {ft,sign}=require('./vegas-scale.cjs')
const {Pixels}=require('./paint.cjs')
const {letter}=require('./elevation.cjs')
const {round:R,floor,min,max,sin,cos,abs}=Math

// Seen from the southeast. The Hilton curtain wall recedes towards the
// re-entrant corner. The Conrad wing turns out to a flat red end cap.
// Roof height and both screen sizes share the Strip's 0.30 px / ft scale.
module.exports=function resortsWorld(p,cx,ground=320) {
  const top=ground-ft(674),deck=ground-31
  const westW=ft(340),westH=ft(294),eastW=ft(64),eastH=ft(300)
  const still=new Pixels(westW+eastW,eastH)
  require('./resorts-fan.cjs')(still,0)
  const glass='161729 201c32 2e2840 3c344a 4f4254 61525c 74646a 87747a 9a8791 b29a93'.split(' ')
  const red='521427 70152d 921732 b32236 d32933 eb3638 ff6549'.split(' ')
  const fire='49132d 72152e 8c0f1f ad0e19 e31b17 ff3920 ff9362'.split(' ')
  const lamps='ffc584 ffeab6 b26d49 e99255 efd6c6 8d94be'.split(' ')
  const bar=(x,y,w,h,body,glow,phase=.33)=>{
    p.r(cx+x,y,w,h,body)
    if(glow) p.light(cx+x,y,w,h,glow,phase)
  }
  function key(x,y) {
    let m=Math.imul(x+22,831779)^Math.imul(y+81,237503)
    m=Math.imul(m^(m>>>13),81717587)
    return (m^(m>>>16))>>>0
  }

  // The cutouts, angled reflection and entrance map into the same animation
  // as the two main displays. Tag 249 stores source x, y and intensity.
  function display(x,y,u,v,gain=255) {
    const k=y*p.width+cx+x
    const rgb=still.base[v*still.width+u]
    const b=c=>R((c&255)*gain/255)
    p.base[k]=b(rgb)|(b(rgb>>>8)<<8)|(b(rgb>>>16)<<16)|0xff000000
    p.mask[k]=u|(v<<8)|(gain<<16)|(249<<24)
  }
  const west=x=>top+9+R(3.2*cos((x+78)*.027)-.029*(x+78))
  const east=x=>top+R(14*(1-Math.sqrt((x-8)/78)))
  const roof=x=>x<=3?west(x):x<=7?top+9:x<86?east(x):top+R((x-86)*.14)
  for(let x=-105;x<=105;x++) {
    const edge=x<=-101||x>=2&&x<8||x>=82&&x<86||x===105
    const end=x>=86
    const y0=roof(x)
    const w=x<2, i=w?x+100:x-8
    const shadow=x>=8&&x<26
    // A broad cool reflection rolls across the bronze glass as the wing turns.
    const shade=w?4.7+1.6*cos(i*.047)+.61*sin(i*.27):
      shadow?1.6:4.7+2.55*sin((i-20)*.074)+.53*cos(i*.25)
    for(let y=y0;y<deck;y++) {
      const row=y-y0
      if(row<3) {
        const c=row===0?2:row===1?6:4
        bar(x,y,1,1,red[c],fire[c])
      } else if(edge) {
        const c=(x===-105||x===7||x===85||x===105)?1:(x===-104||x===4||x===84)?4:2
        bar(x,y,1,1,red[c],fire[c])
      } else if(end) {
        const v=row-18
        if(v>=0&&v<eastH) display(x,y,westW+x-86,v)
        else {
          const c=(v<0?2:1)+(x<90?2:0)+(x%4===0?0:1)
          bar(x,y,1,1,red[c],fire[c],.49)
          if(v>=eastH&&v%3===0) bar(x,y,1,1,'782232','701923')
        }
      } else {
        const f=floor(row/3),pitch=shadow?2:4, room=key(floor(i/pitch),f)
        const mullion=i%pitch===0, sill=row%3===0
        const pane=shade+(room%13===4?.85:0)-(mullion?.85:0)-(sill?1.45:0)
        const grade=row<12?-1:row<24?.6:row<95?0:row>124+4*sin(i*.24)?-2:-1
        const c=max(0,min(9,R(pane+grade)))
        const v=row-31
        if(w && v>=0&&v<westH && !(i%4===1 && row%3===1)) {
          display(x,y,i,v,sill?214:255)
        } else if(shadow && v>=0&&v<westH) {
          // A narrow mirrored image on the return behind Crockfords.
          display(x,y,101-R(i*5.7),v,sill?48:79)
        } else {
          bar(x,y,1,1,glass[c])
          if(!mullion&&row>13&&row%3===1&&room%100<(row<29?30:14))
            p.light(cx+x,y,1,1,lamps[(room>>>8)%lamps.length],.21+(room%13)*.04)
          if(row===12||row===29||row===120) bar(x,y,1,1,'332a40','35162a')
          if(row>140 && !sill && key(x,f)%9===0) bar(x,y,1,1,'b69075','efa057')
        }
      }
    }
  }

  function name(x0,s) {
    letter({r(dx,dy,w,h,c) {
      const x=x0+dx
      bar(x,roof(x0+floor(dx/4)*4+1)+5+dy,1,1,c,'fff9ec')
    }},0,0,s,'fff1dd')
  }
  name(-97,'RESORTS WORLD')
  name(-27,'HILTON')
  name(10,'CROCKFORDS')
  name(54,'CONRAD')
  // White round emblem on the red lantern at the east corner.
  for(let i=0;i<42;i++) {
    const a=2*Math.PI*i/42
    bar(95+R(5*cos(a)),top+11+R(5*sin(a)),1,1,'fff6ec','fff7fc')
  }
  for(const [x,y] of [[92,10],[93,11],[93,12],[94,13],[95,12],[95,11],[95,10],[96,9],[97,9],[98,10],[97,11],[97,12],[97,13]])
    bar(x,top+y,1,1,'fff6ec','fff7fc')

  // Podium with stepped limestone bands, paired red fins and lanterns.
  bar(-106,deck,212,31,'573949')
  for(let x=-106;x<105;x+=4) {
    bar(x,deck,3,11,x%8===2?'c18c7c':'ecd3af','ffd395',.48)
    bar(x,deck,1,11,'982d3d','d6331c')
    bar(x,deck+13,3,17,'564451','703336')
    bar(x,ground-13,2,11,'e5ab75','ffce7b')
  }
  bar(-106,deck,212,1,'ffdca5','ffffbc')
  bar(-106,deck+10,212,3,'b88970','ffac4d')
  for(let x=-2;x<=82;x+=28) {
    bar(x,deck+9,24,17,'eed7b8','ffd99a')
    bar(x+2,deck+11,20,15,'72243b','ab3827')
    bar(x+3,deck+12,18,14,'30263a','372135')
    for(let j=0;j<4;j++) bar(x+5+j*4,deck+17,2,8,'92655d','ffe3a2')
    bar(x+3,deck+12,18,1,'ffb471','ffb656')
  }
  bar(-105,deck-10,85,41,'3a283c')
  bar(-104,deck-10,84,2,'efd7ad','fff6ba')
  bar(-104,deck-8,84,3,'ae745c','ffb341')
  for(let i=0;i<8;i++) bar(-103+i*10,deck-4,9,10,'655260','985234')
  bar(-53,deck-6,32,31,'f0d7b4','ffca80')
  for(let i=0;i<5;i++) bar(-50+i*6,deck-5,1,26,'a97e68','ffa959')
  bar(-49,deck+2,23,19,'372639','402345')
  bar(-50,deck+18,26,10,'a42f39','db3425')
  bar(-48,deck+20,22,8,'ffc47b','ffedb9')
  // Wraparound theatre marquee with a recessed dark ribbon.
  for(let x=-106;x<=-55;x++) {
    const y0=deck+3+R(abs(x+71)*.05)
    for(let v=0;v<23;v++) {
      if(v>=6&&v<=9&&x>-99&&x<-58) bar(x,y0+v,1,1,'291e2e','311e2e')
      else display(x,y0+v,102+R((x+106)*.35),v+26,x<-71?199:155)
    }
  }
  bar(-97,deck-4,60,8,'402637','642334')
  sign(p,cx-67,deck-3,'RESORTS WORLD','fff2e1','fff9e2')
  bar(-106,ground-3,212,3,'46303e')
}
