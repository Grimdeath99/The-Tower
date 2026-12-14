'use strict';

// Secondary buildings along Tokyo Bay, the Han and the Huangpu. Main towers
// are painted separately. The centre of the composition runs from x=800..1780.
module.exports=function waterfront(id,far,mid) {
    const {round:R, cos, sin, abs, PI}=Math;
    const B=320;
    const glass=['7798b1','b8d5dd','455f82','9abdd1'];
    const pearl=['b1bfcb','f6eddb','627791','c7d2d7'];
    const charcoal=['516782','89a8bf','344464','7793aa'];
    const gold=['c69043','ffdf81','9b5b28','e7a958'];
    // Restrained light patches across curtain walls. Stable between rebuilds.
    function lit(x,y) {
        const h=sin(x*15.25+y*77.1)*871.9;
        return h-Math.floor(h);
    }
    function facade(p,x,y,w,c,{mode='ribs',corner=.65,cap=0,glow='ffde98',step=4}={}) {
        const [base,light,dark,bright]=c;
        for(let v=y;v<B;v++){
            const t=v-y, cut=cap&&t<cap ? R(cap-Math.sqrt(cap**2-(cap-t)**2)) : 0;
            const a=x+cut,b=x+w-cut,joint=x+R(w*corner);
            const band=t%step;
            const reflection=x+R(w*(.77-.54*t/(B-y)));
            p.r(a,v,b-a,1,dark);
            p.r(a,v,joint-a,1,band?base:bright);
            if(band && reflection>a && reflection<joint) p.r(a,v,reflection-a,1,bright);
            if(!band) p.r(joint,v,b-joint,1,base);
            if(mode==='ribs' || mode==='offices'){
                for(let u=a+3;u<b-1;u+=mode==='ribs'?3:7)
                    p.r(u,v,1,1,u<joint?(band?light:bright):base);
            } else if(mode==='balconies' && !band){
                p.r(a-1,v,joint-a+1,1,light);
                p.r(joint,v,b-joint,1,bright);
            }
            if(band===1){
                const row=lit(x,v);
                for(let u=a+1;u<b-2;u+=3){
                    const n=lit(u,v);
                    if(n>.7) p.r(u,v,2,1,u<joint?base:bright);
                    if(n>.69-row*.23) p.light(u,v,2,1,row>.8?'fff0cb':glow,.24+.53*n);
                }
            }
            p.r(a,v,1,1,light);p.r(joint,v,1,1,bright);
        }
        p.r(x+cap,y,w-cap*2,1,light);
        if(y<190)p.light(x+w-cap-2,y,1,1,'ff695e',.27);
    }
    function mast(p,x,y,h) {
        p.r(x,y-h,1,h,'7f8e9c');
        p.r(x-1,y-h,2,1,'b04851');p.light(x-1,y-h,2,1,'f94546',.12);
    }
    function lampLine(p,x,y,w,body,glow) {
        p.r(x,y,w,1,body);p.light(x,y,w,1,glow,.41);
    }
    if(id==='tokyo'){
        // Odaiba facing the Shibaura shore. Mori JP is broad-shouldered, with
        // four rounded corners. Toranomon's sloping roof faces Shiodome.
        for(const [x,y,w] of [[803,193,35],[842,213,24],[887,161,23],[922,127,17],[964,159,27],
            [1086,165,33],[1119,130,21],[1144,146,34],[1210,114,36],[1261,177,29],
            [1439,160,20],[1459,190,30],[1601,134,40],[1652,162,28],[1718,183,25]])
            facade(far,x,y,w,glass,{mode:'offices',step:3});
        facade(far,911,137,29,pearl,{cap:8});
        facade(far,927,87,51,glass,{cap:15,corner:.57,step:3});
        for(const d of [4,12,25,34,41]) {
            const y=89+(d===4?8:3);
            far.r(927+d,y,1,310-y,'ccdae0');
            far.light(927+d,y,1,26,'ffe2a5',.39);
        }
        lampLine(far,940,87,25,'e9e9dc','ffd57d');
        facade(far,1073,123,46,charcoal,{mode:'offices',step:3});
        for(let i=0;i<46;i++){
            const y=123-R(i*.55);
            far.r(1073+i,y,1,124-y,i%4===0?'c7ddde':i<26?'94b6c7':'728aa5');
            far.r(1073+i,y,1,1,'ffefed');far.light(1073+i,y,1,1,'ffd28e',.53);
        }
        // Shinagawa and Shiodome high-rise clusters, with low open gaps between.
        for(const [x,y,w,c] of [[823,186,46,pearl],[863,222,22,charcoal],[1094,201,23,pearl],
            [1121,191,24,glass],[1152,181,31,pearl],[1191,171,32,charcoal],[1225,205,18,pearl],
            [1255,174,32,glass],[1281,189,42,pearl],[1305,214,21,glass],[1382,211,37,charcoal],
            [1408,228,27,glass],[1483,225,17,pearl],[1580,211,28,charcoal],[1611,218,32,pearl],
            [1662,200,26,glass],[1696,201,28,glass],[1730,173,29,pearl]])
            facade(mid,x,y,w,c,{mode:x%2?'offices':'balconies',step:4});
        for(let x=1274;x<1540;x+=27)facade(mid,x,257-R(13*cos(x)),23,pearl,{mode:'balconies',step:4});
    }
    if(id==='seoul'){
        // Yeouido to the west, Songpa and the Olympic apartment blocks to the east.
        // Red perimeter frames of Parc.1, and the faceted glass crowns of the IFC.
        for(const [x,y,w] of [[804,160,23],[830,134,27],[860,98,33]]){
            facade(far,x,y,w,glass,{mode:'ribs'});
            const dy=R(w*.41);
            far.poly([[x,y],[x+w-1,y-dy],[x+w-1,y+1]],'7d9bac');
            far.line(x,y,x+w-1,y-dy,'e1e3d8');
            mast(far,x+w-2,y-dy,2);
        }
        for(const [x,y,w] of [[880,112,29],[913,89,35]]){
            facade(mid,x,y,w,charcoal,{step:3,mode:'offices'});
            for(let u of [x,x+R(w*.65),x+w-2]){
                mid.r(u,y-1,2,B-y,'a43d3b');mid.r(u,y,1,B-y,'ef6549');
                mid.light(u,y,1,B-y,'ff5035',.34);
            }
            for(let z=y;z<310;z+=36) {
                lampLine(mid,x,z,w,'d53c35','ff513a');
                for(const s of [-1,1]) {
                    const u=s<0?x+1:x+w-2;
                    mid.line(u,z+9,u-s*6,z,'c44136');
                    mid.line(u,z-1,u-s*5,z+8,'da6146');
                }
            }
        }
        for(const [x,w,h] of [[1098,19,97],[1131,28,118],[1164,25,73],[1191,27,114],[1224,23,129],
            [1283,23,89],[1310,39,103],[1360,24,101],[1456,30,121],[1507,26,119],
            [1519,39,150],[1570,23,77],[1598,26,104],[1624,18,88],[1684,21,132],[1710,21,132]])
            facade(far,x,320-h,w,pearl,{mode:'balconies',step:3});
        // Ribbon windows of a Gangnam office cluster.
        for(const [x,y,w,c] of [[1164,146,28,charcoal],[1197,174,28,glass],[1219,130,41,glass],
            [1245,193,35,pearl],[1259,163,25,charcoal],[1435,183,32,glass],[1482,120,31,pearl]]){
            facade(far,x,y,w,c,{mode:'offices',cap:4});
        }
        for(let i=0;i<16;i++){
            const x=1110+i*41, y=218+R(22*sin(i*1.5)+22*cos(i*2.7));
            if(i===5||i===9||i===12)continue;
            facade(mid,x,y,23,i%3?pearl:glass,{mode:'balconies',step:4});
            facade(mid,x+23,y+9,13,i%3?pearl:glass,{mode:'balconies',step:4});
            mid.r(x+9,y-4,9,4,'a7b0b9');
            mid.r(x+3,y+3,4,2,'597186');
        }
    }
    if(id==='shanghai'){
        // From the Bund: northern commercial district, glass riverfront,
        // Pudong's twin IFC towers, and the gold curtain wall of Aurora Plaza.
        for(const [x,y,w,c] of [[772,180,27,pearl],[818,148,34,glass],[856,192,42,charcoal],
            [891,132,27,pearl],[912,179,26,glass],[1091,173,23,charcoal],[1125,122,27,glass],
            [1171,176,35,pearl],[1202,161,28,charcoal],[1235,196,31,glass],[1306,206,27,glass],
            [1346,184,39,pearl],[1396,160,33,glass],[1442,212,24,charcoal],[1589,204,21,pearl],
            [1642,231,20,glass],[1711,229,37,pearl]])
            facade(far,x,y,w,c,{mode:'offices',cap:4,glow:'b3ecff'});
        // Bank of China tower, domed glass on a square colonnade.
        mid.oval(899,167,20,17,'6c99ae');
        facade(mid,875,167,48,pearl,{mode:'ribs',step:3});
        for(let x=-18;x<=18;x+=4){
            const dy=R(17*Math.sqrt(1-x*x/400));
            mid.r(899+x,167-dy,1,dy,'c1d9e3');
            mid.light(899+x,167-dy,1,dy,'83e1ee',.42);
        }
        lampLine(mid,874,167,50,'f4f0e2','ffe8ad');
        // Twin office blocks. Clip the crowns along opposite diagonals.
        for(const [x,y,w,s] of [[1098,154,32,1],[1134,171,30,-1]]){
            facade(mid,x,y,w,glass,{mode:'offices',step:3});
            for(let i=0;i<w;i++){
                const v=s>0?i:w-1-i, h=R(v*.52);
                mid.r(x+i,y-h,1,h+1,i%3?'98bcca':'d4e6e5');
                mid.r(x+i,y-h,1,1,'ddf0ef');mid.light(x+i,y-h,1,1,'a2f5ff',.31);
            }
            mid.light(x,y,1,165,'84c7ff',.51);
        }
        facade(mid,1164,179,43,gold,{mode:'balconies',step:3,glow:'ffab40'});
        for(let x=1166;x<=1203;x+=4)mid.light(x,180,1,136,'ed7226',.4);
        lampLine(mid,1165,179,42,'ffd785','fff099');
        for(let i=0;i<5;i++){
            const x=1238+i*26, y=225-R(28*sin(i*.88));
            facade(mid,x,y,21,glass,{mode:'balconies',step:4});
        }
        for(const [x,y,w] of [[1394,225,40],[1457,240,33],[1496,247,36],[1558,222,21],
            [1592,236,36],[1640,218,26],[1674,233,27],[1719,211,30]])
            facade(mid,x,y,w,pearl,{mode:'balconies'});
    }
};

