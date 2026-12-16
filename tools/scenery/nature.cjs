'use strict';

// Original pixel scenery for Vertical District. At build time only, rasterize
// painted contours and small cut-paper shapes into independent daylight layers.
// Heights are pixels above the waterline. Each location supplies its own plate width.
module.exports = { terrain, shore, sprites };

const BASE = 320;
const ramp = s => s.split(' ');
const clamp = (x, lo, hi) => Math.min(hi, Math.max(lo, x));
function random(seed) {
    let n = seed >>> 0;
    return (limit = 1) => ((n = (Math.imul(n, 1664525) + 1013904223) >>> 0) / 4294967296) * limit;
}

function noise(seed) {
    const pick = random(seed), table = Float32Array.from({ length: 4096 }, () => pick(2) - 1);
    return x => {
        const i = Math.floor(x), t = x - i;
        return table[i & 4095] + (table[(i + 1) & 4095] - table[i & 4095]) * t * t * (3 - 2 * t);
    };
}

// A single uninterrupted ridge. Long crests and notches are placed by hand.
// Shorter folds fan out down the hillside, east faces in cooler shadow.
function ridge(p, seed, points, paint, { grit = 1, fold = 1, fan = 0, cap = 330 } = {}) {
    const W = p.width;
    const n = noise(seed), palette = ramp(paint);
    const heights = new Float32Array(W);
    let i = 1;
    for (let x = 0; x < W; x++) {
        while (x > points[i][0]) i++;
        const [l,h] = points[i-1], [r,k] = points[i], t = (x-l)/(r-l);
        const s = t + .45 * (t*t*(3-2*t)-t);
        heights[x] = h + (k-h)*s + grit*(6*n(x/30)+3*n(x/8)+1.2*n(x/2));
    }
    const height = x => heights[clamp(Math.round(x),0,W-1)];
    for (let x = 0; x < W; x++) {
        const y0 = BASE-Math.round(height(x));
        const lean = fan ? clamp((x-fan)*.005,-.7,.7) : -.12;
        let start = y0, last;
        for (let y = y0; y <= BASE; y++) {
            const d = y-y0;
            const u = x-lean*d + .08*d*n(x/44) + grit*(2*n(y/16)+n(y/4));
            const slope = (height(u+3)-height(u-3)) / 6;
            const shade = .47 + fold*(.17*slope + .22*n(u/11) + .1*n(u/3) + .06*n(u+y/3));
            const fog = Math.max(0, 1 - (BASE-y)/58);
            const k = clamp(Math.floor((shade*(1-fog)+.42*fog) * palette.length),0,palette.length-1);
            let ink = palette[k];
            if (BASE-y > cap + 14*n(u/9) + 5*n(u/3))
                ink = shade > .55 ? 'f4e8d7' : shade > .32 ? 'd8e1de' : 'c0d0d6';
            if (y === BASE || ink !== last) {
                if (y > start) p.r(x,start,1,y-start,last);
                start = y; last = ink;
            }
        }
    }
    return x => BASE - Math.round(height(x));
}

// The shore at the foot of the Gulf, Manhattan, the Yangtze delta and
// Lake Michigan remains level. The small variations are tree canopies or
// distant structures. Preserve an unbroken horizon under the moving layers.
function plain(p,seed,base,colours,treeLine) {
    const W = p.width;
    const [far,coast,leaf] = ramp(colours), r=random(seed*7), n=noise(seed);
    p.r(0,320-base,W,base,far);
    p.r(0,320-Math.ceil(base*.52),W,Math.ceil(base*.52),coast);
    if(!treeLine) return;
    for(let x=0;x<W;x+=3+Math.floor(r(4))) {
        const h = Math.round(base*.58+treeLine*(.65+.35*n(x/69)) +r(3));
        p.oval(x,BASE-h,3+Math.floor(r(4)),3,leaf);
        p.r(x-3,BASE-h,7,h,leaf);
    }
}

function terrain(id,p,seed) {
    const W = p.width;
    const band = (knots,colors,style) => ridge(p,seed+=193,knots,colors,style);
    switch (id) {
    case 'tokyo':
        // A single, distant Fuji. The upper, truncated cone steepens toward
        // a short, almost level summit, above a much softer Kanto skyline.
        band([[0,17],[500,25],[601,73],[683,98],[740,110],[793,126],[835,145],[876,176],[883,181],[886,184],[890,183],[899,184],[904,182],[912,177],[949,147],[997,122],[1065,103],[1149,76],[1270,56],[1752,38],[2263,30],[W,17]],
            '8aa4be 96adc4 a6bad0 aec6d8 c7d4e0',{grit:.14,cap:155,fold:.85,fan:894});
        band([[0,31],[336,57],[603,40],[797,72],[851,89],[907,91],[962,79],[1010,82],[1213,62],[1380,47],[1477,58],[1908,55],[2227,67],[W,31]],
            '829caf 89a4b8 94aec1 9fb8c8',{grit:.64,fold:.7});
        break;
    case 'dubai':
        plain(p,seed,20,'edd9bd e7cda9 c7af92',0);
        // Low wind-swept sand ridges, below the first row of towers.
        band([[0,4],[282,13],[523,9],[721,12],[839,7],[897,10],[1016,8],[1118,14],[1257,10],[1536,6],[2134,11],[W,4]],
            'd7b18b e2be99 f1cfab f3d3ad',{grit:.1,fold:.55});
        break;
    case 'hawaii': {
        // Waikiki faces the long sloping rim of Leahi. The summit is near
        // its seaward end. The lower eroded ash beds turn ochre in sunlight.
        band([[0,8],[126,58],[271,82],[356,119],[418,102],[559,111],[676,142],[763,127],[845,81],[944,51],[1045,28],[1160,12],[1270,6],[1702,5],[2006,22],[2177,103],[2330,50],[W,8]],
            '639096 79a9a7 8eb6af 9bbbb4 abc6ba',{grit:.7,fan:666});
        const rim = band([[0,12],[300,22],[506,17],[645,22],[745,54],[811,80],[857,94],[910,102],[957,103],[989,110],[1018,125],[1036,138],[1044,143],[1055,141],[1064,130],[1073,123],[1080,110],[1093,102],[1116,68],[1152,37],[1198,21],[1270,7],[1517,3],[1900,6],[2188,25],[2370,36],[W,12]],
            '4d6158 646b52 7b8159 90945b ab9d68 c0ad75 e1bc80',{fan:1018,grit:.45,fold:1.04});
        const r=random(seed+21);
        // Shallow parallel runnels on the crater's dry outer flank.
        for(let x=777;x<1126;x+=5+Math.floor(r(9))) {
            const y=rim(x)+6+r(9), reach=Math.floor(r(48));
            const end=Math.min(BASE,y+18+reach);
            p.line(x,y,x+(x-1018)*.16,end,'696c54');
            if (r()>.5) p.line(x-1,y+4,x+(x-1018)*.16-2,end,'ae9b64');
        }
        const brush=band([[0,6],[214,19],[390,9],[552,13],[692,25],[801,27],[922,31],[1030,28],[1067,44],[1126,21],[1205,9],[1381,3],[1752,6],[2206,12],[W,6]],
            '2b635f 316f61 407e60 568c62 709f5e 97b567',{grit:.35,fold:.94});
        for(let x=701;x<1190;x+=3) {
            const y=brush(x);
            p.oval(x,y,4,2+Math.floor(r(4)),r()<.5?'35715f':'37765f');
            if(r()>.3) p.r(x-2,y-2,3,1,'79a868');
        }
        break;
    }
    default:
        regionalTerrain(id,p,seed,band);
    }
}

