'use strict';
// A separate near-plane prop. Relative measurements from a frontal view:
// 156 units across the cabinet, 81 down the face, 205 from star tip to base.
// Keep the offset frame and crossbar visible behind the row of silver dollars.
const {Pixels,png}=require('./paint.cjs');
const W=128,H=160,frames=120,cols=12;
const TAU=Math.PI*2;
const mix=(a,b,t)=>[0,2,4].map(i=>{
    const v=c=>parseInt(c.slice(i,i+2),16);
    return Math.round(v(a)+(v(b)-v(a))*Math.min(1,Math.max(0,t))).toString(16).padStart(2,'0');
}).join('');
const letters={
    W:[65,65,65,73,73,42,34],E:[31,16,16,30,16,16,31],
    L:[16,16,16,16,16,16,31],C:[14,17,16,16,16,17,14],
    O:[14,17,17,17,17,17,14],M:[65,99,85,73,73,65,65],
    N:[17,25,25,21,19,19,17],V:[17,17,17,17,10,10,4],
    A:[14,17,17,31,17,17,17],D:[30,17,17,17,17,17,30]
};
const headline={
    L:['1100000','1100000','1100000','1100000','1100000','1100000','1100000','1100000','1100000','1111111','1111111'],
    A:['000111000','000111000','001101100','001101100','001101100','011000110','011111110','011111110','110000011','110000011','110000011'],
    S:['0111110','1111111','1100011','1100000','1111000','0111110','0001111','0000011','1100011','1111111','0111110'],
    V:['110000011','110000011','110000011','011000110','011000110','011000110','001101100','001101100','001101100','000111000','000111000'],
    E:['1111111','1111111','1100000','1100000','1111110','1111110','1100000','1100000','1100000','1111111','1111111'],
    G:['01111110','11111111','11000011','11000000','11000000','11001111','11001111','11000011','11000011','11111111','01111110']
};
// Small connected script with a sloping F, a high loop on the l and a long exit stroke.
const script=[
    '  #######       #        #                   ',
    ' #  #          #        ##                   ',
    '    #    ###   ###  #  ##  ###  #  #   ###   ',
    '  ##### #  #  #  # #  ##  #  # #  #   #      ',
    '   #   #   # #   # #  #   #  # #  #    #     ',
    '   #   #  ## #  # #  ##  ##  ##  ##  #  #  ##',
    '  #     ##  # ##   ##  ##  ##  ##  ## ## ##  ',
    ' #                                           '
];