// Structures on the water's edge go over the smallest riverside houses.
module.exports.shore=function shore(id,p) {
    if(id==='tokyo'){
        // White twin towers and a double deck broadside to Tokyo Bay.
        const first=917,second=1352,y=270;
        for(let x=729;x<1577;x++){
            const u=(x-first)/(second-first),m=Math.min(Math.abs(x-first),Math.abs(x-second));
            const wire=Math.round((u<0||u>1)?183+74*Math.sin(m*Math.PI/422):183+73*4*u*(1-u));
            p.r(x,wire,1,2,'becfd5');p.light(x,wire,1,1,x%9===0?'ffe5bc':'658ab1',.29);
            if(x%9===0)p.r(x,wire+2,1,y-wire-2,'9aaeb9');
        }
        for(let x=729;x<1577;x+=59) {
            if(x>first-30 && x<second+35)continue;
            p.r(x,y,7,320-y,'677c90');p.r(x,y,3,320-y,'d0d5d9');
        }
        for(const x of [729,1557]) {
            p.r(x,258,20,62,'7d8d96');p.r(x,258,14,62,'b6c3c6');
            p.r(x,259,20,3,'d9dfe1');
        }
        for(const x of [first,second]){
            p.r(x-13,308,27,12,'6a879d');
            p.r(x-13,308,27,2,'e6e1d6');
            for(const i of [-8,8]){
                p.r(x+i-3,176,6,133,'7190a4');
                p.r(x+i-3,176,4,133,'e4e6da');
                p.light(x+i-3,176,3,132,'a6d9fc',.28);
                p.light(x+i-3,176,5,1,'ff7953',.27);
            }
            for(const v of [182,213,243,272]){
                p.r(x-10,v,20,5,'7791a2');p.r(x-10,v,19,3,'e4e4dc');
                p.light(x-10,v,19,2,'cbeaff',.32);
            }
        }
        p.r(729,y,848,11,'627b90');
        p.r(729,y,848,2,'e2e5df');p.r(729,y+6,848,2,'cbd4d4');
        for(let x=729;x<1573;x+=5){
            p.line(x,y+5,x+3,y+2,'b1bfc5');
            p.light(x,y,2,1,'ffdb94',.32);
            p.light(x+2,y+7,2,1,'b9dbfb',.38);
        }
    }
    if(id==='shanghai'){
        // Pair of glass globes and the convention centre's long stepped roof.
        p.r(858,289,95,31,'425e78');p.r(862,282,83,10,'738aa2');
        for(let i=0;i<6;i++)p.r(858,289+5*i,95,1,'98b4bd');
        for(let i=0;i<14;i++){
            p.r(874+i*4,283,2,25,'b2cecc');p.light(875+i*4,284,1,22,'f0be80',.46);
        }
        for(const [x,r] of [[863,17],[943,14]]) {
            for(let y=-r;y<=r;y++){
                const d=Math.round(Math.sqrt(r*r-y*y));
                p.r(x-d,290+y,2*d+1,1,y%4?'406589':'a1c6d6');
                if(y%4===0)p.light(x-d,290+y,2*d+1,1,'7bf5e8',.48);
                for(let i=-3;i<=3;i++)
                    p.r(x+Math.round(i*d/3),290+y,1,1,'99c1ca');
            }
            p.r(x-6,280,4,3,'ecf6dd');
        }
        // Stone terraces of the riverside mall and the lower cultural block.
        p.r(1082,292,117,26,'6d768a');
        for(let x=1086;x<=1194;x+=9){
            p.r(x,288,6,22,'c9bb9e'); p.r(x,291,4,8,'7c92a0');
            p.light(x,292,3,6,'ffd375',.4);
        }
        p.r(1082,287,117,2,'c9a275');p.light(1082,287,117,1,'ffb058',.33);
    }
    if(id==='seoul'){
        // A double deck of the Banpo crossing on the eastern part of the view.
        for(let x=1170;x<=1674;x+=42){
            p.r(x,297,6,23,'57758a');p.r(x,298,2,22,'bccec7');
            p.r(x-3,298,12,3,'a6aeb2');
        }
        p.r(1162,292,524,6,'728587');p.r(1162,292,524,2,'d7d1b3');
        p.r(1162,306,524,3,'7c94a3');
        const colors=['c585fa','fe8074','f9c086','79d995','59c1eb'];
        for(let x=1171;x<=1662;x+=4) {
            const c=colors[Math.floor((x-1171)/40)%5];
            p.light(x,292,3,1,'ffdb84',.32);
            p.light(x,306,4,1,c,.46);
        }
    }
};
