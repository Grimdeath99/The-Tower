'use strict';

// The coordinates below are on the tower interiors (27 px per bay and
// 64 px between storeys). Never bake tenants, staff or riders into a layer.
module.exports = function drawStandard(g, r, state, t) {
  const {w,h}=g, {id,model,seed}=r, busy=state==='busy';
  const blue='57cefc', ice='c6faff', mint='76f6c0', gold='ffca62', flame='fe7743',
    cream='fff1bb', white='fffdf3', red='ff5561', pink='ff8cb9', purple='c8a9ff',
    ink='152438', dark='22324a', leaf='ace379', honey='e99f54';
  const box=(x,y,a,b,c)=>g.box(Math.round(x),Math.round(y),a,b,c);
  const line=(x,y,a,b,c)=>g.line(Math.round(x),Math.round(y),Math.round(a),Math.round(b),c);
  const disc=(x,y,a,b,c)=>g.oval(Math.round(x),Math.round(y),a,b,c);
  const phase=(n=0)=>(t+n)%6;
  const wave=n=>[0,1,2,2,1,0][phase(n)];
  const angle=(n=0)=>Math.PI*(phase(n)/3-0.5);
  const mid=Math.floor(w/2);
  const tint=(c,alpha)=>c.slice(0,6)+Math.round(alpha).toString(16).padStart(2,'0');
  // Sample the painted glass for a cool or warm reflection. This also keeps
  // highlights legible when the palette differs across variants of a room.
  function glass(x,y) {
    const pixel=parseInt(g.sample(x,y),16);
    return (pixel&255)>(pixel>>16) ? ice:cream;
  }
  function halo(x,y,radius,c,n=0) {
    const z=wave(n), a=(busy?32:22)+12*z;
    disc(x,y,radius+z,radius+z,tint(c,a/2));
    disc(x,y,radius-1,radius-1,tint(c,a));
    box(x-1,y,3,1,tint(c,145+z*38));
  }
  function sparkle(x,y,c=white,n=0) {
    const k=phase(n), a=[1,2,4,3,1,0][k];
    if(!a) return;
    if(a>=2) disc(x,y,a,a,tint(c,48));
    box(x-a+1,y,a*2-1,1,c);
    box(x,y-a,1,a*2+1,c);
    box(x,y,1,1,white);
  }
  // Specular streak traversing a bounded pane. Partial strokes enter on
  // the right so they loop without jumping over the window frame.
  function sheen(x,y,a,b,n=0,c=glass(x,y)) {
    const width=busy?4:2;
    for(let i=0;i<b;i++){
      const left=Math.floor((phase(n)*a/6+a-i*.48)%a);
      for(let j=0;j<width;j++) box(x+(left+j)%a,y+i,1,1,tint(c,j===1?138:53));
      box(x+(left+width+2)%a,y+i,1,1,tint(c,73));
    }
  }
  function chaser(x,y,length,n=0,c=gold) {
    for(let i=0;i<length;i+=6) {
      const k=phase(i/6+n);
      box(x+i,y,3,2,tint(c,[255,159,80,40,47,105][k]));
      if(!k)box(x+i-1,y-1,5,4,tint(c,59));
    }
  }
  function rotor(x,y,radius,n=0,c=ice,blades=3) {
    // One blade-pitch per six-frame loop.
    for(let i=0;i<blades;i++){
      const theta=(i+phase(n)/6)*Math.PI*2/blades;
      const a=Math.cos(theta),b=Math.sin(theta);
      line(x,y,x+radius*a,y+radius*b,c);
      line(x+a*2,y+b*2,x+radius*a-b,y+radius*b+a,tint(c,153));
    }
    disc(x,y,1,1,cream);
  }
  function steam(x,y,n=0,c=white) {
    const length=busy?13:10;
    for(let i=0;i<length;i++) {
      const m=(n+t)*Math.PI/3+i*.63;
      const a=x+Math.sin(m)*(1+i/5);
      box(a,y-i,2,1,tint(c,182-11*i));
      if(busy)box(x+4-Math.cos(m)*1.6,y-2-i,1,1,tint(c,165-11*i));
    }
  }
  function flicker(x,y,width,n=0) {
    disc(x,y-3,Math.floor(width*.7),7+wave(n),tint(flame,58));
    for(let i=0;i<width;i+=2){
      const k=phase(n+i*2+Math.floor(i/4));
      const ht=[3,6,9,7,5,4][k]+(busy?3:0);
      box(x-Math.floor(width/2)+i,y-ht,2,ht,flame);
      box(x-Math.floor(width/2)+i,y-Math.ceil(ht*.6),2,Math.ceil(ht*.6),gold);
      box(x-Math.floor(width/2)+i,y-2,2,2,cream);
    }
  }
  function meter(x,y,w,b,n=0,c=mint){
    for(let i=0;i<w;i+=3) {
      const v=Math.floor([.2,.37,.9,.57,.7,.1][phase(n+i/3+Math.floor(i/4))]*b)+1;
      box(x+i,y-v,2,v,tint(c,192));
      box(x+i,y-v,2,1,white);
    }
  }
  function note(x,y,n=0,c=cream) {
    const k=phase(n); x+=wave(n);y-=k*2;
    disc(x,y,2,1,c); box(x+1,y-6,1,6,c);box(x+2,y-6,2,2,c);
  }
  function fountain(x,y,a,b,n=0,c=ice) {
    for(let i=0;i<a;i+=busy?3:5){
      const k=phase(i+n), len=3+i%5;
      for(let row=0; row<b; row+=18) {
        const pos=row+k*3;
        if(pos<b)box(x+i,y+pos,i%2?1:2,Math.min(len,b-pos),tint(c,i%2?200:144));
      }
      if(k===5)box(x+i-1,y+b-1,4,1,white);
    }
  }
  function leaves(x,y,a,b,n=0,c=leaf) {
    for(let i=0;i<(busy?6:3);i++){
      const k=phase(n+5*i), u=x+(11+i*23)%a+wave(i), v=y+Math.floor((i%3+k)*b/8);
      box(u,v,3,1,c);box(u+(k%2?2:0),v+1,2,1,tint(c,180));
    }
  }
  function lamp(x,y,n=0){
    halo(x,y+2,6,gold,n);
    const reach=11+wave(n)*2;
    for(let i=0;i<reach;i++) {
      const dx=3+Math.floor(i/3);
      box(x-dx,y+i,2*dx+1,1,tint(cream,(reach-i)*(busy?5:3)));
    }
    box(x-3,y,7,1,white);
  }
  function bubbles(x,y,b,n=0){
    for(let i=0;i<(busy?5:3);i++) {
      const k=phase(n+i),u=x+(i*3)%9+wave(i),v=y-Math.round(k*b/6);
      if(k%2===0)disc(u,v,1,1,tint(ice,119));
      box(u,v,1,1,white);
    }
  }
  function spinner(x,y,n=0){
    disc(x,y,7,7,'1d425e');
    disc(x,y,6,6,'287192');
    for(let j=0;j<3;j++){
      const a=angle(n+j*2);
      disc(x+Math.cos(a)*4,y+Math.sin(a)*4,2,2,[cream,blue,pink][j]);
    }
    box(x-4,y-4,4,1,tint(white,173)); box(x-5,y-3,1,2,ice);
  }
  function cup(x,y,n=0) {
    box(x-4,y,9,1,cream);box(x-3,y-5,6,5,'cf9a72');
    box(x-2,y-4,4,3,white);box(x-2,y-5,4,1,'703623');
    steam(x,y-6,n);
  }
  function storefront() {
    // Flush light bulbs either side of the overhead lettering.
    const count=Math.floor((w/2-26)/8);
    for(let side of [-1,1]) for(let i=0;i<count;i++){
      const x=side<0 ? 6+i*8 : w-10-i*8;
      const alpha=[234,144,72,48,55,96][phase(i)];
      box(x,5,4,2,tint(cream,alpha));
      if(phase(i)===0)box(x-1,4,6,4,tint(gold,65));
    }
  }

  function dining(){
    if(id==='cafe') {
      cup(25,34,1); lamp(49,16,2);
      if(busy){cup(70,39,4);sheen(40,12,17,19);}
      return;
    }
    const hot=['noodle-bar','hot-pot-restaurant','korean-barbecue','curry-house','dumpling-kitchen',
      'pasta-trattoria','rice-bowl-counter','seafood-grill','family-diner','burger-grill','steakhouse','tower-canteen'];
    const drinks=['parfait-and-dessert-lounge','juice-and-smoothie-bar','bubble-tea-shop','matcha-stand'];
    const tableCount=Math.floor((w-55)/25);
    if(busy)storefront();
    if(hot.includes(id)){
      // The extractor hood is at y=15 and cooking surface at y=27.
      steam(30,27,1);steam(40,26,4);
      if(id==='hot-pot-restaurant')steam(65,32,1);
      if(id==='seafood-grill')sheen(23,16,24,7,2,ice);
      if(id==='pasta-trattoria')lamp(89,17,1);
      if(id==='steakhouse')lamp(64,17,4);
      if(id==='burger-grill'||id==='korean-barbecue'||id==='steakhouse')flicker(36,31,11);
      else if(id==='dumpling-kitchen') {
        box(26,22-wave(1),15,2,honey);box(31,20-wave(1),5,2,cream);
      } else if(id==='pasta-trattoria'||id==='noodle-bar'){
        const top=21-2*wave(1); line(30,top+1,45,top,cream);
        for(let i=0;i<3;i++)line(31+i*2,top+1,32+i*2,28,gold);
      }
    } else if(id==='pizza-kitchen'||id==='breakfast-cafe'){
      flicker(36,32,14,1);
      halo(35,26,8,gold,2);
    } else if(id==='conveyor-sushi'){
      // Plate spacing matches the travel of one full loop.
      for(let x=55;x<w-17;x+=24) {
        const u=x+4*t;
        if(u>=w-8)continue;
        disc(u,36,6,1,white); box(u-4,33,8,3,cream);box(u-4,32,7,2,red);box(u,32,1,3,ink);
      }
      sheen(22,16,27,14);
    } else if(drinks.includes(id)){
      const color=id==='matcha-stand'?leaf:id==='juice-and-smoothie-bar'?gold:pink;
      for(let j=0;j<(busy?3:2);j++){
        const x=25+j*9,y=28-2*wave(j);
        box(x,22,6,11,'c7f5fa94');box(x,y,6,33-y,color);
        box(x+1,y+1,2,1,white);line(x+4,25,x+6,19,cream);
        if(id==='bubble-tea-shop') for(let i=0;i<3;i++)box(x+(i*2)%6,30+phase(i+j)%3,1,1,dark);
      }
    } else if(['gelato-parlour','patisserie-cafe','sandwich-deli','levantine-mezze-house'].includes(id)){
      sheen(23,13,28,20);sparkle(40,20,white,1);
      if(id==='patisserie-cafe')sparkle(65,26,pink,3);
      if(id==='gelato-parlour')halo(34,22,6,ice,3);
      if(busy)sparkle(28,30,ice,4);
    } else if(id==='crepe-cafe'){
      steam(36,28);
      disc(38,25-[0,4,8,9,6,2][t],7,1,gold);box(33,24-[0,4,8,9,6,2][t],8,1,cream);
    } else if(id==='garden-bistro'){
      leaves(53,12,w-59,21,0);sheen(25,15,27,17,3);
    } else if(id==='skyline-brasserie'||id==='chefs-tasting-room'){
      sheen(23,17,29,17);lamp(63,17,1);steam(34,32,3);
    } else if(id==='taco-counter'){
      steam(40,28,2);sheen(24,22,27,10);
    } else {
      cup(33,35,3);
      if(id==='espresso-kiosk'||id==='neighbourhood-coffee-shop')
        box(39,29,2,2+wave(1),'e1ab76');
      if(id==='pour-over-coffee-house')box(31,24+phase(3),2,2,honey);
      if(id==='afternoon-tea-lounge')lamp(62,17,1);
    }
    if(!busy)return;
    if(id==='hot-pot-restaurant'||id==='korean-barbecue'){
      for(let j=0;j<tableCount;j++)steam(65+j*25,33,j);
    } else if(id==='tower-canteen'){
      for(let x=65;x<w-12;x+=49)meter(x,30,15,8,Math.floor(x/7),gold);
    } else if(id==='skyline-brasserie'||id==='afternoon-tea-lounge') {
      for(let j=0;j<tableCount;j++)lamp(63+j*25,17,j);
    } else if(tableCount>1 && id!=='conveyor-sushi'){
      const x=64+(seed%tableCount)*25;
      if(hot.includes(id))steam(x,34,2);
      else if(!drinks.includes(id))cup(x,36,2);
      else sparkle(x,26,white,4);
    } else if(id!=='conveyor-sushi') {
      sheen(2,13,15,34,2,ice);
      sparkle(75,24,cream,3);
    }
  }

  function shop(){
    const a=seed%5,b=busy?2:1;
    const cases=Math.max(1,Math.floor((w-52)/27));
    // Full-height showroom windows, wall cases and till are independent.
    if(id==='shop'||id==='electronics'){
      const media=id==='electronics', x=media?279:181;
      if(media) {
        meter(169,33,19,10,a,blue);
        for(let i=0;i<b;i++)sheen(111+24*i,20,18,18,i,ice);
        if(busy)meter(218,32,12,9,4,pink);
      }else {
        sheen(25,19,24,19,a,ice);sheen(108,20,25,18,1,ice);
        if(busy)chaser(62,13,38,1,cream);
      }
      // A strip scanner under the display and a short receipt feed.
      box(x,39,12,2,tint(red,105+wave(0)*72));box(x+8,37-t,5,1+t,white);
      if(busy)sheen(4,17,14,23,2,ice);
      return;
    }
    if(id==='video-games'){
      // The display, controllers and checkout line up across all 20 layouts.
      // Keep every shooting star inside the bounds of the demo screen.
      const center=w>>1;
      for(let j=0;j<b;j++){
        const step=phase(j*3),x=center-22+step*8,y=17+step+j*5;
        box(x-3,y-1,4,1,tint(ice,130));box(x,y,3,1,white);
        box(x+1,y-1,1,3,ice);box(x+1,y,1,1,white);
      }
      box(center-27,14+3*t,55,1,tint(blue,45));
      for(const s of [-1,1])box(center+s*16-3,46,2+wave(s+1)*2,1,s<0?blue:mint);
      if(busy){
        sheen(3,18,12,23,1,ice);
        box(w-30,30,3+t,1,ice);
        box(w-30,32,8-t,1,mint);
        box(w-14,37,5,1,tint(red,90+65*wave(1)));
      }
      return;
    }
    if(['clothing-store','shoe-store','childrens-clothing','bags-luggage'].includes(id)){
      const center=w>>1,span=w===267?61:47;
      // Reflections stop at the edge of the display. Keep the header and
      // the countertop clear for the shop sign and real checkout animation.
      sheen(center-(span>>1),14,span,25,a,id==='shoe-store'?ice:cream);
      box(w-36,30,3+phase(1),1,mint);
      if(busy){
        sheen(3,18,12,23,a,ice);
        sparkle(center+16,20,white,a);
        box(w-11,32,4,1,tint(mint,75+85*wave(1)));
      }
      return;
    }
    if(id==='computer-store'){
      // A soft pass of light across the demo row and blinking register LEDs.
      const center=w>>1;
      sheen(center-26,17,53,15,2,ice);
      for(const edge of [w-42,w-22]){
        box(edge+2,30,3+phase(edge)%5,1,ice);
        box(edge+2,32,2+phase(edge+2)%5,1,mint);
      }
      if(busy){
        sheen(3,18,12,23,1,ice);
        box(center-10+3*t,37,2,1,white);
        box(center+11,37,3,1,tint(blue,80+70*wave(1)));
      }
      return;
    }
    if(id==='sporting-goods'){
      // The glass display and the two lights in its plinth share the same
      // center in every layout. Stay clear of the jersey and equipment racks.
      const center=w>>1;
      sheen(center-30,14,61,26,2,ice);
      for(const s of [-1,1]){
        const x=center+s*21;
        box(x-3,45,6,1,tint(white,60+80*wave(s+1)));
        box(x-3+phase(1),45,1,1,white);
      }
      if(busy){
        sheen(3,18,12,23,1,ice);
        box(w-30,30,3+t,1,ice);box(w-30,32,8-t,1,mint);
        box(w-12,32,5,2,tint(mint,60+80*wave(1)));
      }
      return;
    }
    const till=w-26;
    box(till,28,10,5,'1c344b');
    for(let i=0;i<3;i++)box(till+1,29+i,2+phase(i+a),1,i===2?mint:ice);
    if(busy){
      const offset=phase(1);
      box(till+13,36-offset,6,2+offset,white);box(till+14,36-offset,4,1,dark);
      box(till+1,37,8,1,tint(mint,120+wave()*54));
    }
    switch(id){
      case 'toy-shop':
        for(let j=0;j<b;j++){
          const x=35+j*54;
          // The bear's spring-loaded ears tip each way.
          for(let s of [-1,1]){
            const u=x+s*7,v=18+wave(j+(s===1?2:0));
            disc(u,v,3,3,honey);disc(u,v,1,1,pink);
          }
          sparkle(x+9,27,cream,j+1);
        }
        break;
      case 'music-records': case 'watch-boutique':
        for(let i=0;i<b;i++){
          const x=35+i*27, theta=angle(i);
          line(x,27,x+Math.cos(theta)*6,27+Math.sin(theta)*6,id==='music-records'?purple:gold);
          disc(x,27,1,1,white);
          if(id==='music-records')note(x+7,27,i,pink);else sparkle(x+4,21,cream,i);
        }
        break;
      case 'bakery-shop':
        steam(35,24,a); sheen(51,16,21,27,2);
        if(busy)steam(65,36,3);
        break;
      case 'florist':case 'plant-shop':
        leaves(27,14,w-56,22,a,id==='florist'?pink:leaf);
        for(let i=0;i<b;i++)sparkle(34+27*i,24,i?mint:cream,i*2);
        break;
      case 'furniture-showroom':
        for(let i=0;i<(busy?4:2);i++)lamp(74+65*i,21,i);
        sheen(32,16,22,20,1);
        break;
      case 'supermarket':
        for(let j=0;j<(busy?5:2);j++)sheen(50+j*50,15,21,23,j,ice);
        if(busy)meter(w-55,33,10,4,1,mint);
        break;
      case 'cosmetics':case 'designer-fashion':
        sheen(id==='cosmetics'?25:id==='designer-fashion'?53:106,15,15,20,a,white);
        if(busy)sparkle(36,21,pink,2);
        break;
      case 'jewelry-store':case 'bath-body':case 'mobile-accessories':case 'kitchenware':
        for(let i=0;i<cases;i++){
          const x=34+i*27;
          sparkle(x,24+(i%2)*6,white,i*2);
          if(busy||i===a%cases)sheen(x-9,15,18,24,i,ice);
        }
        break;
      case 'pet-supplies':
        sheen(51,15,23,28,a);
        for(let i=0;i<b;i++)bubbles(26+i*54,37,16,i); break;
      default: {
        // Shelf lights are inset in every 27 px display module.
        const warm=['bookshop','art-craft','stationery','home-textiles','gourmet-gifts'].includes(id);
        const hue=warm?cream:ice;
        for(let j=0;j<cases;j++) {
          const x=23+j*27;
          if(j===a%cases||busy && j%2===0)sheen(x,16,21,24,a+j,hue);
          box(x,14,20,1,tint(hue,85+wave(j)*64));
          if(busy)sparkle(x+14,22+(j%3)*6,hue,j+2);
        }
        break;
      }
    }
    if(busy)sheen(6,16,11,27,4,ice);
  }

  function utility(){
    const n=seed%6, count=busy?3:2;
    function gauges(x,y){
      line(x,y,x-3+phase(x),y-3+Math.abs(3-phase(x))*.5,red);
      disc(x,y,1,1,dark);
    }
    function fan(x,y,sz=10,j=0){
      disc(x,y,sz,sz,'162c3fa6');
      rotor(x,y,sz-1,j,busy?ice:'a0ccd9',5);
      if(busy)halo(x,y,sz-2,blue,j);
    }
    function monitor(x,y,a=17,c=blue){
      box(x,y,a,8,'102038c4');meter(x+1,y+7,a-2,6,x,c);
      if(busy)sheen(x,y,a,8,n,ice);
    }
    function server(x,c){
      for(let i=0;i<5;i++) {
        const k=phase(i+x);
        box(x,17+i*5,10,1,tint(c,k===1?238:69));
        box(x+k*2,16+i*5,2,2,k%2?mint:cream);
      }
    }
    if(id==='utility-room'){
      for(let j=0;j<count+1;j++){
        const x=12+j*21;
        meter(x+1,33,12,5,j,mint);
        halo(x+7,27,3,cream,j);
        if(busy)chaser(x,42,12,j,gold);
      }
      return;
    }
    // Status lamp on the control column shared by the plant modules.
    box(4,23,5,2,tint(mint,120+wave(n)*65));
    if(busy)chaser(w-17,6,12,n,ice);
    switch(id){
      case 'water':case 'pressure-booster':case 'heat-pump-room':
        for(let j=0;j<(id==='water'?3:2);j++){
          gauges(18+30*j,18);
          fan(18+30*j,35,6,j);
        }
        if(id==='heat-pump-room')fan(94,31,11,2);
        break;
      case 'chiller-plant':case 'hvac':case 'ventilation-unit':
        for(let j=0;j<(id==='chiller-plant'?4:id==='hvac'?2:3);j++){
          fan(20+j*31,28,9,j);
          if(busy)for(let k=0;k<3;k++)box(9+j*31+phase(k)*3,42+k,5,1,tint(ice,140));
        }
        break;
      case 'power':case 'battery-bank':
        for(let j=0;j<(id==='power'?4:3);j++){
          const x=12+j*21;
          for(let i=0;i<6;i++)box(x,35-i*3,11,2,tint(i===5?gold:mint,i===phase(j)?232:72));
          if(busy)halo(x+4,30-phase(j)*3,5,mint,j);
        }
        break;
      case 'high-voltage-substation':case 'standby-generator':
        if(id==='standby-generator')fan(60,29,12,1);
        for(let j=0;j<(id==='standby-generator'?1:3);j++){
          const x=15+j*41;
          for(let i=0;i<4;i++)box(x,17+i*3,28,1,tint(gold,68+wave(j+i)*76));
          halo(x+phase(j)*4,19,4,gold,j);
          if(busy)chaser(x,41,24,j,gold);
        }
        break;
      case 'lift-machinery-room':
        for(let j=0;j<3;j++){
          const x=20+j*41;rotor(x,28,11,j,cream,4);
          if(busy)for(let i=0;i<3;i++)box(x+14,11+i*10+phase(j),2,4,flame);
        }
        break;
      case 'pneumatic-waste-hub':case 'trash-compactor':case 'waste':case 'waste-chute-inlet':{
        if(id==='pneumatic-waste-hub')fan(74,27,14);
        const bins=id==='pneumatic-waste-hub'?[12,39,99,128]:id==='waste'?[12,42,74]:[12];
        for(let i=0;i<bins.length;i++){
          const x=bins[i],y=24+[0,3,7,9,6,2][phase(i)];
          box(x,y,15,3,dark);
          for(let j=0;j<3;j++)line(x+j*5,y+2,x+3+j*5,y,gold);
          if(busy)for(let j=0;j<3;j++)box(x+j*4,35+(phase(j+i)%3),3,2,[mint,cream,flame][j]);
        }
        if(id==='trash-compactor')server(w-21,gold);
        break;
      }
      case 'leak-detection-station':case 'building-control-room':
        for(let i=0;i<(id==='building-control-room'?5:2);i++)
          monitor(12+30*i,18,19,i%2?mint:blue);
        if(id==='leak-detection-station')gauges(78,22);
        break;
      case 'maintenance-department':case 'spare-parts-store':
        for(let i=0;i<count*2;i++){
          const x=14+(i%3)*26,y=15+Math.floor(i/3)*14;
          box(x,y,8,2,tint(gold,60+wave(i)*83));
          box(x,y+5,3,1,tint(cream,80+phase(i)*30));
        }
        if(id==='maintenance-department')monitor(32,16,31,mint);
        break;
      case 'rooftop-solar-array':
        for(let x=14;x<w-15;x+=35)sheen(x,15,24,18,x,ice);
        if(busy)sparkle(17+phase()*23,18,cream,n);
        break;
      case 'rooftop-radio-relay':
        for(let j=0;j<3;j++){
          const x=15+j*31,y=j===1?12:18;
          for(let i=0;i<count;i++){
            const l=phase(2*i+j)+2;
            line(x-l,y-l,x-l-2,y-l+4,tint(ice,255-l*25));
            line(x+l,y-l,x+l+2,y-l+4,tint(ice,255-l*25));
          }
          halo(x,y,3,red,j);
        }
        break;
      case 'telecom':case 'floor-network-cabinet':case 'backup-server-room':case 'fibre-exchange':
        for(let x=14;x<w-9;x+=20){
          if(x<55||busy)server(x,id==='fibre-exchange'?purple:blue);
          if(busy)halo(x+4,16+phase(x)*5,3,ice,x);
        }
        if(id==='backup-server-room')monitor(37,16,32);
        if(id==='fibre-exchange')chaser(12,10,w-23,2,white);
        break;
      case 'greywater-recycler':case 'organic-digester':case 'thermal-storage':
      case 'rainwater-collector':case 'reserve-water-tank':{
        const columns=id==='rainwater-collector'?4:3;
        const spacing=id==='reserve-water-tank'?39:id==='greywater-recycler'?21:31;
        for(let i=0;i<columns;i++){
          const x=12+spacing*i;
          bubbles(x+1,38,19,i);
          box(x+1,17+wave(i),spacing-12,1,tint(white,174));
          if(busy)sheen(x,15,spacing-10,23,i,ice);
        }
        if(id==='organic-digester'||id==='greywater-recycler')monitor(100,26,17);
        break;
      }
    }
    if(busy){
      // Sequential cabling glows across the upper conduit.
      for(let x=8;x<w-15;x+=24)box(x+phase()*3,10,6,1,tint(ice,174));
    }
  }

  function service(){
    function pulse(x,y,n){
      box(x,y,12,8,'0f2a40');
      const u=phase(n);
      line(x,y+4,x+u,y+4,mint);line(x+u,y+4,x+u+2,y+1,mint);
      line(x+u+2,y+1,x+u+3,y+6,white);line(x+u+3,y+6,x+u+5,y+4,mint);
      line(x+u+5,y+4,x+11,y+4,mint);
    }
    function toolwall(x,y,n){
      // Shelves, test lamps and machining sparks stay behind the counters.
      box(x,y+8,17,2,tint(honey,110+wave(n)*47));
      line(x+10,y+6,x+5+phase(n),y,ice);
      box(x+3+phase(n),y-2,5,3,dark);
      sparkle(x+10,y+7,gold,n);
    }
    function security(x,y,n){
      box(x,y,10,10,ink);
      const u=phase(n);
      line(x+1,y+8,x+4+u,y+1,mint);box(x+u,y+6,3,2,white);
      box(x+1,y+u,8,1,'35caed63');
      if(busy)halo(x+u,y+6,5,mint,n);
    }
    const n=seed%6;
    if(busy)chaser(6,5,Math.min(24,w/4),n,ice);
    switch(id){
      case 'first-aid-room':case 'family-clinic':case 'medical-center':
        if(id==='first-aid-room')pulse(22,16,n);
        else if(id==='family-clinic')for(let j=0;j<3;j++)pulse(18+j*40,16,j);
        else for(let j=0;j<3;j++)for(let row=0;row<2;row++)pulse(18+j*51,17+row*61,j+row);
        if(busy)for(let x=24;x<w-6;x+=30)halo(x,12,5,ice,x);
        break;
      case 'dental-office':case 'eye-clinic':
        for(let i=0;i<3;i++){
          const x=20+i*28;
          if(id==='dental-office'){
            const l=wave(i);
            line(x+5,14,x+1+l,17+l,ink);lamp(x+l,18+l,i);
          }else{
            sheen(x-3,13,9,16,i,white);
            if(busy)box(x-2,17+phase(i)*2,7,1,mint);
          }
        }
        break;
      case 'physiotherapy':
        for(let i=0;i<5;i++){
          const x=11+i*23; box(x,17+wave(i)*3,9,3,busy?gold:cream);
          if(busy)box(x+9,13+phase(i)*3,3,2,mint);
        }
        break;
      case 'bank-branch':case 'civic-center':
        for(let y=0;y<h;y+=64)for(let j=0;j<4;j++){
          const x=id==='civic-center'?16+j*34:12+j*27;
          if(busy||j%2===0)sheen(x,y+12,14,20,j,ice);
          if(id==='bank-branch')box(x+8,y+28+wave(j),6,2,gold);
          else box(x+14,y+29-t,5,1+t,cream);
        }
        break;
      case 'post-office':
        for(let i=0;i<(busy?4:2);i++){
          const x=17+(phase(i)*2+i)%9*8,y=11+i%3*8;
          box(x,y,6,5,cream);line(x,y,x+3,y+2,red);line(x+3,y+2,x+5,y,honey);
        }
        break;
      case 'parcel-lockers':
        for(let x=7;x<70;x+=12){
          const k=phase(x/12*2|0);
          box(x,16+k%3*10,8,6,tint(ice,75+26*k));
          box(x+2,17+k%3*10,4,2,k>2?mint:gold);
        }
        break;
      case 'daycare':
        for(let j=0;j<5;j++){
          const x=14+j*21;
          line(x,9,x+wave(j)-1,13,cream);disc(x+wave(j)-1,14,2,2,[pink,mint,gold][j%3]);
          if(busy)sparkle(x+5,21,cream,j);
        }
        break;
      case 'computer-lab':
        for(let j=0;j<7;j++){
          const x=6+j*18;
          if(j%2===0||busy)meter(x,30-j%2*4,10,10,j,blue);
        }
        break;
      case 'art-school':
        for(let j=0;j<4;j++){
          const x=20+j*34;
          box(x,21,4,7+wave(j),[pink,mint,blue,gold][j]);
          box(x+4,22,4,2+phase(j),cream);
          if(busy)sparkle(x+8,19,white,j);
        }
        break;
      case 'information-desk':
        meter(18,30,18,15,n,blue);sheen(43,13,18,19,1);
        break;
      case 'language-school':case 'tutoring-room':case 'continuing-education':
        for(let y=0;y<h;y+=64){
          for(let x=21;x<w-24;x+=44){
            box(x,y+28,3+phase(x)*3,1,cream);
            box(x,y+30,2+phase(x+2)*2,1,mint);
            if(busy){box(x+3+phase(x)*3,y+27,4,2,white);sparkle(x+15,y+22,cream,x);}
          }
        }
        break;
      case 'laundromat':case 'central-laundry':{
        const large=id==='central-laundry';
        for(let j=0;j<(large?3:6);j++) {
          const x=large?31+j*42:21+j*19;
          if(busy||j%2===0)spinner(x,31,j);
        }
        break;
      }
      case 'service-room':
        for(let j=0;j<2;j++){meter(14+j*33,27,16,10,j,mint);bubbles(19+j*33,39,13,1+j);}
        break;
      case 'security-room':
        for(let j=0;j<2;j++)for(let i=0;i<2;i++)security(14+j*34+i*11,16,j+i);
        break;
      case 'maintenance-shop':
        for(let j=0;j<3;j++)toolwall(19+j*42,20,j);break;
      case 'recycling-center':
        for(let x=12;x<w-13;x+=16){
          box(x+t*2,28,7,5,[mint,blue,gold][Math.floor(x/16)%3]);
          box(x+t*2+2,28,2,5,cream);
        }
        break;
      case 'tower-service-center':
        for(let j=0;j<3;j++){
          security(22+j*44,18,j);
          bubbles(23+j*46,100,16,3+j);
          toolwall(22+j*46,146,j);
        }
        break;
    }
    if(busy)chaser(w-24,5,18,4,ice);
  }

  // Housing art has three palettes per room, all sharing the same fixtures.
  // Entry = [window centre, kitchen hob centre, hanging light / work desk].
  function home(){
    const [window,hob,desk]={
      'artists-loft':[123,52,0], 'bunk-room-family-flat':[99,51,74],
      'commuter-studio':[66,47,0], 'compact-maisonette':[24,27,46],
      'conservatory-apartment':[99,76,0], 'executive-apartment':[74,52,100],
      'family-duplex':[49,26,74], 'furnished-apartment':[73,51,0],
      'home-office-apartment':[76,27,51], 'makers-apartment':[96,52,147],
      'micro-studio':[43,25,0], 'music-room-apartment':[146,53,0],
      'sky-library-apartment':[78,52,227], studio:[74,26,48],
      'three-bedroom-family-flat':[124,51,75], 'twin-study-flat':[96,51,73],
      'book-nook-condo':[71,26,0], 'chefs-kitchen-condo':[148,51,101],
      'compact-family-condo':[94,48,72], condo:[73,51,97],
      'courtyard-condo':[76,51,100], 'family-condo':[99,51,75],
      'gallery-residence':[101,51,75], 'grand-family-residence':[128,76,102],
      'home-gym-condo':[51,26,149], 'multigenerational-condo':[102,76,176],
      'one-bedroom-condo':[73,51,0], 'salon-duplex':[50,26,74],
      'sky-penthouse':[26,25,100], 'split-bedroom-condo':[73,51,97],
      'starter-condo':[68,26,46], 'tower-townhouse':[27,26,49],
      'winter-garden-residence':[128,76,102]
    }[id];
    const y=h-56, n=seed%6;
    if(id!=='micro-studio'){
      sheen(window-8,11,16,16,n);
      if(desk)lamp(desk,18,Math.floor(seed/13)%6);
    }
    const stove=()=>{
      const u=wave(n);
      box(hob-5,y+31,10,1,tint(flame,95+u*70));
      box(hob-3,y+28,7,3,'8f4440');box(hob+4,y+29,3,1,ink);
      box(hob-2,y+28,5,1,cream);steam(hob-1,y+27,n);
    };
    function screen(x) {
      box(x-5,26,10,7,ink);meter(x-4,32,8,5,n,r.light);
    }
    if(['conservatory-apartment','courtyard-condo','winter-garden-residence','sky-penthouse'].includes(id)){
      leaves(18,y+12,27,26,n);
      if(busy)leaves(w-30,y+14,21,21,4,cream);
    }else if(['music-room-apartment','salon-duplex'].includes(id)){
      note(hob+25*(id==='salon-duplex'?1:-1),y+27,n,purple);
      if(busy)note(hob+25*(id==='salon-duplex'?1:-1)+9,y+29,n+2,gold);
    }else if(id==='home-gym-condo'){
      rotor(79,44,4,n,red);box(76,31,5,1,mint);
    }else if(id==='twin-study-flat'||id==='home-office-apartment'){
      screen(w-13); if(busy && id==='twin-study-flat')screen(28);
    }else if(id==='artists-loft'||id==='gallery-residence'){
      sheen(22,25,12,11,3,cream);sparkle(98,31,cream,n);
    }else if(id==='chefs-kitchen-condo'||id==='micro-studio'){
      stove();if(busy&&id==='chefs-kitchen-condo')steam(77,28,4);
    }else if(id==='three-bedroom-family-flat'){
      const v=[0,5,7,8,6,3][t];disc(101+wave(n),42-v,3,3,red);box(100+wave(n),41-v,2,1,cream);
    }else if(id==='book-nook-condo'||id==='sky-library-apartment'){
      sheen(43+(id==='sky-library-apartment'?53:0),9,13,31,3,cream);
    }else if(id==='makers-apartment'){
      sheen(19,13,14,16,2,cream);
      if(busy)toolSpark();
    }
    if(busy){
      if(id!=='micro-studio'&&id!=='chefs-kitchen-condo')stove();
      if(id==='micro-studio')meter(36,33,8,5,n,mint);
      if(y)lamp(id==='compact-maisonette'?65:id==='family-duplex'?51:id==='sky-penthouse'?51:98,y+18,n);
      else if(desk)cup(desk,36,2);
    }
    function toolSpark(){sparkle(70,24,gold,2);sparkle(25,19,white,5);}
  }

  function hotel(){
    const n=seed%6;
    switch(id){
      case 'hotel-laundry':
        spinner(24,33,n);if(busy)spinner(40,33,n+3);break;
      case 'hotel-housekeeping':
        for(let j=0;j<(busy?3:2);j++){
          const x=4+j*16;box(x,36-wave(j)*2,10,3,[white,mint,cream][j]);
          box(x,39-wave(j)*2,9,1,blue);
        }
        break;
      case 'hotel-concierge':case 'hotel-reception':
        for(let j=0;j<(busy?2:1);j++) {
          const x=id==='hotel-reception'?17+j*16:4+j*26;
          box(x,19,10,5,'1c3049');meter(x+1,23,8,3,j,mint);
          box(x+8,27-phase(j),5,1+phase(j),cream);
        }
        break;
      case 'hotel-luggage':
        for(let j=0;j<(busy?3:1);j++){
          let x=4+26*(j%2),y=14+j*11;
          box(x,y,15,5,tint(honey,125+phase(j)*23));box(x+1+phase(j),y,5,2,cream);
        }
        break;
      case 'hotel-pantry':
        steam(35,25,n);if(busy)sheen(4,14,10,17,1);break;
      case 'hotel-lounge':case 'hotel-breakfast':
        for(let i=0;i<(busy?4:2);i++) {
          const x=32+i*21;
          if(id==='hotel-breakfast')cup(x,31,i);
          else lamp(x,12,i);
        }
        break;
      case 'hotel-room':
        sheen(10,13,23,16,n);lamp(63,31,n+1);
        if(busy)cup(47,37,2);
        break;
      default:{
        // Each room has at least one glazed pane by the bed or desk.
        const x={
          'hotel-business-king':71,'hotel-business-single':47,'hotel-compact-single':18,
          'hotel-connecting-family-room':143,'hotel-deluxe-king':52,'hotel-duplex-suite':10,
          'hotel-economy-double':22,'hotel-executive-club-room':61,'hotel-executive-suite':11,
          'hotel-extended-stay-studio':75,'hotel-family-room':69,'hotel-family-suite':72,
          'hotel-group-bunk-room':94,'hotel-junior-suite':29,'hotel-one-bedroom-suite':31,
          'hotel-panorama-king':52,'hotel-presidential-suite':62,'hotel-quiet-garden-room':50,
          'hotel-seven-star-sky-suite':42,'hotel-spa-suite':28,'hotel-standard-double':47,
          'hotel-standard-twin':28,'hotel-step-free-double':50,'hotel-triple-room':29
        }[id];
        const narrow=w===24, pane=narrow?5:13;
        const row=id==='hotel-duplex-suite'?64:0;
        sheen(x-Math.floor(pane/2),row+10,pane,17,n);
        // Drifting sheer curtains part as a lamp inside warms the glass.
        const u=x-Math.floor(pane/2);
        box(u,row+9,1+wave(n),18,'fff6dd75');
        line(u+wave(n),row+9,u+1,row+25,'fffcecc0');
        if(!narrow)halo(x,row+12,5,gold,n);
        if(id==='hotel-spa-suite')steam(111,38,2);
        if(id==='hotel-junior-suite')cup(68,31,2);
        if(id==='hotel-quiet-garden-room')leaves(23,16,13,21,n);
        if(id==='hotel-seven-star-sky-suite')sheen(30,12,43,30,n,cream);
        if(id==='hotel-business-king'||id==='hotel-business-single'||id==='hotel-executive-suite')
          meter(id==='hotel-business-king'?6:id==='hotel-business-single'?23:43,28,9,5,n,blue);
        if(busy){
          if(w>=51){
            sheen(w-17,11,12,18,n+2);
            if(h>=120)sheen(w-35,74,13,18,n+1);
          }else halo(6,23,4,cream,n);
          sparkle(x,row+17,cream,n+3);
          if(id==='hotel-panorama-king'||id==='hotel-executive-club-room')lamp(72,12,3);
        }
      }
    }
  }

  function stars(x,y,a,b,n=0){
    for(let i=0;i<(busy?13:6);i++){
      sparkle(x+(29*i+seed)%a,y+(37*i+Math.floor(seed/4))%b,i%2?white:ice,i+n);
    }
  }
  function fish(x,y,n=0){
    const u=x+phase(n)*3,v=y+wave(n);
    disc(u,v,4,2,n%2?red:gold);box(u-5,v-1,2,3,cream);box(u,v-2,2,5,white);
    box(u+3,v,1,1,ink);
  }
  function decor(){
    const n=seed%6, count=busy?2:1;
    switch(id){
      case 'atrium':
        for(let i=0;i<count;i++)sheen(21+91*i,12,23,56,i,ice);
        lamp(78,27,n);if(busy)leaves(12,58,118,35,3);
        break;
      case 'lobby':
        // A glass glint in the entrance and a pool of reflected light on the tile.
        sheen(10,11,26,21,n,ice);
        lamp(72,13,1);if(busy){sheen(w-54,10,19,29,4,ice);meter(20,33,8,5,n,mint);}
        break;
      case 'public-restroom':
        box(31,26,2,4+phase(n),ice);bubbles(26,35,8,n);
        if(busy)sheen(26,14,9,10,3);break;
      case 'bamboo-spring': case 'rain-wall':case 'rain-court':case 'sky-cascade':{
        const [x,y,a,b]={
          'bamboo-spring':[16,20,3,19], 'rain-wall':[8,7,33,32],
          'rain-court':[41,10,50,82], 'sky-cascade':[74,13,39,39]
        }[id];
        fountain(x,y,a,b,n);
        if(id==='sky-cascade'){
          fountain(56,58,74,40,n+2);
          fountain(39,105,107,48,n+4);
        }
        if(busy||w===24)bubbles(mid,h-20,10,n);
        break;
      }
      case 'blossom-garden':case 'bamboo-grove':case 'palm-conservatory':
      case 'pocket-garden':case 'moss-court':case 'bonsai-nook':case 'orchid-corner':
      case 'fern-bench':{
        const c=id==='blossom-garden'||id==='orchid-corner'?pink:leaf;
        for(let i=0;i<Math.ceil(w/55);i++)leaves(5+i*49,15,Math.min(w-9,43),h-24,n+i,c);
        if(busy||h>56)for(let i=0;i<Math.ceil(w/50);i++){
          const x=7+(i*32+wave(i)*2)%(w-14),y=h-25-phase(i)*2;
          box(x-1,y,2,1,white);box(x+1,y-1,2,2,gold);halo(x,y,3,cream,i);
        }
        break;
      }
      case 'coral-gallery':case 'jellyfish-tank':case 'koi-garden':
        if(id==='jellyfish-tank'){
          bubbles(4,39,33,n);bubbles(12,30,17,1);
          if(busy)halo(10,17+wave(1),5,pink,1);
        }else if(id==='coral-gallery'){
          for(let x=14;x<w-12;x+=26)bubbles(x,78,59,x);
          if(busy)for(let i=0;i<4;i++)fish(22+28*i,26+i%2*22,i);
        }else{
          fish(52,86,n);
          for(let i=0;i<count*3;i++){
            const l=phase(i)+1;box(32+i*14-l,79+i%3*7,2*l,1,tint(ice,243-l*30));
          }
          if(busy)fish(91,83,3);
        }
        break;
      case 'clock-niche':case 'clock-hall':{
        const y=w===24?18:36, arm=w===24?19:45, dx=[-3,-2,2,3,2,-2][t]*(w===24?1:3);
        line(mid,y,mid+dx,y+arm,gold);
        disc(mid+dx,y+arm,w===24?2:3,w===24?3:6,gold);
        box(mid+dx-1,y+arm-2,1,3,cream);
        line(mid,y,mid+4*Math.cos(angle()),y+4*Math.sin(angle()),'ab5436');
        if(busy){lamp(mid,w===24?9:17,n);sparkle(mid+4,y-2,cream,2);}
        break;
      }
      case 'planet-gallery':case 'star-alcove':case 'moon-window':
      case 'starlight-atrium':
        stars(5,7,w-10,h-25,n);
        if(id==='planet-gallery'){
          halo(78,53,13,gold,n);
          line(12+16*t,32,28+16*t,26,ice);
        }
        if(id==='starlight-atrium')for(let x=62;x<158;x+=12)halo(x,63+wave(x),9,ice,x);
        break;
      case 'conversation-room':case 'reading-lounge':case 'reading-seat':case 'velvet-seat':
      case 'lantern-cove':case 'lantern-atrium':case 'sky-library':case 'sunset-sofa':{
        const lamps={
          'conversation-room':[23,63,101,142],'reading-lounge':[24,56,89],
          'reading-seat':[12],'velvet-seat':[12], 'lantern-cove':[12],
          'lantern-atrium':[12,30,45,63,78,95,111,127,144],
          'sky-library':[17,54,90,127,158],'sunset-sofa':[25]
        }[id];
        for(let i=0;i<lamps.length;i++){
          const x=lamps[i],y=id==='lantern-atrium'?(i%2===0?26:57):id==='sky-library'?36:16;
          if(id.startsWith('lantern'))halo(x,y,8,gold,i);
          else lamp(x,y,n+i);
          if(lamps.length===1)sheen(x-4,y+1,8,12,n,cream);
          if(busy||lamps.length===1)sparkle(x+2,y+5,cream,i);
        }
        if(busy&&id==='sky-library')sheen(8+phase(n)*25,54,21,24,1,cream);
        break;
      }
      case 'record-lounge':case 'piano-salon':
        for(let i=0;i<count+1;i++)note((id==='record-lounge'?12:66)+8*i,id==='record-lounge'?26:66,i*2,i%2?gold:ice);
        if(id==='piano-salon')for(let i=0;i<6;i++)box(55+i*7,96,5,2,tint(cream,58+phase(i)*37));
        break;
      case 'hearth-nook':case 'fireside-lounge':
        flicker(mid,w===24?38:40,w===24?10:21,n);if(busy)steam(mid-3,30,n,cream);break;
      case 'city-archive':case 'map-gallery':
        for(let i=0;i<count*2;i++) {
          const x=8+(i*26+seed)%(w-17),y=14+(i*13)%(h-32);
          halo(x,y,3,gold,i);sparkle(x,y,cream,i);
        }
        if(busy)sheen(10,11,w-21,23,n,ice);
        break;
      case 'glass-mosaic':case 'ceramics-gallery':case 'print-gallery':case 'porcelain-niche':
      case 'fossil-gallery':case 'window-nook':case 'prism-hall':
        for(let i=0;i<Math.ceil(w/54);i++){
          const x=w<40?5:12+(i*43+seed%14)%(w-30);
          sheen(x,11,Math.min(14,w-x-1),h-28,n+i);
          if(busy)sparkle(x+6,21+i*4,i%2?cream:white,n+i);
        }
        if(id==='prism-hall')for(let i=0;i<4;i++)halo(43+i*14,71-wave(i)*7,9,[ice,pink,blue,purple][i],i);
        if(id==='fossil-gallery')lamp(137,13,n);
        break;
    }
  }

  function theatre(){
    const n=seed%6, count=busy?2:1;
    const beam=(x,y,target,end,c)=>{
      for(let j=0;j<end-y;j++) {
        const f=j/(end-y), span=1+Math.floor(f*13);
        box(x+f*(target-x)-span,y+j,span*2+1,1,tint(c,67-36*f));
      }
      disc(target,end,16,2,tint(c,89));
    };
    switch(id){
      case 'badminton-court':
        // Mark the past trajectory with a fading trail below the net lights.
        for(let i=0;i<5;i++){
          let f=(phase(n)+6-i*.12)%6, x=36+28*Math.min(f,6-f);
          let y=63+5*Math.abs(f-3)-32*Math.sin(Math.PI*f/3)**2;
          box(x,y,4,3,tint(cream,240-i*44));
        }
        if(busy)chaser(20,100,w-43,n,ice);
        break;
      case 'billiards-hall':
        for(let i=0;i<count;i++){
          disc(19+i*59+phase(i)*6,34-i,2,2,white);
          halo(40+i*54,17,5,gold,i);
        }
        break;
      case 'board-game-room':
        for(let i=0;i<count;i++){
          const x=29+i*43+t*3,y=34-[0,4,6,6,4,1][phase(i)];
          box(x,y,5,5,white);box(x+1,y+1,1,1,dark);box(x+3,y+3,1,1,dark);
          if(t%2)box(x+2,y+2,1,1,red);
        }
        break;
      case 'bowling-club':
        for(let i=0;i<count;i++) {
          const k=phase(i*3),x=37+i*73+Math.floor(k/3);
          disc(x,46-k*4,k<3?4:3,k<3?4:3,i?red:blue);
          box(x-1,45-k*4,2,1,white);
          if(k===5)sparkle(x+1,19,cream,3);
        }
        break;
      case 'cardio-club':case 'strength-gym':case 'cycling-studio':
        for(let x=14;x<w-7;x+=22){
          if(id==='cardio-club'){
            box(x,28,5,2,mint);box(x-5+phase(x)*2,42,6,1,blue);
          }else if(id==='cycling-studio')rotor(x+3,38,5,x,purple,3);
          else box(x-2,21+wave(x)*4,7,3,tint(red,146+phase(x)*17));
          if(busy)halo(x,10,5,ice,x);
        }
        break;
      case 'climbing-gym':
        for(let j=0;j<(busy?5:3);j++){
          for(let i=0;i<4;i++){
            const x=16+j*22+i%2*4,y=23+i*22;
            disc(x,y,3,2,tint(j%2?purple:gold,60+35*phase(i+j)));
            if(!phase(j+i))halo(x,y,5,cream,i);
          }
        }
        break;
      case 'esports-arena':
        for(let i=0;i<2;i++){
          for(let j=0;j<4;j++){
            const y=22+phase(j)*5;
            box(49+i*80+(j%2?1:-1)*10,y,1,3,i?pink:ice);
          }
          if(busy)meter(25+i*80,59,48,5,i,i?pink:mint);
        }
        break;
      case 'indoor-sky-wheel':
        // Hub and rim lighting, independent of the existing rotating cabins.
        for(let j=0;j<36;j++){
          const a=j*Math.PI/18,x=106+61*Math.sin(a),y=85+60*Math.cos(a);
          box(x,y,2,2,tint(j%2?cream:gold,phase(j)===0?255:105));
          if(busy&&phase(j)===0)halo(x,y,5,cream,j);
        }
        rotor(106,85,7,1,gold,6);
        break;
      case 'mini-golf':
        for(let i=0;i<count;i++){
          const x=35+i*87;rotor(x,24,9,n+i,cream,4);disc(x+7+phase(i)*4,44-wave(i),2,2,white);
        }
        break;
      case 'rhythm-arcade':case 'video-arcade':
        for(let i=0;i<(id==='rhythm-arcade'?3:4);i++){
          const x=id==='rhythm-arcade'?21+i*37:13+i*22;
          const y=33-phase(i)*3;
          box(x,y,3,4,i%2?pink:blue);line(x-1,y+1,x+1,y-1,white);line(x+1,y-1,x+3,y+1,white);
          if(busy)halo(x,40,4,i%2?purple:mint,i);
        }
        break;
      case 'mirror-maze':case 'photo-studio':
        for(let i=0;i<count*2;i++){
          if(id==='photo-studio'){
            const x=i%2?56:22;halo(x,19,7,white,i);sparkle(x,20,ice,i);
          }else sheen(15+i*29,13,9,29,i*2,ice);
        }
        break;
      case 'planetarium':case 'playhouse':
        stars(20,17,w-40,56,n);
        line(55+8*t,48-t*4,68+8*t,39-t*4,ice);sparkle(68+8*t,39-t*4,white,n);
        if(id==='planetarium')halo(56,44,12,gold,n);
        else if(busy)beam(41,13,39+12*wave(1),94,cream);
        break;
      case 'observation-deck':
        // The aircraft is continuous between equal window groups.
        for(let i=0;i<count;i++){
          const x=14+i*62+11*phase(2*i);
          line(x-11,28+i*10,x,27+i*10,'fff0cd99');box(x,26+i*10,3,2,white);
        }
        for(let i=0;i<10;i++)box(9+i*14,61+i%3*5,2,2,tint(gold,61+phase(i)*36));
        break;
      case 'multiplex-cinema':
        for(let i=0;i<(busy?16:7);i++){
          const x=119+(i*49+t*5)%172,y=27+Math.round((296-x)*.16)+i%8;
          box(x,y,2,2,'d9faff92');
        }
        for(let j=0;j<count;j++)chaser(136+j*54,145-j*64,78,n+j,ice);
        if(busy)sheen(340,76,15,51,t,ice);
        break;
      case 'cinema': case 'event-hall':
        if(id==='event-hall')beam(35,12,16+wave(n)*13,43,cream);
        for(let j=0;j<4;j++)halo(77+j*32,14,6,gold,j);
        if(busy)chaser(64,46,w-74,1,gold);
        break;
      case 'yoga-studio':
        sheen(21,11,34,22,n,cream);
        if(busy){leaves(66,12,29,25,2);halo(58,18,8,gold,2);}
        break;
      case 'karaoke-room':
        meter(23,29,26,10,n,blue);
        if(busy)for(let i=0;i<3;i++)note(25+i*12,32,i*2,pink);
        break;
      case 'comedy-club':case 'grand-concert-hall':case 'jazz-club':
        beam(21,13,[16,19,25,31,27,22][phase(n)],h-15,id==='jazz-club'?purple:cream);
        if(id!=='comedy-club'){
          for(let i=0;i<(busy?6:3);i++)note(24+i*17,54+i%3*8,i,cream);
          if(id==='grand-concert-hall')chaser(22,87,w-44,n,gold);
        }
        if(busy)beam(w-17,14,26+wave(n+3)*11,h-15,pink);
        break;
    }
  }

  function transit(){
    if(id==='subway'){
      // Follow the left and right ticket gates. Trains and track lights
      // already have their own schedule, so this layer stays above them.
      for(let j=0;j<(busy?8:4);j++){
        const x=j<4?43+j*18:487+(j-4)*18;
        box(x+1,21,10,6,'1d425a');
        meter(x+2,26,8,4,j,ice);
        box(x+1,31,9,1,phase(j)<3?mint:cream);
      }
      for(let j=0;j<6;j++){
        const x=470+j*17,y=91;
        box(x,y+phase(j),4,2,phase(j)<4?mint:blue);
        if(busy)halo(x,y+4,4,mint,j);
      }
      if(busy){sheen(232,77,57,20,2);chaser(228,105,126,3,cream);}
    } else if(id==='dock'){
      for(let y=0;y<3;y++)for(let x=6;x<w-17;x+=21){
        const u=x+phase(y)*3;
        box(u,31+y*5,8,1,tint(ice,108+y*42));
        if(busy)box(u-4,33+y*5,4,1,white);
      }
      if(busy)halo(183,33,6,gold);
    }else if(id==='parking'){
      for(let j=0;j<4;j++){
        const x=25+j*46;
        box(x-7,13,14,2,tint(ice,125+phase(j)*21));
        if(busy)halo(x,16,9,white,j);
      }
      // A passing headlight reflects off the rear wall, behind parked cars.
      for(let j=0;j<2;j++)disc(18+32*t+j*11,29,10,5,'ffe6ae63');
    }else if(id==='billboard'){
      meter(39,23,24,10,2,cream);
      sheen(8,12,25,21,2,cream);
      if(busy)sparkle(24,18,white,3);
    }
  }

  function office(){
    const n=seed%6, floors=r.height;
    if(id==='office'){
      for(let j=0;j<(busy?4:2);j++){
        const x=12+j*32;
        meter(x+2,35,10,5,j,blue);sheen(x+4,10,19,15,j,ice);
      }
      return;
    }
    const key=id.slice(7);
    // Keep occupied workstations visible. Larger corporate suites reserve
    // the rightmost two storeys for a subject-specific display case.
    const widths={accounting:51,aerospace:132,architecture:54,'creative-hq':78,'data-science':78,
      design:51,energy:132,engineering:54,'financial-hq':105,'games-studio':54,'global-hq':132,
      insurance:51,'legal-duplex':78,logistics:54,'media-duplex':54,'mobility-hq':105,
      newsroom:54,'open-plan':51,publishing:54,'regional-bank':78,'regional-hq':132,
      robotics:51,software:51,'tech-hq':78};
    const span=widths[key], base=w-span, tall=span>=78&&key!=='data-science'&&key!=='legal-duplex'||key==='robotics',
      center=base+Math.floor(span/2),cy=h-(tall?54:24);
    for(let row=0;row<floors;row++){
      const end=row>=floors-(tall?2:1)?base:w, y=row*64;
      // Light reflected from the monitors bounces on the rear glass.
      for(let x=28+((row*11+seed)%29);x<end-18;x+=busy?32:66){
        const i=(x+row)%6;
        if(!busy && phase(i)===0)continue;
        box(x,y+21,13,9,tint(blue,24+phase(i)*9));
        box(x+3,y+26,6,2,tint(ice,91+phase(i)*22));
        if(busy)box(x+1,y+33,7,1,tint(mint,75+phase(i)*21));
      }
      const col=1+(row*4+seed)%Math.max(1,Math.floor((end-62)/22));
      sheen(4+col*22,y+7,17,17,row+n,ice);
      if(busy)for(let x=12;x<end-25;x+=88)box(x,y+2,21,2,tint(cream,69+phase((x+row)%6)*30));
    }
    const x=center,y=cy;
    switch(key){
      case 'accounting':case 'financial-hq':case 'regional-bank':
        if(key==='regional-bank'){
          rotor(x,y,11,n,gold,2);sparkle(x+15,y-7,white,n);
        }else if(key==='financial-hq'){
          meter(x-37,y+20,72,16,n,blue);chaser(x-38,y-37,75,n,mint);
        }else {
          for(let j=0;j<3;j++)disc(x-9+phase(j)*4,y-8+j*9,2,2,j%2?gold:cream);
        }
        break;
      case 'aerospace':
        for(let i=0;i<2;i++)sheen(x-35+i*42,y-23,26,22,n+i,ice);
        stars(base+8,y-28,span-16,56,n);
        break;
      case 'architecture':case 'logistics':case 'software':
        if(key==='architecture')meter(x-14,y+11,29,17,n,cream);
        if(key==='logistics'){line(x-17,y,x+14,y-7,gold);disc(x-16+t*6,y-t,2,2,white);}
        if(key==='software'){
          for(let i=0;i<4;i++)box(x-10,y-9+i*6,7+2*phase(i),2,i%2?mint:ice);
        }
        break;
      case 'creative-hq':case 'design':
        for(let i=0;i<4;i++){
          const a=angle(n)+Math.PI*i/2;
          disc(x+Math.cos(a)*12,y+Math.sin(a)*9,3,3,[purple,blue,pink,gold][i]);
        }
        break;
      case 'energy':
        for(let j=0;j<3;j++)rotor(base+31+j*33,y-9,15,n+j,white,3);
        break;
      case 'engineering':
        rotor(x-8,y,7,n,gold,4);rotor(x+8,y+3,6,12-2*t,ice,4);break;
      case 'games-studio':
        box(x-12+phase(n)*4,y+10,7,2,white);box(x-9+phase(n)*4,y+4-t*3,1,3,gold);break;
      case 'insurance':
        fountain(base+10,y-2,15,12,n,ice);
        break;
      case 'legal-duplex':
        line(x-11,y-3+wave(n),x+11,y-1-wave(n),gold);
        box(x-15,y+9+wave(n),8,2,cream);box(x+7,y+11-wave(n),8,2,cream);
        break;
      case 'regional-hq':
        fountain(x-12,y-11,23,36,n);sparkle(x,y+22,ice,n);break;
      case 'mobility-hq':
        for(let i=0;i<2;i++){
          const u=base+15+phase(i*3)*11;
          box(u,y+5,13,5,blue);box(u+2,y+6,8,2,cream);
        }
        break;
      case 'newsroom':case 'media-duplex':
        meter(base+9,y+8,26,15,n,blue);
        if(key==='media-duplex'){sheen(82,76,45,17,n,ice);meter(73,24,17,10,2,mint);}
        break;
      case 'open-plan':case 'global-hq':
        for(let j=0;j<2;j++){
          const a=angle(n+j*3);sparkle(x+Math.cos(a)*(tall?24:12),y+Math.sin(a)*9,gold,j);
        }
        break;
      case 'publishing':
        line(x,y+10,x-14+6*t,y-9,cream);line(x+1,y+10,x-13+6*t,y-9,white);
        break;
      case 'robotics':
        halo(x+1,y+18,5,blue,n);sparkle(x+2,y+17,white,n);break;
      case 'tech-hq':case 'data-science':
        for(let i=0;i<4;i++){
          const k=phase(i);
          box(x-17+k*5,y-10+i*6,4,3,i%2?mint:blue);
          if(busy)box(x+13-k*5,y-11+i*6,2,2,white);
        }
        break;
    }
  }

  if(id.startsWith('hotel-'))hotel();
  else switch(model){
    case 'Food':dining();break;
    case 'Shop':shop();break;
    case 'Utility':utility();break;
    case 'PublicService':case 'Service':case 'Security':case 'Operations':service();break;
    case 'Home':case 'Condo':home();break;
    case 'Public':decor();break;
    case 'Leisure':case 'Cinema':case 'Event':theatre();break;
    case 'Office':office();break;
    case 'Terminal':case 'Advertising':case 'Parking':transit();break;
    default:throw Error('Missing standard motion for '+id);
  }
};

