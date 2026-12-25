// Run node tools/draw-local-rooms.cjs in the repository root. No external dependencies.
// Draw the interiors at their native scale. Actor, assembly and lighting layers live
// in TowerCanvas, so a replacement sprite works with real visitors and opening hours.
'use strict';
const fs = require('node:fs');
const {deflateSync, crc32} = require('node:zlib');
const rooms = require('../Data/local-rooms.json');
const root = 'Assets/Rooms/';
const ink='1b2234', dark='303147', cream='fff6ce', glow='ffcb67', white='fffcf0',
      wood='85493c', oak='cd8c56', tea='446958', mint='81bb65', leaf='b7df73',
      sea='419fb2', ice='9ce5df', red='ed5357', pink='ffadc6', lilac='aa8ade';

function int32(n) { const b=Buffer.alloc(4); b.writeUInt32BE(n); return b; }
function chunk(type, data) {
  const b=Buffer.concat([Buffer.from(type),data]);
  return Buffer.concat([int32(data.length), b, int32(crc32(b))]);
}
function blend(a, b, t) {
  const v=parseInt(a,16), u=parseInt(b,16);
  return [16,8,0].map(i=>Math.round(((v>>i)&255)*(1-t)+((u>>i)&255)*t).toString(16).padStart(2,'0')).join('');
}
const glyphs = {
  A:'25755', B:'65656', C:'74447', D:'65556', E:'74647', F:'74644', G:'74557', H:'55755',
  I:'72227', J:'71152', K:'55655', L:'44447', M:'57755', N:'57775', O:'25552', P:'65644',
  Q:'25573', R:'65655', S:'74217', T:'72222', U:'55557', V:'55552', W:'55775', X:'55255',
  Y:'55222', Z:'71247', '-':'00700', '.':'00002', '&':'25257', '/':'11244', 0:'75557', 1:'26227',
  2:'71747', 3:'71717', 4:'55711', 5:'74717', 6:'74757', 7:'71122', 8:'75757', 9:'75711'
};
function raster(w,h) {
  const data = Buffer.alloc((w*3+1)*h), colors=new Map();
  function box(x,y,a,b,color) {
    if (!color || color.length!==6) throw Error('Bad color '+color);
    if (!colors.has(color)) colors.set(color,Buffer.from(color,'hex'));
    x=Math.round(x); y=Math.round(y);
    const l=Math.max(0,x), r=Math.min(w, x+Math.round(a));
    if(r<=l) return;
    for(let i=Math.max(0,y); i<Math.min(h,y+Math.round(b)); i++){
      const row=i*(w*3+1)+1;
      data.fill(colors.get(color), row+l*3, row+r*3);
    }
  }
  function line(x,y,x2,y2,c) {
    const n=Math.max(Math.abs(x2-x),Math.abs(y2-y),1);
    for(let i=0;i<=n;i++)box(x+(x2-x)*i/n,y+(y2-y)*i/n,1,1,c);
  }
  function oval(x,y,rx,ry,c) {
    for(let j=-ry;j<=ry;j++){
      const r=Math.round(rx*Math.sqrt(1-j*j/(ry*ry+.25)));
      box(x-r,y+j,2*r+1,1,c);
    }
  }
  function text(label,x,y,c,size=1) {
    for(const letter of label.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toUpperCase()){
      const code=glyphs[letter]||'00000';
      for(let j=0;j<5;j++)for(let i=0;i<3;i++)if(code[j]&(4>>i))
        box(x+i*size,y+j*size,size,size,c);
      x+=4*size;
    }
  }
  function paste(source,x,y,scale) {
    for(let j=0;j<source.h;j++)for(let i=0;i<source.w;i++) {
      const k=(source.w*3+1)*j+i*3+1;
      box(x+i*scale,y+j*scale,scale,scale,source.data.toString('hex',k,k+3));
    }
  }
  function png() {
    return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
      chunk('IHDR',Buffer.concat([int32(w),int32(h),Buffer.from([8,2,0,0,0])])),
      chunk('IDAT',deflateSync(data,{level:9})),chunk('IEND',Buffer.alloc(0))]);
  }
  return {w,h,data,box,line,oval,text,paste,png};
}

// Each pair is tied to the two designs of a role in the specified city.
// Palettes set the woodwork, accent, plaster and sky. Each scene also has a
// dedicated display, stage prop, wall treatment or planting plan.
const schemes = {
  peach:'b85050 ffac95 f3d9ba 7fcdb7', pine:'205841 8bdb99 b3c9b1 4d97a0',
  orchid:'75468c f2a9f6 dab4cf 9085d4',
  red:'a73239 ff8560 f1c782 7994b6', coral:'c1524d ffa876 f2d29a 62b6bf',
  jade:'206f5b 76d695 f3dca1 67bec8', tea:'617832 c6de6a dfcc90 87c5ad',
  rose:'b74469 ffaac8 fcd8b7 84bfd1', sky:'357eb5 94e4ee d4e6d9 6196c4',
  night:'272c63 70eef2 384b75 2d407c', wine:'652240 e96b78 be8165 635485',
  navy:'27406a 80c7ef cec1aa 79a4c7', salt:'217585 a2ebda c4ded2 4895b3',
  plum:'613963 d499ed e1b2b5 7e88b9', gold:'86512a ffca59 e7bd80 b98874',
  amber:'b74d24 ffc253 f5c27c 819baa', sand:'a26e47 ffdf93 ecd6a3 71bbcc',
  noir:'433450 ffb15d 765466 47446c', azur:'313e8a 7ca5fe b9bdd8 2984ac',
  violet:'592184 ee82f2 4e397f 40377b', neon:'8a205e ff5fa0 334779 3b3688'
};
const plans = {
  tokyo:[
    'sky CEL art','night LAB robot', 'red PAPER books','azur INDIGO cloth',
    'tea MATCHA tea','rose SANDO cake', 'wine RAMEN noodles','jade SUSHI sushi',
    'neon CRANE arcade','night LIGHTS lights', 'amber PARCEL parcel','sky VISION clinic',
    'tea TATAMI screen','navy MOON moon', 'salt SUMIDA city','sand KOENJI timber',
    'rose SAKURA sakura','amber MAPLE maple'],
  osaka:[
    'amber TEST pans','navy CARGO boxes', 'navy SAKAI knives','rose CANDY candy',
    'noir KISSATEN records','jade MELON soda', 'amber TAKOYAKI grill','red UMEDA grill',
    'coral COMEDY comedy','sky TENPIN lanes', 'wine LUGGAGE bags','red FESTIVAL map',
    'rose FERRIS wheel','night CANAL river', 'sky CANAL river','gold SAKAI timber',
    'wine LANTERN lantern','plum WISTERIA vines'],
  seoul:[
    'violet SOUND wave','night GAMES robot', 'neon VINYL records','rose BEAUTY bottles',
    'sky CLOUD cake','sand SALT bakery', 'red MAPO grill','amber JONGNO pot',
    'violet SING karaoke','night ARENA arcade', 'plum PORTRAIT photo','salt WASH laundry',
    'jade HANOK screen','plum NAMSAN city', 'sky HAN river','rose YEONNAM wardrobe',
    'jade PINE pine','tea BAMBOO bamboo'],
  dubai:[
    'sky YACHT sail','sand DESIGN tower', 'plum OUD bottles','gold GOLD pearls',
    'amber SAFFRON coffee','tea PISTACHIO cake', 'red EMBER oven','gold SPICE pot',
    'night ORBIT planets','amber RACE race', 'gold BAGGAGE bags','navy MARINA map',
    'gold DUNE dunes','night STARS moon', 'salt MARINA river','sand PALM palm',
    'sand DESERT rock','jade CACTUS cactus'],
  'abu-dhabi':[
    'wine ART art','jade POWER power', 'coral WEAVER cloth','salt PEARLS pearls',
    'tea DATE tea','sand CARDAMOM coffee', 'salt PEARL grill','coral CORAL fish',
    'sand SALON sculpture','navy FALCON planets', 'navy LANGUAGE books','gold SCRIPT books',
    'sand PEARL arch','jade OASIS palm', 'sky COAST river','gold STONE arch',
    'tea PALMS palm','sky MOSAIC fountain'],
  shanghai:[
    'rose STUDIO art','salt PORT boxes', 'wine SILK cloth','jade JADE jars',
    'amber BLOOM cake','jade JASMINE tea', 'coral DUMPLING steam','red CLAYPOT pot',
    'night EXPO sculpture','plum DANCE lights', 'azur PRINT printer','coral PARCEL parcel',
    'noir DECO arch','night RIVER city', 'sky PUDONG river','wine PIANO piano',
    'jade MOON gate','rose PLUM sakura'],
  'hong-kong':[
    'noir FILM movie','navy RISK graph', 'tea TEA jars','sky MODELS toys',
    'gold MILK tea','amber TART bakery', 'red DIM SUM steam','wine NOODLES noodles',
    'red CINEMA movie','jade SNOOKER pool', 'plum TAILOR cloth','night PHOTO photo',
    'salt HARBOUR river','azur PODS moon', 'gold LOFT city','tea FOLD timber',
    'red LANTERNS lantern','sky ORIOLE glass'],
  beijing:[
    'gold INK art','red RAIL train', 'sky KITES kite','red LANTERN lantern',
    'jade TEA tea','red HAWTHORN candy', 'wine DUCK oven','amber COPPER pot',
    'gold SHADOW shadow','red OPERA opera', 'azur LANGUAGE books','jade CYCLE bike',
    'red GATE screen','sky WINTER moon', 'wine COURT timber','azur TILE screen',
    'rose PEONY peony','gold LION lion'],
  'new-york':[
    'amber PRESS news','night TRADE graph', 'red NEWS books','plum RECORDS records',
    'gold BAGELS bakery','rose CHEESECAKE cake', 'red SLICES oven','jade DELI deli',
    'sky SKYLINE lookout','jade PIANO piano', 'amber COURIER bike','night LAUNDRY laundry',
    'navy MIDTOWN city','gold BROADWAY arch', 'coral BRICK brick','sky CHELSEA easel',
    'night IRON steel','amber PARK maple'],
  'las-vegas':[
    'neon MARQUEE movie','violet STRIP wave', 'neon BOOTS boots','plum COSTUME dress',
    'rose CHROME soda','neon DONUT bakery', 'wine VELVET grill','gold BUFFET deli',
    'neon REVUE opera','night GOLF golf', 'red TICKETS tickets','rose WEDDING flowers',
    'wine VELVET city','rose FLAMINGO palm', 'neon NEON city','violet POOL pool',
    'violet NEON glass','neon MIRROR lights'],
  'san-francisco':[
    'navy APPS code','sky SURVEY sail', 'jade CYCLES bike','rose FLOWERS flowers',
    'sand STEAM bakery','sky DRIP coffee', 'navy WHARF pot','coral TACOS grill',
    'azur SCIENCE planets','salt WHARF ship', 'red REPAIR bike','jade VET clinic',
    'sky BAY river','coral SUNSET bridge', 'plum PAINT city','navy MUSIC piano',
    'tea REDWOOD forest','jade CACTUS cactus'],
  chicago:[
    'sky DRAFT tower','jade TRADE graph', 'navy JAZZ records','red BASEBALL balls',
    'salt COFFEE coffee','gold COCOA soda', 'red DEEP DISH oven','amber DOGS grill',
    'noir JAZZ piano','violet RINK lanes', 'azur CHECK-IN tickets','gold SHOES boots',
    'sky LAKE river','coral STOCKYARD brick', 'sand PRAIRIE city','red HEARTH brick',
    'sky STEEL steel','salt WIND wind'],
  hawaii:[
    'salt REEF fish','coral RESORT sail', 'sky SURF surf','rose LEI flowers',
    'sky ICE soda','gold KONA coffee', 'jade POKE fish','tea BANANA grill',
    'sky REEF aquarium','sand STRINGS guitar', 'amber BEACH surf','salt DIVE bags',
    'salt LANAI palm','plum ORCHID vines', 'tea VERANDA palm','coral SURF surf',
    'salt FALLS waterfall','wine LAVA rock']
};
const roles=['Office','Shop','Café','Restaurant','Leisure','Service','Hotel','Residential','Decor room'];

