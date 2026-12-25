'use strict';

// Native cutaway layers, in the same coordinates as the interior. All moving
// parts use the supplied frame index so the first frame also works as a still.
const ink = '172034', steel = '4a6379', edge = '91afbd', ice = 'cff3fa',
  brass = 'dc8950', gold = 'ffc353', cream = 'fff4bd';
const wave = [0, 1, 2, 1, 0, -1], swing = [0, 1, 1, 0, -1, -1];
const mix = (a, b, weight) => {
  const left = parseInt(a, 16), right = parseInt(b, 16);
  return [16,8,0].map(shift => Math.round(((left >> shift) & 255) * (1-weight) +
    ((right >> shift) & 255) * weight).toString(16).padStart(2, '0')).join('');
};

// Stencils on the delivery cases and enamel badges on the secure entrances.
// Each row is seven bits, left to right. Keep the signs legible at 1x.
const stencils = {
  bed:    [64,64,92,95,127,65,65],
  house:  [8,28,54,99,62,54,54],
  tower:  [60,36,53,37,53,37,127],
  bag:    [28,20,127,85,65,65,127],
  cup:    [20,10,0,126,69,62,0],
  bowl:   [5,10,20,127,62,28,62],
  reel:   [62,85,65,93,65,85,62],
  note:   [15,9,15,9,57,59,3],
  plant:  [3,39,55,28,8,62,28],
  drop:   [8,8,28,62,111,127,62],
  plus:   [28,28,127,127,127,28,28],
  bolt:   [14,28,56,126,14,28,24],
  shirt:  [51,45,127,62,34,34,62],
  parcel: [62,93,93,127,73,73,127],
  train:  [62,65,93,127,85,62,34],
  game:   [0,62,119,97,53,34,0],
  book:   [0,119,73,73,73,119,8],
  key:    [48,72,79,55,5,0,0],
  star:   [8,8,28,127,28,8,8],
  wave:   [8,8,62,0,127,62,0],
  globe:  [28,42,73,127,73,42,28],
  bell:   [8,62,34,34,34,127,8],
  lens:   [28,63,99,93,93,99,63],
  flower: [28,8,107,54,107,8,28],
  clock:  [62,73,73,79,65,65,62],
  fan:    [12,76,108,28,27,25,24],
  dress:  [34,54,28,28,62,62,127],
  tools:  [34,54,62,28,28,28,28],
  letter: [0,127,99,85,73,65,127],
  moon:   [24,48,98,96,113,62,28],
  car:    [0,62,34,127,93,127,34]
};

function motif(r) {
  const name = r.name.toLowerCase();
  if (r.activity === 'Office') {
    if (/news|publish|translation|language|legal/.test(name)) return 'book';
    if (/air|global|international|logistic|freight/.test(name)) return 'globe';
    if (/game|pixel|animation/.test(name)) return 'game';
    if (/robot|power|energy|security|software/.test(name)) return 'bolt';
    return 'tower';
  }
  if (r.activity === 'Hotel') return /night|moon|dream|sky/.test(name) ? 'moon' : 'bed';
  if (r.activity === 'Household') return r.vacancy === 'Ownership' ? 'key' : 'house';
  if (r.activity === 'Plant') return /water|pressure|leak/.test(name) ? 'drop' :
    /chiller|heat|air|ventilation/.test(name) ? 'fan' : 'bolt';
  if (r.activity === 'Parking') return 'car';
  if (r.id === 'subway') return 'train';
  if (r.id === 'dock') return 'wave';
  if (r.activity === 'Restroom') return 'drop';
  if (r.model === 'Food') return r.role === 'Café' || /café|cafe|coffee|cocoa|gelato|tea|matcha|espresso|juice|dessert/.test(name) ? 'cup' : 'bowl';
  if (/music|piano|record|jazz|karaoke|dance|concert|song|vinyl/.test(name)) return 'note';
  if (/botani|blossom|florist|orchid|flower|rose/.test(name)) return 'flower';
  if (/garden|plant|grove|forest|bonsai|palm|moss|fern|bamboo/.test(name)) return 'plant';
  if (/clinic|dental|medic|health|first aid|therapy/.test(name)) return 'plus';
  if (/print|library|school|education|tutor|reading|book|archive/.test(name)) return 'book';
  if (/photo|camera/.test(name)) return 'lens';
  if (/cinema|film|screen|theatre/.test(name)) return 'reel';
  if (/arcade|game|esports/.test(name)) return 'game';
  if (/clock|watch/.test(name)) return 'clock';
  if (/river|cascade|tank|rain|aqua|water|koi|coral|ocean/.test(name)) return 'drop';
  if (/planet|atlas|map|globe/.test(name)) return 'globe';
  if (/luggage|parcel|supplies/.test(name)) return 'parcel';
  if (/mail|post office/.test(name)) return 'letter';
  if (/fashion|dress/.test(name)) return 'dress';
  if (/clothing|laund|linen/.test(name)) return 'shirt';
  if (r.model === 'Shop') return 'bag';
  if (r.activity === 'Dispatch') return 'tools';
  if (r.activity === 'PublicService' || r.activity === 'ServiceOnly' ||
      r.role === 'Service' || r.activity === 'Circulation') return 'bell';
  return 'star';
}

