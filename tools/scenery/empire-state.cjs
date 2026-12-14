'use strict'

const {feet}=require('./midtown-scale.cjs')

// Fifth Avenue elevation. Survey heights in feet, rising from the street.
// The long shaft occupies seven bays. Only the ends step back at 72 and 81.
module.exports = function empireState(p,cx,ground=320) {
  const y=ft=>ground-feet(ft)
  function bar(x,v,w,h,body,glow,t=.26) {
    p.r(cx+x,v,w,h,body)
    if(glow) p.light(cx+x,v,w,h,glow,t)
  }
  const left=w=>-Math.floor(w/2)
  const rim=(w,v,day,night)=>bar(left(w),v,w,1,day,night)
  const stone='d0b596', gold='ffd382', ivory='fff2c9', nickel='887b75', ink='493f52'
  const lamps=['ffc288','ffe5a7','ffc777','d2e6ef','ffd795','f3ad78']

  // Top, foot, face width, bays, floors, depth tone. The 21st and 30th
  // floor steps are along the side streets and read as changes in relief.
  for(const [top,bottom,width,bays,floors,tone] of [
    [73.5,0,200,11,5,0],[251,73.5,160,9,15,1],[300.5,251,160,9,4,0],
    [363.5,300.5,135,7,5,1],[866,363.5,135,7,42,0],
    [974,866,115,6,9,0],[1033,974,95,5,4,0],[1045,1033,87,5,1,1]
  ]) {
    const w=feet(width), l=left(w), v=y(top), h=y(bottom)-v
    const bay=i=>l+1+Math.round(i*(w-1)/bays)
    const crown=bottom>=866
    bar(l,v,w,h,tone?'bca38b':stone)
    bar(l,v,1,h,'907779',crown?'be835a':null)
    bar(l+w-1,v,1,h,ink,crown?'986246':null)
    for(let i=0;i<bays;i++) {
      const x=bay(i), span=bay(i+1)-x
      const shade=i===bays-1 || Math.abs(2*i+1-bays)<2
      const face=shade?'ae9581':tone?'e5c4a0':'f7ddba'
      const pier=span>3?2:1, glass=span-pier
      bar(x,v,pier,h,face,crown?(shade?'b87850':gold):null)
      if(pier===2) bar(x+1,v,1,h,shade?'dbc6a4':stone,crown?'fff1bd':null)
      bar(x+pier,v,glass,h,shade?'726971':'958882')
      for(let j=0;j<floors;j++) {
        const a=v+Math.round(j*h/floors), b=v+Math.round((j+1)*h/floors)
        const k=(i*43+j*31+j*i*7+floors*17+j*j*13)%113
        const pane=shade?'393a4f':k<33?'5b6171':'48495c'
        const lit=k<34+(j*19)%37
        bar(x+pier,a+1,glass,b-a-1,pane,lit?lamps[k%lamps.length]:null,.24+.006*k)
        if(k%8===0 && glass===2) bar(x+pier,a+1,1,1,'b6b0a1')
      }
    }
    rim(w,v,top>=866?'ffe6be':stone,top>=866?ivory:null)
    if(top===866||top===974) {
      // Floodlit parapets and projecting corner piers, without a dark
      // horizontal cornice crossing the uninterrupted centre.
      for(const x of [l,l+w-2]) {
        bar(x,v-1,2,6,'e0c49f',gold)
        bar(x,v-1,1,5,'ffe4b9',ivory)
      }
    }
  }

  // Observation terrace and machinery house. Above this, four narrow
  // buttresses flank a 35-foot shaft with a central strip of glass.
  rim(feet(87),y(1050),'eee1c5','fffde1')
  const root=y(1092), neck=y(1212)
  for(let j=root;j<y(1050);j++) {
    const w=j<root+3?11:13
    rim(w,j,j%2?nickel:stone,j%2?'b77849':ivory)
    bar(-3,j,7,1,stone,gold)
    bar(-1,j,2,1,ink,'966441')
  }
  const mast=feet(35)
  for(let j=neck;j<root;j++) {
    const r=(mast-1)/2+(j>=root-4?1:0)
    rim(r*2+1,j,'8b7872','c18357')
    bar(-r,j,1,1,ink,'fbb26a')
    bar(1-r,j,1,1,'fff1d2','ffffe3')
    bar(-1,j,2,1,j%3?'596074':'8b8682',j%3?'c6814b':'edbc76')
    bar(1,j,1,1,'ecd1ac','fff7cc')
    bar(r,j,1,1,ink,'cf8a48')
  }
  const cap=y(1250), ledge=y(1224)
  rim(mast+2,neck,'b49c83',gold)
  for(let j=ledge;j<neck;j++) {
    rim(feet(33),j,'55576a','af8061')
    for(let i=-2;i<=2;i+=2) bar(i,j,1,1,'d3cec2','fff6d8')
  }
  rim(feet(33),ledge,'f4dbb8',ivory)
  for(let j=cap;j<ledge;j++) rim(j===cap?3:feet(25),j,j%2?nickel:stone,j%2?gold:ivory)

  // Broadcast antenna, including its stepped lower aerials and tip beacon.
  const tip=y(1454)
  bar(0,tip,1,cap-tip,'514b61','ffc278')
  bar(-1,y(1373),1,cap-y(1373),'a69991','ffdda5')
  bar(1,y(1334),1,cap-y(1334),'564c5d','995f42')
  for(const ft of [1292,1311,1355,1395]) rim(ft<1320?5:3,y(ft),'875d58','ff995a')
  bar(0,tip,1,2,'ca4b42','ff6244',.94)
}