// New additions are keyed by room name, independent of rank and display order.
// The first two tokens are the palette and marquee. A scene may add a motif to
// a base layout, e.g. a model ship framed by a marina window.
const expansion = {
  // Offices
  "Kansai Translation": "amber BOOKS books translation",
  "Namba Theatre Agency": "wine CAST movie playbill",
  "Osaka Canal Survey": "salt SURVEY sail bridge",
  "Pixel Craft Bureau": "azur PIXEL art pixel",
  "Tokyo Rail Dispatch": "navy RAIL train rail",
  "Origami Packaging": "rose FOLD art crane",
  "Skincare Research": "peach GLOW bottles sample",
  "Circuit Layout Office": "pine CIRCUIT power circuit",
  "Cloud Security Lab": "night CLOUD code servers",
  "Han River Flood Desk": "sky GAUGE graph river",
  "Korean Drama Bureau": "orchid DRAMA movie playbill",
  "Seoul Transit Maps": "neon TRANSIT code route",
  "Seoul Textile Studio": "jade TEXTILE cloth swatch",
  "Webtoon Workshop": "coral COMICS art comic",
  "Capital Heritage Desk": "sand HISTORY tower palace",
  "Mangrove Survey Lab": "pine COAST fish trees",
  "Desert Tram Planning": "amber TRAM train rail",
  "Falcon Aviation Tech": "sky WINGS sail wings",
  "Skyline Visuals": "violet RENDER tower blueprint",
  "Prism Interior Design": "plum PRISM art swatch",
  "Forbidden City Survey": "red PALACE tower palace",
  "Kowloon Ferry Control": "salt FERRY sail river",
  "Mandarin Media Lab": "noir SOUND wave mix",
  "Silk Pattern Studio": "jade SILK cloth swatch",
  // Shops
  "Osaka Festival Masks": "red MASKS mask",
  "Paper Crane Gifts": "rose CRANES crane",
  "Kintsugi Gallery": "noir REPAIR jar",
  "Knife Roll Leather": "gold LEATHER bags",
  "Retro Cartridge Shop": "violet RETRO cartridge",
  "Tokyo Train Models": "navy TOKYO train",
  "Hanji Paper House": "amber HANJI paper",
  "Seoul Frame Shop": "sky FRAMES glasses",
  "Seoul Palace Gifts": "jade PALACE palace",
  "Celadon Workshop": "pine CELADON jar",
  "Han River Anglers": "salt TACKLE fishing",
  "Little Seoul Toys": "peach TOYS bear",
  "Screen & Sound": "night SOUND headset",
  "Streetwear Loft": "coral STREET dress",
  "Amber Incense House": "gold AMBER incense",
  "Island Falconry Shop": "sand FALCON wings",
  "Dubai Dune Outfitters": "amber DUNE helmet",
  "Palm Basket Shop": "tea BASKET basket",
  "Spice Souk": "red SPICE spices",
  "Silk Veil Boutique": "orchid SILK cloth",
  "Beijing Opera Gifts": "wine OPERA mask",
  "Jade Seal Workshop": "jade SEALS seals",
  "Kowloon Market Toys": "sky KOWLOON train",
  "Tea Chest Company": "noir TEA chest",
  // Cafés
  "Fluffy Stack Café": "peach STACK cake pancake",
  "Tokyo Rail Café": "night RAIL coffee rail",
  "Canal Lantern Tea": "wine CANAL tea bridge",
  "Yuzu Soft Serve": "amber YUZU soda ice",
  "Black Sesame Bar": "noir SESAME cake sesame",
  "Kissa Pour Over": "gold KISSA coffee drip",
  "Bukchon Tea Room": "jade BUKCHON tea palace",
  "Dal Cream Coffee": "rose CREAM coffee cream",
  "Black Sugar Lounge": "wine PEARLS tea pearls",
  "Chestnut Bakery": "gold NUTS bakery bun",
  "Han River Picnic Bar": "sky PICNIC deli bridge",
  "Tangerine Soda Club": "coral SODA soda citrus",
  "Snow Bowl Bingsu": "sky BINGSU cake snow",
  "Seoul Tower Tea": "plum NAMSAN tea tower",
  "Dallah Coffee House": "gold DALLAH coffee pot",
  "Pistachio Cold Brew": "tea COLD coffee cream",
  "Rosewater Gelato": "rose GELATO cake ice",
  "Honey Cake Counter": "amber HONEY cake pancake",
  "Dubai Marina Sweets": "salt MARINA bakery boat",
  "Oasis Sundown Café": "amber OASIS coffee sunset",
  "Hutong Tea Steps": "sand HUTONG tea palace",
  "Harbour Pineapple Bun": "gold BUNS bakery bun",
  "Jasmine Cold Tea": "jade JASMINE tea foliage",
  "Red Bean Waffle Bar": "wine WAFFLE bakery waffle",
  // Restaurants
  "Canal Festival Yatai": "red YATAI grill bridge",
  "Shoyu Ramen Works": "wine SHOYU noodles broth",
  "Tempura Basket": "gold TEMPURA deli basket",
  "Golden Curry Pot": "amber CURRY pot curry",
  "Kushikatsu Corner": "red SKEWERS grill skewers",
  "Tsukiji Market Grill": "salt MARKET fish catch",
  "Bibimbap Bowl House": "jade BIBIMBAP deli bowl",
  "Gochujang Rice Club": "red CHILLI pot bowl",
  "Gwangjang Food Lane": "coral MARKET noodles awning",
  "Mandu Steam Kitchen": "sand MANDU steam steam",
  "Seoul Fried Chicken": "gold CHICKEN grill basket",
  "Charcoal Bulgogi": "noir BULGOGI grill hood",
  "Kimchi Pot Kitchen": "red KIMCHI pot curry",
  "Han River Fish Grill": "sky RIVER grill catch",
  "Lemon Mint Grill": "pine MINT grill foliage",
  "Shawarma Workshop": "amber WRAPS oven spit",
  "Saffron Rice Table": "salt SAFFRON deli arch",
  "Sumac Flatbread": "wine SUMAC oven bread",
  "Dubai Creek Catch": "navy CREEK fish boat",
  "Palm Grove Supper": "tea PALM grill sunset",
  "Northern Dumplings": "coral DUMPLING steam steam",
  "Scallion Noodle Bar": "jade SCALLION noodles broth",
  "Wok Flame Kitchen": "night WOK pot flame",
  "Imperial Banquet Hall": "red BANQUET deli palace",
  // Leisure
  "Origami Playroom": "rose ORIGAMI crafts",
  "Rhythm Circuit": "violet RHYTHM rhythm",
  "Capsule Game Alley": "sky CAPSULE capsule",
  "Pinball Workshop": "neon PINBALL pinball",
  "Namba Puppet Stage": "wine PUPPET puppet",
  "Tokyo Metro Museum": "navy METRO metro",
  "Midnight Board Café": "night PLAY board",
  "Pastel Photo Lab": "peach STUDIO booth",
  "K-Pop Dance Studio": "orchid DANCE dance",
  "Laser Mirror Maze": "neon LASER laser",
  "Climbing Colour Wall": "coral CLIMB climbing",
  "Han River VR Flight": "azur FLIGHT vr",
  "Silver Screen Club": "noir SCREEN movie",
  "Seoul History Walk": "jade HISTORY palace",
  "Moonlight Yoga": "plum YOGA yoga",
  "Pearl Bowling Club": "gold BOWLING lanes",
  "Sky Racing Arcade": "sky PILOT vr",
  "Dubai Dune Gallery": "sand DUNES dune",
  "Falcon Heritage Hall": "gold FALCON falcon",
  "Mangrove Discovery": "pine MANGROVE trees",
  "Jade Strategy Club": "jade GO board",
  "Neon Table Tennis": "violet PING tennis",
  "Great Wall Miniature": "amber GREAT wall",
  "Victoria Harbour Deck": "salt HARBOUR lookout",
  // Services
  "Camera Care Station": "navy CAMERA photo",
  "Tokyo Rail Lost Items": "gold LOST bags",
  "Namba Market Post": "red MARKET parcel",
  "Quiet Study Desk": "tea STUDY study",
  "Tiny Steps Daycare": "peach PLAY bear",
  "Osaka Language Desk": "sky HELP route",
  "Circuit Repair Café": "pine REPAIR circuit",
  "Colour Consult Room": "plum COLOUR swatch",
  "Han River Cycle Care": "salt CYCLE bike",
  "Seoul Transit Help": "azur METRO route",
  "After School Lab": "sky STUDY study",
  "Family Health Desk": "jade HEALTH clinic",
  "Smile Dental Lab": "navy SMILE dental",
  "Bukchon Craft School": "gold CRAFT crane",
  "Dubai Visitor Hub": "salt VISIT tower",
  "Gold Watch Care": "noir WATCH watch",
  "Corniche Safety Post": "coral SAFETY clinic",
  "Desert Field Clinic": "sand FIRST clinic",
  "Palm Court Nursery": "rose PALM bear",
  "Linen Express": "sky LINEN laundry",
  "Quick Print Counter": "violet PRINT printer",
  "Silk Care Studio": "orchid SILK dress",
  "Capital Visitor Bank": "amber BANK bank",
  "Mandarin Classroom": "wine SCHOOL paper",
  // Hotels
  "Ink Wash Hotel Room": "navy INK river ink",
  "Paper Screen Twin": "sand PAPER screen screen",
  "Tea Garden Single": "tea GARDEN vines tea",
  "Tokyo Neon Capsule": "neon TOKYO city pods",
  "Namba Theatre Suite": "wine THEATRE city drapes",
  "Zen Soaking Suite": "pine ZEN timber bath",
  "Bukchon Garden Stay": "jade BUKCHON vines palace",
  "Compact Work Stay": "navy WORK timber study",
  "Ondol Family Room": "amber ONDOL screen warm",
  "Soft Peach Double": "peach PEACH arch mirror",
  "Studio Stay Twin": "violet STUDIO piano studio",
  "Moon Jar Suite": "gold JARS arch jars",
  "Han River Sky Suite": "sky HAN bridge bridge",
  "Seoul Summit King": "salt SUMMIT river peak",
  "Al Ain Oasis Stay": "tea OASIS palm dunes",
  "Creek View Double": "sky CREEK river boat",
  "Brass Lantern Suite": "jade BRASS arch lamps",
  "Silk Canopy Room": "plum SILK arch canopy",
  "Corniche View Suite": "salt SHORE river shore",
  "Oud Spa Retreat": "noir SPA timber bath",
  "Pearl City Twin": "sand PEARL screen tea",
  "Porcelain Blue Hotel": "azur CHINA arch porcelain",
  "Courtyard Gate King": "red COURT screen palace",
  "Bund Terrace Suite": "night BUND river balcony",
  // Residential
  "Book Nook Studio": "tea BOOKS timber library",
  "Canal Bridge Home": "wine CANAL bridge canal",
  "Cook’s Market Flat": "gold MARKET timber pans",
  "Modular Tatami Flat": "jade TATAMI screen warm",
  "Shoji Study Flat": "navy SHOJI screen study",
  "Yamanote Rail Loft": "pine RAIL city train",
  "Compact Loft Home": "sand LOFT timber ladder",
  "Namsan View Flat": "night NAMSAN city tower",
  "Pastel Bunk Home": "peach BUNK city ladder",
  "Soft Oak Family Flat": "amber OAK timber toys",
  "Hanok Lane Home": "wine HANOK screen palace",
  "Hanji Garden Home": "jade HANJI screen plants",
  "River Lights Loft": "violet HAN river balcony",
  "Studio Recording Flat": "navy STUDIO piano studio",
  "Pearl Arch Flat": "sky PEARL arch lamps",
  "Desert Linen Flat": "sand LINEN timber library",
  "Oasis Villa Flat": "gold OASIS palm dunes",
  "Courtyard Palm Home": "tea PALM palm arch",
  "Marina Balcony Loft": "salt MARINA river boat",
  "Capital Sea View": "sky SHORE river shore",
  "Harbour Hills Studio": "jade HILLS river peak",
  "Hutong Roof Flat": "navy ROOF city palace",
  "Shikumen Brick Loft": "coral PAINT easel art",
  "Lacquer Library Home": "red LIBRARY timber library",
  // Decor rooms
  "Folded Paper Court": "rose PAPER vines cranes",
  "Fuji Window Garden": "pine FUJI gate fuji",
  "Woven Bamboo Nook": "tea BAMBOO bamboo woven",
  "Koi Crossing": "jade KOI pine koi",
  "Moss Lantern Path": "navy MOSS bamboo lamps",
  "Namba Neon Walk": "neon NAMBA lights signs",
  "Hanji Lantern Path": "orchid HANJI lantern color",
  "Namsan Pine Lookout": "tea NAMSAN pine tower",
  "Plum Bench": "rose PLUM sakura flowers",
  "Moon Jar Gallery": "noir MOON rock jars",
  "Seoul Stream Walk": "sky STREAM bamboo steps",
  "Soundwave Gallery": "violet WAVE lights wave",
  "Fern Rain Court": "pine RAIN waterfall ferns",
  "Gyeongbok Pavilion": "jade GARDEN gate palace",
  "Corniche Shell Walk": "salt SHELL palm shell",
  "Dubai Sand Window": "sand DUNES palm dunes",
  "Oasis Reading Room": "tea OASIS palm library",
  "Crystal Date Palm": "gold CRYSTAL glass chandelier",
  "Falcon Wing Court": "amber WINGS steel wings",
  "Zellij Blue Court": "azur ZELLIJ fountain tiles",
  "Scarlet Lantern Row": "red SCARLET lantern rows",
  "Bund Clock Gallery": "wine BUND gate clock",
  "Scholar Stone Court": "jade STONE bamboo rocks",
  "Temple Sky Alcove": "navy TEMPLE gate temple",
};