function stamp(g, x, y, mark, c) {
  for (let j = 0; j < 7; ++j)
    for (let i = 0; i < 7; ++i)
      if (stencils[mark][j] & (64 >> i)) g.box(x+i,y+j,1,1,c);
}

function pointLight(g, x, y, p, color) {
  const alpha = ['25','41','66','37','19','10'][p];
  g.oval(x,y,5,4,color+'12');
  g.oval(x,y,3,2,color+alpha);
  g.box(x-1,y,3,1,color);
  if (p === 1 || p === 2) g.box(x,y-1,1,3,cream);
}

function workLamp(g, x, y, p) {
  g.box(x-3,y-3,7,5,ink);
  g.box(x-2,y-2,5,3,'b64826');
  g.box(x-1,y-3,3,3,brass);
  pointLight(g,x,y-1,p,p===0 || p===5 ? 'ee6927' : 'ffb431');
}

function trestle(g, x, base, span, p) {
  for (const leg of [x+3,x+span-4]) {
    g.box(leg-1,base-10,3,10,ink);
    g.box(leg-3,base-2,7,2,ink);
    g.box(leg,base-5,1,3,edge);
  }
  g.box(x,base-11,span,7,ink);
  for (let i=1;i<span-1;i++)
    for (let j=0;j<4;j++)
      if ((i+j)%7 < 4) g.box(x+i,base-10+j,1,1,j===0 ? cream : gold);
  workLamp(g,x+3,base-13,p);
}

