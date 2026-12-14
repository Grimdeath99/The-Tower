'use strict'

// Original panoramic silhouettes. The shoreline is y=320 on both planes.
// Keep each connected group on one plane so its spans survive parallax.
module.exports = function gulfIsland(id,far,mid,seed) {
  const B=320
  const {round:R,floor,abs,max,min,sin,cos,sqrt,PI}=Math
  let state=(seed|0)^0x35ed6b19
  function rnd() {
    state=(Math.imul(state,1664525)+1013904223)|0
    return (state>>>0)/4294967296
  }
  const lamp=['fff2ce','ffcc8c','fff1b1','ace5f3','ffda9a']
  const ice='a9efff', amber='ffe1a0'
  const panes={
    steel:'264765 355975 4b7991 6199ac 86b8c2 a5d2d3 cedfe0 e7f1e7 fff7dc',
    jade:'153c5c 184d70 246583 347e9a 4f9faf 7ec3c7 addadb dbecdf fff4cf',
    pearl:'385874 51788a 7397a6 92b4b6 b4c7c1 cad8cc e5ddca f9e8cc fffadd',
    bronze:'693e47 885149 a56050 c07d5a d2966e e7ad78 f7ca98 ffdfb2 fff8d8',
    sand:'555365 756868 948076 b39c84 d6b694 f1c79a f5d8b8 ffeac3 fff5dd',
    haze:'527794 6991ac 83a5bc 8fb5c3 a7c6ce bad4d3 cfdcd8 e4e4d8 f6e9cd'
  }
  for(const name in panes) panes[name]=panes[name].split(' ')
  function glow(p,x,y,w,lit,level=.28) {
    p.light(x,y,w,1,lit,level)
  }
  function pixel(p,x,y,c,lit,level) {
    p.r(x,y,1,1,c)
    if(lit) glow(p,x,y,1,lit,level)
  }
  function beacon(p,x,y) {
    pixel(p,x,y,'ba595a','ff605e',.13)
  }
  function strip(p,x,y,w,c,lit,level) {
    p.r(x,y,w,1,c)
    if(lit) glow(p,x,y,w,lit,level)
  }
  function rooms(p,x,y,w,spacing=4,density=.36) {
    const tone=lamp[floor(rnd()*5)], threshold=.22+rnd()*.29
    for(let i=1;i<w-1;i+=spacing)
      if(rnd()<density) glow(p,x+i,y,min(w-i-1,spacing-1),rnd()<.7?tone:lamp[floor(rnd()*5)],threshold+rnd()*.29)
  }

  // A glass facade is specified as a horizontal section of the tower at
  // each height. Reflection bands follow the bend and fluting of each face.
  function glass(p,x,y,w,name,shape,finish={}) {
    const colors=panes[name], {pitch=3,lit=ice,flute=0,tilt=0,facet=false}=finish
    const h=B-y
    for(let j=0;j<h;j++) {
      const t=j/h, v=y+j
      const [a,b]=shape?shape(t,j):[0,w]
      const u=x+R(a), n=max(1,R(b)-R(a))
      const sill=j%pitch===0
      const belt=j%47<2 && j>3
      for(let i=0;i<n;i++) {
        const s=i/n
        const turn=.62+tilt*(t-.5)
        const cloud=sin((v+.44*i)*.095+x*.022)>.88 ? 1:0
        let tone=facet ? (s<turn?4:1) : 1+R(3.2*sin(PI*s)+1.4*cos(PI*s))
        if(abs(s-.24+.08*sin(t*4))<.055) tone++
        if((s>.7 && s<.79) || (flute && i%flute===1)) tone--
        tone+=cloud+(sill?1:0)-(belt?2:0)-(t>.65&&i%7<3?1:0)
        let c=colors[min(7,max(0,tone))]
        let light
        if(flute && i%flute===0) c=colors[s<turn ? 6:4]
        if(facet && abs(i-turn*n)<.51) c=colors[6]
        if(i===n-1) c=colors[0]
        if(i===0) {c=colors[7];light=lit}
        if(j===0) {c=colors[8];light=lit}
        pixel(p,u+i,v,c,light)
      }
      if(!sill && !belt && j%pitch===1 && n>3) rooms(p,u,v,n,4,p===far?.26:.37)
    }
  }

  // Dubai Creek Harbour looking west towards Downtown, then north past
  // the DIFC. The buttressed core shrinks by a third of a turn per terrace.
  function khalifa(cx) {
    const p=mid
    p.r(cx,16,1,49,'556d83')
    p.r(cx-1,39,1,36,'9cbcc6')
    beacon(p,cx,15)
    for(const y of [31,45,56]) glow(p,cx,y,1,'fee3b2',.21)
    // Left, front and right exposed ends of the Y plan. The offsets are
    // cumulative extents, measured from the needle to each rounded nose.
    const steps=[
      [52,0,1],[63,-2,1],[74,-2,3],[84,-3,3],[94,-3,5],
      [104,-6,5],[114,-6,7],[124,-8,7],[134,-8,9],[145,-11,9],
      [156,-11,12],[167,-13,12],[178,-13,15],[190,-16,15],
      [202,-16,18],[215,-19,18],[229,-19,21],[243,-22,21],
      [257,-22,24],[271,-25,24],[285,-25,27],[299,-28,27]
    ]
    const silver=['203e58','2b5a76','447997','6395b1','86b1c9','a3cfd5','d8e6de','fff4d9']
    let lo=0, hi=0
    for(let k=0;k<steps.length;k++) {
      const [y,a,b]=steps[k], end=steps[k+1]?.[0]||B
      const capLeft=a<lo
      for(let v=y;v<end;v++) {
        const belt=[81,113,144,177,214,256,284].some(h=>abs(v-h)<=1)
        const sill=v%3===0
        const wing=min(7,1+floor(k/3))
        for(let i=a;i<=b;i++) {
          const outside=i===a||i===b
          const nose=abs(i)<=wing
          const phase=nose ? (i+wing)/(2*wing+1):((i+30)%6)/6
          let tone=2+R(1.7*sin(phase*PI)+1.35*cos(phase*PI))
          if(!nose&&i<0) tone++
          if(sill) tone++
          if(belt) tone-=2
          if(i===0) tone=6
          if(i===a || (i===-wing&&k>2)) tone=7
          if(i===b) tone=1
          let lit
          if((outside || i===-wing) && k>2) lit=i===b?'78b5dd':ice
          if(i===0 && k>3) lit='fff1c8'
          if(v===y && (i<lo||i>hi)) {tone=7;lit=amber}
          pixel(p,cx+i,v,silver[max(0,min(7,tone))],lit,.22)
        }
        if(!belt && v%3===1 && k>2) rooms(p,cx+a,v,b-a+1,3,.32)
      }
      if(k>4) {
        const x=cx+(capLeft?a:b)
        pixel(p,x,y-1,'decea9','ffb36b',.15)
        strip(p,capLeft?x:x-2,y,3,'fff5d8',amber)
      }
      lo=a; hi=b
    }
  }

  // Paired swimming-pool or hotel sky bridges. The underside is stepped
  // towards its abutments and the opening looks through to the other plane.
  function bridge(p,x,y,w,h,body) {
    for(let j=0;j<h;j++) {
      strip(p,x,y+j,w,panes[body][j===0?8:j===h-1?1:j%3===1?2:5],j===0?ice:null)
      if(j%3===1) rooms(p,x,y+j,w)
    }
    strip(p,x,y+h,w,'e6ddbf',amber)
    for(let i=0;i<5;i++) {
      p.r(x+i,y+h+1+i,5-i,1,'608293')
      p.r(x+w-5,y+h+1+i,5-i,1,'608293')
    }
  }

  function dubai() {
    // Business Bay, the residential blocks by the lake and the two
    // ribbed crowns of the JW Marriott Marquis.
    for(const [x,y,w] of [[725,232,18],[749,205,20],[812,223,18],[841,201,23],
       [872,236,16],[918,214,21],[965,230,18],[1059,246,14],[1126,226,14],
       [1199,219,23],[1249,232,28],[1360,212,15],[1393,228,27],[1620,206,23],
       [1679,215,15],[1710,226,31],[1760,214,16],[1810,240,25]]) {
      glass(far,x,y,w,'haze',null,{flute:x%2?5:0,facet:true})
      far.r(x+3,y-3,w-7,3,'afd0cc')
    }
    for(const x of [778,799]) {
      glass(far,x,186,18,'steel',(t,j)=>[max(0,7-j*.42),18-max(0,9-j*.42)],{flute:4})
      for(let i=0;i<3;i++) {
        far.r(x+6+3*i,183+3*i,1,28,'dcded5')
        far.light(x+6+3*i,183+3*i,1,28,ice,.33)
      }
    }
    // Address Downtown, with its narrow arched crown and spire.
    glass(mid,877,211,27,'pearl',(t,j)=>[max(0,11-j*.47),27-max(0,12-j*.47)],{flute:6})
    mid.r(889,193,2,47,'7499a5')
    mid.r(889,205,1,39,'f6efdb')
    beacon(mid,889,192)
    // Address Fountain Views — three sections rise from a shared podium.
    for(const [x,y,w] of [[914,214,21],[940,199,25],[970,209,22]]) {
      glass(mid,x,y,w,'steel',(t,j)=>[max(0,4-j),w-max(0,3-j)],{pitch:3})
      mid.r(x+2,y-2,3,B-y+2,'d9d9cc')
      mid.r(x+w-5,y+2,2,B-y-2,'819aa9')
      strip(mid,x+1,y+5,w-2,'f1ecda',amber)
    }
    glass(mid,908,274,89,'pearl',null,{flute:5})
    khalifa(1031)
    // The Address Sky View cantilever projects past its twin towers.
    for(const x of [1082,1120]) {
      glass(mid,x,211,22,'jade',(t,j)=>[max(0,3-j),22],{pitch:3})
      mid.r(x+3,210,2,110,'e2e4d9')
      mid.r(x+17,212,2,108,'b2d1d1')
    }
    bridge(mid,1078,212,74,7,'pearl')
    // The Index has concrete side cores framing deep horizontal slots.
    glass(mid,1191,202,45,'steel',null,{facet:true})
    for(const x of [1191,1204,1219,1232]) mid.r(x,199,4,121,'d2bda6')
    for(const y of [204,224,255,282]) {
      strip(mid,1190,y,47,'f8dfbf',amber)
      mid.r(1195,y+1,37,2,'365973')
    }
    for(const x of [1291,1346]) glass(mid,x,253,18,'sand',null,{flute:4})
    bridge(mid,1291,249,73,20,'sand')
    // Emirates Towers, with long oblique roof planes and off-centre pins.
    for(const [x,y] of [[1440,219],[1470,203]]) {
      glass(mid,x,y,26,'steel',(t,j)=>[0,min(26,1+j*.82)],{facet:true})
      for(let i=0;i<26;i++) pixel(mid,x+i,y+R(i/.82),'fff7d9',ice)
      mid.r(x,y-17,1,56,'b3bfc1')
      beacon(mid,x,y-18)
    }
    // Perforated torus of the Museum of the Future on the green mound.
    for(let y=-20;y<=20;y++) for(let x=-32;x<=32;x++) {
      const edge=(x/32)**2+(y/20)**2
      if(edge>1||((x-2)/18)**2+((y+6)/9)**2<1) continue
      const cut=(R(y+3*sin(x*.24))%7===0 && rnd()<.75)||(x%8===0&&rnd()<.6)
      pixel(mid,1541+x,269+y,cut?'536a78':edge>.94?'ffebcb':y<0?'c9d6d4':'8aa9b0',cut?'fff1be':null)
    }
    mid.oval(1540,306,54,18,'75936a')
    for(const [x,y,w] of [[1574,197,17],[1600,193,17],[1646,184,22],[1749,207,24]])
      glass(mid,x,y,w,'steel',(t,j)=>[max(0,6-j*.38),w-max(0,7-j*.37)],{flute:4})
  }

  // Western Corniche from the Marina breakwater. Nation Towers and the
  // framed ADNOC slab are to the left of the five curved blue blades.
  function abuDhabi() {
    for(const [x,y,w] of [[712,175,26],[760,228,35],[830,209,31],[889,240,26],
       [918,212,33],[1106,193,35],[1147,201,23],[1197,180,53],[1346,217,23]])
      glass(far,x,y,w,'haze',null,{flute:x%2?7:4})
    // The asymmetric Nation Towers share a high occupied bridge.
    for(const [x,y,w] of [[766,131,35],[834,112,39]]) {
      glass(mid,x,y,w,'steel',null,{flute:9,facet:true})
      mid.r(x+3,y-9,w-6,9,'8ea7ab')
      mid.r(x+4,y-8,w-12,7,'547584')
      strip(mid,x+2,y-9,w-4,'f5ddbb',amber)
      for(const u of [x,x+w-5]) mid.r(u,y-1,5,321-y,'f5d6ae')
    }
    bridge(mid,799,153,37,14,'pearl')
    // Exposed white granite frame and the void below the ADNOC canopy.
    glass(mid,887,83,45,'jade',null,{facet:true,tilt:.1})
    for(const x of [885,928]) {
      mid.r(x,60,6,260,'f7e9d8')
      mid.r(x+4,61,2,259,'afbdba')
      mid.light(x,62,1,243,ice,.32)
    }
    mid.r(885,60,49,6,'d9dcd4')
    strip(mid,885,60,49,'fff2d6',ice)
    mid.r(894,81,31,3,'387380')
    for(let i=0;i<5;i++) strip(mid,898+i*5,87,3,'d3e2dd',ice)
    // Each Etihad tower has a curved roof edge with its tip rising above
    // the glazing. Keep the two rear blades visible between the front ones.
    for(const [x,y,w,lean,bend,hand] of [
      [946,137,37,-3,-5,1],[1088,123,36,13,6,-1],
      [979,87,40,-5,-6,1],[1015,52,43,9,-3,1],[1055,100,39,14,2,-1]
    ]) {
      const curve=t=>lean*(1-t)+bend*sin(t*PI)
      const reach=t=>R(w*(.82+.18*sin(PI*t*.94)))
      const roof=j=>min(1,sqrt(j/22))
      glass(mid,x,y,w,'jade',(t,j)=>{
        const a=R(curve(t)), s=reach(t), d=s-max(1,R(s*roof(j)))
        return hand>0?[a,a+s-d]:[a+d,a+s]
      },{lit:'c7fbff'})
      for(let j=0;j<B-y;j++) {
        const t=j/(B-y),s=reach(t),a=x+R(curve(t)),v=y+j
        const tip=hand>0?a:a+s-1
        const maxI=max(0,R(s*roof(j))-1)
        if(j<23) pixel(mid,tip+hand*maxI,v,'f6eee0',ice)
        if(j===0) beacon(mid,tip,y-1)
        for(const [f,c] of [[0,'dce7dc'],[.06,'629ba7'],[.71,'a2cacf'],[.97,'45758a']]) {
          const i=R(f*s)
          if(i<=maxI) pixel(mid,tip+hand*i,v,c,f===0?'cef9fc':null)
        }
        if(j>24 && j%45===13) strip(mid,a+1,v,s-2,'294d6a','5daccb',.36)
      }
    }
    glass(mid,941,282,172,'pearl',null,{flute:8})
    strip(mid,943,283,169,'ffeac0',amber)
    // The rotating balcony bands of the Grand Hyatt Emirates Pearl,
    // the copper Bab Al Qasr and the sea-facing Khalidiya Palace wings.
    glass(mid,1140,131,56,'steel',(t,j)=>[8*cos(t*PI),55-5*sin(t*PI)],{pitch:4})
    for(let j=0;j<189;j++) {
      const x=1170+R(18*sin(j/83-1.6))
      strip(mid,x,131+j,3,j%4?'bcd4d4':'f8eaca',j%4?null:amber)
    }
    for(const [x,y] of [[1220,147],[1255,158]]) {
      glass(mid,x,y,35,'bronze',(t,j)=>[max(0,13-j*.5),35-max(0,19-j*.62)],{flute:5})
      mid.r(x+13,y,3,B-y,'efb070')
      mid.light(x+14,y+3,1,B-y-3,'ff9c4c',.25)
      for(let j=0;j<32;j++) {
        pixel(mid,x+R(max(0,13-j*.5)),y+j,'f6cd9f',amber)
        pixel(mid,x+34-R(max(0,19-j*.62)),y+j,'ffd693',amber)
      }
    }
    for(const [x,y,w] of [[1310,229,38],[1341,208,42],[1382,226,39]]) {
      glass(mid,x,y,w,'sand',null,{pitch:5,flute:6})
      strip(mid,x,y+3,w,'ffe1ba',amber)
    }
    // Long, low rose-sandstone hotel wings with rhythmic pointed arches.
    // The larger central dome belongs to the palace, well west of the towers.
    for(const [x,w,y] of [[1394,432,275],[1413,71,259],[1752,58,259],[1491,67,252],
      [1676,68,252],[1550,131,241],[1579,71,222]]) {
      mid.r(x,y,w,B-y,'c48e71')
      mid.r(x+2,y+2,w-9,B-y-2,'e6b18a')
      for(let j=y+5;j<306;j+=13) {
        for(let i=x+4;i<x+w-5;i+=8) {
          mid.oval(i,j+4,2,3,'855d55')
          mid.r(i-2,j+4,5,6,'654e4b')
          mid.r(i-3,j+3,1,7,'f7d2a4')
          if(rnd()<.64) mid.light(i-1,j+3,3,6,amber,.32+rnd()*.4)
        }
        strip(mid,x,j+10,w,'fce1b6',amber)
      }
      strip(mid,x-2,y,w+4,'f3d9b2',amber)
      for(let i=1;i<w;i+=4) mid.r(x+i,y-2,2,2,'efd0a0')
      if(w>140||w===131) continue
      const r=y===222?28:12, u=x+(w>>1)
      for(let j=0;j<r;j++) {
        const d=R(r*sqrt(1-(j/r)**2))
        strip(mid,u-d,y-2-j,d*2+1,'b47557')
        strip(mid,u-d,y-2-j,R(d*1.53),'ecb779')
        for(let i=-2;i<=2;i++) pixel(mid,u+R(i*d*.43),y-2-j,'fbdc99',amber)
      }
      mid.r(u,y-r-9,1,9,'b97b54')
      pixel(mid,u,y-r-8,'ffd682',amber)
    }
  }

  // Waikiki from the water, looking towards the southeast end of the beach.
  // The headland continues in the terrain plane. Decrease floor pitch along
  // the eastern shore to suggest the sweep of the bay into the distance.
  function waikiki() {
    function hotel(p,x,y,w,stone,step=5,arc=0) {
      const rail=stone==='pink'?'ffc0aa':stone==='white'?'fffaea':'ffe8c7'
      const soffit=stone==='pink'?'da877f':stone==='white'?'b5cfd0':'d7b18b'
      const side=stone==='pink'?'ab736f':stone==='white'?'7797a2':'998973'
      const pane=p===mid?'305568':'63849a'
      const turn=R(w*.72)
      const setback=max(0,arc)
      p.r(x+4,y-4,w-8,5+setback,side)
      p.r(x+5,y-5,max(2,turn-7),5+setback,rail)
      if(setback) {
        p.r(x+10,y-2,w-21,6,pane)
        p.r(x+11,y-1,w-23,2,'79a8ba')
        for(let i=x+10;i<x+w-11;i+=5) p.r(i,y-2,1,6,soffit)
      }
      p.r(x+R(w*.4),y-6,max(2,R(w*.25)),3,soffit)
      for(let i=0;i<w;i++) {
        const rise=R(arc*(1-(2*i/w-1)**2)),u=x+i,v=y+rise
        p.r(u,v,1,B-v,i>turn?side:pane)
        for(let j=v;j<B;j+=step) {
          if((i+2)%5===0) p.r(u,j,1,step,i<turn?soffit:side)
          else if((i+1)%5===0) p.r(u,j,1,step,i<turn?'6e989f':'68848b')
          if(step>4) pixel(p,u,j+step-1,i<turn?'8aafb2':'597583')
          pixel(p,u,j,i>turn?soffit:rail)
          if(step>4) pixel(p,u,j+1,i<turn?soffit:side)
          if(i%5===1 && i<w-3 && rnd()<.44)
            glow(p,u-1,j+step-2,2,lamp[floor(rnd()*5)],.24+rnd()*.45)
        }
        if(i===turn || i===turn+1 || i===0 || i>=w-2)
          p.r(u,v,1,B-v,i===turn+1?soffit:rail)
        strip(p,u,v-1,1,rail,i%7!==6?amber:null,.38)
      }
    }
    // The Sheraton's broad concave run of lanais is bookended by deeper
    // concrete end walls, with the separate coral Mailani Tower at its foot.
    for(const [x,y,w] of [[648,188,42],[704,208,37],[755,169,38],[814,186,22],
      [863,196,40],[916,177,28],[945,205,27],[990,214,21],[1009,231,20]])
      hotel(far,x,y,w,'white',4)
    hotel(mid,725,226,54,'tan',5)
    hotel(mid,782,239,39,'white',5)
    hotel(mid,806,192,42,'white',5,-3)
    hotel(mid,841,162,70,'white',5,9)
    hotel(mid,886,185,28,'tan',5,-3)
    hotel(mid,904,219,34,'pink',6,-1)
    // The octagonal Hyatt towers, then the lower towers at Kuhio Beach.
    for(const x of [976,1000]) {
      hotel(far,x,223,24,'tan',4)
      for(let u=0;u<4;u++) {
        far.r(x+u,224+u,1,96,'c5a58d')
        far.r(x+20+u,227-u,1,96,'ae9683')
      }
      far.r(x+5,215,14,6,'e7c39a')
      strip(far,x+4,214,16,'fff4d8',amber)
    }
    for(const [x,y,w] of [[1028,235,20],[1046,248,14],[1061,242,19],[1090,262,16],
      [1125,263,19],[1150,267,13],[1171,254,19],[1199,259,23],[1232,264,16]])
      hotel(far,x,y,w,'white',3)
    // Grove crowns spill down the coastal bluffs past the Gold Coast.
    for(let x=1110;x<1402;x+=3) {
      const bluff=29*Math.exp(-(((x-1355)/73)**2))
      const y=R(293-bluff+9*sin(x*.047)+7*cos(x*.016)+7*rnd()+max(0,x-1365))
      far.r(x,y,4,B-y,'4d7970')
      far.oval(x,y,6,6,'488477')
      far.oval(x-2,y-2,4,4,'6b976b')
      for(let j=0;j<4;j++) far.r(x-5+floor(rnd()*8),y-6+floor(rnd()*4),2,1,'98b673')
    }
    // On the Gold Coast smaller condominium wings give way to low villas.
    for(const [x,y,w] of [[1092,277,19],[1113,278,15],[1159,276,24],[1190,281,26],
      [1222,270,24],[1253,275,16],[1275,269,29]])
      hotel(mid,x,y,w,'tan',4)

    function tiledRoof(x,y,w,h,tile) {
      for(let j=0;j<h;j++) {
        const off=R(j*.47)
        strip(mid,x-off,y+j,w+2*off,j===0?'ffaf84':j===h-1?'843f49':tile)
        for(let i=x-off+1;i<x+w+off;i+=4) pixel(mid,i,y+j,'e28b68')
      }
    }
    // The Banyan Wing of the Moana Surfrider, with classical verandas.
    for(const [x,y,w] of [[1004,279,59],[1014,270,34],[1022,265,18]]) {
      mid.r(x,y,w,B-y,'8ba9ae')
      for(let j=y;j<B;j+=6) {
        strip(mid,x,j,w,'ffefda')
        for(let u=x+2;u<x+w-2;u+=4) {
          mid.r(u,j,1,6,'fff5e3')
          mid.r(u+1,j+1,2,4,'436073')
          if(rnd()<.42) mid.light(u+1,j+2,2,2,amber,.44)
        }
      }
      mid.poly([[x-1,y],[x+(w>>1),y-6],[x+w,y]],'fff7e2')
      strip(mid,x-1,y,w+2,'d0baa7',amber)
    }

    function pinkWing(x,y,w,depth=0) {
      mid.r(x,y,w,B-y,'bd666a')
      mid.r(x+1,y,w-6,B-y,'feab9f')
      mid.r(x+2,y,1,B-y,'ffddba')
      strip(mid,x-2,y,w+3,'843947')
      strip(mid,x-2,y+1,w+3,'ffd0ad',amber)
      for(let j=y+4;j<309;j+=7) {
        const arcade=j>286
        for(let i=x+4;i<x+w-4;i+=5) {
          const tone=i<x+w-6?'713d54':'8e505b'
          mid.r(i-1,j+1,3,arcade?5:3,tone)
          pixel(mid,i,j,tone)
          if(arcade || rnd()<.47) mid.light(i,j+1,2,arcade?4:2,amber,.22+rnd()*.47)
          pixel(mid,i+1,j,'ffc8aa')
          strip(mid,i-1,j+4,3,arcade?'674558':'f6c6ab')
        }
      }
      if(depth) tiledRoof(x+2,y-depth,w-4,depth,'bd5146')
    }
    // Low Spanish Revival wings, pink stucco, clay roof, two cupolas
    // and the stepped and scroll-topped parapet of the historic Royal.
    pinkWing(912,285,96,5)
    pinkWing(921,274,76,6)
    pinkWing(934,265,50,5)
    for(const x of [924,983]) {
      pinkWing(x,267,13)
      mid.r(x+1,261,10,6,'ffaf97')
      for(const i of [3,7]) mid.r(x+i,262,2,5,'733d50')
      mid.oval(x+6,260,5,4,'c4594c')
      mid.oval(x+5,259,3,3,'f18d68')
      strip(mid,x,261,12,'ffceab',amber)
      mid.r(x+6,253,1,4,'944852')
    }
    pinkWing(947,255,25,4)
    for(const [dx,h] of [[0,2],[3,5],[6,9],[8,11],[10,12]]) {
      mid.r(947+dx,255-h,25-2*dx,h+2,'ffb49f')
      strip(mid,947+dx,255-h,25-2*dx,'b95651',amber)
    }
    mid.oval(959,251,3,3,'ffdab5')
    mid.oval(959,251,2,2,'764154')
    mid.light(958,250,3,3,'ffdc90',.4)
    pinkWing(936,287,47,3)
    // Shade parasols and slender leaning coconut palms at water level.
    for(let i=908;i<=1012;i+=10) {
      const j=303+floor(rnd()*4)
      mid.r(i,j,1,12,'674c47')
      mid.oval(i,j,4,2,'db4872')
      strip(mid,i-3,j-1,4,'ff9da1')
      strip(mid,i-4,j+1,9,'b92f56')
    }
    for(const [x,y,bend] of [[915,276,-6],[922,290,7],[941,283,-7],[976,288,6],[998,275,9],[1013,284,-8]]) {
      const a=x+bend
      mid.line(x,316,a,y,'57433f')
      mid.line(x-1,316,a-1,y,'bf8c60')
      for(let i=-3;i<=3;i++) {
        for(let t=0;t<=10;t++) {
          const u=a+R(t*i*.38),v=y+R(t*(abs(i)-2)*.34-4*sin(t*.31))
          mid.r(u,v,1,2,'22645b')
          pixel(mid,u,v-1,t<7?'729c54':'308066')
        }
      }
    }
    // The white Diamond Head Light stands at the end of the bluffs.
    mid.poly([[1302,320],[1328,275],[1350,268],[1377,279],[1419,320]],'786748')
    mid.poly([[1302,313],[1328,275],[1350,268],[1364,273],[1343,285]],'a39761')
    for(let i=0;i<70;i++) {
      const x=1317+floor(rnd()*84),y=278+R(abs(x-1356)*.82)+floor(rnd()*14)
      mid.oval(x,y,5,4,'497751')
      mid.oval(x-2,y-2,3,2,'80a057')
    }
    mid.poly([[1347,232],[1353,232],[1356,274],[1344,274]],'fff5d5')
    mid.poly([[1352,232],[1353,232],[1356,274],[1352,274]],'93abad')
    for(let y=242;y<271;y+=10) mid.r(1349,y,2,4,'45566b')
    mid.r(1345,227,11,7,'594551')
    mid.r(1347,228,7,5,'ffd890')
    mid.light(1347,228,7,5,'fffac2',.08)
    mid.poly([[1343,227],[1350,220],[1357,227]],'ac493f')
    mid.r(1350,218,1,6,'833841')
    strip(mid,1343,234,15,'eae2ca',amber)
    // Coastal palms and low red roofs taper off along the seaward end.
    for(let x=1271;x<1358;x+=24+floor(rnd()*32)) {
      const w=17+floor(rnd()*23), y=292-floor(rnd()*10)
      mid.r(x,y,w,B-y,'f5ca9e')
      mid.r(x+w-6,y,6,B-y,'ac8772')
      tiledRoof(x+1,y-6,w-2,6,'b6624d')
      for(let u=x+2;u<x+w-4;u+=5) {
        mid.r(u,y+2,3,6,'45707c')
        if(rnd()<.58) mid.light(u,y+2,3,5,amber,.35)
      }
    }
    for(const [x,y] of [[1258,293],[1282,296],[1311,295],[1341,303],[1375,306]]) {
      mid.line(x,319,x-3,y,'775e4b')
      for(let i=-3;i<=3;i++) {
        const u=x-3+2*i,v=y+abs(i)-5
        mid.line(x-3,y,u,v,'529558')
        mid.line(u,v,u+i,v+3,'348065')
      }
    }
  }

  if(id==='dubai') dubai()
  if(id==='abu-dhabi') abuDhabi()
  if(id==='hawaii') waikiki()
}