function draw(room) {
  const {name,originId,role,width,capacity}=room;
  const isNew=room.collection==='New';
  const recipe=isNew ? expansion[name] : plans[originId][2*roles.indexOf(role)+(room.id.endsWith('-2')?1:0)];
  if(!recipe)throw Error('Missing local room layout for '+name);
  const [scheme,sign,prop,motif]=recipe.split(' ');
  const [base,accent,wall,sky]=schemes[scheme].split(' ');
  const trim=blend(base,ink,.5), shade=blend(wall,trim,.44), light=blend(wall,cream,.52);
  const c=raster(width*27-3,56), {w,box:b,line:l,oval:o,text}=c, cx=w>>1;
  let seed=[...room.id].reduce((k,v)=>(k*31+v.charCodeAt(0))>>>0,7);
  const rand=(n)=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)>>>8)%n;
  const pick=(colors)=>colors[rand(colors.length)];
  const bright=[cream,glow,ice,accent,pink,mint,red,lilac];
  const oriental=['tokyo','osaka','shanghai','beijing','hong-kong','seoul'].includes(originId);
  const gulf=['abu-dhabi','dubai'].includes(originId);
  const neon=['neon','violet','night'].includes(scheme);
  function frame(x,y,a,h,color,border=ink){
    b(x,y,a,h,border);b(x+1,y+1,a-2,h-2,color);
  }
  function star(x,y,col=cream){b(x-1,y,3,1,col);b(x,y-1,1,3,col)}
  function pendant(x,y,lantern=false){
    b(x,2,1,y-2,trim);
    if(lantern){
      o(x,y,4,5,trim);o(x,y,3,4,red);b(x-1,y-3,2,7,glow);
      b(x-2,y-5,5,1,ink);b(x-2,y+5,5,1,ink);b(x,y+6,1,2,glow);
    }else{
      b(x-1,y-4,3,4,trim);b(x-3,y-2,7,3,base);
      b(x-5,y,11,1,trim);b(x-4,y+1,9,1,glow);b(x-2,y+2,5,1,cream);
    }
  }
  function floor(){
    b(0,0,w,56,ink);b(1,2,w-2,39,shade);
    for(let y=5;y<39;y+=6)for(let x=2-(y%4)*3;x<w;x+=15)
      b(x,y,14,5,blend(wall,shade,rand(5)/18));
    b(0,38,w,3,trim);b(0,40,w,1,light);
    const floor=neon?trim:blend(wood,shade,.61);
    for(let y=41;y<55;y+=4)for(let x=-(y%3)*7;x<w;x+=24){
      b(x,y,24,4,blend(floor,ink,rand(5)/20));b(x,y,23,1,blend(floor,accent,.37));
      b(x,y,1,4,blend(floor,trim,.6));
    }
    b(1,3,w-2,1,accent);b(0,1,w,2,trim);
  }
  function skyline(x,y,a,h,water=false) {
    const bottom=y+h-(water?5:0);
    b(x,y,a,h,sky);
    for(let i=1;i<=5;i++)b(x,y+Math.floor(h*i/7),a,Math.ceil(h/7),
      blend(sky,neon?'ef78ab':'ffd4a2',i/6));
    for(let i=x;i<x+a;){
      const size=Math.min(a+x-i,rand(7)+4), roof=bottom-3-rand(Math.max(3,Math.floor(h*.55)));
      b(i,roof,size,bottom-roof,pick([trim,blend(sky,ink,.32),blend(sky,ink,.5)]));
      if(size>4&&rand(2))b(i+2,roof-3,1,3,trim);
      for(let j=i+1;j<i+size-1;j+=3)for(let k=roof+1;k<bottom;k+=3)
        if(rand(4))b(j,k,2,1,pick([light,ice,accent]));
      i+=size;
    }
    if(water){
      b(x,bottom,a,5,blend(sky,sea,.4));
      for(let i=0;i<a/3;i++)b(x+rand(a-4),bottom+rand(5),4,1,pick([ice,cream,sky]));
    }
  }
  function window(x,y,a,h,water=false){
    frame(x,y,a,h,light,trim);skyline(x+2,y+2,a-4,h-4,water);
    const k=Math.max(1,Math.round(a/15));
    for(let i=1;i<k;i++)b(x+Math.floor(a*i/k),y,2,h,trim);
    b(x,y+6,a,1,trim);b(x,y+h-1,a,2,light);
    for(let i=0;i<6;i++)b(x+3+i,y+14-i,1,2,ice);
  }
  function entrance(){
    frame(2,12,16,39,accent);frame(3,14,14,35,blend(sky,trim,.38),trim);
    b(4,15,12,5,ice);b(4,20,12,2,trim);
    for(let i=0;i<8;i++){b(6+i,32-i,1,2,ice);b(6+i,36-i,1,1,ice)}
    b(4,33,2,6,glow);b(1,50,18,2,shade);b(2,50,16,1,light);
  }
  function marquee(){
    b(0,0,w,12,trim); b(1,2,w-2,8,base);b(0,10,w,1,accent);
    const x=cx-sign.length*2+1;
    for(let i=5;i<x-3;i+=6){
      const color=neon||i%4===1?glow:accent;
      b(i,5,3,2,color);b(w-i-3,5,3,2,color);
    }
    text(sign,x,4,ink);text(sign,x,3,cream);
  }
  function plant(x,y,tall=false,flower=false){
    const h=tall?18:9;
    for(let j=-2;j<3;j++){
      const end=x+j*3, py=y-6-h+Math.abs(j)*3;
      l(x,y-5,end,py,tea);o(end,py,2,tall?5:3,j%2?mint:tea);
      b(end-1,py-2,1,4,leaf);if(flower)star(end,py-2,pick([cream,pink,red,glow]));
    }
    frame(x-4,y-6,9,7,base);b(x-5,y-6,11,2,light);b(x-3,y-4,2,4,accent);
  }
  function counter(x,y,a,h=12){
    frame(x,y,a,h,base,trim);
    for(let i=x+3;i<x+a-2;i+=5)b(i,y+2,1,h-4,blend(base,accent,.5));
    b(x-1,y-2,a+2,3,wood);b(x-1,y-2,a+2,2,light);b(x,y+h-2,a,1,trim);
  }
  function monitor(x,y){
    frame(x-6,y-11,13,9,sky);b(x-4,y-9,6,1,ice);b(x-4,y-7,3,1,white);
    b(x-1,y-3,3,3,trim);b(x-4,y-1,9,1,ink);
  }
  function bookcase(x,y,a,h,type='books'){
    frame(x,y,a,h,trim);b(x+1,y+1,a-2,1,light);
    for(let row=y+h-3;row>y+6;row-=9){
      b(x+1,row,a-2,2,oak);b(x+1,row,a-2,1,light);
      for(let j=x+3;j<x+a-4;j+=type==='books'?4:6){
        const color=pick(bright), size=3+rand(4);
        if(type==='bottles'){
          b(j,row-4,4,4,color);b(j+1,row-6,2,2,glow);b(j,row-3,3,1,cream);
        }else if(type==='jars'){
          o(j+1,row-3,2,2,color);b(j,row-5,3,2,color);b(j,row-6,3,1,light);b(j,row-3,3,1,base);
        }else{
          b(j,row-size,3,size,color);b(j+1,row-size,1,size,blend(color,ink,.28));b(j,row-2,3,1,cream);
        }
      }
    }
  }
  function disc(x,y,r=7){
    o(x,y,r,r,ink);o(x,y,r-2,r-2,dark);o(x,y,r-3,r-3,ink);
    o(x,y,2,2,accent);b(x,y,1,1,cream);
  }
  function bike(x,y){
    for(const k of [-8,8]){o(x+k,y,6,6,ink);o(x+k,y,4,4,shade);o(x+k,y,1,1,cream)}
    for(const [a,d,i,j] of [[-8,0,-4,-7],[-8,0,0,0],[-4,-9,0,0],[-4,-7,5,-7],[5,-7,0,0],[4,-10,8,0]])
      l(x+a,y+d,x+i,y+j,accent);
    b(x-7,y-10,6,2,ink);b(x+4,y-11,5,2,trim);
  }
  function surf(x,y){
    for(let k=-1;k<=1;k++){
      o(x+k*7,y+Math.abs(k)*2,3,12,trim);o(x+k*7,y+Math.abs(k)*2,2,11,k===0?red:ice);
      b(x+k*7,y-8,1,19,cream);b(x+k*7-2,y+4,5,2,glow);
    }
  }
  function piano(x,y){
    frame(x,y-16,24,14,dark);b(x+1,y-14,22,1,glow);b(x+1,y-7,22,4,white);
    for(let j=2;j<23;j+=3)b(x+j,y-7,1,2,ink);
    b(x+1,y-2,2,3,ink);b(x+21,y-2,2,3,ink);b(x+8,y-19,9,5,cream);
  }
  function fish(x,y,color){
    o(x,y,4,2,color);l(x-4,y,x-7,y-2,color);l(x-4,y,x-7,y+2,color);
    b(x-7,y-2,2,5,color);b(x+2,y-1,1,1,ink);b(x-1,y-2,1,5,cream);
  }

  // Miniatures are shared by display cabinets, studio reference boards,
  // exhibition plinths and the scenic windows in hotel rooms.
  function miniature(x,y,type){
    switch(type){
      case 'mask':
        o(x,y,8,8,cream);
        for(const s of [-1,1]){
          for(let j=0;j<8;j++)b(x+6*s-j/3,y-11+j,1+j*.7,1,cream);
          l(x+s*6,y-3,x+s*2,y,base);l(x+s*5,y-1,x+s*2,y+1,ink);
          l(x+s*6,y+2,x+s*4,y+4,red);
        }
        b(x-1,y+4,3,2,trim);b(x-1,y-6,3,4,red);break;
      case 'wings':case 'crane':
        for(const s of [-1,1])for(let i=0;i<10;i++){
          const a=x+s*i,t=y-i*.7;
          b(a,t,1,9-i*.7,s===1?cream:accent);b(a,t+6-i/2,1,2,base);
        }
        if(type==='crane'){l(x,y+3,x+4,y-8,cream);l(x+4,y-8,x+8,y-6,glow)}
        else{b(x-2,y-2,5,8,glow);o(x,y-3,3,3,cream);b(x+1,y-4,2,2,ink);b(x+2,y-2,4,1,glow)}
        break;
      case 'jar':case 'seals':case 'incense':
        if(type==='seals'){
          frame(x-7,y+3,15,6,tea);frame(x-5,y-2,11,6,mint);o(x,y-4,4,4,ice);star(x-2,y-5);
        }else if(type==='incense'){
          frame(x-6,y+1,13,6,glow);b(x-3,y+7,7,2,trim);l(x,y+1,x+4,y-8,cream);
          for(let i=0;i<4;i++)b(x+3-i,y-8-i,2,1,ice);
        }else{
          o(x,y+2,7,7,trim);o(x,y+2,6,7,sign==='CELADON'?ice:cream);
          b(x-3,y-7,7,4,light);b(x-4,y-7,9,1,base);b(x-4,y+8,9,2,oak);
          if(sign==='REPAIR'){l(x-4,y-3,x+1,y+1,oak);l(x+1,y+1,x-1,y+7,oak);l(x+1,y+1,x+5,y-1,oak)}
          else b(x-5,y+1,11,1,accent);
        }break;
      case 'cartridge':case 'pixel':
        frame(x-9,y-9,19,15,ink,accent);
        for(let i=0;i<5;i++)for(let j=0;j<5;j++)if([10,31,21,31,17][j]>>i&1)
          b(x-5+i*2,y-6+j*2,2,2,ice);
        frame(x-6,y+5,13,5,base);b(x-3,y+6,5,2,glow);break;
      case 'rail':case 'train':
        frame(x-10,y-5,21,12,light);b(x-9,y+3,19,2,base);
        for(let i=-8;i<9;i+=5)b(x+i,y-3,3,5,trim);
        b(x-6,y-7,13,2,ink);b(x-10,y+8,21,2,trim);
        for(const q of [-6,6])o(x+q,y+7,2,2,ink);
        break;
      case 'paper':case 'swatch':
        for(let i=0;i<5;i++){
          const a=x+i*2-8,t=y-8+i*2;
          frame(a,t,11,11,pick(bright));b(a+1,t+1,8,1,cream);
          if(type==='paper')b(a+2,t+4,6,1,base);
        }
        if(type==='paper')l(x-10,y+7,x-5,y-10,ink);break;
      case 'glasses':
        frame(x-10,y-9,21,18,ice,light);
        for(let i=0;i<9;i++)b(x+i-6,y-i+3,2,1,white);
        for(let i of [-5,5]){o(x+i,y,4,4,trim);o(x+i,y,3,3,sky);b(x+i-2,y-2,2,1,white)}
        b(x-1,y-1,3,1,ink);break;
      case 'palace':case 'temple':
        frame(x-8,y,17,9,base);b(x-3,y+2,7,7,ink);
        for(let i=-8;i<=8;i+=4)b(x+i,y,1,9,glow);
        for(let j=0;j<(type==='temple'?3:2);j++){
          const r=9-j*2,t=y-j*5;
          b(x-r,t,2*r+1,1,glow);
          for(let i=0;i<5;i++)b(x-r+i,t-i-1,(r-i)*2+1,1,i%2?base:trim);
          b(x-r-1,t-2,2,2,accent);b(x+r,t-2,2,2,accent);
        }break;
      case 'fishing':
        l(x-8,y+7,x+3,y-10,ink);b(x+3,y-10,1,13,cream);fish(x+2,y+5,red);break;
      case 'bear':
        for(let s of [-5,5])o(x+s,y-6,3,3,oak);
        o(x,y+4,6,6,oak);o(x,y-2,7,6,glow);o(x,y,3,2,cream);
        for(let s of [-3,3])b(x+s,y-4,2,2,ink);b(x-1,y-1,3,2,trim);b(x-4,y+4,9,2,red);break;
      case 'headset':case 'helmet':
        o(x,y-1,9,9,trim);o(x,y-1,7,7,accent);
        if(type==='headset'){
          o(x,y+1,6,7,shade);for(let s of [-7,7])frame(x+s-2,y,5,8,base);
        }else{frame(x-7,y-3,15,6,sky);b(x-5,y-2,7,1,ice);b(x-4,y+6,9,2,ink)}
        break;
      case 'basket':case 'spices':case 'chest':
        o(x,y-1,6,7,oak);o(x,y-1,4,6,shade);frame(x-8,y,17,9,oak);
        for(let i=1;i<8;i+=2)b(x-7,y+i,15,1,glow);
        if(type==='spices')for(let j=0;j<7;j++)b(x-j,y-6+j,j*2+1,1,j===0?cream:pick([red,glow,mint]));
        if(type==='chest'){b(x-8,y,17,1,trim);b(x-2,y+3,5,3,trim);b(x,y+3,1,2,glow)}
        break;
      case 'study':
        b(x-8,y+5,17,3,wood);monitor(x-1,y+5);b(x+7,y-6,1,12,trim);b(x+4,y-7,7,3,glow);break;
      case 'route':case 'circuit':case 'river':
        frame(x-11,y-10,23,21,type==='circuit'?tea:dark);
        for(let i=-1;i<=1;i++){
          const color=type==='river'?ice:bright[3+i];
          l(x-9,y+i*4-2,x-3,y+i*4-2,color);l(x-3,y+i*4-2,x+2,y+i*4+3,color);
          l(x+2,y+i*4+3,x+9,y+i*4+3,color);
          for(const j of [-7,6])b(x+j,y+i*4+(j<0?-3:2),2,2,cream);
        }
        if(type==='circuit')frame(x-4,y-3,9,8,ink,glow);break;
      case 'dental':
        o(x-3,y-3,5,5,white);o(x+3,y-3,5,5,white);
        for(let i of [-4,4])o(x+i,y+2,2,6,white);star(x+7,y-7,ice);break;
      case 'watch':
        b(x-3,y-11,7,23,wood);o(x,y,8,8,trim);o(x,y,7,7,glow);o(x,y,6,6,cream);
        l(x,y,x-3,y-3,ink);l(x,y,x+4,y-2,ink);o(x,y,1,1,base);break;
      case 'bank':
        for(let i=0;i<6;i++)b(x-i*2,y-9+i,i*4+1,1,glow);
        for(let j=-8;j<9;j+=5)b(x+j,y-3,3,10,cream);b(x-10,y+7,21,2,oak);break;
      case 'tower':case 'blueprint':
        b(x-2,y-5,5,16,trim);b(x-1,y-12,2,8,red);
        frame(x-5,y-6,11,6,accent);b(x-4,y-4,9,2,cream);b(x-4,y+7,9,3,shade);break;
      case 'bridge':
        b(x-10,y+6,21,2,accent);
        for(let i=-9;i<=9;i++){const t=5-Math.floor(i*i/9);b(x+i,y+t,1,2,red);if(i%3===0)b(x+i,y+t,1,7-t,cream)}
        for(const s of [-8,8])b(x+s,y-7,2,16,red);break;
      case 'boat':
        b(x-10,y+1,21,3,wood);b(x-7,y+4,15,2,oak);b(x,y-10,1,13,ink);
        for(let i=0;i<10;i++)b(x-i,y-9+i,i,1,cream);
        l(x+2,y-7,x+7,y,accent);b(x-8,y+7,17,1,white);break;
      default:throw Error('Missing miniature '+type+' for '+name);
    }
  }
  function studioWall(){
    const x=83;
    frame(64,7,39,23,trim,light);
    if(['translation','servers','playbill','comic','mix','sample','trees'].includes(motif)){
      if(motif==='trees'){palm(x,39);return}
      if(motif==='sample'){bookcase(66,8,35,20,'bottles');return}
      if(motif==='mix'){
        for(let a=67;a<100;a+=4){b(a,10,2,16,ink);b(a,11+rand(13),3,3,pick(bright))}
        return;
      }
      for(let j=-1;j<2;j++){
        const a=x+11*j;
        frame(a-5,9,11,18,motif==='servers'?ink:cream);
        if(motif==='playbill'||motif==='comic')o(a,14,4,3,pick([base,red,sky]));
        for(let t=motif==='playbill'||motif==='comic'?19:12;t<26;t+=3)
          b(a-3,t,4+rand(4),1,motif==='servers'?ice:trim);
      }
    }else miniature(x,18,motif);
    // Warm drafting lights above each workstation.
    for(let i=109;i<w-9;i+=17)b(i,4,10,1,glow);
  }
  function kitchen(){
    const x=35,t=25;
    switch(motif){
      case 'rail':case 'bridge':case 'tower':case 'boat':case 'palace':
        miniature(w-19,t,motif);break;
      case 'awning':case 'hood':case 'arch':case 'foliage':
        for(let a=21;a<w-6;a+=7){
          const h=motif==='arch'?2+Math.round(4*Math.sin(a/6)):3+rand(4);
          b(a,12,6,h,motif==='foliage'?pick([leaf,mint,tea]):a%2?accent:base);
          b(a,12+h,6,1,motif==='foliage'?mint:cream);
        }break;
      case 'catch':fish(x,t-3,ice);break;
      case 'sunset':o(w-19,22,6,6,glow);palm(w-34,47);break;
      case 'steam':case 'broth':case 'curry':case 'bowl':case 'flame':case 'snow':case 'sesame':
        frame(21,15,27,21,trim);
        for(let i=0;i<7;i++)b(x-10+i,t+i,20-2*i,1,i===0?glow:cream);
        if(motif==='flame'||motif==='broth'||motif==='steam'||motif==='curry'){
          for(let a=x-7;a<x+8;a+=4)b(a,t-7+rand(3),2,6,motif==='flame'?red:light);
          if(motif==='flame')b(x-8,t+4,17,3,glow);
          if(motif==='steam')for(let i=0;i<3;i++)frame(x-9,t-3+i*3,19,4,oak);
        }else{
          o(x,t-2,8,4,motif==='sesame'?dark:motif==='snow'?ice:glow);
          for(let i=0;i<7;i++)b(x-6+rand(12),t-6+rand(4),3,2,pick([cream,red,mint]));
        }break;
      case 'skewers':case 'spit':case 'bread':
        for(let j=0;j<3;j++){
          const a=26+j*7;b(a,16,1,20,glow);
          for(let a2=0;a2<4;a2++)o(a,19+a2*4,motif==='spit'?4:2,2,a2%2?oak:wood);
        }break;
      case 'ice':case 'pancake':case 'waffle':case 'bun':case 'basket':
        if(motif==='basket'){miniature(x,t,'basket');break}
        for(let a of [28,40]){
          if(motif==='ice'){
            for(let i=0;i<5;i++)b(a-i,t+6-i,i*2+1,1,oak);
            for(let i=0;i<4;i++)o(a,t-i*2,4-i,2,i%2?white:accent);
          }else if(motif==='bun')o(a,t,5,4,glow);
          else for(let j=0;j<4;j++){b(a-5,t-5+j*3,11,3,wood);b(a-5,t-5+j*3,11,2,glow)}
        }break;
      case 'cream':case 'pearls':case 'citrus':case 'pot':case 'drip':
        for(let a of [28,39]){
          frame(a-4,t-5,9,13,motif==='pearls'?wood:motif==='citrus'?glow:accent);
          b(a-3,t-5,7,3,cream);b(a-2,t-9,1,5,red);
          if(motif==='pearls')for(let i=-2;i<3;i+=2)o(a+i,t+5,1,1,ink);
          if(motif==='pot')l(a-3,t+1,a-7,t-5,glow);
        }break;
      default:throw Error('Missing kitchen '+motif);
    }
  }
  function exhibition(){
    const m=cx+9;
    if(['movie','lookout','lanes'].includes(prop)){
      stage();
      for(let x=28;x<w-10;x+=24)pendant(x,15);
      return;
    }
    window(19,12,w-22,27,true);
    if(['board','crafts','tennis'].includes(prop)){
      for(let x=44;x<w-10;x+=45){
        frame(x-18,34,37,8,prop==='tennis'?sky:oak);
        for(let s of [-15,15])b(x+s,42,3,9,trim);
        if(prop==='tennis'){frame(x,28,2,13,light);o(x+9,25,2,2,cream)}
        else if(prop==='crafts')miniature(x,24,'crane');
        else for(let j=0;j<12;j++)b(x+rand(28)-14,35+rand(5),2,2,j%2?white:ink);
        pendant(x,16);
      }
    }else if(['capsule','pinball','booth','vr'].includes(prop)){
      for(let x=34;x<w-12;x+=27){
        frame(x-12,13,25,38,base);frame(x-10,15,21,24,trim,accent);
        if(prop==='booth')showcase(x,27,'photo');
        if(prop==='vr')miniature(x,27,'headset');
        if(prop==='pinball'){for(let i=0;i<7;i++)o(x-7+rand(15),19+rand(16),2,2,pick(bright));l(x-7,35,x,37,cream)}
        if(prop==='capsule'){
          o(x,27,9,10,ice);for(let i=0;i<12;i++)o(x-6+rand(13),26+rand(9),2,2,pick(bright));
        }
        frame(x-6,43,13,6,ink);b(x-4,41,9,1,glow);
      }
    }else if(['laser','dance','rhythm','climbing','yoga'].includes(prop)){
      for(let a=20;a<w-12;a+=17){
        frame(a,13,17,25,blend(sky,ink,.2));
        if(prop==='climbing')for(let t=0;t<8;t++)o(a+3+rand(10),16+rand(20),2,1,pick(bright));
        else l(a+3,33,a+13,17,ice);
      }
      if(prop==='laser')for(let i=0;i<12;i++)l(22,16+rand(34),w-5,16+rand(34),pick([pink,ice,red]));
      if(prop==='yoga')for(let x=25;x<w-20;x+=26){frame(x,40,22,10,accent);pendant(x+8,18)}
      if(prop==='dance'||prop==='rhythm')for(let j=0;j<3;j++)for(let x=21;x<w-13;x+=13)
        b(x,39+j*4,12,3,prop==='dance'?blend(accent,sky,j/3):pick(bright));
    }else if(prop==='dune'||prop==='metro'){
      const d=prop==='dune', x=m-(d?30:54), len=d?60:108;
      if(d){o(m-32,21,7,7,glow);for(let i=20;i<w-3;i++)b(i,30+5*Math.sin(i/15),1,15,oak)}
      frame(x,22,len,21,base);b(x+1,36,len-2,3,accent);
      for(let a=x+4;a<x+len-8;a+=13)frame(a,25,11,9,ice);
      for(let a of [x+10,x+len-10]){o(a,43,6,6,ink);o(a,43,3,3,shade)}
      if(d)frame(x+len-3,32,14,10,accent);else b(21,48,w-24,3,trim);
    }else if(prop==='trees'||prop==='wall'){
      for(let i=21;i<w-4;i++)b(i,30+6*Math.cos(i/12),1,17,tea);
      for(let x=32;x<w-6;x+=27){
        if(prop==='trees'){palm(x,49);miniature(x-7,20,'wings')}
        else {const t=29+7*Math.cos(x/12);frame(x-12,t,27,12,shade);miniature(x,t-2,'palace')}
      }
    }else if(['palace','falcon','puppet'].includes(prop)){
      for(let x=m-45;x<=m+45;x+=30){
        frame(x-15,13,30,27,trim,light);miniature(x,26,prop==='palace'?'palace':prop==='puppet'?'mask':'wings');
        pendant(x-14,17,prop==='puppet');counter(x-11,41,22,9);
      }
    }else throw Error('Missing exhibition for '+prop);
    entrance();marquee();
  }
  function landscape(x,y,a,h,dunes=false){
    b(x,y,a,h,sky);o(x+a-8,y+6,4,4,cream);
    for(let i=0;i<a;i++){
      const n=dunes?Math.floor(h*(.5+.25*Math.sin(i/8))):
        Math.max(2,Math.round(h-3-Math.abs(a/2-i)*1.3));
      b(x+i,y+h-n,1,n,dunes?oak:trim);
      b(x+i,y+h-n,1,2+rand(3),dunes?glow:n>h*.55?white:base);
    }
  }
  function furnishing(start,beds){
    const x=(start+beds)>>1;
    switch(motif){
      case 'ink':case 'peak':case 'dunes':
        landscape(start+2,8,beds-start-7,21,motif==='dunes');
        if(motif==='dunes')palm(start+7,41);
        break;
      case 'bath':
        frame(beds-33,31,31,16,oak);b(beds-32,32,29,4,ice);b(beds-32,35,29,1,cream);
        for(let k=0;k<6;k++){b(beds-30+k*5,37,1,9,wood);b(beds-30+k*5,24+rand(5),1,4,light)}
        break;
      case 'screen':case 'plants':case 'tea':case 'library':case 'study':
        if(motif==='library')bookcase(start+1,6,20,24);
        else if(motif==='study'){monitor(beds-17,36);pendant(beds-18,11)}
        else{plant(start+9,31,false,true);b(x,29,12,3,oak);b(x+4,25,5,4,cream)}
        break;
      case 'warm':case 'lamps':case 'arch':case 'canopy':case 'drapes':
        for(let i=0;i<width;i++)pendant(25+18*i,11,motif==='lamps');
        if(motif==='warm'){frame(23,49,w-28,5,glow);b(25,51,w-32,1,oak)}
        else for(const z of [start,beds-8])for(let i=0;i<7;i++)b(z+i,5,1,20+Math.floor(Math.sin(i)*4),i%2?accent:base);
        if(motif==='canopy')for(let i=beds;i<w-1;i++)b(i,4,1,7+Math.sin(i/6)*3,base);
        break;
      case 'porcelain':case 'jars':case 'mirror':case 'studio':case 'toys':case 'palace':
        miniature(x,19,{porcelain:'jar',jars:'jar',mirror:'glasses',studio:'headset',toys:'bear',palace:'palace'}[motif]);
        b(x-12,30,25,2,oak);break;
      case 'boat':case 'train':case 'tower':case 'bridge':case 'canal':
        miniature(x,19,motif==='canal'?'bridge':motif);if(motif==='canal')pendant(start+4,14,true);break;
      case 'shore':case 'balcony':
        b(start+1,21,beds-start-4,10,sea);
        for(let i=0;i<14;i++)b(start+3+rand(beds-start-10),22+rand(9),4,1,ice);
        b(start,22,beds-start-2,2,trim);for(let i=start;i<beds-4;i+=5)b(i,24,1,9,trim);break;
      case 'art':artwork(x,17);break;
      case 'pans':b(18,9,31,2,trim);for(let a=23;a<49;a+=9){b(a,10,1,8,ink);o(a,21,4,4,trim);o(a,21,3,3,oak)}break;
      case 'pods':case 'ladder':
        if(motif==='pods')for(let a=beds;a<w-8;a+=25){frame(a,6,23,20,trim,accent);b(a+2,21,18,3,base);b(a+3,18,8,3,white)}
        b(beds-6,12,1,37,oak);b(beds,12,1,37,oak);
        for(let i=14;i<50;i+=5)b(beds-6,i,7,1,glow);break;
      default:throw Error('Missing furnishings '+motif);
    }
  }
  function courtyard(){
    switch(motif){
      case 'fuji':case 'dunes':
        o(cx,23,21,21,trim);o(cx,23,19,19,light);landscape(cx-15,12,31,22,motif==='dunes');break;
      case 'wave':case 'signs':
        b(4,7,w-8,43,ink);
        if(motif==='wave')for(let i=7;i<w-5;i+=3){const h=2+Math.floor(13*Math.abs(Math.sin(i*.12)));b(i,26-h,2,h*2,accent);b(i,25,2,3,cream)}
        else{skyline(5,9,w-10,40,true);for(let i=11;i<w-12;i+=22){frame(i,12+rand(7),14,20,base,accent);text('GO',i+4,21,cream)}}
        break;
      case 'koi':case 'steps':
        for(let i=35;i<w-34;i+=16){
          fish(i,42+rand(4),red);
          if(motif==='steps')o(i+4,39,7,2,shade);
        }
        if(motif==='koi')for(let a=-32;a<=32;a++){const h=35-Math.round(Math.cos(a*.05)*9);b(cx+a,h,1,3,wood);b(cx+a,h-6,1,1,red);if(a%8===0)b(cx+a,h-6,2,8,red)}
        break;
      case 'cranes':case 'color':case 'rows':
        for(let a=12;a<w-10;a+=17){const h=19+rand(11);b(a,4,1,h-5,trim);if(motif==='cranes')miniature(a,h,'crane');else pendant(a,h,true)}
        break;
      case 'woven':case 'library':
        if(motif==='library')bookcase(cx-19,7,39,27);
        else{frame(cx-20,7,41,27,oak);for(let k=cx-19;k<cx+20;k+=3)b(k,8,1,24,glow);plant(cx,32,false)}
        break;
      case 'lamps':case 'tiles':case 'ferns':case 'flowers':
        for(let a=9;a<w-7;a+=16){
          if(motif==='tiles')frame(a-6,40,13,8,sky,white);
          else if(motif==='lamps'){b(a-1,36,3,11,trim);frame(a-4,30,9,9,glow);b(a-6,29,13,2,trim)}
          else if(a<cx-15||a>cx+15)plant(a,49,false,motif==='flowers');
        }break;
      case 'chandelier':
        b(cx,4,2,13,glow);for(let i=-5;i<=5;i++){const a=cx+5*i,y=13+Math.abs(i)*2;l(cx,13,a,y,glow);b(a,y,1,9,ice);star(a,y+9)}break;
      case 'rocks':
        for(let i=-2;i<3;i++){o(cx+11*i,32,9,8+rand(6),trim);o(cx+11*i-2,30,6,7,shade)}break;
      case 'clock':case 'palace':case 'temple':case 'tower':case 'wings':
        frame(cx-14,10,29,28,shade);miniature(cx,23,motif==='clock'?'watch':motif);
        frame(cx-17,37,35,6,light);break;
      case 'jars':case 'shell':
        for(let a=19;a<w-13;a+=23){frame(a-8,34,17,13,trim);miniature(a,24,motif==='jars'?'jar':'basket')}break;
      default:throw Error('Missing scene '+motif);
    }
  }

  function showcase(x,y,type) {
    switch(type){
      case 'books':case 'bottles':case 'jars':bookcase(x-11,y-13,23,27,type);break;
      case 'records':
        frame(x-11,y-12,23,24,pick([base,shade]));disc(x,y,9);break;
      case 'boots':
        for(const z of [-6,4]){b(x+z,y-9,6,16,trim);b(x+z,y-8,5,12,base);
          b(x+z,y-7,5,2,accent);b(x+z,y+4,10,5,base);b(x+z,y+8,10,2,ink);star(x+z+2,y,glow)}
        break;
      case 'dress':case 'cloth':
        b(x-10,y-11,21,2,trim);
        for(let i=0;i<3;i++){
          const a=x-7+7*i, color=pick([base,accent,ice,cream]);
          b(a,y-10,1,2,ink);b(a-3,y-8,7,5,trim);b(a-2,y-8,5,14,color);
          b(a-2,y-3,5,2,glow);b(a-3,y+1,7,8,color);b(a-3,y+7,7,1,base);
        }break;
      case 'pearls':
        frame(x-11,y-11,23,23,trim,glow);
        for(let j=0;j<=12;j++)o(x-7*Math.cos(j*Math.PI/12),y-6+10*Math.sin(j*Math.PI/12),1,1,cream);
        o(x,y+5,3,3,glow);star(x,y+5,white);break;
      case 'bike':bike(x,y+4);break;
      case 'surf':surf(x,y);break;
      case 'flowers':plant(x,y+11,true,true);break;
      case 'lantern':pendant(x-5,y-3,true);pendant(x+5,y+3,true);break;
      case 'kite':
        for(let i=-8;i<=8;i++)b(x-7+Math.abs(i),y+i,15-Math.abs(i)*2,1,i<0?glow:red);
        b(x,y-8,1,17,cream);b(x-8,y,17,1,cream);l(x,y+8,x-3,y+13,ink);break;
      case 'candy':
        for(let i=-7;i<=7;i+=7){b(x+i,y,1,10,cream);o(x+i,y,4,4,pick(bright));star(x+i,y,white)}
        break;
      case 'knives':
        frame(x-11,y-11,23,23,trim);
        for(let k=-8;k<10;k+=6){b(x+k,y-9,2,6,oak);b(x+k,y-3,4,10,ice);b(x+k,y-3,1,11,white)}
        break;
      case 'balls':
        o(x,y,9,9,cream);for(let i=-6;i<=6;i+=2){b(x-5+Math.floor(Math.abs(i)/3),y+i,2,1,red);b(x+4-Math.floor(Math.abs(i)/3),y+i,2,1,red)}
        break;
      case 'printer':case 'photo':
        frame(x-10,y-7,21,16,ink,base);o(x,y,6,6,sky);o(x,y,4,4,dark);o(x+1,y-2,1,1,white);
        b(x+6,y-5,3,2,glow);b(x-8,y-10,7,3,trim);if(type==='printer')b(x-6,y+5,13,6,cream);break;
      case 'clinic':
        frame(x-10,y-11,21,23,white);b(x-6,y-7,13,4,base);b(x-2,y-10,5,11,base);
        text('EFP',x-5,y+4,ink);break;
      case 'laundry':
        frame(x-11,y-11,23,25,light);b(x-10,y-10,21,4,trim);b(x+3,y-9,5,2,ice);
        o(x,y+3,8,8,trim);o(x,y+3,6,6,sky);o(x-2,y+5,3,2,ice);star(x+3,y+1);break;
      case 'tickets':
        frame(x-10,y-11,21,24,base);frame(x-8,y-10,17,17,sky);
        for(let i=-9;i<11;i+=4)b(x+i,y-11,2,4,cream);
        b(x-4,y+1,9,5,dark);b(x-8,y+7,17,1,glow);break;
      case 'parcel':case 'boxes':case 'bags':
        for(let n=0;n<4;n++){
          const a=x-10+(n%2)*10,t=y-9+11*Math.floor(n/2),bags=type==='bags';
          frame(a+2,t-2,6,4,shade);frame(a,t,10,10,bags?pick(bright):oak);
          b(a+4,t+1,2,8,bags?trim:light);b(a+1,t+5,3,2,cream);
        }break;
      case 'toys':case 'robot':
        frame(x-6,y-9,13,10,ice);b(x-4,y-6,9,3,ink);b(x-3,y-5,2,1,glow);
        b(x+2,y-5,2,1,glow);frame(x-7,y+1,15,8,base);b(x-3,y+3,6,2,white);
        for(const k of [-1,1]){b(x+8*k-1,y+1,3,6,trim);b(x+4*k-1,y+9,3,3,trim)}
        break;
      default: miniature(x,y,type);
    }
  }
  function retail(){
    const service=role==='Service', span=w-48, n=width===4?2:3;
    frame(20,13,span,27,blend(wall,base,.25),trim);
    for(let i=0;i<n;i++){
      const x=20+Math.floor((i+.5)*span/n);
      if(prop==='map')window(x-12,14,24,25,true);
      else showcase(x,26,prop);
      if(i>0)b(20+Math.floor(i*span/n),13,1,26,trim);
      if(prop!=='lantern')b(x-5,12,11,2,cream);
    }
    const a=service?w-35:w-29;
    frame(a+2,14,w-a-5,14,trim,accent);
    for(let i=0;i<3;i++)b(a+5,17+i*3,w-a-12-rand(6),1,light);
    counter(a,40,w-a-2,12);monitor(w-15,38);
    if(service&&prop!=='laundry'||prop==='books'||prop==='records'){
      counter(22,42,a-27,9);
      for(let i=25;i<a-11;i+=12){b(i,35,10,5,pick(bright));b(i+1,36,8,2,light)}
    }else{
      b(20,40,span,3,trim);b(20,40,span,1,light);
      plant(27,50,false,['flowers','candy','jars'].includes(prop));
    }
    entrance();marquee();
  }
  function food(){
    const cafe=role==='Café', n=Math.floor((w-53)/26);
    frame(19,12,32,28,shade);b(20,14,30,1,light);
    if(['tea','coffee','soda','records'].includes(prop)){
      bookcase(20,14,30,16,prop==='tea'?'jars':'bottles');
      frame(22,25,18,12,trim);b(24,27,14,2,accent);b(24,31,5,5,cream);b(32,31,5,5,cream);
    }else if(['cake','bakery','deli','candy','sushi','fish'].includes(prop)){
      frame(20,16,30,21,blend(ice,base,.4));
      for(let t=0;t<2;t++)for(let j=0;j<3;j++){
        const a=26+9*j,y=24+t*9;
        o(a,y-2,3,2,prop==='bakery'?oak:cream);b(a-3,y-3,7,2,prop==='bakery'?glow:pick([red,pink,accent,mint]));
        b(a-4,y+1,9,1,light);if(prop==='cake')b(a,y-6,2,1,red);
      }
    }else if(prop==='oven'){
      o(35,30,13,13,base);o(35,30,10,10,ink);
      for(let j=27;j<45;j+=3){b(j,30-rand(6),3,9,red);b(j,31-rand(4),2,7,glow)}
    }else{
      frame(21,15,28,4,trim);b(23,18,23,1,cream);
      for(let j=0;j<3;j++)b(24+j*7,30-rand(7),1,7,light);
      for(let j=0;j<2;j++){
        const x=23+j*12;
        frame(x,29,11,8,prop==='steam'?oak:dark);b(x,30,11,2,prop==='grill'?red:ice);
        if(prop==='noodles')l(x+7,32,x+11,24,ink);
      }
    }
    counter(20,39,30);b(42,31,7,6,ink);b(43,32,5,3,ice);
    for(let i=0;i<n;i++){
      const x=66+Math.floor(i*(w-85)/(n-1));
      if(prop==='records')showcase(x,24,prop);
      else if(i===n-1&&prop==='tea')bookcase(x-12,13,25,23,'jars');
      else if(i%2&&['pot','grill','deli'].includes(prop)){
        frame(x-12,13,25,22,trim);for(let t=0;t<4;t++)b(x-9,17+t*4,11+rand(8),1,light);
      }else window(x-12,13,25,23,originId==='hawaii'||gulf);
      if(prop==='grill'){
        b(x-2,10,5,13,dark);frame(x-5,21,11,4,shade);b(x-6,25,13,1,glow);
      }else if(prop!=='records')pendant(x,18,oriental&&!cafe);
      if(originId==='hawaii'||prop==='tea')
        for(let k=-11;k<10;k+=3)b(x+k,12,2,rand(6)+1,pick([mint,tea,leaf]));
      if(prop==='sushi'||prop==='noodles'){
        counter(x-13,37,26,9);b(x-12,34,10,1,cream);b(x-10,32,6,2,red);
      }else{
        b(x-2,39,4,12,ink);b(x-5,50,11,1,trim);frame(x-8,36,17,4,light);
        b(x-5,35,11,1,cream);
        if(prop==='pot'||prop==='grill'){b(x-4,33,9,4,ink);b(x-3,33,7,1,red)}
        else if(cafe){b(x-4,32,4,3,cream);b(x+2,34,5,1,accent)}
      }
      for(const s of [-1,1]){
        const a=x+8*s;
        b(a-2,44,2,8,trim);b(a+2,44,2,8,trim);frame(a-4,41,9,4,accent);
        if(prop!=='sushi'&&prop!=='noodles')frame(a+4*s-1,34,3,11,base);
      }
    }
    if(isNew)kitchen();
    entrance();marquee();
  }
  function office(){
    const count=width-2;
    window(16,6,w-20,28,true);
    frame(20,7,41,25,trim,accent);
    const x=40;
    switch(prop){
      case 'wave':case 'graph':case 'power':case 'code':
        for(let i=0;i<16;i++){
          const h=3+rand(14);
          b(x-15+i*2,prop==='wave'?19-h/2:28-h,1,h,pick([ice,accent,glow]));
        }break;
      case 'movie':case 'art':case 'news':
        for(let k=0;k<3;k++){
          frame(x-16+k*11,11,11,16,light);o(x-11+k*11,16,3,3,pick([red,sky,base]));
          b(x-14+k*11,22,7,2,wood);
        }break;
      case 'fish':fish(x-6,16,glow);fish(x+6,23,red);break;
      case 'sail':
        for(let k=0;k<13;k++){b(x-k,10+k,k,1,white);b(x+2,13+k,k,1,accent)}
        b(x-14,24,27,3,oak);break;
      case 'pans':bookcase(22,8,36,22,'jars');break;
      case 'tower':case 'train':
        for(let i=0;i<5;i++){
          const h=prop==='tower'?17-4*Math.abs(i-2):10;
          frame(x-15+i*6,28-h,7,h,sky,white);b(x-14+i*6,30-h,4,2,ice);
        }break;
      default:showcase(x,19,prop);
    }
    if(isNew)studioWall();
    frame(w-52,8,43,11,base);text(sign,w-30-sign.length*2,11,cream);
    for(let i=0;i<count;i++){
      const a=22+Math.floor((i+.5)*(w-26)/count);
      if(i%2===1&&a<w-55)pendant(a,9);
      b(a-13,38,2,13,trim);b(a+11,38,2,13,trim);frame(a-14,36,29,4,light);
      monitor(a-6,36);b(a+4,34,7,2,pick(bright));
      b(a+4,45,2,7,ink);b(a+1,51,9,1,ink);frame(a+1,34,9,12,base);b(a+1,36,9,2,accent);
    }
    entrance();plant(w-10,51,true);
  }

  function palm(x,y){
    l(x,y,x+2,y-25,wood);l(x+1,y,x+3,y-25,oak);l(x+2,y,x+4,y-25,wood);
    for(let i=-3;i<=3;i++){
      const dx=i*4,t=y-34+Math.abs(i)*3;
      for(let j=0;j<4;j++)l(x+3,y-25,x+3+dx,t+j,j===0?leaf:j===1?mint:tea);
      b(x+3+dx,t+3,1,3,tea);
    }
    o(x+1,y-23,2,2,oak);
  }
  function hanging(x,y,a,flower=false){
    for(let i=x;i<x+a;i+=2){
      const size=2+rand(flower?11:7);
      b(i,y,2,size,pick([tea,mint,leaf]));
      if(flower)b(i,y+size-2,2,rand(6)+3,pick([pink,lilac,cream]));
    }
  }
  function artwork(x,y){
    frame(x-12,y-8,25,17,light,trim);o(x+5,y-3,3,3,red);
    for(let i=-10;i<11;i++)b(x+i,y+6,1,1,base);
    for(let i=-10;i<11;i++){
      const h=Math.round(Math.abs(Math.cos(i*.22))*6);
      b(x+i,y+6-h,1,h,base);b(x+i,y+5-h,1,2,accent);
    }
  }
  function couch(x,y,a){
    frame(x,y-10,a,10,base);b(x+1,y-9,a-2,2,accent);b(x,y-1,a,6,trim);
    b(x+2,y-2,a-4,2,light);b(x+2,y-6,5,4,accent);b(x+a-8,y-7,5,5,cream);
    for(let k of [x-1,x+a-3]){frame(k,y-4,4,10,base);b(k+1,y+6,2,2,ink)}
  }
  function pool(x,y,a){
    frame(x,y,a,11,oak);frame(x+2,y+2,a-4,7,tea);b(x+4,y+11,3,5,wood);b(x+a-7,y+11,3,5,wood);
    for(let j=0;j<7;j++)b(x+4+rand(a-10),y+3+rand(4),2,2,pick(bright));
    l(x+3,y-2,x+a-7,y+5,glow);
  }
  function suite(){
    const home=role==='Residential', span=w-15;
    const edge=i=>15+Math.floor(span*i/width), nBeds=Math.ceil(capacity/2), beds=edge(width-nBeds);
    const x=home?edge(1):20, a=Math.max(21,beds-x-3);
    if(prop==='brick'||prop==='timber'){
      if(prop==='timber')for(let j=3;j<w;j+=5)b(j,4,1,36,oak);
      else for(let j=5;j<37;j+=5)for(let k=0;k<w;k+=12)b(k+(j%2)*6,j,11,4,pick([wood,base,shade]));
    }
    if(home){
      const n=edge(1)-17;
      frame(17,7,n,14,wood);b(19,9,n-4,10,light);b(17+Math.floor(n/2),8,1,12,wood);
      b(20,25,4,8,ice);b(23,25,3,2,ice);
      frame(17,34,n,14,base);b(17,33,n,2,cream);b(19,39,n-4,1,shade);
      frame(18+n/2,36,n/2-3,9,ink);b(19+n/2,38,n/2-5,4,sky);
      b(23,30,10,4,trim);
    }
    window(x,6,a,29,['palm','river','surf','bridge','wheel'].includes(prop));
    if(prop==='arch'||gulf){
      for(const s of [-1,1])for(let i=0;i<10;i++)
        b(s<0?x+i:x+a-i-1,6,1,Math.ceil(10-Math.sqrt(100-(10-i)**2)),wall);
    }
    if(prop==='wheel'){
      const m=x+(a>>1);
      for(let j=0;j<=32;j++){
        const f=j*Math.PI/16,u=m+Math.cos(f)*12,v=20+Math.sin(f)*12;
        if(j%4===0)l(m,20,u,v,cream);b(u-1,v-1,3,3,j%2===0?accent:glow);
      }
    }
    if(prop==='bridge'){
      for(let j=0;j<a-4;j++){
        const size=Math.round(Math.sin(j*Math.PI/(a-4))*11);
        b(x+2+j,13+size,1,2,red);if(j%5===0)b(x+2+j,13+size,1,15-size,red);
      }b(x+2,27,a-4,2,red);
    }
    if(prop==='moon'||prop==='dunes'){
      o(x+a*.7,15,6,6,cream);
      if(prop==='moon')o(x+a*.7-3,13,5,5,sky);
      else for(let i=0;i<a-3;i++)b(x+i+1,19+3*Math.sin(i/9),1,12,oak);
    }
    if(prop==='screen'){
      b(x+1,7,a-2,26,light);
      for(let j=8;j<33;j+=6)b(x,j,a,1,wood);
      for(let j=0;j<a;j+=7)b(x+j,7,1,26,wood);
      o(x+a/2,20,7,7,base);o(x+a/2,20,5,5,accent);
    }
    if(prop==='vines')hanging(x,4,a,true);
    if(prop==='palm')palm(x+a-12,44);
    const chair=x+2;
    couch(chair,41,Math.min(27,a-3));
    if(a>38){
      if(prop==='piano')piano(beds-26,48);
      else if(prop==='surf')surf(beds-14,31);
      else if(prop==='pool')pool(beds-28,34,25);
      else if(prop==='easel'){l(beds-23,49,beds-14,22,wood);l(beds-4,49,beds-14,22,wood);artwork(beds-14,30)}
      else if(prop==='wardrobe'||prop==='timber')showcase(beds-14,31,prop==='wardrobe'?'cloth':'books');
      else{
        b(beds-23,41,2,9,trim);b(beds-6,41,2,9,trim);frame(beds-25,38,23,4,light);
        if(prop==='palm'||prop==='screen'||prop==='vines')plant(beds-13,37,false,true);else monitor(beds-14,38);
      }
    }
    b(beds-1,4,1,42,trim);b(beds+1,4,w-beds-2,35,shade);
    for(let i=beds+2;i<w-1;i+=4)b(i,4,1,35,wall);
    const twin=name.endsWith('Twin');
    for(let i=width-nBeds;i<width;i++){
      const k=edge(i), r=edge(i+1)-k-1, single=(capacity%2===1&&i===width-nBeds);
      if(r>22)artwork(k+(r>>1),16);else pendant(k+(r>>1),15,oriental);
      frame(k,26,r,18,trim);b(k+2,28,r-4,10,base);
      frame(k,37,r,12,light);b(k+1,38,r-2,5,cream);b(k+1,43,r-2,4,accent);b(k+1,46,r-2,1,base);
      if(single)frame(k+6,34,r-12,6,white,light);
      else for(let t=0;t<2;t++)frame(k+2+t*Math.floor(r/2),34,Math.floor(r/2)-3,6,white,light);
      if(twin||prop==='moon'&&capacity===4)b(k+r/2-1,32,2,18,trim);
      b(k+1,49,2,2,wood);b(k+r-3,49,2,2,wood);
    }
    if(!home)plant(20,50,false,true);
    if(isNew)furnishing(x,beds);
    pendant(beds-4,14);entrance();
  }
  function sculpture(x,y){
    frame(x-9,y-5,19,6,shade);b(x-11,y-6,23,2,light);
    for(let k=0;k<3;k++){
      const s=k%2?-1:1;
      for(let t=0;t<9;t++)b(x-5+(t-4)*s,y-15-k*8+t,10,1,t<2?cream:t<6?accent:base);
    }
  }
  function stage(){
    const stageProps=['comedy','opera','shadow','movie','piano','guitar','karaoke'];
    if(stageProps.includes(prop)){
      frame(17,11,w-17,33,trim);frame(36,14,w-56,26,dark,accent);
      for(let i=0;i<21;i++)star(38+rand(w-63),17+rand(18),pick(bright));
      for(let k=0;k<7;k++){
        const x=19+4*k,h=31-3*k;
        b(x,11,4,h,k%2?base:blend(base,trim,.4));b(w-x+15,11,4,h,k%2?base:blend(base,trim,.4));
      }
      const m=cx+9;
      switch(prop){
        case 'piano':piano(m-12,37);break;
        case 'guitar':
          for(let x=m-18;x<m+30;x+=18){o(x,31,5,5,oak);o(x,26,4,4,glow);b(x-1,16,3,12,oak);o(x,28,2,2,ink)}
          break;
        case 'movie':case 'shadow':
          frame(m-29,14,59,25,light);
          if(prop==='movie')skyline(m-27,16,55,21,true);
          else for(let x=m-17;x<m+22;x+=16){o(x,23,3,3,trim);b(x-2,26,5,11,trim);l(x-7,25,x+7,31,trim)}
          break;
        case 'karaoke':case 'comedy':
          b(m,19,2,19,light);o(m+1,20,3,3,cream);b(m-5,37,13,2,glow);
          for(const k of [-1,1]){b(m+k*16,22,2,7,accent);o(m+k*16-1,29,2,2,accent);b(m+k*16,22,6,2,accent)}
          break;
        case 'opera':o(m,26,10,10,glow);o(m,24,8,8,red);
          for(let k of [-1,1])b(m+3*k-1,22,3,3,white);b(m-4,29,9,1,ink);break;
      }
      for(let j=25;j<w-15;j+=19)couch(j,44,15);
    }else if(prop==='arcade'||prop==='race'){
      for(let i=0;i<5;i++){
        const a=20+i*27;
        frame(a,13,26,38,base);frame(a+2,16,22,23,trim,accent);
        if(sign==='CRANE'){
          b(a+13,17,1,6,white);l(a+13,22,a+9,26,cream);l(a+13,22,a+17,26,cream);
          for(let n=0;n<3;n++)o(a+6+n*6,33+rand(2),3,3,pick(bright));
        }else{
          skyline(a+3,18,20,16);b(a+9,31,8,3,glow);b(a+12,27,3,4,red);
        }
        b(a+3,42,20,2,accent);b(a+8,45,9,3,trim);b(a+10,46,5,1,glow);
      }
    }else if(prop==='planets'||prop==='aquarium'){
      frame(19,12,w-21,32,prop==='aquarium'?sky:ink);
      for(let j=0;j<55;j++)b(21+rand(w-26),14+rand(27),1,1,pick(bright));
      for(let j=0;j<5;j++){
        const a=33+j*27,t=24+rand(8);
        if(prop==='aquarium'){
          fish(a,t,pick([red,glow,ice]));for(let i=0;i<5;i++)b(a+i*2,36-rand(6),2,12,pick([mint,tea,leaf]));
        }else{
          const color=pick(bright);o(a,t,7,7,color);o(a+2,t+1,5,5,blend(color,ink,.23));
          l(a-12,t+3,a+12,t-3,cream);l(a-8,t+3,a+6,t-1,glow);
        }
      }
      for(let j=26;j<w-19;j+=27)couch(j,43,20);
    }else{
      window(19,13,w-22,27,prop==='ship');
      switch(prop){
        case 'sculpture':for(let x=39;x<w-14;x+=34)sculpture(x,48);break;
        case 'pool':pool(31,35,47);pool(95,35,47);break;
        case 'lights':lights(20);break;
        case 'lookout':
          for(let x=35;x<w-10;x+=33){
            l(x,33,x-7,49,ink);l(x,33,x+7,49,ink);b(x-9,28,18,6,trim);b(x-9,28,3,6,accent);
          }break;
        case 'lanes':case 'golf':
          for(let j=0;j<3;j++){
            const x=42+j*44;
            frame(x-20,32,42,19,prop==='golf'?tea:oak);
            l(x-6,33,x-17,49,cream);l(x+6,33,x+17,49,cream);
            if(prop==='golf'){b(x,21,1,17,white);b(x,21,9,6,red);o(x-8,45,1,1,white)}
            else{for(let k=-1;k<=1;k++){b(x+k*5,28,3,9,cream);b(x+k*5,30,3,2,red)}o(x,44,4,4,base)}
          }break;
        case 'ship':
          for(let x=46;x<150;x+=42){
            b(x,16,1,20,trim);for(let n=0;n<=14;n++)b(x-n,17+n,n,1,cream);
            b(x-17,35,32,4,wood);counter(x-16,42,32,8);
          }break;
      }
    }
    entrance();marquee();
  }
  function lights(start){
    b(start,12,w-start-2,39,trim);
    for(let j=0;j<4;j++)for(let k=start+2;k<w-10;k+=10)b(k,36+j*4,9,3,pick([accent,base,sky,lilac,ice]));
    for(let k=start+3;k<w-4;k+=6)b(k,14,2,6+rand(14),pick(bright));
  }

  function tree(x,y,kind){
    if(kind==='palm'){palm(x,y);return}
    if(kind==='bamboo'||kind==='cactus'){
      for(let i=-1;i<=1;i++){
        const a=x+i*7,h=(kind==='bamboo'?36:25)-rand(8);
        b(a,y-h,5,h,tea);b(a+1,y-h,2,h,mint);
        if(kind==='cactus'){o(a+2,y-h,2,2,mint);star(a+2,y-h-2,pink);b(a-3,y-h+5,3,7,tea)}
        else for(let j=6;j<h;j+=8){b(a,y-j,5,1,leaf);l(a,y-j,a-6,y-j-5,tea)}
      }return;
    }
    b(x-2,y-26,5,26,wood);b(x-1,y-24,1,24,oak);
    if(kind==='pine'||kind==='forest'){
      for(let i=0;i<3;i++)for(let j=0;j<=10;j++){
        const r=Math.floor(j*(.6+i*.25));
        b(x-r,y-36+i*7+j,2*r+1,1,j===0?leaf:j<4?mint:tea);
      }return;
    }
    const colors=kind==='maple'?[wood,red,glow,'ec8439']:['sakura','peony'].includes(kind)?[base,pink,cream,'f998b4']:[tea,mint,leaf,'63a45e'];
    for(let i=0;i<7;i++){
      const a=x-12+4*i,t=y-29+3*Math.abs(i-3);
      l(x,y-10,a,t,wood);o(a,t,6,6,colors[0]);o(a,t-2,5,4,colors[1]);
      for(let j=0;j<7;j++)b(a-4+rand(8),t-6+rand(7),2,2,pick(colors));
    }
  }
  function garden(){
    window(1,4,w-2,35,true);
    const water=['fountain','waterfall','bamboo','pine','gate'].includes(prop);
    if(water){
      frame(4,38,w-8,11,sea,trim);
      for(let j=0;j<25;j++)b(6+rand(w-18),40+rand(7),4+rand(4),1,pick([ice,cream,sky]));
    }
    if(['lantern','vines','glass'].includes(prop)){
      hanging(2,4,w-4,prop==='vines');
      for(let x=14;x<w-6;x+=17)pendant(x,14+rand(9),prop==='lantern');
    }
    if(prop==='lights')lights(2);
    if(prop==='gate'){o(cx,23,21,21,trim);o(cx,23,18,18,light);o(cx,23,16,16,sky);tree(cx,44,'sakura')}
    if(prop==='steel'||prop==='glass'||prop==='wind'){
      for(let x=26;x<w-10;x+=41){
        sculpture(x,46);
        if(prop==='wind'){l(x-12,9,x+12,27,cream);l(x+12,9,x-12,27,cream);o(x,18,2,2,glow)}
      }
    }else if(prop==='rock'){
      for(let x=10;x<w-14;x+=15){
        const h=7+rand(17);
        o(x,43,11,5,trim);o(x,42-h/2,11,h/2,prop==='rock'&&sign==='LAVA'?dark:shade);
        o(x-4,40-h/2,6,Math.floor(h/2),base);b(x-4,40-h,7,2,accent);
      }
    }else if(prop==='fountain'||prop==='waterfall'){
      for(let i=-16;i<=16;i++){
        const h=prop==='fountain'?28-Math.floor(i*i/10):27+rand(7);
        b(cx+i,42-h,1,h,pick([sky,sea,ice,white]));
      }
      if(prop==='fountain')frame(cx-22,33,45,6,light);
      for(let i=0;i<23;i++)b(cx-20+rand(40),41+rand(4),4,1,white);
    }else if(prop==='lion'){
      frame(cx-13,40,27,7,trim);o(cx,29,9,10,base);o(cx,20,11,11,accent);o(cx,20,7,7,light);
      for(const i of [-1,1]){b(cx+i*4-1,18,3,2,trim);b(cx+i*5-2,35,5,5,accent)}
      o(cx,22,2,2,base);
    }
    if(!['lights','glass','steel','wind'].includes(prop)){
      for(const x of [22,w-22]){
        tree(x,43,prop);frame(x-16,42,33,7,base);b(x-16,42,33,1,accent);
        for(let k=0;k<8;k++)o(x-12+k*4,40,3,rand(3)+1,pick([leaf,tea,mint]));
      }
    }
    if(!water&& !['lights','lion','wind','steel','glass'].includes(prop)){
      frame(cx-18,33,37,11,oak);b(cx-17,37,35,1,wood);frame(cx-20,43,41,4,light);
      b(cx-16,47,3,4,trim);b(cx+14,47,3,4,trim);
    }
  }
  floor();
  switch(role){
    case 'Office':office();break;
    case 'Shop':case 'Service':retail();break;
    case 'Café':case 'Restaurant':food();break;
    case 'Leisure':if(isNew)exhibition();else stage();break;
    case 'Hotel':case 'Residential':suite();break;
    case 'Decor room':garden();if(isNew)courtyard();break;
    default:throw Error(role);
  }
  b(0,0,w,1,ink);b(0,0,1,56,ink);b(w-1,0,1,56,ink);b(0,55,w,1,ink);
  return c;
}