// A two-part block and tackle. The strap and the shadow follow the actual
// height of the case. Its enamel label identifies the fixture being installed.
function hoist(g, x, top, base, p, art) {
  const {paint,bright,mark} = art;
  const y = base-19-[0,4,10,15,12,5][p];
  const pulley = x+swing[p];
  g.box(x-6,top,13,3,ink);
  g.box(x-5,top,11,1,edge);
  g.box(x-4,top+2,9,3,steel);
  g.box(x-3,top+2,6,2,gold);
  for (const i of [-2,2]) {
    g.line(x+i,top+5,pulley+i,y-7,ink);
    g.line(x+i+1,top+5,pulley+i+1,y-7,edge);
  }
  const load = x+2*swing[p];
  g.oval(load,base-1,9,1,ink+'80');
  for (const i of [-7,7]) g.line(pulley,y-8,load+i,y+1,cream);
  g.box(pulley-2,y-9,6,4,ink);
  g.box(pulley-1,y-8,4,2,gold);
  g.box(load-10,y,21,15,ink);
  if (['bowl','cup','bolt','tools','drop','fan'].includes(mark)) {
    // Steel-cased appliances, right angle copper pipes and a vented panel.
    g.box(load-9,y+1,19,12,steel);
    g.box(load-9,y+1,19,1,ice);
    g.box(load-9,y+12,19,1,edge);
    for (let j=0;j<4;j++) g.box(load+4,y+3+j*2,4,1,ink);
    for (const i of [-7,6]) {
      g.box(load+i,y-2,3,4,brass);
      g.box(load+i,y-2,1,3,cream);
      g.box(load+i-1,y-2,4,1,gold);
    }
  } else if (['bed','key','house','shirt','dress'].includes(mark)) {
    // Quilted pad, folded corners and two straps around the furniture.
    g.box(load-9,y+1,19,12,bright);
    g.box(load-9,y+8,19,5,art.rim);
    g.line(load-9,y+2,load-5,y+6,art.rim);
    g.line(load+9,y+2,load+6,y+5,art.rim);
    for (const i of [-8,6]) {
      g.box(load+i,y+1,2,12,paint);
      g.box(load+i,y+10,2,2,cream);
    }
  } else {
    g.box(load-9,y+1,19,12,'9a5c3c');
    for (let i=0;i<3;i++) {
      g.box(load-9,y+1+4*i,16,3,'d89055');
      g.box(load-9,y+1+4*i,16,1,'f3bd7a');
    }
    for (const i of [-8,6]) {
      g.box(load+i,y+1,2,12,steel);
      g.box(load+i,y+1,1,12,edge);
      g.box(load+i,y+11,1,1,cream);
    }
  }
  const label=load+(['bowl','cup','bolt','tools','drop','fan'].includes(mark) ? -3:0);
  g.box(label-5,y+2,10,10,ink);
  g.box(label-4,y+3,8,8,paint);
  stamp(g,label-4,y+3,mark,bright);
  g.box(load-9,y+13,18,1,brass);
}

function flash(g, x, y, p) {
  const power = [1,3,2,1,2,1][p];
  g.oval(x,y,power*3,power*2,'79edff40');
  g.box(x-power-1,y,power*2+3,1,'affeef');
  g.box(x,y-power,1,power*2+1,'ffffff');
  for (let i=0; i<5; ++i) {
    const age = (p+2*i)%6, dx = [1,2,1,-1,2][i], dy = [-2,-1,0,2,1][i];
    const px=x+dx*(age+1), py=y+dy*age+Math.floor(age*age/4);
    g.line(px,py,px+Math.sign(dx),py+Math.sign(dy+age/3),age>3 ? 'ff8736' : 'ffe688');
  }
}

// A crouching fitter bracing the tool with both hands. Feet and the supply
// cable stay on the floor while shoulders, visor and drill follow the seam.
function fitter(g, x, base, p, art) {
  const shoulder = base-15+wave[p], tip=base-18+[0,-2,-1,1,3,2][p];
  g.oval(x+2,base-1,12,2,'161c3090');
  g.line(x+3,base-10,x+11,base-1,ink);
  g.line(x+11,base-1,x+15,base-4,ink);
  for (const dx of [-5,3]) {
    g.box(x+dx,base-9,5,8,ink);
    g.box(x+dx+1,base-8,3,4,steel);
    g.box(x+dx,base-4,4,1,gold);
    g.box(x+dx,base-2,7,2,ink);
  }
  g.box(x-5,shoulder-1,11,base-5-shoulder,ink);
  g.box(x-4,shoulder,9,base-7-shoulder,art.jacket);
  g.box(x-2,shoulder,2,6,cream);
  g.box(x-4,base-9,9,1,gold);
  g.box(x-4,shoulder-10,10,10,ink);
  g.box(x-3,shoulder-6,9,5,'b96e4b');
  g.box(x-2,shoulder-6,10,6,ink);
  g.box(x,shoulder-5,7,3,art.paint);
  g.box(x+4,shoulder-5,3,2,ice);
  g.box(x-4,shoulder-11,10,5,'bd6129');
  g.box(x-3,shoulder-12,8,5,art.helmet);
  g.box(x,shoulder-12,2,4,cream);
  g.box(x-5,shoulder-8,13,2,art.helmet);
  g.box(x-4,shoulder-8,11,1,cream);
  for (let i=0; i<4; i++) g.line(x-2,shoulder+2+i,x+9,tip+2+i,i===0 ? edge : i===3 ? ink : steel);
  g.box(x+5,tip-2,8,5,ink);
  g.box(x+6,tip-1,5,2,gold);
  g.box(x+12,tip,4,1,ice);
  g.box(x+8,tip+2,4,3,'eea864');
  flash(g,x+16,tip,p);
}