// Bands of houses are painted into the ground they sit on. Windows share
// that layer's light mask, so hillside streets never slide off the contour.
function district(p,seed,ground,clusters,coastal) {
    const r = random(seed*17);
    const walls = ramp(coastal ? 'd6d3bf c8c7c0 f1d7b3 d5b59f aac3c2' : 'b3c2c8 c4c5c6 e0d5be bbc8cc d4d3ca');
    const roofs = ramp(coastal ? 'b9826b 7d8695 a06d61 826561' : '536e84 7e7480 6b8494 8f7876');
    for (const [left,right,rows] of clusters) {
        for(let j=0;j<rows;j++) {
            for(let x=left+r(15);x<right;x+=7+r(5)) {
                if(r()<.14) continue;
                const y = ground(x)+6+j*7+Math.floor(r(4));
                if (y>313) continue;
                const w=5+Math.floor(r(5)),h=4+Math.floor(r(coastal?6:8));
                const roof = roofs[Math.floor(r(roofs.length))];
                p.r(x,y-h,w,h,'748994');
                p.r(x,y-h,w*.68,h,walls[Math.floor(r(walls.length))]);
                p.r(x-1,y-h-1,w+2,1,roof);
                if (coastal) p.r(x+1,y-h-2,w-2,1,roof);
                else p.r(x+1,y-h-3,3,2,'93a0ad');
                for (let k=1;k+2<h;k+=3) {
                    p.r(x+1,y-h+k,1,2,'79919f');
                    p.r(x+3,y-h+k,1,2,'7c8e9a');
                    if (r()<.32) p.light(x+1,y-h+k,1,1,'ffd8a4',.28+r(.54));
                }
                if(r()<.52) {
                    p.oval(x-1,y-2,2,3,'4a7375');
                    p.r(x-2,y-5,2,2,'71907a');
                }
            }
        }
    }
}