const sprites=rooms.map(draw);
if(new Set(sprites.map(s=>crc32(s.data))).size!==rooms.length)throw Error('Repeated interior');
fs.mkdirSync(root+'Local',{recursive:true});
const indexPath=root+'frames.json';
const current=fs.readFileSync(indexPath,'utf8');
const previous=JSON.parse(current);
const entries=[];
for(let i=0;i<sprites.length;i++){
  const {id}=rooms[i], frame=sprites[i], path='Local/'+id+'.png';
  const image=frame.png();
  if(!fs.existsSync(root+path)||!fs.readFileSync(root+path).equals(image))fs.writeFileSync(root+path,image);
  // Respect previously generated state sheets when redrawing the base interiors.
  const prior=previous[id];
  const sheets=prior?.sheets||[path];
  const frames={...prior?.frames, 'day-0':[0,0,0,frame.w,56]};
  const rows=Object.entries(frames).map(([name,value])=>'      "'+name+'": '+JSON.stringify(value));
  entries.push('  "'+id+'": {\n    "sheets": '+JSON.stringify(sheets)+',\n    "frames": {\n'+rows.join(',\n')+'\n    }\n  }');
}
// Preserve the hand-edited metadata in the rest of the sprite pack.
const clean=current.replace(/  "local-[\w-]+": \{\r?\n    "sheets": \["Local\/.*?\n  \},\r?\n/gs,'');
const next=clean.replace(/(?=  "lobby": \{)/,entries.join(',\n')+',\n');
const check=JSON.parse(next);
if(rooms.some(r=>check[r.id]?.frames?.['day-0']?.[3]!==27*r.width-3))throw Error('Invalid frame index');
fs.writeFileSync(indexPath,next);
// Dynamic texture loads are invisible to Godot's selected-resources exporter.
const presetPath='export_presets.cfg';
const preset=fs.readFileSync(presetPath,'utf8');
const packaged=rooms.map(r=>'"res://Assets/Rooms/Local/'+r.id+'.png"');
const updated=preset.replace(/^export_files=PackedStringArray\((.*)\)$/m,(_,paths)=>{
  const keep=paths.split(', ').filter(p=>!p.startsWith('"res://Assets/Rooms/Local/'));
  return 'export_files=PackedStringArray('+[...keep,...packaged].join(', ')+')';
});
if(!packaged.every(path=>updated.includes(path)))throw Error('Missing local room export resources');
if(updated!==preset)fs.writeFileSync(presetPath,updated);
console.log('Indexed '+sprites.length+' distinct local interiors');
if(process.argv.includes('--gallery')){
  fs.mkdirSync('artifacts',{recursive:true});
  for(const id of Object.keys(plans)){
    const city=rooms.filter(room=>room.originId===id);
    for(let i=0;i<city.length;i+=18)gallery(id+(i?'-'+(i/18+1):''),city.slice(i,i+18));
  }
  function gallery(id,group){
    const sheet=raster(920,Math.ceil(group.length/2)*156+46);
    sheet.box(0,0,sheet.w,sheet.h,'0c1624');
    sheet.text(group[0].origin+'  /  '+group[0].country,16,14,glow,3);
    group.forEach((room,i)=>{
      const x=14+(i%2)*452,y=42+156*Math.floor(i/2),img=sprites[rooms.indexOf(room)];
      sheet.box(x,y,440,146,'172a41');
      sheet.text(room.name,x+10,y+8,cream,2);
      sheet.paste(img,x+220-img.w,y+25,2);
    });
    fs.writeFileSync('artifacts/local-'+id+'.png',sheet.png());
  }
}