// Existing service, venue, utility, large office and small decor sheets already
// carry platforms, tradespeople or a central FITTING OUT board. Only rig the
// outside edges on these sheets. Keep the crew and lettering unobstructed.
function construction(g, r, art) {
  const {w,h} = g, {p,seed} = art;
  const base=h-4;
  const builtIn = art.small || r.utility || r.id.startsWith('office-') ||
    ['Leisure','Dispatch','PublicService'].includes(r.activity);
  if (!builtIn) {
    g.box(1,2,w-2,h-4,'152e48a0');
    const posts = Math.max(1,Math.round((w-10)/(43+seed%9)));
    const span = (w-10)/posts;
    for (let i=0;i<=posts;i++) {
      const x=4+Math.round(i*span);
      if (i<posts) {
        const x2=4+Math.round((i+1)*span);
        for(let top=7;top<base-9;top+=44) {
          const end=Math.min(base-2,top+43);
          g.line(x,top,x2,end,steel);
          g.line(x,end,x2,top,edge);
          g.line(x,end-1,x2,top-1,ink);
          if (top>7) g.box(x,top-1,x2-x,3,steel);
        }
      }
      g.box(x-1,4,4,base-4,ink);
      g.box(x,4,2,base-4,edge);
      for (let y=6;y<base-2;y+=21) {
        g.box(x-2,y,6,3,steel);
        g.box(x-1,y,3,1,cream);
      }
    }
    g.box(2,3,w-4,4,ink);
    g.box(3,4,w-6,1,edge);
    g.box(2,base-2,w-4,3,ink);
    g.box(3,base-2,w-6,1,brass);
  }
  if (w<49) {
    g.box(3,10,9,2,art.paint);
    g.box(3,10,7,1,art.bright);
    workLamp(g,7,8,p);
    flash(g,11,28+wave[p],p);
    if (!builtIn) trestle(g,3,base,18,p);
    return;
  }
  if (builtIn && w<108) {
    g.box(w-16,12,12,3,art.paint);
    g.box(w-14,12,9,1,art.bright);
    workLamp(g,w-10,10,p);
    flash(g,12,base-17+wave[p],p);
    return;
  }
  const right = !!(seed&16);
  const inset = Math.min(20,14+(seed>>>17)%7);
  const crane = right ? w-inset-1 : inset;
  hoist(g,crane,5,base,p,art);
  if (!builtIn) {
    const x = w<78 ? 13 : right ? 19 : w-36;
    if (w>=78) {
      g.box(x+15,11,4,base-11,ink);
      g.box(x+16,12,1,base-12,edge);
      fitter(g,x,base,(p+2)%6,art);
    }
    if (w>=98) {
      const span=Math.min(48,w-80);
      trestle(g,Math.round((w-span)/2)+(right ? 5 : -5),base,span,p);
    } else workLamp(g,right ? 7 : w-8,10,p);
  } else {
    const x=right ? 12 : w-21;
    workLamp(g,x,base-14,p);
    flash(g,x,base-33+wave[p],p);
  }
  if (h>65) {
    // Narrow, moving maintenance cradle hanging from the other end of the rail.
    const x=right ? 13 : w-39;
    const y=20+[0,4,11,17,14,6][p];
    for (const dx of [0,22]) {
      g.box(x+dx,4,2,y+5,ink);
      g.box(x+dx,4,1,y+5,edge);
    }
    g.box(x-2,y+5,28,5,ink);
    g.box(x-1,y+5,26,2,brass);
    g.box(x,y-6,23,2,edge);
    workLamp(g,x+4,y-8,p);
    flash(g,x+15,y+2,p);
  }
}