function regionalTerrain(id,p,seed,band) {
    const W = p.width;
    switch (id) {
    case 'osaka':
        // Long, low Ikoma ridge behind the level Osaka basin.
        band([[0,28],[174,49],[465,42],[694,57],[806,54],[911,66],[990,68],[1039,72],[1120,66],[1286,55],[1380,49],[1460,31],[1536,45],[1908,35],[2227,46],[W,28]],
            '8e98b1 9ba8bf acb5c5 b9bdc7',{grit:.32,fold:.65});
        break;
    case 'seoul': {
        // Namsan sits in the middle distance below the remote granite caps.
        band([[0,22],[268,67],[410,62],[648,124],[793,68],[901,113],[916,126],[957,103],[1056,84],[1156,115],[1180,121],[1210,133],[1230,149],[1243,136],[1260,141],[1290,115],[1386,82],[1499,127],[1760,62],[2025,104],[2238,70],[2450,91],[W,22]],
            '969dbb a3acc6 adb8cc b8c4d2 cbd0d9',{grit:.87,fan:1189});
        const slope = band([[0,24],[212,76],[366,47],[552,93],[804,74],[915,94],[968,128],[991,157],[1019,166],[1058,162],[1118,143],[1187,93],[1305,87],[1457,74],[1579,110],[1776,65],[2012,90],[2199,72],[2328,83],[W,24]],
            '5c7e82 6d8b8b 7d9898 83a5a0 94b0ac',{fan:1020,grit:.43});
        district(p,seed,slope,[[39,233,3],[440,555,4],[840,949,6],[961,991,4],[1145,1255,6],[1275,1488,4],[1664,1790,5],[2100,2270,4]],false);
        break;
    }
    case 'abu-dhabi':
        // Narrow strips of coral sand and mangroves across the lagoon.
        plain(p,seed,10,'ebdbb3 d2c69a 82a78d',6);
        p.r(0,314,W,3,'f3e7c7');
        p.r(0,317,W,3,'8ab6ae');
        break;
    case 'new-york':
        plain(p,seed,11,'c2ced5 93acb6 6a8891',9);
        break;
    case 'shanghai':
        plain(p,seed,13,'c6ced8 93a9b5 7a979f',9);
        break;
    case 'hong-kong': {
        // Wooded hills fall away towards the western harbour channel.
        band([[0,50],[165,144],[315,109],[469,190],[614,121],[801,127],[909,164],[989,190],[1049,215],[1087,213],[1116,202],[1180,183],[1259,155],[1336,169],[1390,170],[1455,122],[1490,81],[1540,43],[1580,52],[1650,95],[1730,140],[1860,123],[2115,160],[2372,98],[W,50]],
            '548087 648f93 77a1a1 83aea6 94b7ac',{grit:.68,fan:1076,fold:1.04});
        const slopes=band([[0,41],[191,92],[609,57],[789,95],[894,122],[962,141],[1050,121],[1099,139],[1164,157],[1243,134],[1323,96],[1464,58],[1510,26],[1544,14],[1603,41],[1701,71],[2123,85],[2313,124],[W,41]],
            '395c67 467374 527e78 638e78 79a17b',{grit:.63,fan:1167});
        district(p,seed,slopes,[[469,507,2],[928,989,2],[1121,1168,2],[1178,1244,2],[1442,1481,2],[1960,2023,2]],false);
        break;
    }
    case 'beijing':
        // Thin bands of Western Hills, receding south-east into the plain.
        band([[0,34],[145,71],[326,59],[497,80],[595,67],[759,86],[829,80],[914,93],[971,80],[1005,85],[1091,64],[1189,74],[1302,52],[1512,51],[1765,39],[1825,44],[2138,26],[2330,29],[W,15]],
            'a6aabb b2b7bf bfc4c1 c6c6bd d7d1c7',{grit:.68,fan:928,fold:.73});
        band([[0,13],[230,44],[419,48],[602,62],[750,53],[893,71],[942,62],[1049,44],[1206,56],[1396,36],[1508,41],[1757,29],[1893,32],[2214,16],[2427,23],[W,13]],
            '888e92 939ca0 99a097 a7aaa0',{grit:.54});
        break;
    case 'las-vegas':
        // The Spring Mountains rise in long shoulders above a flat valley.
        band([[0,52],[183,85],[372,98],[492,134],[598,133],[662,145],[737,130],[790,116],[823,119],[861,147],[916,166],[943,178],[972,159],[999,165],[1056,133],[1131,146],[1159,162],[1190,173],[1211,169],[1274,134],[1320,146],[1366,129],[1407,122],[1454,113],[1570,161],[1629,149],[1661,151],[1714,129],[1820,109],[1925,146],[2112,121],[2358,75],[W,52]],
            '916f92 a0809b b1899d c498a1 d6a5a1',{fold:1.04,grit:.9,fan:1173});
        band([[0,12],[162,37],[345,31],[577,66],[758,64],[829,79],[935,68],[989,48],[1003,59],[1027,61],[1043,66],[1059,58],[1127,51],[1240,66],[1397,38],[1535,69],[1764,37],[2198,51],[W,12]],
            '936d7b b78082 ca9288 e5a589 ecb68f',{grit:.57});
        plain(p,seed,19,'d9a080 e9b488 a78366',0);
        break;
    case 'san-francisco': {
        // Looking east through the Golden Gate. The animated inner bay
        // covers the bottom 23 rows. Leave a low saddle behind Alcatraz.
        const water=297, r=random(seed+351), n=noise(seed+173);
        band([[0,42],[158,79],[267,66],[486,89],[617,72],[705,58],[778,65],[873,63],
            [935,57],[1006,61],[1123,54],[1194,58],[1239,51],[1270,53],[1310,48],
            [1361,43],[1406,47],[1457,57],[1525,62],[1592,56],[1647,67],[1728,58],
            [1834,61],[2002,44],[2223,49],[2417,63],[W,42]],
            '97aec7 a3b8cd afc2d2 bbcbd6 c9d6d9',{grit:.25,fold:.65});
        // Haze separates the East Bay ridgelines from the low foothills.
        band([[0,31],[236,59],[345,40],[530,65],[650,40],[774,50],[907,44],
            [955,49],[1001,44],[1135,46],[1211,38],[1240,41],[1268,38],[1293,42],
            [1324,35],[1371,32],[1407,37],[1431,34],[1475,43],[1507,52],[1573,45],
            [1670,53],[1813,44],[1971,37],[2119,53],[2375,47],[W,31]],
            '6589ae 7798b6 86a4be 96b1c2 a5bdc9',{grit:.25,fold:1.04});
        // A thin, blue-grey band of distant blocks, with the most distinct
        // silhouettes running along the shore to the south of Berkeley.
        for(let x=0;x<W;x+=1+Math.floor(r(3))) {
            const y=water-2-Math.round(2*n(x/19)+r(4));
            const c=r()<.5?'839eb1':'9fb7c3';
            p.r(x,y,2,water-y+1,c);
            if(r()<.6) p.r(x,y,1,1,'c0cdd0');
            if(r()<.15) p.light(x,y+1,1,1,'c9dfef',.34+r(.52));
        }
        // Tiburon and Belvedere recede to the left of Raccoon Strait.
        const cape=band([[0,27],[151,77],[226,48],[323,58],[510,71],[584,60],
            [660,85],[730,82],[778,64],[828,72],[876,58],[909,64],[929,57],
            [944,48],[960,45],[974,33],[985,30],[994,18],[1060,8],
            [1720,9],[1850,36],[2010,57],[2081,43],[2186,65],[2276,44],[2418,50],[W,27]],
            '587993 668da0 729a9e 83a5a3 9eb5a6 b9c6a9',{grit:.27,fold:1.18,fan:896});
        // Pale cottages follow the contours. Individual roofs are only
        // two or three pixels here, far smaller than the city foreground.
        for(const [left,right] of [[85,294],[329,428],[525,700],[792,978],[1890,2113],[2273,2485]]) {
            for(let j=0;j<7;j++) for(let x=left+r(9);x<right;x+=4+r(6)) {
                if(n(x/18+j/3)<-.36 || r()<.24) continue;
                const y=cape(x)+5+j*4+Math.floor(r(4)),w=2+Math.floor(r(3));
                if(y>=water-1) continue;
                p.r(x,y-2,w,3,'577a8e');
                p.r(x,y-2,w-1,2,r()<.52?'dcd4ba':'aec1be');
                p.r(x-1,y-3,w+1,1,r()<.3?'a68978':'77939e');
                if(r()<.35) p.light(x,y-1,1,1,'ffdaa0',.32+r(.44));
            }
        }
        // Angel Island. The summit of Mount Livermore breaks above the
        // wooded shoulders, with dry grass on the exposed western ridges.
        const summit=1108;
        const island=band([[0,0],[984,0],[1000,20],[1007,31],[1027,40],[1041,55],
            [1059,61],[1071,60],[1082,69],[1094,73],[1104,82],[1113,83],[1126,78],
            [1145,71],[1162,56],[1176,53],[1187,47],[1201,46],[1218,36],[1239,31],
            [1248,20],[1264,0],[W,0]],
            '436881 517989 628988 77988a 92a989 a8b68c bbc093',{fan:summit,grit:.22,fold:1.25});
        // Groves of oaks and eucalyptus break up the grass in the gullies.
        // Clusters follow the same radial folds as the upper slopes.
        for(let x=1005;x<1245;x+=2) {
            const y0=island(x);
            for(let y=y0+1;y<water-1;y+=2) {
                const u=x-(x-summit)*.005*(y-y0);
                const shade=n(u/10+y/27)+.48*n(u/4-y/7)+.28*n(y/6)+.24*r();
                if(shade<.95-(y-y0)/55 || (x>1054 && x<1090 && y>282)) continue;
                p.oval(x,y,1+Math.floor(r(2)),1+Math.floor(r(2)),shade>.86?'456e7b':'527d7e');
                if(r()<.36) p.r(x-1,y-1,2,1,r()<.3?'87a58b':'689786');
            }
        }
        const lip=band([[0,0],[996,7],[1005,25],[1031,36],[1050,38],[1067,33],[1085,35],
            [1118,46],[1139,43],[1150,36],[1188,30],[1199,33],[1239,26],[1250,15],[1284,0],[W,0]],
            '3d6478 467682 588886 74998a 90a993',{grit:.24,fold:1.22,fan:1118});
        // Camp Reynolds' pale western waterfront buildings are the only
        // close cluster here. Let the undeveloped tip fall away to the bay.
        for(const x of [1053,1060,1066,1072,1078,1084]) {
            const y=Math.min(water-4,lip(x)+7);
            p.r(x,y,5,3,'688494');
            p.r(x,y,4,2,'e6d9bb');
            p.r(x-1,y-1,6,1,'a76f59');
            p.r(x+1,y-2,2,1,'c28569');
            p.r(x+2,y,1,2,'698897');
            if(r()<.52) p.light(x+1,y+1,1,1,'ffdc9c',.48);
        }
        for(let x=1005;x<1243;x+=3+Math.floor(r(6))) {
            p.r(x,water-1,2+Math.floor(r(4)),1,r()<.8?'476979':'a1ada2');
        }
        break;
    }
    case 'chicago':
        plain(p,seed,3,'91b6cc 759dac 6b8c96',0);
        break;
    default: throw new Error('Undefined landscape: '+id);
    }
}