function draw(index) {
    const day=index===0, still=index<2;
    const t=still?0:(index-2)/frames;
    const p=new Pixels(W,H);
    const r=p.r.bind(p),l=p.line.bind(p);
    const shade=(a,b)=>day?a:b;
    // The soft skirt is behind the opaque painted pixels. A small additive
    // bloom goes over the face later, keeping the lettering high contrast.
    function glow(x,y,rx,ry,c,amount){
        if(day)return;
        for(let j=-ry;j<=ry;j++)for(let i=-rx;i<=rx;i++){
            const a=Math.round(255*amount*Math.max(0,1-(i/rx)**2-(j/ry)**2)**3);
            if(a>0 && (x+i)>=0 && (x+i)<W && y+j>=0 && y+j<H &&
                (p.base[(y+j)*W+x+i]>>>24)<a) r(x+i,y+j,1,1,c+a.toString(16).padStart(2,'0'));
        }
    }
    const pulse=still ? .8 : .5+.5*Math.cos(TAU*3*t);
    glow(64,65,64,43,'ffab38',.66);
    glow(48,27,28,29,'ff4226',.18+.52*pulse);
    for(const x of [35,60]){
        r(x-3,14,7,137,'132637');
        r(x-2,15,5,135,shade('288ab2','136085'));
        r(x-2,15,1,134,shade('74d2ea','42b8d2'));
        r(x+2,15,1,134,shade('0c5889','082e55'));
        r(x-2,85,5,18,shade('126794','287f99'));
        for(const y of [107,137]){
            r(x-2,y,5,1,'123c54');r(x-2,y+1,4,1,shade('60bad2','216e82'));
            r(x-1,y+3,1,1,'afdbe7');r(x+1,y+3,1,1,'afdbe7');
        }
        r(x-4,148,9,4,shade('6e7c86','283043'));
        r(x-4,148,9,1,shade('c6c9bc','67a6bf'));
    }
    r(32,13,31,7,'15354a'); r(33,14,29,5,shade('2a92b1','126385'));
    r(33,14,29,1,shade('b1ebfa','76dfff')); r(34,18,28,1,'09476a');
    // Eight unequal points over the crossbar, with a second hot edge inside.
    const star=[[0,-20],[2,-5],[9,-10],[5,-2],[18,0],[5,2],[10,10],[2,5],
                [0,20],[-2,5],[-10,10],[-5,2],[-18,0],[-5,-2],[-9,-10],[-2,-5]];
    function burst(scale,colour,dy=0){
        const path=star.map(([x,y])=>[48+Math.round(x*scale),27+Math.round(y*scale)+dy]);
        p.poly(path,colour);
        path.forEach(([x,y],i)=>l(x,y,...path[(i+1)%16],colour));
    }
    burst(1.03,shade('683334','882129'),1);
    burst(1,shade('cf2925',mix('e74a27','ffed79',pulse)));
    burst(.84,shade('ef5529',mix('b50b23','ff5026',pulse)));
    const ray=shade('ffb036',mix('ef4220','fff996',pulse));
    star.forEach(([x,y],i)=>{if(i%2===0) l(48,27,48+x*.82,27+y*.82,ray);});
    p.oval(48,27,3,3,shade('bd2028',mix('c3221e','ff8c25',pulse)));
    p.oval(48,27,1,1,shade('f68c29',mix('ff9128','fffed6',pulse)));

    // Rounded ends, pointed top and bottom, a chrome return and a gold chase.
    const path=[[64,39],[112,55],[116,57],[118,61],[118,68],[116,72],[112,74],
        [64,95],[16,74],[12,72],[10,68],[10,61],[12,57],[16,55]];
    const outline=(scale,dy,color)=>{
        const points=path.map(([x,y])=>[Math.round(64+(x-64)*scale),Math.round(66+(y-66)*scale)+dy]);
        p.poly(points,color);
        points.forEach(([x,y],i)=>l(x,y,...points[(i+1)%points.length],color));
    };
    outline(1.03,2,'192737'); outline(1.02,1,shade('8999a4','9d5a28'));
    outline(1,0,shade('ae6433','ca661b'));
    outline(.975,0,shade('ecaa39','ff9726'));
    // Inset by a uniform three pixels along the cabinet normals.
    const inner=[[64,43],[111,58],[114,60],[115,62],[115,67],[113,70],[110,71],
        [64,91],[18,71],[15,70],[13,67],[13,62],[14,60],[17,58]];
    const face=shade('fff9e9','ffeabe');
    p.poly(inner,face);
    inner.forEach(([x,y],i)=>l(x,y,...inner[(i+1)%inner.length],face));
    for(let i=0;i<path.length;i++){
        const [x,y]=path[i],[u,v]=path[(i+1)%path.length];
        const n=Math.max(1,Math.round(Math.hypot(u-x,v-y)/3.3));
        for(let k=0;k<n;k++){
            const a=Math.round(64+(x+(u-x)*k/n-64)*.97);
            const b=Math.round(66+(y+(v-y)*k/n-66)*.945);
            const angle=Math.atan2((b-66)*2,a-64);
            const on=still ? .86 : Math.max(0,Math.cos(angle*12-TAU*8*t))**2;
            if(!day && on>.46) {r(a-1,b,3,1,'ffdd60');r(a,b-1,1,3,'ffdd60');}
            r(a,b,1,1,shade('fff6b8',mix('e37919','fffff8',.18+.82*on)));
        }
    }
    function small(char,x,y,ink,h=7){
        const width=char==='W'||char==='M'?7:5;
        for(let j=0;j<h;j++)for(let i=0;i<width;i++)
            if(letters[char][Math.round(j*6/(h-1))]&(1<<(width-1-i)))r(x-(width-5)/2+i,y+j,1,1,ink);
    }
    for(const [i,ch] of [...'WELCOME'].entries()){
        const x=31+11*i,y=49;
        const hot=still ? .45 : Math.max(0,Math.cos(TAU*(2*t-i/9)))**4;
        p.oval(x,y+1,6,6,shade('61687c','d18154'));
        p.oval(x,y,6,6,shade('929a9e',mix('e69758','ffffe3',hot)));
        p.oval(x,y,5,5,shade('ffffff',mix('ffdfbc','ffffff',hot)));
        r(x-3,y-5,6,1,'fffaf0');
        small(ch,x-2,y-3,shade('cf1826',mix('cb0d25','ff372f',hot)));
    }
    const blue=shade('074785','144094');
    r(34,58,5,1,blue);r(36,59,1,4,blue);
    r(40,58,4,1,blue);r(40,59,1,3,blue);r(43,59,1,3,blue);r(40,62,4,1,blue);
    script.forEach((row,j)=>[...row].forEach((ch,i)=>{if(ch==='#')r(46+i,56+j,1,1,blue);}));
    let cursor=25;
    for(const c of 'LAS VEGAS'){
        if(c===' '){cursor+=3;continue;}
        const rows=headline[c];
        for(let j=0;j<rows.length;j++)for(let i=0;i<rows[j].length;i++){
            if(rows[j][i]==='1')r(cursor+i,65+j,1,1,shade('d91923',j===0?'ff5634':'ed1222'));
        }
        cursor+=rows[0].length+2;
    }
    for(const [i,ch] of [...'NEVADA'].entries())small(ch,45+i*7,78,blue,5);

    // Low island under the posts, with desert planting and two uplights.
    p.oval(50,152,34,2,shade('78594c','152237'));
    r(17,151,66,2,shade('a27459','32354c'));
    r(19,151,61,1,shade('e1b682','845035'));
    for(const [x,s] of [[22,6],[27,4],[46,4],[68,6],[76,4]]){
        for(let i=-3;i<=3;i++)
            l(x,151,x+i*2,151-s+Math.abs(i),i%2===0?shade('42604a','14404b'):shade('718252','1f6261'));
        r(x-1,149,3,2,shade('97aa67','3e8380'));
    }
    for(const x of [32,57]){
        r(x-2,149,4,2,'24283d'); r(x-1,148,3,1,shade('bacccf','fff6b1'));
    }
    return p;
}

function atlas(){
    // Cell zero is daylight. Cell one is a lit still for motion preferences.
    const sheet=new Pixels(W*cols,H*Math.ceil((frames+2)/cols));
    for(let i=0;i<frames+2;i++){
        const src=draw(i);
        const offset=Math.floor(i/cols)*H*sheet.width+(i%cols)*W;
        for(let y=0;y<H;y++)sheet.base.set(src.base.subarray(y*W,(y+1)*W),offset+y*sheet.width);
    }
    return sheet;
}
module.exports=atlas;
if(require.main===module) png(require('node:path').join(__dirname,'../../Assets/Scenery/vegas-sign.png'),[atlas()]);