// Diffuse shafts of light falling across the clear room, with dust at different
// distances. The letting board is drawn later, around the center of the glass.
function sunlight(g, x, top, size, p, art) {
  const lean = swing[p], len=34+art.seed%8;
  for (let j=0; j<len; ++j) {
    const px=x-Math.floor(j*(8+lean)/len);
    g.box(px,top+j,size+Math.floor(j/9),1,art.bright+(j<16?'27':'19'));
    g.box(px+2,top+j,1,1,'fff8dc3c');
    g.box(px+size+4,top+j,2,1,'fff7db1f');
  }
  for (let i=0;i<5;i++) {
    const phase=(p+2*i)%6;
    const u=x+(art.seed%(size+1)+7*i)%size-3+swing[phase];
    const v=top+6+6*i-wave[(p+i)%6];
    g.box(u,v,1,1,phase===0?'ffffff':cream+'bb');
    if (phase===0) {
      g.box(u-1,v,3,1,cream+'aa');
      g.box(u,v-1,1,3,cream+'aa');
    }
  }
}

// The sheer is fixed on the rail and tieback. A passing draft lifts the free
// hem on the inside first. Leave the existing door and hardware visible.
function sheer(g,x,top,p,art,reverse) {
  const step = reverse?-1:1;
  for (let i=0;i<9;i++) {
    const length = 32 + Math.floor(i/3) + wave[(p+Math.floor(i/4))%6];
    for (let j=0;j<length;j++) {
      const shift = j<21 ? Math.round(i*(1-j/40)) :
        Math.round(i/2 + (j-21)*(i+1)*(5+wave[p])/100);
      const px=x+step*shift;
      const c = i%4===0 ? 'fff5d5c9' : i%4===3 ? art.paint+'9b' : art.bright+'9b';
      g.box(px,top+j,1,1,j===length-2 ? cream : c);
    }
  }
  g.box(reverse ? x-5:x,top+21,6,2,brass);
  g.box(reverse ? x-5:x,top+21,6,1,gold);
  g.box(reverse ? x-11:x-1,top-2,13,2,ink);
  g.box(reverse ? x-10:x,top-2,11,1,art.bright);
}

function brochure(g,x,base,p,art) {
  // An upturned page on the stack of plans. No workstations or people are
  // introduced into a vacant office.
  g.oval(x+8,base,12,1,ink+'72');
  g.box(x-1,base-6,19,7,ink);
  g.box(x,base-4,17,3,'b47142');
  g.box(x+3,base-3,6,1,cream);
  g.box(x+12,base-4,2,3,art.paint);
  g.box(x,base-7,14,3,art.bright);
  g.box(x,base-5,15,1,edge);
  const bend=[0,1,3,5,4,1][p];
  for (let i=0;i<13;i++) {
    const lift=Math.round(bend*(i/13)**2);
    g.box(x+1+i,base-8-lift,1,2,i===11 || i===2 ? art.paint : 'fff5d5');
  }
}

function towels(g,x,base,p,art) {
  g.oval(x+4,base,8,1,ink+'80');
  for (let i=0;i<2;i++) {
    const left=x+i, top=base-4-4*i;
    g.box(left-1,top-1,13-2*i,5,ink);
    g.box(left,top,11-2*i,3,i===0 ? art.bright : 'fff9df');
    g.box(left,top+2,9-2*i,1,i===0 ? art.paint : edge);
    g.box(left+2,top,1,2,brass);
  }
  const shine=[0,1,2,2,1,0][p];
  g.box(x+1+2*p-shine,base-9,1+shine*2,1,cream);
  g.box(x+1+2*p,base-9-shine,1,1+shine*2,'ffffff');
}