// Quay / boulevard design. Curb, masonry, rail, metal trim, flowers,
// planting frequency, and a piece of street furniture for this location.
const street = {
    tokyo: ['ccd2d1 7790a3 354964 728ea5 e75566',.45,'vendor'],
    osaka: ['e8c99e 9a7771 4c414e 906759 f07a50',.48,'lantern'],
    seoul: ['c9d2cd 83969f 384f5c 779195 f1a4aa',.73,'glass'],
    dubai: ['f8d9af c79c7a 88674f e5b67b ee6c70',.69,'arcade'],
    'abu-dhabi': ['ffedcc d7b892 896742 f9d597 e95a92',.81,'arcade'],
    'new-york': ['d7c6ae 927566 374051 6b727a f9ae52',.43,'bench'],
    shanghai: ['c8d1d1 818c9b 405775 667ea1 c883b8',.52,'glass'],
    'hong-kong': ['cbd0ba 879b94 2f5560 648689 e98d52',.49,'vendor'],
    beijing: ['ead2a8 b09973 814337 b35a3d e55242',.68,'lantern'],
    'las-vegas': ['f2c69f a97e7d 55475d df9970 fe6bb0',.38,'marquee'],
    'san-francisco': ['ecd0ae 967662 364950 638883 f9b45d',.5,'bench'],
    chicago: ['e1d3bb 7c8b91 35485a 779297 ffd073',.56,'bench'],
    hawaii: ['fce1a4 af9064 604c45 996e50 fb7066',.79,'beach']
};

