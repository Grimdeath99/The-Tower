// Six transparent animation cells per occupancy level. Room IDs index the same
// fixtures as draw-local-rooms.cjs. Within each city, the last ID component is
// the one-based design number. A slash separates the main prop from a detail.
'use strict';
const fixtures = {
  'Office': {
    'tokyo': 'art robot art/pixel train/rail art/crane',
    'osaka': 'pans boxes books/translation movie/playbill sail/bridge',
    'seoul': 'wave robot bottles/sample power/circuit code/servers graph/river movie/playbill code/route cloth/swatch art/comic',
    'dubai': 'sail tower train/rail tower/blueprint art/swatch',
    'abu-dhabi': 'art power tower/palace fish/trees sail/wings',
    'shanghai': 'art boxes cloth/swatch',
    'hong-kong': 'movie graph sail/river',
    'beijing': 'art train tower/palace wave/mix',
    'new-york': 'news graph',
    'las-vegas': 'movie wave',
    'san-francisco': 'code sail',
    'chicago': 'tower graph',
    'hawaii': 'fish sail',
  },
  'Shop': {
    'tokyo': 'books cloth crane jar train',
    'osaka': 'knives candy mask bags cartridge',
    'seoul': 'records bottles paper glasses palace jar fishing bear headset dress',
    'dubai': 'bottles pearls helmet spices cloth',
    'abu-dhabi': 'cloth pearls incense wings basket',
    'shanghai': 'cloth jars seals',
    'hong-kong': 'jars toys train',
    'beijing': 'kite lantern mask chest',
    'new-york': 'books records',
    'las-vegas': 'boots dress',
    'san-francisco': 'bike flowers',
    'chicago': 'records balls',
    'hawaii': 'surf flowers',
  },
  'Café': {
    'tokyo': 'tea cake coffee/rail soda/ice coffee/drip',
    'osaka': 'records soda cake/pancake tea/bridge cake/sesame',
    'seoul': 'cake bakery tea/palace coffee/cream tea/pearls bakery/bun deli/bridge soda/citrus cake/snow tea/tower',
    'dubai': 'coffee cake coffee/cream cake/ice bakery/boat',
    'abu-dhabi': 'tea coffee coffee/pot cake/pancake coffee/sunset',
    'shanghai': 'cake tea bakery/waffle',
    'hong-kong': 'tea bakery bakery/bun',
    'beijing': 'tea candy tea/palace tea/foliage',
    'new-york': 'bakery cake',
    'las-vegas': 'soda bakery',
    'san-francisco': 'bakery coffee',
    'chicago': 'coffee soda',
    'hawaii': 'soda coffee',
  },
  'Restaurant': {
    'tokyo': 'noodles sushi noodles/broth deli/basket fish/catch',
    'osaka': 'grill grill grill/bridge pot/curry grill/skewers',
    'seoul': 'grill pot deli/bowl pot/bowl noodles/awning steam/steam grill/basket grill/hood pot/curry grill/catch',
    'dubai': 'oven pot oven/spit deli/arch fish/boat',
    'abu-dhabi': 'grill fish grill/foliage oven/bread grill/sunset',
    'shanghai': 'steam pot noodles/broth',
    'hong-kong': 'steam noodles pot/flame',
    'beijing': 'oven pot steam/steam deli/palace',
    'new-york': 'oven deli',
    'las-vegas': 'grill deli',
    'san-francisco': 'pot grill',
    'chicago': 'oven grill',
    'hawaii': 'fish grill',
  },
  'Leisure': {
    'tokyo': 'arcade lights crafts rhythm metro',
    'osaka': 'comedy lanes capsule pinball puppet',
    'seoul': 'karaoke arcade board booth dance laser climbing vr movie palace',
    'dubai': 'planets race lanes vr dune',
    'abu-dhabi': 'sculpture planets yoga falcon trees',
    'shanghai': 'sculpture lights tennis',
    'hong-kong': 'movie pool lookout',
    'beijing': 'shadow opera board wall',
    'new-york': 'lookout piano',
    'las-vegas': 'opera golf',
    'san-francisco': 'planets ship',
    'chicago': 'piano lanes',
    'hawaii': 'aquarium guitar',
  },
  'Service': {
    'tokyo': 'parcel clinic photo bags study',
    'osaka': 'bags map parcel bear route',
    'seoul': 'photo laundry circuit swatch bike route study clinic dental crane',
    'dubai': 'bags map tower watch laundry',
    'abu-dhabi': 'books books clinic clinic bear',
    'shanghai': 'printer parcel dress',
    'hong-kong': 'cloth photo printer',
    'beijing': 'books bike bank paper',
    'new-york': 'bike laundry',
    'las-vegas': 'tickets flowers',
    'san-francisco': 'bike clinic',
    'chicago': 'tickets boots',
    'hawaii': 'surf bags',
  },
  'Hotel': {
    'tokyo': 'screen moon screen/screen city/pods timber/bath',
    'osaka': 'wheel river river/ink vines/tea city/drapes',
    'seoul': 'screen city vines/palace timber/study screen/warm arch/mirror piano/studio arch/jars bridge/bridge river/peak',
    'dubai': 'dunes moon river/boat arch/lamps arch/canopy',
    'abu-dhabi': 'arch palm palm/dunes river/shore timber/bath',
    'shanghai': 'arch city river/balcony',
    'hong-kong': 'river moon screen/tea',
    'beijing': 'screen moon arch/porcelain screen/palace',
    'new-york': 'city arch',
    'las-vegas': 'city palm',
    'san-francisco': 'river bridge',
    'chicago': 'river brick',
    'hawaii': 'palm vines',
  },
  'Residential': {
    'tokyo': 'city timber screen/warm screen/study city/train',
    'osaka': 'river timber timber/library bridge/canal timber/pans',
    'seoul': 'river wardrobe timber/ladder city/tower city/ladder timber/toys screen/palace screen/plants river/balcony piano/studio',
    'dubai': 'river palm timber/library palm/arch river/boat',
    'abu-dhabi': 'river arch arch/lamps palm/dunes river/shore',
    'shanghai': 'river piano easel/art',
    'hong-kong': 'city timber river/peak',
    'beijing': 'timber screen city/palace timber/library',
    'new-york': 'brick easel',
    'las-vegas': 'city pool',
    'san-francisco': 'city piano',
    'chicago': 'city brick',
    'hawaii': 'palm surf',
  },
  'Decor room': {
    'tokyo': 'sakura maple vines/cranes gate/fuji bamboo/lamps',
    'osaka': 'lantern vines bamboo/woven pine/koi lights/signs',
    'seoul': 'pine bamboo lantern/color pine/tower sakura/flowers rock/jars bamboo/steps lights/wave waterfall/ferns gate/palace',
    'dubai': 'rock cactus palm/dunes glass/chandelier fountain/tiles',
    'abu-dhabi': 'palm fountain palm/shell palm/library steel/wings',
    'shanghai': 'gate sakura gate/clock',
    'hong-kong': 'lantern glass lantern/rows',
    'beijing': 'peony lion bamboo/rocks gate/temple',
    'new-york': 'steel maple',
    'las-vegas': 'glass lights',
    'san-francisco': 'forest cactus',
    'chicago': 'steel wind',
    'hawaii': 'waterfall rock',
  },
};