function vacant(g,r,art) {
  const {w,h} = g, {p,seed}=art;
  const hotel=r.vacancy==='HotelInventory';
  const office=r.activity==='Office';
  const base=h-5;
  for (let level=0;level<r.height;level++) {
    const top=level*64+9;
    const span=Math.min(23,Math.max(7,Math.floor(w/10)));
    const count=Math.max(1,Math.floor(w/96));
    for (let i=0;i<count;i++) {
      const x=Math.round((i+0.35+(seed%13)/70)*w/count)-Math.floor(span/2);
      sunlight(g,x,top,span,(p+i+level)%6,art);
    }
    if (office) {
      // Lowered side blinds and weighted, gently swinging pull cords. Full
      // width of the glass in the middle stays clear for the letting board.
      const width=18+seed%11;
      const x=w-width-5;
      for (let j=0;j<5;j++) {
        g.box(x,top+3*j,width,2,art.paint+'d0');
        g.box(x,top+3*j,width,1,art.bright+'b0');
      }
      const cord=x+2+swing[p]*2;
      g.line(x+2,top,x+2,top+13,ink);
      g.line(x+2,top+13,cord,top+30,cream);
      g.box(cord-1,top+29,3,5,ink);
      g.box(cord,top+29,1,4,gold);
    } else {
      const left = w<51 ? 3 : hotel || r.role ? 19 : 6;
      sheer(g,left,top+2,p,art,false);
      if (w>78) sheer(g,w-(hotel?27:6),top+2,(p+2)%6,art,true);
    }
  }
  if (office) brochure(g,12+seed%8,base,p,art);
  else if (hotel) towels(g,w<51 ? 5 : w-22,base,p,art);
  else if (w>=78) {
    // The prospective tenant's key and a small tag hanging from the jamb.
    const x=8, y=base-14;
    g.box(x-3,y-3,7,5,ink);
    g.box(x-2,y-2,5,3,brass);
    g.box(x-1,y-2,2,2,cream);
    g.line(x,y,x+swing[p],y+5,gold);
    g.box(x-2+swing[p],y+4,6,6,art.paint);
    g.box(x-1+swing[p],y+5,4,3,art.bright);
    g.box(x+swing[p],y+5,2,1,ink);
  }
}

// Broad reflected strips and a shorter trailing highlight. The source of
// light is off screen. Repeat it with a stagger across long stretches of glass.
function reflection(g,left,top,width,height,p,art,slats) {
  const lanes=Math.max(1,Math.round(width/78));
  const span=Math.floor(width/lanes);
  const broad=Math.max(3,Math.floor(span/7));
  for(let i=0;i<lanes;i++){
    const phase=(i+p)%6;
    const center=left+i*span+Math.floor(span*(phase+0.5)/6);
    const strength=['13','20','32','2e','20','11'][phase];
    for(let j=0;j<height;j++) {
      const x=center+Math.floor((height/2-j)*.46);
      const glint=slats && (j+2)%5===0;
      const y=top+j;
      const l=Math.max(left,x), r=Math.min(x+broad,left+width);
      if(r>l)g.box(l,y,r-l,1,art.bright+(glint?'55':strength));
      if(x-4>=left && x-3<left+width) g.box(x-4,y,2,1,ice+(glint?'83':strength));
      if(glint && x+5<left+width && x>=left) g.box(x,y,5,1,ice+'50');
    }
  }
}

function badge(g,x,y,p,art){
  g.box(x+1,y+1,15,15,ink+'95');
  g.box(x,y,15,15,ink);
  g.box(x+1,y+1,13,13,art.rim);
  g.box(x+2,y+2,11,11,art.paint);
  g.box(x+1,y+1,13,1,art.bright);
  stamp(g,x+4,y+4,art.mark,art.bright);
  g.box(x+2+p*2,y+1,2,1,'f6fcff');
  g.box(x+12-p*2,y+13,2,1,'9ed2db');
}