function shore(id,p,seed) {
    const W = p.width;
    const r = random(seed+781);
    const [colors,growth,style] = street[id];
    const [lip,stone,dark,trim,flower] = ramp(colors);
    const beach = style==='beach', desert = style==='arcade' || style==='marquee';
    const plant = beach ? ramp('13474a 1c6857 399359 7bb54e') :
        desert ? ramp('2c5042 4e7345 729459 a3b762') : ramp('244453 30615b 4b8063 88a660');
    const paving = style==='bench' ? 8 : desert ? 19 : 14;
    p.r(0,51,W,9,stone);
    p.r(0,51,W,1,lip);
    p.r(0,55,W,2,dark);
    p.r(0,57,W,3,lip);
    for(let x=0;x<W;x+=paving) {
        p.r(x,52,1,3,dark);
        p.r(x-1,58,1,2,stone);
        p.r(x+1,52,paving-1,1,trim);
    }
    if (beach) {
        // Coral sand, scattered basalt at the water's edge and a low boardwalk.
        for(let x=0;x<W;x+=5) {
            const h=Math.floor(r(4));
            p.oval(x,48,7,h+2,'f5ddaa');
            p.oval(x,51,7,h+3,'e5bd7f');
            if (r()<.32) {
                p.oval(x,48,4,h+1,'54595c');
                p.r(x-2,47-h,3,1,'949086');
            }
        }
        p.r(0,54,W,1,trim);
        for(let x=3;x<W-8;x+=10) {
            p.r(x,47,2,9,dark); p.r(x,47,1,7,trim);
            p.line(x,48,x+5,50,dark); p.line(x+5,50,x+10,48,dark);
        }
    } else if (id==='dubai') {
        p.r(0,47,W,6,stone); p.r(0,47,W,1,lip); p.r(0,48,W,1,trim);
        for(let x=1;x<W;x+=12) {
            p.r(x,45,3,9,trim); p.r(x,45,1,9,lip); p.r(x-1,44,5,1,lip);
            p.r(x+6,50,4,2,dark); p.r(x+7,49,2,4,trim);
        }
    } else {
        const spacing = style==='bench' ? 8 : 13;
        p.r(0,46,W,1,trim);p.r(0,47,W,1,dark);p.r(0,50,W,1,trim);
        for(let x=1;x<W;x+=spacing) {
            p.r(x,46,1,8,dark); p.r(x-1,45,3,1,trim);
            if(style==='bench') p.r(x+4,48,1,3,dark);
            if(style==='glass') p.r(x+1,48,spacing-1,2,'8abbaeba');
            if(style==='lantern') p.r(x-1,44,3,1,lip);
        }
    }

    function planter(x,w) {
        const high = r()<.2;
        for(let j=2;j<w-2;j+=3) {
            const x1=x+j;
            const low=style==='marquee' && x1>667 && x1<710;
            const h=2+Math.floor(r(low ? 1 : high ? 11 : 6));
            p.r(x1-2,55-h,5,h,plant[0]);
            p.oval(x1,55-h,3,3,plant[1]);
            p.oval(x1-1,54-h,2,2,plant[2]);
            p.r(x1-1,52-h,2,1,plant[3]);
            if (beach || r()<.3) {
                p.r(x1,53-h,2,1,flower);
                p.r(x1+1,52-h,1,1,'ffdfa0');
            }
        }
        p.r(x-1,54,w+2,1,lip); p.r(x,55,w,3,dark); p.r(x,55,w-2,2,stone);
        p.r(x,55,1,2,lip);
    }
    function bench(x) {
        for(let j=0;j<3;j++) p.r(x,49+j*2,16,1,trim);
        for(let dx of [2,13]) p.r(x+dx,49,1,9,dark);
        p.r(x-1,54,18,1,dark);p.r(x,53,16,1,'b68b69');
    }
    function vendor(x) {
        const steel = r()<.45 ? 'bf5e59' : '7795b4';
        p.r(x,37,11,21,dark); p.r(x,37,9,20,steel);
        p.r(x,37,9,1,lip);p.r(x+1,39,7,7,'e9e9cf');
        p.light(x+1,39,7,7,'ffe8b6',.14);
        for(let y=40;y<=43;y+=3) for(let j=2;j<=6;j+=2)
            p.r(x+j,y,1,2,r()<.5?'bf5753':'4783b1');
        p.r(x+6,47,2,2,dark);p.r(x+1,52,7,3,dark);
        p.light(x+7,47,1,1,'8df5b2',.17);
    }
    // Small local cues above the curb. Keep the two travel lanes unobstructed.
    function cycle(x,color) {
        for(const dx of [0,8]) {
            p.oval(x+dx,55,2,2,dark); p.oval(x+dx,55,1,1,stone);
        }
        p.line(x,55,x+2,51,color); p.line(x+2,51,x+8,55,color);
        p.r(x+1,51,6,1,color); p.r(x+6,49,1,5,dark); p.r(x+1,50,3,1,dark);
    }
    function ring(x) {
        p.r(x,41,2,16,dark);
        p.oval(x,44,4,4,'de6244');p.oval(x,44,2,2,'b9c9c4');
        for(const dy of [-4,3]) p.r(x-1,44+dy,2,2,'fff2e1');
        for(const dx of [-4,3]) p.r(x+dx,43,2,2,'fff2e1');
    }
    function streetCue(x) {
        switch(id) {
        case 'tokyo':
            // Curved street mirror on a vermilion post, parked bicycles.
            p.r(x,34,2,24,'d4693e'); p.oval(x,34,5,5,'cf623c');p.oval(x,34,4,4,'7193b5');
            p.r(x-3,32,4,2,'cbe2ed');p.r(x,39,1,9,'ffe4b9');
            cycle(x+6,'b0433d');cycle(x+14,'445f79');break;
        case 'osaka':
            // Canal balustrade with paired lantern posts.
            for(let d of [0,18]) {
                p.r(x+d,34,2,24,'704538');p.r(x+d-2,34,6,7,'b33229');
                p.r(x+d-1,34,4,7,'eb7049');p.r(x+d-2,33,6,1,dark);
                p.light(x+d-1,34,4,7,'ff9256',.18);
            }
            break;
        case 'seoul':
            for(let d=0;d<=20;d+=4) p.r(x+d,51,1,7,trim);
            cycle(x,'298779');cycle(x+8,'46af9b');break;
        case 'dubai':
            // Smooth, enclosed silver and glass transit shelter.
            p.r(x+1,40,30,18,'9ca6a6');p.r(x+2,40,28,16,'367d93');
            for(let j=2;j<30;j+=6) p.r(x+j,40,1,16,'d4dade');
            p.r(x,37,32,4,'cbc9bf');p.r(x+1,37,30,2,'f3efdf');
            p.r(x,39,32,1,'913e3c');p.r(x+2,51,28,1,'85c9d1');
            p.light(x+4,41,23,1,'caf5f0',.26);break;
        case 'abu-dhabi':
            // Corniche shade sails between pale masts.
            for(let d of [0,21,42]) p.r(x+d,33,1,25,'b9a98b');
            p.poly([[x,33],[x+22,41],[x+42,33],[x+35,43],[x+14,43]],'f8efd3');
            p.line(x+14,43,x+35,43,'d1bb89');
            bench(x+6);cycle(x+28,'277f84');break;
        case 'new-york':
            // Green steel park furniture and a curbside fire hydrant.
            bench(x); p.r(x,49,16,2,'315c54');
            p.r(x+24,50,4,8,'8f3433');p.r(x+24,50,2,8,'dc5840');
            p.r(x+22,53,8,2,'b74336');p.r(x+25,49,2,1,'e1684a');
            p.r(x+23,57,6,1,dark); break;
        case 'shanghai':
            // A cluster of round milky globes on a Bund-style lamp post.
            p.r(x-1,28,3,30,dark);p.r(x-2,53,5,5,dark);p.r(x-8,34,17,2,dark);
            for(let d of [-8,0,8]) {
                const y=d===0 ? 24 : 30;
                p.r(x+d-1,y+2,3,4,dark);
                p.oval(x+d,y,3,3,'efe9d2');p.light(x+d-2,y-2,5,5,'ffdc8d',.13);
            }
            break;
        case 'hong-kong':
            p.r(x,34,2,24,'6b7678');p.oval(x,34,4,4,'ab443d');
            p.r(x-3,33,7,3,'f3d9b4');p.r(x-2,40,6,9,'f6efdb');
            for(let j=0;j<3;j++)p.r(x-1,41+j*2,4,1,'659a93');
            for(let d of [7,15,23]) {
                p.r(x+d,50,2,8,'2a363b'); p.r(x+d,51,2,2,'f6c151');
            }
            break;
        case 'beijing':
            // Vermilion posts, upturned eaves and a tiled, hip-and-gable roof.
            for(let d of [2,8,26,32]) p.r(x+d,37,2,21,'9e4034');
            p.r(x,35,36,4,'325a66');p.r(x+1,37,34,1,'eac17a');
            p.poly([[x-3,32],[x+4,33],[x+13,26],[x+22,26],[x+30,33],[x+38,32],[x+35,36],[x,36]],'4f5561');
            for(let d=0;d<32;d+=3) p.line(x+d,35,x+11+d*.39,28,'747580');
            p.r(x+10,25,15,2,'a89465');bench(x+9);break;
        case 'las-vegas':
            p.r(x+4,20,3,38,dark);p.r(x+1,22,9,26,'722e4e');
            p.r(x,22,11,1,'efb655');p.r(x,48,11,1,'efb655');
            for(let d=26;d<45;d+=5) {
                for(let j=-2;j<=2;j++) {
                    p.r(x+5+j,d-Math.abs(j),1,2,'ffc070');
                    p.light(x+5+j,d-Math.abs(j),1,2,'ffae53',.91);
                }
            }
            break;
        case 'san-francisco':
            // Waterfront viewing scopes.
            for(let d of [0,16]) {
                p.r(x+d,44,2,14,'334754'); p.r(x+d-2,56,6,2,'384854');
                p.oval(x+d,43,3,3,'94a2a3');p.r(x+d-3,42,7,2,'d6d2bc');
                p.r(x+d-5,42,2,2,dark);p.r(x+d+3,41,2,4,dark);
            }
            break;
        case 'chicago':
            ring(x);cycle(x+9,'2997b6');break;
        case 'hawaii':
            // Upright rental surfboards behind the sand.
            for(let j=0;j<4;j++) {
                const u=x+j*5,y=42+j%2*4;
                p.oval(u,y,2,55-y,['ef915f','31b5be','f5c95c','f4e4cc'][j]);
                p.r(u,y-7,1,17,'fff3cc');p.r(u-2,y+4,5,1,'467f96');
            }
            p.r(x-3,51,23,2,'805240');p.r(x-3,51,2,7,dark);p.r(x+18,51,2,7,dark);
            break;
        }
    }

    // Sparser alternates use the same local materials.
    // Reserve the low foreground at the resort entrances for planters. This
    // keeps the castle, Liberty, the ship and the SAHARA pylon in view.
    const clear=[];
    if (style==='marquee') {
        const {strip:v}=require('./vegas-scale.cjs');
        for (const [centre,radius] of [[v.luxor,62],[v.excalibur,65],[v.newYork,88],
            [v.mgm,28],[v.hollywood,31],[v.rio,58],[v.eiffel,33],[v.paris,29],
            [v.guitar,32],[v.treasure,44],[v.trump,38],[v.fontainebleau,63],[v.sahara,56],[v.strat,31]])
            clear.push([centre-radius,centre+radius]);
    }
    const frontage=[];
    for(let x=8;x<W-74;x+=Math.floor(85+r(90))) {
        const detail = r();
        if (clear.some(([a,b])=>x+37>=a && x-2<=b)) {
            planter(x,23);
        } else if ((x>865 && x<1115) || detail<.22) {
            frontage.push(x);
            streetCue(x);
        } else if (detail<.3) {
            planter(x,32);
        } else if (detail<.43) {
            bench(x);
            planter(x+20,17);
        } else if (style==='vendor') {
            vendor(x);if(r()<.6) vendor(x+12);
        } else if (style==='lantern') {
            for(let dx of [0,35]) p.r(x+dx,33,2,25,dark);
            p.r(x-2,33,41,2,trim);p.r(x-3,33,43,1,lip);
            for(let dx=6;dx<34;dx+=8) {
                p.r(x+dx,35,1,10,dark);
                p.oval(x+dx,40,2,3,flower);
                p.r(x+dx-1,38,1,4,'ffac60');
                p.light(x+dx-1,38,3,5,'ff7a47',.24);
            }
            bench(x+10);
        } else if (id==='abu-dhabi') {
            streetCue(x);
        } else if (style==='arcade') {
            for(let dx=0;dx<=40;dx+=10) {
                p.r(x+dx,36,3,22,stone); p.r(x+dx,36,1,21,lip);
                p.r(x+dx-1,36,5,3,trim);p.r(x+dx-1,55,5,3,stone);
            }
            p.r(x-2,34,47,3,trim);p.r(x-2,33,47,2,lip);
            for(let dx=0;dx<=42;dx+=5) p.r(x+dx,31,2,3,lip);
            planter(x+5,31);
        } else if (style==='glass' || style==='marquee') {
            p.r(x,37,35,18,'88abc1b3');
            p.line(x+2,46,x+9,37,'b4d2de');p.line(x+2,49,x+11,37,'b4d2de');
            for(let dx of [0,12,24,34]) p.r(x+dx,37,1,21,dark);
            p.r(x-2,34,39,4,dark);p.r(x-2,34,39,1,lip);
            p.r(x-1,35,37,2,flower);p.light(x-1,35,37,1,flower,.18);
            if (style==='marquee') {
                for(let dx=0;dx<36;dx+=4) p.light(x+dx,37,2,1,'ffda60',.91);
            }
            bench(x+3);
        } else if (beach) {
            const cap = r()<.5 ? flower : '3aa9b3';
            p.r(x+10,38,1,19,dark);
            p.poly([[x,43],[x+10,37],[x+21,43]],cap);
            p.poly([[x+7,43],[x+10,37],[x+13,43]],lip);
            p.r(x-1,43,23,1,dark);
            bench(x+2);
        } else {
            bench(x);
            p.r(x+23,50,5,8,dark);p.r(x+22,49,7,1,trim);
        }
        if (r()<growth) planter(x+48,25);
    }
    for (let x=2;x<W;x+=29) {
        if (r()<growth*.42 && !frontage.some(start=>x+28>=start-9 && x<=start+43))
            planter(x,14+Math.floor(r(13)));
    }

    // Low path lights in the paving never turn on as a single uniform strip.
    for (let x=13;x<W;x+=47) {
        p.r(x,55,2,4,dark);
        p.r(x,55,2,1,lip);
        p.light(x,55,2,1,'ffdfa6',.18+r(.5));
    }

    if(['seoul','abu-dhabi','chicago','new-york'].includes(id)) {
        const path = id==='abu-dhabi'?'3ba9a5':id==='seoul'?'a66359':'4d937b';
        p.r(0,58,W,2,path);
        for(let x=2;x<W;x+=42)p.r(x,58,8,1,lip);
    }
    // The animation code uses a fixed wheel line on y=66.
    p.r(0,60,W,9,'475562'); p.r(0,60,W,2,'334456'); p.r(0,68,W,1,'d3b47f');
    p.r(0,69,W,3,'223447');
    for(let x=0;x<W;x+=24) p.r(x,64,10,1,'9aa7ad');
    for(let x=10;x<W;x+=103) {
        p.r(x,59,7,2,dark);
        for (let j=0;j<7;j+=2) p.r(x+j,59,1,2,'202c37');
        p.r(x+2,66,5,1,'58616c');
    }
}
// A cel-shaded bank of individually placed cloud lobes. Layering a second,
// scalloped row in front gives each sheet its own sunward lip and shadow.
const banks = [
    [[34,54,23,5],[64,47,19,12],[80,41,20,19],[109,36,23,21],[128,32,28,24],[153,38,19,18],[168,47,21,14],[202,51,25,9],[227,58,16,3]],
    [[25,66,14,4],[54,61,24,7],[81,60,25,14],[101,49,21,24],[124,52,24,23],[152,62,20,11],[166,57,17,13],[193,60,19,10],[212,68,31,3]],
    [[26,44,18,3],[59,42,19,6],[82,43,32,8],[110,38,30,13],[143,38,19,12],[169,32,24,17],[192,37,18,10],[211,42,22,6]],
    [[26,67,20,4],[54,65,21,8],[72,56,19,16],[91,58,15,12],[114,66,38,12],[134,52,17,20],[156,42,22,19],[171,34,25,24],[192,48,20,18],[207,61,21,10],[227,68,13,3]]
];
function clouds(p,variant,thin) {
    const startX = variant*256, startY = thin ? 96 : 0;
    const r = random(2401+variant*771+(thin?501:0));
    const n = noise(2473+variant*871);
    const shades = ramp('a7bbd9 b6c9e2 c5d6ea dce7f3 e9f1fb f5faff fffef9');
    const air = (color,a) => color + Math.round(255*clamp(a,0,1)).toString(16).padStart(2,'0');
    // Thin windswept filaments with ragged ends, drawn behind the main banks.
    for(let i=0;i<(thin?19:8);i++) {
        const length = Math.floor(r(94)) + (thin ? 68 : 24);
        const x0 = Math.floor(6+r(244-length)), y0 = thin ? 28+r(20) : 14+r(7)+[52,65,42,66][variant];
        const radius = thin ? .5+r(1.7) : .6+r(.9);
        const opacity = .28+r(.38);
        for(let x=0;x<length;x++) {
            const t = x/length;
            const y = y0 + (thin ? 3*n(x/112+i)+(.5-t)*7 + (126-x-x0)*.09 : 0);
            const weight = Math.sin(t*Math.PI) * (1+.45*n(x/15+i)+.27*n(x/4));
            const h = Math.round(radius*weight);
            if (weight>.05 && h>0 && y-h>0 && y+h<(thin?63:95))
                p.r(startX+x0+x,startY+y-h,1,2*h,air(shades[5],weight*opacity));
        }
    }
    const blobs = thin ? banks[(variant+2)%4].map(([x,y,w,h])=>[x,31+y*.12+(124-x)*.086,w,h*.26]) : banks[variant];
    for (let pass=0; pass<2; pass++) {
        const layer = pass === 0 ? blobs : blobs.slice(1,-1).map(([x,y,w,h]) =>
            [x-8,thin ? y+1 : y+h*.75+5,w*1.1,h*.5]);
        for(let y=2;y<(thin ? 62 : 94);y++) {
            for(let x=3;x<253;x++) {
                const rx = x + 3*n(y/9+x/28) + n(y/4);
                const ry = y + (thin?.35:1)*(2.2*n(x/9+y/27)+n(x/3+y/6)+.48*n(x+y/2));
                let depth = -99,light = 0;
                for(let [cx,cy,w,h] of layer) {
                    const u = (rx-cx)/w, v = (ry-cy)/h;
                    const d = (1-u*u-v*v)*h*.5;
                    if (d>depth) { depth=d; light=-.35*u-.71*v; }
                }
                if (depth < 0) continue;
                const textured = (light+.12*n(x/17+y/9)+.09*n(x/5+y/8));
                const rim = depth<1.6 && light>.22;
                const value = rim?6:clamp(Math.round(3.35+3.4*textured-pass*.44),0,6);
                const opacity = Math.min(1,Math.min(x-3,252-x)/36);
                p.r(startX+x,startY+y,1,1,air(shades[value],opacity*(thin?.51:1)));
            }
        }
    }
}

