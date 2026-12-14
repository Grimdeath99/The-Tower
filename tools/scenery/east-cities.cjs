'use strict'

// Original elevations for three opposing waterfront or city views. Widths are
// compressed between building groups so the defining roofs read at game scale.
// All lighting is painted alongside the facade it belongs to, on the same plane.
module.exports = function eastCities(id,far,mid,seed) {
  const {abs,round:R,floor:F,max,min,sin,cos,PI} = Math
  const p = mid, B = 320, gold='ffca79', ivory='fff2ce', ice='a3f6ff', pink='ff719b'
  const panes = [ivory,'ffc57a','a3d8e6','ffe499','ffd6ad','becdff']
  const paints = [
    '28445b 3f6478 567f91 72a2ae 95bdc2 b4d5d6 d5e6db fff4de', // harbour green
    '30445f 4d5f79 677995 8093a7 98b2c3 b0ccdb d3e1e4 fff6dd', // steel
    '524954 75656b 938176 ad9581 c7b29c d8c9b8 ead8b7 fff4d9', // bronze
    '403f5e 5f6080 787e97 9293ab adacbd c7c9d4 e1dedc fff1da', // slate
    '283d60 335d83 417c9f 619bb0 7fbbd0 a2d3e2 d3e9ee e9fcfa'  // folded glass
  ].map(c=>c.split(' '))
  function hash(x,y,n=0) {
    let v = Math.imul(x+seed,68719121) ^ Math.imul(y+71,4537559) ^ Math.imul(n+29,237583)
    v = Math.imul(v ^ (v>>>16),0x7feb352d)
    return (v ^ (v>>>15))>>>0
  }
  function bar(a,x,y,w,h,c,glow,t=.33) {
    a.r(x,y,w,h,c)
    if(glow) a.light(x,y,w,h,glow,t)
  }
  function wire(a,x,y,u,v,c,glow,t=.37) {
    const n=max(1,abs(u-x),abs(v-y))
    for(let i=0;i<=n;i++) bar(a,R(x+(u-x)*i/n),R(y+(v-y)*i/n),1,1,c,glow,t)
  }
  function aerial(a,x,b,h) {
    bar(a,x,b-h,1,h,'41536b')
    bar(a,x-1,b-F(h*.31),3,F(h*.31),'8795ab')
    bar(a,x,b-h,1,2,'d36a57','ff553c',.19)
  }
  // Rasterise one floor at a time. Custom envelopes can taper, flare, lean,
  // step or turn. Ribs and reflections follow the moving edges of the plate.
  function skin(a,cx,top,w,material,shape=0,profile=null,bottom=B) {
    const tone=paints[material], light=hash(cx,w)%panes.length
    const pitch=shape===3?5:3
    for(let y=top;y<bottom;y++){
      const j=y-top, t=j/(bottom-top), floor=F(j/pitch)
      const [x0,x1]=profile?profile(y,t):[cx-w/2,cx+w/2]
      const l=R(x0),r=R(x1)
      if(r<l) continue
      const belt=shape!==3 && j%45<=1, band=j%pitch===0
      for(let x=l;x<=r;x++){
        const d=x-l, q=(x-l)/(r-l||1), u=abs(2*q-1), pane=F(d/4)
        const z=hash(pane+cx,floor,material)
        let s=q<.12?3:q<.56?4:q<.79?2:1
        if(shape===1) s=u>.9?1:u>.75?2:u>.52?3:u>.32?4:5
        if(q>.25+t*.4 && q<.4+t*.4) s++
        if(q>.55-t*.45 && q<.67-t*.45) s--
        if(t>.42+abs(q-.45)*.55+(hash(pane,cx)%6)*.026) s--
        if(band) s-=shape===3?-1:1
        if(belt) s=1
        if(!band && !belt && z%10===0) s++
        if(d%4===0) s+=shape===2?2:1
        if(shape===3 && d%5<2 && !band) s=1
        if(x===l || x===r) s=x===l?6:1
        let glow
        if(!belt && j%pitch===1 && d%4<3 && z%10<4) glow=panes[z%4===0?z%panes.length:light]
        if(j===0) { s=6; glow='ffcb80' }
        bar(a,x,y,1,1,tone[min(7,max(0,s))],glow,.21+((z>>>6)%13)*.045)
      }
    }
  }
  function groups(a,blocks) {
    for(const [x,y,w,c,s=0] of blocks) {
      skin(a,x,y,w,c,s)
      const dx=R(w*.26), tone=paints[c]
      bar(a,x-dx,y-5,dx,5,tone[3])
      bar(a,x-dx,y-6,dx+3,1,tone[6])
      bar(a,x-dx,y-4,2,4,tone[5])
      if(w>24) aerial(a,x-3,y-6,4+hash(x,y)%9)
    }
  }

  // Composite panorama from inside Victoria Harbour, looking west. Wan Chai
  // and Central to the south (left), West Kowloon to the north (right).
  function hongKong() {
    const {px}=require('./hong-kong-scale.cjs')
    const y=m=>B-px(m)
    groups(far,[[780,157,24,3],[816,151,23,1],[864,176,32,1,2],[894,148,25,0],
      [924,174,25,1],[954,184,22,0],[1012,174,21,0],[1049,196,26,2,2],
      [1098,199,22,1],[1158,169,30,1,2],[1191,221,24,1],[1217,188,23,2],
      [1242,175,20,1],[1307,201,23,0,2],[1364,178,25,2],[1399,202,25,0],
      [1461,191,28,3,2],[1486,218,16,2],[1587,202,18,0],[1650,193,21,1],
      [1715,191,35,3,2],[1744,209,29,2],[1803,151,24,1],[1840,158,28,3]])
    // Tamar's open gateway and the two Lippo Centre shafts. The cantilevered
    // volumes alternate on the left and right of each central lift bank.
    for(const x of [1053,1081]) {
      const top=x===1053?y(172):y(186)
      skin(p,x,top,21,4,1)
      for(let i=0;i<4;i++) {
        const cy=top+5+i*22, k=(i%2?1:-1)*3
        skin(p,x+k,cy,20,0,0,v=>[x+k-10+max(0,v-cy-9),x+k+10-max(0,v-cy-9)],cy+14)
        bar(p,x+k-8,cy+13,17,1,'305368')
      }
    }
    for(const x of [1020,1054]) skin(p,x,248,16,1,2)
    skin(p,1037,248,50,0,2,null,260)
    bar(p,1028,259,20,1,'b7cbcf',ivory)
    require('./central-plaza.cjs')(p,979,B)
    require('./bank-of-china.cjs')(p,1121,B)

    groups(p,[[799,206,34,4],[840,242,22,1],[882,224,31,4,1],[916,222,21,1],
      [947,228,18,0],[1009,231,20,0,1],[1096,250,13,1],[1148,277,19,0],
      [1310,257,17,0],[1410,224,17,2],[1505,255,12,2]])
    // Hong Kong Convention and Exhibition Centre. A long pale gull-wing
    // roof fronts Central Plaza, over a swept band of harbour glass.
    const tip=938
    for(let i=-47;i<=47;i++) {
      const v=i/47,u=tip+i
      const top=272+R(16*v*v-11*abs(v)-2*v)
      const hem=top+R(11*(1-v*v)+1)
      bar(p,u,top,1,hem-top,v<-.14?'bfccd3':v<.04?'e8eadf':v<.56?'adbec4':'d6e0df')
      bar(p,u,top,1,1,'f3f5e8','9bdfec')
      if(i%5===0) bar(p,u,top+1,1,hem-top-1,'839da6')
      bar(p,u,hem,1,B-hem,i%4?'477483':'86afba',i%4?null:'98eff9')
      bar(p,u,hem,1,2,'334c63',ice)
      bar(p,u,hem+7,1,1,'e1c4a0',gold)
    }
    // HSBC's exoskeleton. Keep the exposed V trusses clear of the bank's
    // two neighbours, Cheung Kong Center and cylindrical-window Jardine House.
    skin(p,1160,y(283),25,1,2)
    for(let j=y(283);j<300;j+=4) bar(p,1148,j,25,1,'c8cece',j%8===2?'94c3de':null)
    skin(p,1198,y(179),38,1,2)
    for(const x of [1178,1191,1204,1217]) {
      bar(p,x,209,3,100,'c9cbca')
      bar(p,x,209,1,100,'fff2da',gold)
    }
    for(let v=219;v<297;v+=18) {
      bar(p,1178,v,42,2,'dce1db',ivory)
      for(let x=1179;x<1216;x+=13) {
        wire(p,x,v,x+6,v+6,'d5e0df','ffde99')
        wire(p,x+6,v+6,x+12,v,'d5e0df','ffde99')
      }
    }
    bar(p,1227,213,28,107,'bdbeb1')
    bar(p,1247,213,8,107,'808e95')
    bar(p,1227,212,28,2,'ece4cf','ffe0a2')
    for(let x=1230;x<1255;x+=4) for(let j=217;j<311;j+=4) {
      const h=hash(x,j)
      p.oval(x,j,1,1,x<1247?'637380':'4f6370')
      if(h%3===0) p.light(x,j,1,1,panes[h%6],.25+h%8*.06)
    }
    // Granite Exchange Square wings in front of the Peak, and the two IFC
    // towers on a common podium. One IFC stands 210 metres tall.
    for(const x of [1273,1301]) {
      skin(p,x,207,24,2,1)
      for(let j=208;j<302;j+=5) bar(p,x-11,j,23,2,'546675')
    }
    require('./two-ifc.cjs')(p,1343,B)
    const one=1386, top=y(210)
    skin(p,one,top,26,1,1,v=>[one-13+max(0,top+7-v),one+13-max(0,top+7-v)])
    for(const i of [-10,-6,0,6,10]) {
      const start=top+max(0,abs(i)-5)
      bar(p,one+i,start,1,295-start,'cadae3')
      bar(p,one+i,start,1,8,'e8ece8',ice)
    }
    bar(p,1320,295,91,25,'315774')
    for(let j=297;j<310;j+=4) bar(p,1321,j,89,1,'c9d5cb','ffebaa')
    for(let j=1320;j<1410;j+=6) p.r(j,296,1,17,'82a8b3')

    // The Center. Stacked octagonal tiers of glass and horizontal LEDs.
    const apex=y(346), core=1433
    skin(far,core,apex+42,30,4,1)
    for(let j=0;j<4;j++) {
      const w=14-j*3
      skin(far,core,apex+36-j*6,2*w,4,1,null,apex+42-j*6)
      bar(far,core-w,apex+36-j*6,w*2+1,1,'c0d0cc','86dfff')
    }
    aerial(far,core,apex+18,18)
    for(let j=apex+45;j<284;j+=7) bar(far,core-15,j,31,1,'8bb9c6',j<211?'6ca0df':'cb8cba')
    for(const x of [1442,1480]) {
      skin(p,x,247,35,1)
      for(let j=250;j<297;j+=9) bar(p,x-17,j,35,2,'b55e60','f6725e')
      bar(p,x-17,245,35,3,'a94950','fa655c')
    }
    // Observation wheel and Star Ferry piers.
    const wheel=1255
    for(let i=0;i<24;i++) {
      const a=i*PI/12,b=(i+1)*PI/12
      const x=wheel+R(17*cos(a)), v=278+R(17*sin(a))
      wire(p,x,v,wheel+R(17*cos(b)),278+R(17*sin(b)),'dfcbc0','ff4e52')
      if(i%2===0) wire(p,x,v,wheel,278,'c8c3b4','ba505d')
      bar(p,x-1,v,3,2,'8b414c','ff6969')
    }
    for(const x of [wheel-10,wheel+10]) wire(p,x,302,wheel,278,'fff6d8','ff855e')
    for(const x of [1007,1049,1091,1133,1175,1217,1259,1301]) {
      bar(p,x,299,36,16,'e3d6c1')
      p.poly([[x-1,299],[x+18,293],[x+37,299]],'48675e')
      for(let u=x+2;u<x+34;u+=6) bar(p,u,302,4,4,'325367',ivory)
      bar(p,x,300,36,1,'ffedd7',gold)
    }

    // Across the channel. The Cullinan pair, the high bridge between the
    // wings of The Arch and ICC's glass skirt over Union Square.
    for(const x of [1665,1689]) {
      skin(p,x,y(270),21,1,2)
      bar(p,x-10,y(270),3,164,'9ab9bf')
      for(let j=y(270)+5;j<298;j+=5) bar(p,x-9,j,15,1,'4b7186')
    }
    groups(p,[[1719,199,21,0,1],[1766,173,29,4,1],[1796,191,24,1],[1824,222,21,0]])
    for(const x of [1660,1710]) {
      skin(p,x,184,19,2,2)
      skin(p,x,177,10,1,2,null,185)
      bar(p,x-8,192,2,116,'c1d9db',ice,.52)
    }
    skin(p,1685,192,37,0,2,null,211)
    for(let i=-16;i<=16;i++) {
      const h=R(18*(1-Math.sqrt(1-i*i/256)))
      bar(p,1685+i,210,1,h+1,'698b98')
      bar(p,1685+i,211+h,1,1,'d9e7de',ice)
    }
    require('./icc.cjs')(p,1624,B)

    // M+ and its terracotta fins, low on the West Kowloon waterfront.
    bar(p,1548,298,67,16,'475c62')
    bar(p,1553,264,49,35,'315865')
    bar(p,1602,264,3,35,'1d394d')
    for(let i=0;i<48;i+=2) {
      bar(p,1554+i,265,1,33,'598384')
      for(let v=268;v<297;v+=3) {
        const a=sin(i*.18+v*.05)*5
        if(abs(v-283+a)<8) p.light(1554+i,v,1,2,v+a>283?'6eacaf':'c89063',.68)
      }
    }
    for(const x of [1557,1563]) bar(p,x,269,2,8,'e4e6d7',ivory)
    for(const x of [1559,1562]) bar(p,x,271,1,3,'e4e6d7',ivory)
    bar(p,1560,273,2,2,'e4e6d7',ivory)
    bar(p,1567,272,5,1,'e4e6d7',ivory)
    bar(p,1569,270,1,5,'e4e6d7',ivory)
    bar(p,1548,298,67,2,'a4bab3','bde8e7')
    for(const x of [917,991,1058,1155,1228,1317,1399,1479,1551,1616,1684,1760]) {
      for(let i=x-20;i<x+24;i+=5) {
        const h=hash(i,x)
        if(h%7===0) continue
        bar(p,i,307,2,9,'543e40')
        p.oval(i,307-h%4,3+h%3,4+h%2,'285359')
        p.oval(i-1,305-h%4,3,3,h%3?'568364':'689765')
      }
    }
    for(const [x,w] of [[896,616],[1536,292]]) {
      bar(p,x,313,w,3,'667989')
      bar(p,x,313,w,1,'e6d5bd',gold)
      for(let j=x+6;j<x+w;j+=16) {
        bar(p,j,307,1,6,'384b5c')
        bar(p,j-1,306,3,1,'fff4d9',ivory)
      }
    }
  }

  // Guomao from the southeast. Layer the commercial towers behind the Third
  // Ring Road frontage. Keep the sky visible through the CCTV cantilever.
  function beijing() {
    groups(far,[[771,199,38,3],[809,217,21,0],[860,178,38,0,2],[904,181,30,3],
      [977,169,32,1,1],[996,197,38,2],[1058,153,23,4],[1194,194,41,0],
      [1264,176,29,3],[1302,151,35,4,1],[1354,187,27,0],[1400,228,23,3],
      [1454,211,45,2],[1503,221,35,3],[1550,199,28,2],[1612,197,20,3],
      [1665,221,30,1],[1759,218,49,1,1]])
    // China World Tower III and III-B. Recessed service floors and brushed
    // metal fins catch the low western light.
    for(const [x,y,w] of [[833,130,44],[881,149,38]]) {
      skin(far,x,y,w,1,2,(v,t)=>{
        const d=w/2-(v<y+9?5:v<y+19?3:0)
        return [x-d,x+d]
      })
      for(let j=0;j<3;j++){
        const d=w/2-[5,3,0][j]
        bar(far,x-d,y+j*10,2*d,2,'d6d7ce','ffdbb1')
      }
      for(let k=-12;k<=12;k+=4)bar(far,x+k,y+3,1,120,'a9bace',abs(k)>11?'d4e5e3':null)
      for(let j=y+40;j<253;j+=37)bar(far,x-w/2,j,w+1,3,'495f77')
      for(let k of [-12,11])bar(far,x+k,y-1,2,2,'c89080','fb5947')
    }
    // Beijing Yintai Centre: one square lantern above two lower wings.
    skin(p,938,172,40,2,2)
    for(let x of [917,932,944,956])bar(p,x,172,3,121,'d9c8b3','ffdf9a')
    bar(p,916,171,44,4,'ecdbbf','ffc777')
    bar(p,921,165,33,6,'48516b')
    bar(p,924,151,28,14,'c18b53','e57f30')
    for(let x=925;x<952;x+=4)bar(p,x,153,2,10,'ffdd98','ffde7a')
    bar(p,922,149,32,3,'716474',gold)
    for(let x of [901,975]){
      skin(p,x,211,33,2)
      bar(p,x-17,210,35,4,'ddc397','ffce89')
      for(let j=-15;j<=15;j+=6)bar(p,x+j,215,2,65,'c8b29a')
    }

    // CITIC tower. Flared crown, concave waist and rounded structural ribs.
    const zun=(v,t)=>R(17+(t<.45?5*((t-.45)/.45)**2:8*((t-.45)/.55)**2))
    skin(p,1028,35,44,1,1,(v,t)=>[1028-zun(v,t),1028+zun(v,t)])
    for(let y=35;y<286;y++){
      const d=zun(y,(y-35)/285)
      for(let dir of [-1,1]){
        for(let off of [1,3,6,9,13]){
          const x=1028+dir*(d-off)
          bar(p,x,y,1,1,off<4?'d9e3df':'b9cad3',
            y<56?'ffe499':off===1?'a9ddfa':null)
        }
        if(y<55)bar(p,1028+dir*(d-2),y,1,1,'daaa76',gold)
      }
    }
    bar(p,1006,35,45,2,'eee3c5',gold)
    bar(p,1008,37,41,1,'bba383','ffd585')
    for(let x of [1007,1048])bar(p,x,34,2,2,'dc7972','fe3f32')

    // Television Cultural Center. Its single folded metal roof slopes down
    // past the atrium and off the low theatre wing.
    skin(far,1203,190,39,3,2,y=>[1184, min(1223,1186+(y-190)*1.6)])
    wire(far,1184,190,1225,215,'f5ddbd',gold)
    wire(far,1225,215,1225,269,'c0bdb7',gold)
    wire(far,1225,269,1251,282,'f4dfa4',gold)
    // CCTV loop. Two inclined shafts, an oblique soffit and the dark return
    // of the overhang. Vary the spacing of the diagrid close to the joints.
    const steel='486278'
    function truss(top,bottom,shape){
      for(let y=top;y<bottom;y++){
        const [l,r]=shape(y).map(R)
        if(r<l)continue
        for(let x=l;x<=r;x++){
          const j=x-l,z=hash(F(x/3),F(y/3)), joint=(j+y*2)%23
          const edge=j<2 || x===r, side=j<10
          const grid=(x+y)%11===0 || (x-y)%11===0 || (y<193 && joint===1)
          const base=side?steel:y%3===0?'5d8494':'8eacb4'
          const lit=z%7<3 && y%3===1 && x%3!==0
          bar(p,x,y,1,1,edge?'d6ddd4':grid?'bed0cd':base,
            edge?ice:grid?'7390a8':lit?'ffecb4':null,.41+z%7*.05)
        }
      }
    }
    truss(174,292,y=>[1079-(y-174)*.23,1114-(y-174)*.23])
    truss(174,292,y=>[1128+(y-174)*.22,1161+(y-174)*.22])
    p.poly([[1085,202],[1147,201],[1133,222],[1101,210]],'324861')
    truss(165,215,y=>[max(1078,1159-(y-165)*5),min(1160,1160-(y-200)*4)])
    wire(p,1078,181,1159,165,'d1dbd6','c8f0ff')
    wire(p,1078,182,1140,206,'c4c6bf','96d4da')
    wire(p,1140,206,1160,201,'d9ceaa',gold)
    bar(p,1081,179,2,2,'d67062','ff4843')
    bar(p,1158,165,2,2,'d67062','ff4843')
    // Eastern business district. White limestone frames and rounded atria
    // punctuate the glass offices and apartment slabs beyond the ring road.
    groups(p,[[778,235,48,1],[813,225,32,0],[855,247,43,2,3],[986,242,39,1],
      [1242,217,29,3,2],[1283,200,30,4],[1339,189,42,1,1],[1378,221,24,2],
      [1428,204,44,0,2],[1480,238,30,3],[1532,246,35,1,3],[1571,231,25,2],
      [1620,239,35,1],[1706,227,48,2,3],[1753,246,41,3,3],[1796,221,35,2]])
    for(let x of [1271,1297,1405,1448,1509,1547]){
      const y=x<1400?200:x<1500?203:237
      bar(p,x,y,4,283-y,'d6d7cb')
      bar(p,x,y,1,283-y,'e5dac9','ffcc8b')
    }
    for(let x=778;x<1785;){
      const h=hash(x,267),w=38+h%43, y=263+h%17
      skin(p,x+w/2,y,w,1+h%3,3)
      bar(p,x,y,w+1,3,'dfd4c3','ffe5ba')
      bar(p,x,y+9,w+1,2,'a78682',h%2?gold:'ed5c39')
      for(let j=x+3;j<x+w-5;j+=7){
        bar(p,j,y+13,5,8,steel)
        if(hash(j,y)%3===0)bar(p,j+1,y+14,3,5,'cfac81',gold)
      }
      x+=w+3
    }
    for(let x=788;x<1780;x+=60){
      bar(p,x,279,1,24,'4d5865')
      wire(p,x,281,x+5,277,'4d5865')
      bar(p,x+4,277,5,1,'ccc0ae','ffe78c')
    }
    bar(p,775,293,1020,3,'576677')
    bar(p,775,293,1020,1,'cbb6af','ffb36b')
  }

  // North shore of Dotonbori from the Tombori River Walk. The commercial
  // signs have original motifs. Shops face the water under the oval wheel.
  function osaka() {
    const ink='35304f', red='cc4744', warm='ffe499', teal='368989'
    groups(far,[[795,183,36,3],[837,150,39,2,3],[891,177,64,3],
      [955,128,45,1,3],[976,185,29,2],[1118,146,34,2,3],[1161,178,38,1],
      [1215,149,43,3,2],[1262,170,41,2],[1309,141,47,1,3],[1371,186,32,1],
      [1419,161,39,3,3],[1465,182,32,2],[1532,127,45,1,2],[1576,158,35,3,3],
      [1632,167,47,2],[1714,153,49,1,3],[1782,180,51,3]])
    // Lit dot matrix lettering. The small vertical signs read sushi, tea
    // and bath in kana, alternating with illuminated paper lanterns.
    const type=[
      ['00010','11111','00110','01010','00110','00010','00100'], // す
      ['01000','01000','01000','01000','01001','01001','00110'], // し
      ['01000','11111','01000','01000','01110','10001','00010'], // ち
      ['00000','00000','00100','01110','10101','00110','00010'], // ゃ
      ['00100','10110','11101','10101','10110','00100','01000']  // ゆ
    ]
    function kana(x,y,k,c,l){
      type[k].forEach((row,v)=>[...row].forEach((b,u)=>{
        if(b==='1')bar(p,x+u,y+v,1,1,c,l,.26)
      }))
    }
    const panels=[['b53741','ff6355'],['207490','59edfc'],['67416b','ff6aca'],
      ['da7640','ffad5c'],['4956ac','8898ff'],['388b75','59f1b5']]
    function shop(x,y,w,n){
      const h=hash(x,n), pl=paints[(n+F(x/28))%5], [ad,neon]=panels[n%6]
      const strip=n%5===1 || n%5===4
      const front=(n+F(n/4))%4, awning=front===2?259:front===0?268:front===1?276:265
      bar(p,x,y,w,B-y,pl[2])
      bar(p,x+2,y,w-9,B-y,pl[5])
      bar(p,x+3,y-7,14,7,pl[3])
      bar(p,x+2,y-8,16,2,pl[6])
      bar(p,x-1,y,w+1,2,pl[7],warm)
      if(n%3===0)aerial(p,x+18,y,13)
      for(let j=y+6;j<awning-6;j+=strip?16:front===2?10:13){
        bar(p,x+3,j,w-11,9,pl[0])
        for(let k=x+4;k<x+w-13;k+=6){
          const z=hash(k,j)
          bar(p,k,j+1,5,7,pl[2+z%3])
          bar(p,k,j+1,5,2,pl[4+z%3],z%4?panes[z%6]:null,.31+z%8*.04)
          bar(p,k,j+5,4,2,pl[1],z%4===0?panes[z%6]:null,.53)
        }
        if(strip){
          bar(p,x+1,j+6,w-6,1,pl[1])
          for(let k=x+1;k<x+w-6;k+=3)bar(p,k,j+6,1,4,pl[1])
          bar(p,x,j+10,w-4,2,pl[4],neon,.49)
        }
      }
      // Projecting acrylic lightbox.
      if(n%5!==1 && n%5!==4){
        const k=x+(n%2===0?2:w-13), v=min(awning-31,y+5+n%4*10)
        bar(p,k-1,v-1,12,30,ink)
        bar(p,k,v,10,27,ad,neon,.58)
        bar(p,k+1,v+1,8,25,'433e59')
        kana(k+2,v+3,n%3*2,'fce6b8',ivory)
        kana(k+2,v+14,min(4,n%3*2+1),'fce6b8',ivory)
      }
      if([2,5,10,15,19].includes(n)){
        // Raised sign scaffold with a concentric sun or striped roundel.
        for(let d of [5,w-8])bar(p,x+d,y-11,2,11,ink)
        wire(p,x+5,y-8,x+w-8,y,ink)
        wire(p,x+w-8,y-8,x+5,y,ink)
        const j=y-31-(n%4)*6
        bar(p,x+1,j,w-4,y-j-5,ink)
        bar(p,x+2,j+1,w-6,y-j-7,ad,neon,.58)
        bar(p,x+3,j+2,w-8,y-j-9,pl[0])
        const cy=F((j+y-5)/2),cx=x+F(w/2)
        if(n===10 || n===19){
          for(let d=-8;d<=8;d+=3)bar(p,x+4,cy+d,w-10,1,ad,neon,.92)
          p.oval(cx,cy,9,9,ivory)
          p.oval(cx,cy,7,7,ad)
          for(let d=-5;d<=5;d+=2){
            const len=R(Math.sqrt(36-d*d))
            bar(p,cx-len,cy+d,len*2+1,1,ivory,warm)
          }
        }else if(n===5){
          // Noodle bowl and rising steam.
          for(let j=0;j<9;j++)bar(p,cx-13+j,cy+j,25-2*j,1,j===2?red:ivory,j===2?pink:ivory)
          for(let k of [-7,-2,4])for(let u=0;u<8;u++)bar(p,cx+k+R(sin(u)),cy-u-2,1,1,ivory,ice)
          wire(p,cx+3,cy,cx+14,cy-11,'c18c57',gold)
          wire(p,cx+6,cy,cx+16,cy-9,'c18c57',gold)
        }else{
          for(let k of [-6,6]){
            bar(p,cx+k-4,cy-2,9,7,'fff3d4',ivory)
            for(let d=0;d<3;d++)bar(p,cx+k-5+d,cy-6+d,10,2,red,pink)
            bar(p,cx+k-1,cy-6,2,11,'36554e')
          }
          kana(cx-6,cy+8,0,ivory,ice)
          kana(cx+1,cy+8,1,ivory,ice)
        }
      }else if(n%4===0){
        // Rooftop dining terrace, timber lattice and suspended bulbs.
        bar(p,x+1,y-9,w-4,9,ink)
        for(let k=x+2;k<x+w-5;k+=5)bar(p,k,y-8,3,7,'aa754a',gold,.43)
        p.poly([[x-2,y-9],[x+5,y-17],[x+w-8,y-17],[x+w+1,y-9]],'345468')
        for(let k=x+6;k<x+w-8;k+=3)wire(p,k,y-16,k-1,y-10,'688388')
        bar(p,x-2,y-10,w+4,2,'785147')
        for(let k=x+2;k<x+w-3;k+=5)bar(p,k,y-10,2,2,'e6a14a',gold)
      }else if(n%5===3){
        const u=x+w-18
        bar(p,u,y-25,14,43,ink)
        bar(p,u+1,y-24,12,41,ad,neon,.32)
        bar(p,u+2,y-23,10,39,'553a4e')
        for(let j=0;j<3;j++)kana(u+4,y-20+j*12,[0,1,4][j],ivory,warm)
      }else if(n%4===1){
        bar(p,x+4,y-13,w-11,13,pl[1])
        for(let k=x+5;k<x+w-12;k+=4)bar(p,k,y-11,2,9,pl[5])
        bar(p,x+3,y-14,w-9,2,pl[6],neon)
      }
      bar(p,x,awning,w,298-awning,ink)
      bar(p,x,awning+1,w,5,ad,neon,.47)
      if(front===0)for(let j=x+2;j<x+w-6;j+=7){
        bar(p,j,276,6,16,'9b654c')
        bar(p,j+1,278,4,12,'eab776',warm,.45)
        bar(p,j,283,7,1,'775147')
        bar(p,j,269,3,5,'ffd6b1',ivory)
        p.oval(j+2,277,2,3,red)
        bar(p,j+1,275,3,5,'e56745','ff7044',.34)
        bar(p,j+1,275,1,4,'ffb471',warm)
      }else if(front===2){
        // Timber screens and hanging indigo noren.
        for(let j=x+2;j<x+w-3;j+=4){
          bar(p,j,266,3,23,'c48b68','f8ad65',.47)
          for(let u=271;u<290;u+=6)bar(p,j,u,3,1,'855444')
        }
        bar(p,x-1,258,w+1,4,'365468')
        for(let j=x+3;j<x+w-7;j+=8){
          bar(p,j,261,7,12,'474778')
          bar(p,j+2,265,3,3,ivory,ivory)
        }
      }else{
        for(let j=x+2;j<x+w-8;j+=9){
          bar(p,j,awning+7,8,286-awning,'578697',front===1?'74bcbc':gold,.6)
          bar(p,j,awning+7,8,2,'ffcf89',ivory)
          bar(p,j+2,awning+10,1,282-awning,'b4c1b6')
        }
        if(front===3)for(let j=x+1;j<x+w-3;j+=6)bar(p,j,270,4,8,'8f4c38','ef6f46')
      }
      bar(p,x,294,w,2,'a58a7f')
    }
    let i=0
    for(const [x,y,w] of [[764,221,41],[806,195,58],[866,230,38],[905,182,43],
      [950,253,38],[1084,213,49],[1134,191,42],[1178,251,36],[1216,235,50],
      [1267,212,51],[1320,172,49],[1370,236,40],[1411,210,47],[1459,245,36],
      [1496,180,41],[1538,212,49],[1588,190,58],[1647,218,33],[1681,192,46],
      [1728,216,40],[1769,196,45]])shop(x,y,w,i++)

    // Turquoise lift cores behind the Ebisu wheel. A stylised red sea bream
    // and rising sun fill the central sign rather than a character or logo.
    skin(p,1035,128,89,0,2)
    for(let x of [990,1066]){
      bar(p,x,120,14,167,'455471')
      for(let j=122;j<281;j+=6)bar(p,x+1,j,11,4,teal,'4296ae',.52)
      bar(p,x+2,118,2,162,'c3e3da',ice)
    }
    bar(p,1004,134,62,132,teal,'328899')
    for(let j=139;j<260;j+=8)bar(p,1005,j,60,2,'589eac','54aec1')
    p.oval(1035,172,26,26,'ffe19d')
    for(let j=-20;j<=20;j++){
      const d=R(Math.sqrt(21*21-j*j))
      bar(p,1035-d,172+j,2*d+1,1,'edaa62',gold)
    }
    p.poly([[1043,170],[1058,161],[1055,171],[1059,181],[1041,176]],red)
    p.oval(1031,171,17,11,red)
    p.oval(1030,174,15,7,'ee6953')
    for(let x of [1029,1034,1039,1044])wire(p,x,164,x-3,174,'fc9069','ff8974')
    p.oval(1021,169,3,3,'fff3d4')
    p.oval(1020,169,1,1,ink)
    wire(p,1017,175,1024,176,'ffdfc6',ivory)
    for(let j=0;j<3;j++){
      bar(p,1010,202+j*13,50,10,ink)
      for(let x=1012;x<=1053;x+=7)bar(p,x,204+j*13,5,6,'daa661',j===1?ice:gold)
    }

    // One closed path, sampled by distance so the cabins on the bends have
    // the same pitch as those on the straight section of the track.
    const r=50,h=86,span=2*h+2*PI*r
    function track(t,radius){
      let s=t*span,x,y
      if(s<h){x=radius;y=s}
      else if((s-=h)<r*PI){x=radius*cos(s/r);y=h+radius*sin(s/r)}
      else if((s-=r*PI)<h){x=-radius;y=h-s}
      else {s-=h;x=-radius*cos(s/r);y=-radius*sin(s/r)}
      return [1035+R(x),135+R(y)]
    }
    for(let j=0;j<1024;j++){
      for(let k=-4;k<=4;k++){
        const [x,y]=track(j/1024,r+k)
        bar(p,x,y,1,1,abs(k)===4?'90542b':'e79b37',abs(k)===3?warm:'b86a21')
      }
    }
    for(let j=0;j<96;j++){
      wire(p,...track(j/96,r-3),...track((j+.5)/96,r+3),'ffe988',gold)
      wire(p,...track((j+.5)/96,r+3),...track((j+1)/96,r-3),'fff2b0',ivory)
    }
    for(let j=0;j<32;j++){
      const [x,y]=track(j/32,r+1)
      bar(p,x-5,y-4,11,9,'8c4135')
      bar(p,x-4,y-5,9,11,'c83b37')
      bar(p,x-4,y-4,9,2,'ffe0a2',warm)
      bar(p,x-4,y-2,9,4,'473757')
      for(let d of [-3,1])bar(p,x+d,y-2,3,3,'7cafbd',j%3?ice:ivory)
      bar(p,x-3,y+3,7,1,'fc884b','ff643b')
    }
    // Canal promenade, open railings and gilded deck over moving traffic.
    bar(p,772,298,1028,22,'564559')
    for(let x=772;x<1798;x+=4)bar(p,x,291,1,8,'493f58')
    bar(p,772,291,1028,1,'ac8574',gold)
    bar(p,772,300,1028,2,'e6b691','ffc072')
    bar(p,939,306,211,14,'30344c')
    bar(p,939,310,211,2,'cf7a47',gold)
    for(let x=940;x<1149;x+=14){
      wire(p,x,312,x+7,319,'879b91')
      wire(p,x+7,319,x+14,312,'789691')
    }
    for(let x of [944,982,1098,1141]){
      bar(p,x,282,2,24,ink)
      bar(p,x-2,282,6,6,'f8c575',warm)
      bar(p,x-3,281,8,2,ink)
      bar(p,x,279,2,2,ink)
    }
  }

  if(id==='hong-kong')hongKong()
  else if(id==='beijing')beijing()
  else if(id==='osaka')osaka()
}