function blinds(g,left,top,width,height,art,privateRoom) {
  const spacing=privateRoom?4:5;
  const count= Math.max(1,Math.round(width/(privateRoom?39:28)));
  g.box(left,top,width,height,ink+(privateRoom?'3c':'68'));
  g.box(left,top,width,3,ink);
  g.box(left+1,top,width-2,1,art.rim);
  const depth=privateRoom ? 11+art.seed%7 : height-2;
  for(let j=3;j<depth;j+=spacing) {
    g.box(left,top+j,width,spacing-1,art.paint+(privateRoom?'bd':'82'));
    g.box(left,top+j,width,1,art.rim+'bf');
    g.box(left,top+j+spacing-1,width,1,ink+'ac');
  }
  for(let i=0;i<=count;i++) {
    const x=left+Math.round((width-2)*i/count);
    g.box(x,top,2,depth,ink+'c9');
    g.box(x,top+1,1,depth-1,edge+'8f');
    if (privateRoom)g.box(x,top+depth,1,height-depth,steel+'9f');
  }
  g.box(left,top+depth-1,width,2,ink);
  g.box(left+1,top+depth-1,width-2,1,art.rim);
  if(!privateRoom){
    const mid=left+Math.floor(width/2);
    g.box(mid-7,top+height-5,15,4,ink);
    g.box(mid-6,top+height-4,13,1,edge);
  }
}

function closed(g,r,art) {
  const {w,h}=g, {p,seed}=art;
  const existingGate=!r.role && (['Counter','Dispatch','PublicService','Leisure','Parking'].includes(r.activity) ||
    ['cinema','event-hall','dock'].includes(r.id));
  const privateRoom=['Household','Hotel','Office'].includes(r.activity);
  const tallWindows=r.activity==='Office' || r.activity==='Household' || r.activity==='Hotel';
  const floors=tallWindows ? r.height : 1;
  const customFront=!existingGate && !art.small && r.id!=='subway' && r.activity!=='Plant';
  const top=h-43;
  // The original gates, night platform, dark cinema and small decor shutters
  // already supply metalwork. Reflections sit on their finished surfaces.
  for(let level=0;level<floors;level++) {
    const y=top-level*64;
    if(customFront) blinds(g,3,y-2,w-6,41,art,privateRoom);
    reflection(g,3,y,w-6,38,(p+level)%6,art,!privateRoom);
  }
  if(h>60 && !tallWindows && r.id!=='multiplex-cinema') {
    const count=Math.max(2,Math.floor(w/110));
    for (let i=0;i<count;i++) {
      const x=Math.round((i+.5)*w/count);
      g.box(x-5,6,11,4,ink);
      g.box(x-4,9,9,1,art.rim);
      pointLight(g,x,9,(p+i)%6,art.bright);
    }
  }
  if(w<49) {
    g.box(4,top-2,w-8,3,art.paint);
    g.box(4,top-2,w-8,1,art.rim);
    pointLight(g,Math.floor(w/2),top,p,art.bright);
    return;
  }
  if (r.id!=='multiplex-cinema') {
    const x=existingGate ? 7 : w-22;
    badge(g,x,h-32,p,art);
  }
  // A dim standby light on the jamb. Do not cover the center lock on the
  // standard shops, or the left-hand lock on the regional interiors.
  const x = w-10-seed%5;
  g.box(x-5,top,11,5,ink);
  g.box(x-4,top,9,1,art.rim);
  pointLight(g,x,top+2,p,'ff7558');
}

module.exports = function drawStates(g,r,state,t) {
  const seed = r.seed >>> 0;
  // Pick up woodwork and enamel from the actual interior so two shops in
  // the same category keep their own colors even with the lights down.
  const fixture = g.sample(2+seed%(g.w-4),g.h-9-((seed>>>8)%23));
  const enamel = mix(r.accent,fixture,.28+((seed>>>12)%13)*.02);
  const art = {
    seed, p:(t+seed%6)%6, mark:motif(r),
    jacket:['e0662b','e39132','71a844','d84f2f'][(seed>>>13)%4],
    helmet:[gold,'fff0cb','f68c32'][(seed>>>9)%3],
    paint:mix(enamel,ink,.55), rim:mix(enamel,edge,.49),
    bright:mix(r.light || ice,fixture,.12),
    small:r.model==='Public' && r.activity==='Audience' && r.width<=2
  };
  if (state==='construction') construction(g,r,art);
  else if (state==='vacant') vacant(g,r,art);
  else if (state==='closed') closed(g,r,art);
  else throw Error('Unsupported cutaway state '+state);
};