function palm(p) {
    const r = random(592);
    const trunk = ramp('514945 73614f 957858 bc9a6a e9c182');
    for(let y=193;y<256;y++) {
        const t = (y-193)/62;
        const x = Math.round(35+5*t+2*Math.sin(t*Math.PI));
        const w = Math.round(3+2*t);
        p.r(x-1,y,w,1,trunk[0]);
        p.r(x-1,y,w-1,1,trunk[1+Math.floor((y%4)/2)]);
        p.r(x-1,y,1,1,trunk[y%4===0 ? 2:3]);
        if (y%4===0) p.r(x-2,y,w-1,1,trunk[3]);
    }
    p.r(36,254,9,2,trunk[0]); p.r(37,253,5,1,trunk[2]);
    // The local droop and midrib angles define each individual frond.
    const leaf = ramp('183f46 1d5951 36745a 569465 86b05d b6ce6b');
    for(const [dx,dy,lift,tone] of [[-8,-22,5,2],[13,-20,7,2],[-28,-11,11,2],[32,-8,12,2],[-32,4,8,1],[39,5,11,1],[29,14,6,0],[-20,18,5,0],[12,20,2,0],[28,0,9,2],[-27,5,8,2],[-5,12,3,1]]) {
        const length = Math.ceil(Math.hypot(dx,dy));
        for (let i=0;i<length;i++) {
            const t = i/length, sway = Math.sin(t*Math.PI);
            const x = 36+t*dx, y = 193+dy*t-sway*lift;
            const h = Math.floor(sway*(5+r(7))+.8);
            if (t<.84) p.r(x-1,y,3,Math.max(1,Math.floor(h*.38)),leaf[tone+1]);
            p.line(x,y,x+Math.sign(dx)*Math.min(4,Math.ceil(h*.55)),y+h,leaf[tone+(i%3===0?0:1)]);
            p.r(x,y,1,2,leaf[tone+2]);
            if (i%4!==0) p.r(x,y,1,1,leaf[tone+3]);
        }
    }
    for (let i=0;i<7;i++) {
        const x=34+r(5), y=195+r(5);
        p.oval(x,y,1,1,'5f5738');p.r(x-1,y-1,1,1,'cd9c58');
    }
}