const ink='17243a', navy='193657', white='fffce9', lemon='fff595', amber='ffbc54',
  red='fa575f', rose='ffb0ca', blue='3fbcea', foam='b1f8ff', mint='99f3bb', green='739f4b';
const rise=[0,1,2,3,2,1], sway=[0,1,1,0,-1,-1], wave=[0,1,3,4,3,1];
const mod=(n,d=6)=>(n%d+d)%d;
const round=Math.round;
const alpha=(color,v)=>color.slice(0,6)+Math.min(255,round(v)).toString(16).padStart(2,'0');

module.exports=function drawLocal(g,r,state,t){
  const n=Number(r.id.split('-').at(-1));
  const [prop,detail]=fixtures[r.role][r.originId].split(' ')[n-1].split('/');
  const busy=state==='busy', w=g.w, cx=w>>1, seed=r.seed>>>0;
  const phase=(i=0)=>mod(t+i+seed), p=phase(), beat=rise[p];
  const tint=r.accent, light=r.light;
  const palette=[tint,foam,amber,light,mint,rose];
  const box=(x,y,a,h,c)=>g.box(round(x),round(y),round(a),round(h),c);
  const line=(x,y,X,Y,c)=>g.line(round(x),round(y),round(X),round(Y),c);
  const dot=(x,y,c)=>box(x,y,1,1,c);
  const oval=(x,y,a,h,c)=>g.oval(round(x),round(y),a,h,c);
  const pick=i=>palette[mod(seed+i)];
  // Match projected light to the actual fixture and its surrounding paint.
  // Reflected colors stay distinct even on two shops with the same footprint.
  function reflection(x,y,source){
    const material=g.sample(x,y);
    return [0,2,4].map(i=>round(.38*parseInt(material.slice(i,i+2),16)+
      .62*parseInt(source.slice(i,i+2),16)).toString(16).padStart(2,'0')).join('');
  }
  function wash(x,y,a,h,q){
    // Narrow, moving highlights follow the shape of the underlying surfaces.
    const u=round((a-5)*q/5);
    for(let i=0;i<h;i++){
      const start=x+mod(u-Math.floor(i/2),a-4);
      for(let j=0;j<4;j++)dot(start+j,y+i,alpha(reflection(start+j,y+i,light),j===1?150:74));
    }
  }
  // Translate a section of the original artwork, preserving each room's palette.
  // Read only from day-0, so no frame depends on any previous drawing pass.
  function shift(x,y,a,h,dx,dy){
    for(let i=0;i<a;i++)for(let j=0;j<h;j++)dot(x+i+dx,y+j+dy,g.sample(x+i,y+j));
  }
  function sparkle(x,y,q,c=white){
    const radius=[1,2,2,1,0,0][q];
    if(radius){
      line(x-radius,y,x+radius,y,c);line(x,y-radius,x,y+radius,c);
      if(q===2)for(const d of [-1,1])dot(x+d,y+d,lemon);
    }
    dot(x,y,white);
  }
  function glow(x,y,q,c=amber){
    const strength=rise[q]*15+(busy?36:20);
    oval(x,y,7,5,alpha(c,strength));oval(x,y,4,3,alpha(c,strength+42));
    box(x-2,y,5,1,white);
  }
  function glint(x,y,a,h,q){
    // Slanted specular reflection clipped to the individual shop window or picture.
    for(let j=0;j<h;j++){
      const u=Math.floor((a+h/2)*q/5-j/2);
      if(u>=0&&u+1<a)box(x+u,y+j,2,1,'fffcd596');
      if(u>3&&u-4<a)dot(x+u-4,y+j,'fffcd566');
    }
  }
  function steam(x,y,q,c=white){
    for(let i=0;i<(busy?2:1);i++){
      const a=x+i*5, k=mod(q+3*i);
      for(let j=0;j<(busy?11:8);j++){
        const d=a+sway[mod(k+Math.floor(j/2))];
        if(mod(k+j)!==5)box(d,y-j,2,1,alpha(c,212-15*j));
      }
      box(a+2*sway[k],y-3-k*2,2,2,alpha(c,180-k*22));
    }
  }
  function bubbles(x,y,q,color=foam){
    for(let i=0;i<(busy?4:2);i++){
      const k=mod(q+2*i);
      const u=x+i*3+sway[k], v=y-2*k-i;
      if(i%2===0)oval(u,v,1,1,alpha(color,165));
      dot(u,v,white);
    }
  }
  function ripples(x,y,a,q,c=foam){
    for(let i=0;i<(busy?6:3);i++){
      const u=x+mod(q*3+i*11+seed,a-7), v=y+i%4;
      box(u,v,3+rise[mod(q+i)],1,i%2?white:c);
    }
  }
  function notes(x,y,q){
    for(let j=0;j<(busy?3:1);j++){
      const k=mod(q+j*2), a=x+8*j+sway[k], v=y-2*k;
      const col=alpha(pick(j),245-k*15);
      box(a,v,3,2,col);box(a+2,v-5,1,6,col);box(a+2,v-5,3,1,col);
    }
  }
  function marquee(){
    // Animate the bulbs either side of the lettering without painting over text.
    for(let i=0;i<Math.floor((cx-26)/6);i++){
      const k=phase(-i), q=rise[k];
      if(q<2&&!busy)continue;
      for(let u of [5+6*i,w-8-6*i]){
        if(q===3)box(u-1,4,5,4,alpha(amber,135));
        box(u,5,3,2,[tint,light,lemon,white][q]);
      }
    }
    if(busy)glint(4,16,12,30,phase(2));
  }
  function terminal(x,y,q,i){
    box(x-5,y-10,11,7,navy);
    if(i%2===0){
      for(let a=0;a<5;a++){
        const h=1+wave[mod(q+a*2)];
        box(x-4+a*2,y-4-h,1,h,pick(i+a));
      }
    }else{
      box(x-4,y-9,6,1,foam);box(x-4,y-7,1+q,1,tint);
      box(x-4,y-5,5,1,mint);dot(x+mod(q+i)-1,y-5,lemon);
    }
    dot(x+5,y-3,q%3?mint:red);
    if(busy)box(x-5,y-2,11,2,'95fbff56');
  }
  function meter(x,y,w,h,q){
    box(x,y,w,h,ink);
    for(let j=1;j<w-1;j+=3){
      const size=2+Math.floor((h-4)*(.55+.45*Math.sin((q+j*.5)*Math.PI/3)));
      box(x+j,y+h-size,2,size,pick(j));box(x+j,y+h-size-1,2,1,white);
    }
  }
  function train(x,y,q){
    for(let i=0;i<4;i++)box(x-8+i*5,y-3,3,4,mod(i-q)<2?lemon:blue);
    box(x-11+q*4,y+3,4,2,white);
  }
  function clock(x,y,q){
    const angle=Math.PI*q/3;
    line(x,y,x+4*Math.sin(angle),y-4*Math.cos(angle),red);dot(x,y,ink);
  }
  function vinyl(x,y,q){
    const a=Math.PI*q/3;
    for(let s of [-1,1]){
      const u=x+s*6*Math.cos(a),v=y+s*6*Math.sin(a);
      line(u,v,u-s*2*Math.sin(a),v+s*2*Math.cos(a),'bdeaffad');
    }
    box(x-1,y-1,3,3,pick(q));dot(x,y,white);
    if(busy)notes(x-6,y+1,q);
  }
  function blower(x,y,q){
    // A six-phase leaf fan rotating around a single fixed hub.
    for(let i=0;i<3;i++){
      const a=i*Math.PI*2/3+q*Math.PI/9;
      line(x,y,x+6*Math.cos(a),y+6*Math.sin(a),mint);
      oval(x+5*Math.cos(a),y+5*Math.sin(a),2,1,green);
    }
    dot(x,y,white);
  }
  function blossom(x,y,q,c){
    for(let j=0;j<(busy?6:3);j++){
      const k=mod(q+j), a=x+mod(j*11+seed,22)+sway[k]*2,t=y+mod(k*4+j*3,23);
      box(a,t,2,1,c);dot(a+sway[k],t+1,white);
    }
  }
  function waterWheel(x,y,q,radius=5,col=foam){
    for(let i=0;i<3;i++){
      const a=(i*6+q)*Math.PI/9;
      line(x,y,x+radius*Math.cos(a),y+radius*Math.sin(a),col);
    }
    oval(x,y,1,1,white);
  }
  function office(){
    const count=r.width-2;
    wash(w-50,10,39,7,phase(4));
    for(let i=0;i<count;i++){
      const x=22+Math.floor((i+.5)*(w-26)/count),q=phase(i*5);
      if(busy||mod(i+seed,2)===0)terminal(x-6,36,q,i);
      if(busy&&i%2===1&&x<w-55)glow(x,11,q);
      if(busy&&i%2===0){
        box(x+3,34-rise[q],7,2+rise[q],white);box(x+4,34-rise[q],4,1,tint);
      }
    }
    switch(prop){
      case 'wave':case 'graph':case 'code':case 'power':meter(23,10,35,15,p);break;
      case 'train':case 'tower':
        for(let i=0;i<5;i++){
          const h=prop==='tower'?17-4*Math.abs(i-2):10;
          box(26+i*6,30-h,4,2,phase(i)<3?foam:amber);
          if(h>=10)box(26+i*6,34-h,4,1,pick(i));
        }break;
      case 'robot':
        box(36,13,9,3,ink);box(37+beat,14,2,1,lemon);box(41+beat,14,2,1,lemon);
        for(let s of [-1,1]){
          line(40+s*7,20,40+s*12,18-beat,foam);
          line(40+s*12,18-beat,40+s*15,21-2*beat,white);
          box(39+s*15,20-2*beat,3,3,amber);
        }break;
      case 'sail':ripples(24,25,32,p);line(40,11,44+beat,13,red);break;
      case 'fish':bubbles(27,24,p);bubbles(46,27,phase(2));break;
      case 'movie':case 'art':case 'news':
        for(let j=0;j<3;j++){
          let x=24+11*j;
          if(phase(j*2)<2){box(x+1,12,9,14,'fff7a367');box(x,26,11,1,white)}
          else glint(x,12,10,14,phase(j*2));
        }break;
      default:glint(24,10,32,15,p);sparkle(28+4*p,19,p,lemon);
    }
    if(detail){
      switch(detail){
        case 'rail':train(83,18,p);break;
        case 'mix':case 'servers':meter(66,10,35,15,p);break;
        case 'route':case 'circuit':case 'river':
          for(let i=0;i<3;i++){const k=phase(i*2);box(74+k*3,12+i*4+beat,3,2,white)}
          break;
        case 'pixel':
          box(79,15,2,1,amber);box(84,15,2,1,amber);
          for(let j=0;j<5;j++)dot(78+j*2,22+(p+j)%2,foam);
          break;
        case 'wings':case 'crane':shift(72,10,21,15,sway[p],-beat);break;
        case 'sample':bubbles(81,24,p);break;
        case 'trees':blower(86,15,p);break;
        default:glint(66,9,34,17,p);sparkle(72+4*p,15+beat,p);
      }
    }
    if(busy)glint(w-51,9,41,9,phase(3));
  }

  function cabinet(x,q){
    const step=rise[q], y=26;
    switch(prop){
      case 'records':vinyl(x,y,q);break;
      case 'cartridge':case 'toys':case 'robot':
        box(x-4,y-5,9,3,ink);
        for(let i=0;i<2;i++)box(x-4+4*i+step,y-4,2,1,mint);
        box(x-4,y+6,3+q,2,pick(q));break;
      case 'bike':
        for(let s of [-1,1])waterWheel(x+s*8,30,q,4,white);
        box(x-2,28,4,2,amber);break;
      case 'headset':meter(x-5,y-6,11,12,q);break;
      case 'laundry':
        oval(x,y+3,6,6,blue);
        for(let j=0;j<3;j++){
          const a=Math.PI*(q+j*2)/3;
          oval(x+3*Math.sin(a),y+3+3*Math.cos(a),2,2,pick(j));
        }
        waterWheel(x,y+3,q);box(x+3,17,5,2,q%2?mint:amber);break;
      case 'printer':case 'tickets':
        box(x-5,y+2,11,2+step*2,white);
        for(let j=0;j<step;j++)box(x-3,y+3+j*2,7,1,navy);
        box(x-4+q,22,4,1,mint);break;
      case 'clinic':case 'dental':
        box(x-9,y+3,19,7,navy);
        for(let j=0;j<18;j++)dot(x-9+j,y+6+[0,0,-1,-3,3,0][mod(q-j)],mint);
        dot(x+q*3-8,32,white);break;
      case 'train':train(x,y,q);break;
      case 'bottles':case 'incense':case 'jars':
        if(prop==='incense')steam(x+4,21,q);
        else {glint(x-10,15,20,20,q);sparkle(x-7+q*3,20+step,q)}
        break;
      case 'lantern':glow(x-5,23,q,red);glow(x+5,29,mod(q+3),amber);break;
      case 'watch':clock(x,y,q);sparkle(x-6,20,q);break;
      case 'bags':case 'parcel':case 'books':case 'paper':case 'chest':case 'basket':
        if(prop==='books'||prop==='paper'){
          const u=x-8+q*3;
          shift(u,21,3,13,0,-2);box(u,34,3,2,amber);
          glint(x-10,15,20,18,q);
        }else{
          const a=x-10+10*(q%2),v=y-9+11*(q>2?1:0);
          box(a+1,v+2,8,2,white);box(a+1,v+5,7,1,foam);
          box(x-10,36,19,1,alpha(amber,128+step*42));
        }break;
      case 'photo':
        oval(x,y,5,5,navy);waterWheel(x,y,q,4,blue);oval(x,y,2,2,ink);
        if(q===1)glow(x+7,y-5,q,white);else sparkle(x+3,y-2,q);
        break;
      case 'kite':case 'crane':case 'wings':case 'mask':case 'bear':
        shift(x-10,y-9,21,18,sway[q],-step);
        sparkle(x+6,y-6-step,q);break;
      case 'cloth':case 'dress':case 'swatch':case 'surf':
        for(let j=-1;j<=1;j++){
          const u=x+j*7;
          shift(u-2,21,5,12,sway[mod(q+j)],0);
          box(u-2,27+rise[mod(q+j)],5,1,alpha(pick(j),178));
        }break;
      case 'route':case 'circuit':case 'map':case 'tower':
        for(let i=-1;i<=1;i++)box(x-8+3*mod(q+i),y+4*i+sway[q],3,2,pick(i));
        sparkle(x-6+3*q,y+step,q);break;
      case 'fishing':
        bubbles(x-5,35,q);ripples(x-10,35,20,q);break;
      case 'flowers':
        blossom(x-11,14,q,rose);glow(x,21,q,rose);break;
      case 'study':
        terminal(x-1,y+5,q,1);glow(x+7,y-6,q);break;
      default:
        // Brass, polished blades, glasses and ceramics catch a moving highlight.
        glint(x-10,16,21,19,q);
        sparkle(x-7+q*3,19+step,q);
        if(busy)sparkle(x+5,31-step,mod(q+3),lemon);
    }
  }
  function retail(){
    marquee();
    const span=w-48, count=r.width===4?2:3;
    for(let i=0;i<count;i++){
      const a=20+Math.floor((i+.5)*span/count), q=phase(i*2);
      if(busy||i===seed%count)cabinet(a,q);
      if(busy||rise[q]===3)box(a-5,13,11,2,q%2?tint:lemon);
    }
    const a=w-(r.role==='Service'?35:29);
    terminal(w-15,38,p,1);
    // The display behind the till rolls through new entries as receipts print.
    box(a+5,17+(p%3)*3,w-a-10,1,white);
    if(busy){
      const size=2+2*beat;
      box(w-29,36-size,6,size,white);box(w-30,36,8,2,ink);
      for(let j=0;j<beat;j++)box(w-28,35-size+2*j,4,1,navy);
    }
  }
  function dining(){
    marquee();
    const count=Math.floor((w-53)/26), cafe=r.role==='Café';
    wash(21,15,28,20,phase(1));
    // Centre of the pass at x=35. Keep animated cups, steam and garnishes
    // above the worktop so live handoffs and plates remain legible.
    if(prop==='oven'||prop==='grill'||detail==='flame'){
      for(let j=0;j<7;j++){
        const a=25+3*j,h=2+rise[phase(j*5)]*(busy?3:2);
        box(a,32-h,3,h,red);box(a+1,33-h,2,h,amber);dot(a+1,32-h,white);
      }
      box(23,33,19,2,alpha(lemon,110+beat*35));
      if(busy)steam(28,24,p,lemon);
    }else if(['soda','citrus','pearls','snow','ice'].includes(prop)||['ice','pearls','snow'].includes(detail)){
      bubbles(25,31,p);if(busy)bubbles(36,33,phase(4));
      sparkle(33,21,p);glint(22,16,26,19,phase(2));
    }else if(['coffee','tea','records'].includes(prop)){
      steam(25,29,p);if(busy)steam(34,28,phase(2));
      box(25,34-beat,3,1+beat,'bb6743');box(33,31,3,4,light);
      box(23+3*p,27,3,1,white);
    }else if(['noodles','pot','steam'].includes(prop)||['broth','bowl'].includes(detail)){
      steam(26,27,p);steam(37,25,phase(3));
      if(prop==='noodles'){
        line(28,23-beat,40,19-beat,lemon);line(30,24-beat,42,20-beat,white);
        for(let i=0;i<3;i++)line(31+i*2,23-beat,32+i*2+sway[p],28,amber);
      }
    }else{
      glint(21,17,27,19,p);
      sparkle(26+9*(p%3),20+(p>=3?9:0),p);
      if(busy)steam(25,29,phase(2));
    }
    for(let i=0;i<count;i++){
      const x=66+Math.floor(i*(w-85)/(count-1)), q=phase(i*2);
      if(busy||i===seed%count){
        if(prop==='records')vinyl(x,24,q);
        else if(prop==='grill'){
          box(x-4,33,9,2,red);box(x-3,32-rise[q],5,1+rise[q],amber);
          steam(x-2,30,q);
        }else{
          glow(x,20,q,pick(i));
          if(cafe&&prop!=='soda')steam(x-2,31,q);
          else if(prop==='soda')bubbles(x-3,32,q);
          else if(prop==='sushi'){
            const u=x-12+mod(q*4,20);
            box(u,32,6,2,white);box(u+1,30,4,2,red);
          }else steam(x,32,q);
        }
      }
      if(busy&&prop!=='records')box(x-5,35,11,1,alpha(white,89+rise[q]*42));
    }
    box(43,32,5,2,p%2?mint:foam);dot(43+p%4,32,white);
  }
  function bedroom(){
    const home=r.role==='Residential';
    const edge=i=>15+Math.floor((w-15)*i/r.width);
    const beds=edge(r.width-Math.ceil(r.capacity/2));
    const x=home?edge(1):20, span=Math.max(21,beds-x-3), m=(x+beds)>>1;
    // A soft circling pool of light beneath the fixed hanging lamp.
    glow(beds-4,16,p);
    wash(x+2,9,span-4,18,phase(2));
    for(let j=0;j<11;j++)box(beds-6-(j>>1),18+j,5+(j>>1)*2,1,alpha(lemon,27+beat*11-j));
    if(home){
      box(26,26,1,2+beat,foam);box(25+sway[p],29,2,2,blue);
      if(busy)steam(27,30,p);
    }else{
      const k=phase(1);
      shift(14,32,12,8,sway[k],0);
      if(busy)blossom(13,17,k,rose);
    }
    if(['river','palm','bridge','wheel','surf'].includes(prop)||['boat','shore','balcony'].includes(detail))
      ripples(x+2,27,span-5,p);
    if(prop==='wheel'){
      const u=x+(span>>1);
      for(let j=0;j<8;j++){
        const a=j*Math.PI/4+p*Math.PI/24;
        box(u+11*Math.cos(a)-1,19+11*Math.sin(a),3,3,pick(j));
      }
    }else if(prop==='screen'){
      // A warm silhouette passing behind the paper divider.
      box(x+1+Math.floor((span-10)*p/5),9,7,22,'88594952');
      if(busy)glow(m,20,p,lemon);
    }else if(prop==='piano'){
      box(beds-24+p*3,41,2,4,amber);notes(beds-21,31,p);
    }else if(prop==='moon'){
      sparkle(x+6+2*p,15+beat,p);glow(x+span*.7,15,phase(3),foam);
    }else if(prop==='vines'||prop==='palm'){
      blossom(x+1,8,p,prop==='vines'?rose:mint);
      if(prop==='palm')shift(x+span-21,10,15,10,sway[p],0);
    }else if(prop==='pool')pool(beds-28,34,25,p);
    else if(prop==='easel')glint(beds-25,24,21,12,p);
    else glint(x+2,8,span-5,22,p);
    if(detail==='bath'){
      steam(beds-26,32,p);ripples(beds-31,32,27,p);
    }else if(detail==='train')train(m,19,p);
    else if(detail==='tea')steam(m+6,24,p);
    else if(detail==='boat')shift(m-10,11,21,14,sway[p],sway[phase(2)]);
    else if(detail==='canopy'||detail==='drapes')shift(x,8,7,16,sway[p],0);
    else if(detail==='lamps')for(let j=0;j<r.width;j++)glow(25+j*18,11,phase(j));
    else if(detail==='library'||prop==='timber'||prop==='wardrobe')glint(beds-23,18,18,23,p);
    if(busy){
      glint(w-22,10,19,14,phase(4));
      if(detail==='study')terminal(beds-17,36,p,0);
      else if(span>38&&['city','river','moon','arch','bridge','wheel','brick','dunes'].includes(prop))
        terminal(beds-14,38,p,1);
      box(w-22,43,17,2,alpha(lemon,44+beat*32));
    }
  }

  function pool(x,y,a,q){
    const u=x+6+round((a-14)*q/5),v=y+5+sway[q];
    oval(u,v,2,2,ink);oval(u,v,1,1,white);
    if(busy)oval(x+a-8-rise[q],y+3,1,1,red);
  }
  function arcade(x,q){
    const u=x+13, z=rise[q];
    if(prop==='arcade'&&r.originId==='tokyo'){
      const a=u+[-4,-3,0,3,4,0][q],y=20+z*2;
      box(x+5,17,16,11,g.sample(x+6,21));
      line(a,17,a,y,white);line(a,y,a-3,y+3,white);line(a,y,a+3,y+3,white);
      if(q>2)oval(a,y+4,2,2,amber);
    }else if(prop==='pinball'||prop==='capsule'){
      const a=u+Math.round(Math.cos(q*Math.PI/3)*6),y=20+3*z;
      oval(a,y,3,3,tint);oval(a-1,y-1,1,1,white);sparkle(a+3,y-1,q);
    }else if(prop==='booth')sparkle(u+4,21,q,white);
    else{
      for(let i=0;i<3;i++){
        const d=mod(q+i*2);
        line(u-2-d,22+2*d,u-3-d,23+2*d,white);
        line(u+2+d,22+2*d,u+3+d,23+2*d,white);
      }
      box(u-4+sway[q]*2,29,8,4,red);box(u-2+sway[q]*2,29,4,2,foam);
    }
    box(x+4,42,19,2,pick(q));box(x+6+q*2,42,4,2,white);
  }
  function beams(x,y,q,a=2){
    // Widen the pools of light towards the stage, keeping the backboard legible.
    for(let i=0;i<a;i++){
      const lamp=x+32*i, k=mod(q+3*i), dx=wave[k]*5-10;
      for(let j=0;j<20;j++){
        const sz=1+Math.floor(j/4);
        box(lamp-sz+dx*j/20,y+j,2*sz+1,1,alpha(pick(i),65-2*j));
      }
      box(lamp-2,y,5,2,lemon);
      oval(lamp+dx,y+21,7,2,alpha(light,135));
    }
  }
  function leisure(){
    marquee();
    const m=cx+9;
    if(['arcade','race','vr','booth','pinball','capsule'].includes(prop)){
      for(let i=0;i<5;i++){
        const x=20+i*27,q=phase(2*i);
        if(busy||i%2===0)arcade(x,q);
        if(busy)glow(x+12,15,q,tint);
      }
    }else if(['pool','golf','lanes','tennis','board','crafts'].includes(prop)){
      if(prop==='pool'){pool(31,35,47,p);if(busy)pool(95,35,47,phase(4))}
      else for(let j=0;j<3;j++){
        const q=phase(j*2);
        if(!busy&&j!==seed%3)continue;
        if(prop==='golf'||prop==='lanes'){
          const a=42+44*j,x=a+6-q*2,y=47-q*2;
          const radius=prop==='lanes'?3:1;
          oval(x,y,radius,radius,prop==='lanes'?blue:white);dot(x-1,y-1,white);
          if(q===5)sparkle(a-2,34,2,lemon);
          if(prop==='golf')line(a,20,a+8,19+rise[q],red);
        }else{
          const a=44+j*45;
          if(prop==='tennis')oval(a-13+q*5,31-wave[q]*2,2,2,white);
          else if(prop==='board')box(a-14+q*5,35+sway[q],4,3,q%2?white:ink);
          else shift(a-10,15,20,17,sway[q],-rise[q]);
          glow(a,18,q);
        }
      }
      if(busy)beams(38,14,p,4);
    }else if(['lights','dance','laser','rhythm','climbing','yoga'].includes(prop)){
      if(prop==='lights'||prop==='rhythm'||prop==='dance'){
        for(let i=0;i<10;i++){
          const a=24+i*13,q=phase(i);
          for(let j=0;j<3;j++)if(busy||mod(q+j)<2)
            box(a,39+j*4,11,3,alpha(pick(q+j),busy?222:148));
          if(busy||i%2===0)box(a+3,14,3,3+3*wave[q],pick(q));
        }
      }else if(prop==='laser'){
        for(let j=0;j<(busy?6:2);j++){
          const y=18+wave[phase(j)]*6;
          line(21,y,w-4,17+wave[phase(2*j)]*7,pick(j));sparkle(22,y,p,pick(j));
        }
      }else if(prop==='climbing'){
        for(let j=0;j<(busy?7:3);j++){
          const k=phase(j*2);
          box(28+17*j+sway[k]*4,34-4*k,4,3,pick(j));
        }
      }else for(let j=0;j<5;j++)glow(33+26*j,19,phase(j),rose);
      if(busy)beams(37,13,p,4);
    }else if(prop==='planets'||prop==='aquarium'){
      for(let j=0;j<5;j++){
        const x=32+j*27,q=phase(j);
        if(prop==='aquarium'){
          if(busy||j%2===0)bubbles(x-4,34,q);
          if(busy)ripples(x-10,15,21,q);
        }else{
          let a=q*Math.PI/3;
          oval(x+10*Math.cos(a),26+8*Math.sin(a),1,1,foam);
          sparkle(x-6,17,q,lemon);
          if(busy)line(x-8+q*2,31,x+5+q*2,26,alpha(light,172));
        }
      }
    }else if(['metro','dune','lookout','ship','trees','wall','palace','puppet','falcon','sculpture'].includes(prop)){
      if(prop==='metro'||prop==='dune'){
        const d=prop==='dune',x=m-(d?30:54),len=d?60:108;
        for(let a=x+4;a<x+len-8;a+=13)glint(a+1,26,9,7,phase(a));
        for(let a of [x+10,x+len-10])waterWheel(a,43,p,4,light);
        glow(x+len-3,35,p,amber);
      }else if(prop==='lookout'){
        for(let j=0;j<4;j++){
          const a=35+j*33,q=phase(j);
          shift(a-9,28,18,6,sway[q],-rise[q]);sparkle(a-8,30-rise[q],q,foam);
        }
      }else if(prop==='ship'){
        for(let x=46;x<150;x+=42){ripples(x-17,37,35,phase(x));line(x,16,x+6,16+sway[p]*2,red)}
      }else{
        const count=prop==='sculpture'?4:prop==='wall'||prop==='trees'?5:4;
        for(let j=0;j<count;j++){
          const x=count===5?32+j*27:43+j*30,q=phase(j);
          if(prop==='puppet'||prop==='falcon')shift(x-9,17,19,16,sway[q],-rise[q]);
          if(prop==='trees')blossom(x-10,15,q,mint);
          else {glint(x-10,17,19,19,q);sparkle(x+5,19+rise[q],q)}
        }
      }
      if(busy)beams(37,14,p,4);
    }else{
      // Screen and music stages use the same fixed proscenium.
      if(prop==='movie'){
        glint(m-27,16,54,21,p);ripples(m-25,33,48,p);
        for(let j=0;j<4;j++)box(m-23+12*j,19+rise[phase(j)],4,2,lemon);
      }else if(['piano','guitar','karaoke'].includes(prop)){
        notes(m-13,30,p);if(busy)notes(m+10,29,phase(2));
        if(prop==='piano')box(m-10+3*p,30,3,4,amber);
      }else if(prop==='shadow'){
        for(let x=m-17;x<m+22;x+=16)shift(x-6,20,13,16,sway[phase(x)],-beat);
      }else{
        sparkle(m-14,21,p,lemon);sparkle(m+14,21,phase(3));
        if(busy)glow(m,20,p,rose);
      }
      beams(m-16,14,p,2);if(busy){beams(m-44,14,phase(2),1);beams(m+44,14,phase(3),1)}
    }
  }
  function garden(){
    wash(6,7,31,20,phase(4));
    if(prop==='waterfall'||prop==='fountain'){
      for(let j=0;j<(busy?8:4);j++){
        const x=cx-13+j*(busy?4:8),q=phase(j);
        const y=prop==='waterfall'?11:16+round(Math.pow((x-cx)/5,2));
        box(x,y+q*2,2,6,'e7ffffcc');box(x+1,y+q*2+5,1,3,blue);
        box(x-1,40+q%3,4,2,white);
      }
      ripples(cx-27,41,54,p);
      if(busy){bubbles(cx+13,45,p);bubbles(cx-22,46,phase(3))}
    }else if(prop==='lights'||detail==='wave'||detail==='signs'){
      if(detail==='wave'){
        meter(6,7,w-12,busy?36:20,p);
        if(busy)for(let a=12;a<w-12;a+=22)glow(a,45,phase(a),rose);
      }
      else if(detail==='signs'){
        for(let j=0;j<5;j++)glow(18+j*22,24,phase(j),pick(j));
        ripples(10,44,w-20,p);
      }else for(let x=5;x<w-5;x+=6){
        const q=phase(x/6|0);box(x,14,2,6+4*wave[q],pick(q));
        if(busy)box(x,37+q%4*4,5,3,pick(q+1));
      }
    }else if(['glass','wind','steel'].includes(prop)){
      for(let x=26;x<w-10;x+=41){
        const q=phase(x);
        if(prop==='wind')waterWheel(x,18,q,10,white);
        else {glint(x-10,13,21,25,q);sparkle(x+5,21+rise[q],q)}
        if(busy)glow(x,40,q,pick(x));
      }
      if(detail==='chandelier')for(let j=-5;j<=5;j++)sparkle(cx+5*j,22+Math.abs(j)*2,phase(j));
    }else{
      const pale=prop==='sakura'||prop==='peony'?rose:prop==='maple'?amber:mint;
      // Let the foliage sway from its rooted edge. Falling leaves travel down
      // and wrap behind the crowns, away from the visitor aisle.
      for(let x of [22,w-22]){
        const q=phase(x);
        if(!['rock','lantern','cactus'].includes(prop)){
          shift(x-10,10,20,11,sway[q],0);
          if(busy)shift(x-13,20,26,6,sway[mod(q+1)],0);
        }
        blossom(x-11,13,q,pale);
      }
      if(['lantern','vines'].includes(prop)){
        const start=detail==='rows'||detail==='color'?12:14;
        for(let x=start;x<w-10;x+=17){
          let y=14;
          // Lanterns hang at variable heights. Sample the centre to find
          // their warm core rather than placing lights over the doorway.
          while(y<28&&g.sample(x,y).toLowerCase()!=='ffcb67')y++;
          if(y<28)glow(x,y+2,phase(x),red);
          else sparkle(x,16+rise[phase(x)],phase(x),rose);
        }
      }
      if(['pine','bamboo','gate'].includes(prop))ripples(34,40,w-68,p);
      if(detail==='koi'){
        const u=cx-20+p*7;
        oval(u,43+sway[p],4,1,red);dot(u+2,43+sway[p],white);
        line(u-4,43,u-6,43+sway[p]*2,amber);
      }else if(detail==='clock')clock(cx,23,p);
      else if(detail==='lamps')for(let i=9;i<w-7;i+=16)glow(i,34,phase(i));
      else if(detail==='tower')glow(cx,15,p,red);
      else if(detail==='cranes')for(let i=12;i<w-10;i+=17)shift(i-7,14,14,15,sway[phase(i)],0);
      else if(detail==='jars'||detail==='shell')for(let x=19;x<w-13;x+=23)glint(x-7,14,15,18,phase(x));
      else if(detail==='fuji'||detail==='dunes'){
        const a=cx-15+4*p;
        box(a,16,7,2,'fffde0a8');box(a+2,15,3,1,'fffde0bf');
      }
      if(busy)for(let j=0;j<4;j++){
        const q=phase(j*2);
        sparkle(14+Math.floor(j*(w-26)/4)+2*q,38-rise[q],q,lemon);
      }
    }
  }
  switch(r.role){
    case 'Office':return office();
    case 'Shop':case 'Service':return retail();
    case 'Café':case 'Restaurant':return dining();
    case 'Hotel':case 'Residential':return bedroom();
    case 'Leisure':return leisure();
    case 'Decor room':return garden();
    default:throw Error('Missing local motion for '+r.id);
  }
};