function broadleaf(p) {
    const r = random(421);
    const wood = ramp('393e41 554d43 736452 94805f');
    for (let y=213;y<256;y++) {
        const x=117+Math.round(1.4*Math.sin(y/8));
        const w = y<232?4:y<253?6:10;
        p.r(x-(y>252?2:0),y,w,1,wood[0]);
        p.r(x,y,w-2,1,wood[1]); p.r(x,y,1,1,wood[2]);
    }
    for (let i=0;i<9;i++) {
        const x=91+r(54), y=197+r(25);
        p.line(119,240-i,x,y,wood[0]);p.line(120,240-i,x+1,y,wood[1]);
        p.line(119,238-i,x,y-1,wood[3]);
    }
    const c=ramp('153f46 22574d 316a53 498057 659353 87ac5b a8bf65 c5d76d');
    for(const [cx,cy,w,h,top] of [[109,208,20,21,1],[134,201,16,23,1],[116,188,23,19,3],[119,215,16,14,1],[97,215,11,11,2],[139,215,12,10,1],[141,200,9,12,3],[125,182,14,14,4],[108,190,13,14,4],[98,203,13,11,3],[124,203,16,11,3],[110,212,11,8,3]]) {
        p.oval(cx,cy,w,h,c[Math.max(0,top-1)]);
        // Paint clusters from lower right to upper left, allowing narrow gaps
        // between branches and a scattering of individual sunlit leaves.
        for(let a=1;a>=-1;a-=.14) {
            for(let b=1;b>=-1;b-=.17) {
                if (a*a+b*b>1.02) continue;
                const x=cx+b*w+r(3)-1, y=cy+a*h+r(2)-1;
                const k=clamp(Math.floor(top-a-b*.6+r(1.8)),0,6);
                p.oval(x,y,1+Math.floor(r(4)),1+Math.floor(r(3)),c[k]);
                if (r()>.45) p.r(x-2,y-2,1+Math.floor(r(3)),1,c[k+1]);
            }
        }
    }
}

function sprites(p) {
    for(let i=0;i<4;i++) { clouds(p,i,false); clouds(p,i,true); }
    palm(p);
    broadleaf(p);
}

