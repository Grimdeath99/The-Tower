'use strict';

// Namsan's concrete shaft and broadcast mast have different proportions.
// Keep both the plaza and the transmitter on the same plane as the ridge.
exports.namsan=function namsan(p,cx,ground) {
    const top=ground-132;
    const steel='626785', pale='f7f0e2', blue='7cbedf';
    function bar(x,y,w,h,tint,glow,threshold=.34) {
        p.r(cx+x,top+y,w,h,tint);
        if(glow) p.light(cx+x,top+y,w,h,glow,threshold);
    }
    function ledge(y,r) {
        bar(-r,y,r*2+1,1,'565775','6e87d1');
        bar(-r,y-1,r*2+1,1,pale,'fbe9bf');
        for(let x=-r+1;x<r;x+=3) bar(x,y-2,1,1,steel);
    }
    // Main tapered shaft. The sunlit side cools as the tower floodlights start.
    for(let i=0;i<58;i++){
        const w=i<42?4:4+Math.floor((i-41)/6);
        const y=77+i;
        bar(-w,y,2*w+1,1,steel,'3f6ad4');
        bar(1-w,y,w+3,1,'b6c4cd',i<16?'78b2ef':i<44?'538bd7':'4268b6');
        bar(1-w,y,3,1,pale,i<25?'ccf8ff':'9ddafa');
        if(i%9===6) bar(-w,y,2*w+1,1,'909db0','6999d4');
    }
    // Plaza terraces and a viewing balustrade on the summit.
    bar(-19,131,37,8,'537476');
    bar(-16,126,31,6,'516784');
    bar(-14,127,24,2,'8ab4be','f3bf83',.43);
    bar(-18,130,34,2,'cbcac0','f3ad62');
    bar(-17,125,34,1,pale,'c4f4fa');
    bar(-10,122,20,3,'b5a393');
    for(let i=-16;i<=15;i+=3) bar(i,126,1,4,steel);
    for(let i=-16;i<=15;i+=4) bar(i,124,1,1,'c0c5af','ffc579');
    // White cylindrical observatory with a shadowed undercut and several
    // wraparound gallery floors beneath the smaller revolving restaurant.
    for(let j=0;j<=7;j++){
        const w=12-j;
        bar(-w,78+j,w*2+1,1,steel,'43518e');
        bar(-w,78+j,w,1,'8da1ae','678dd5');
    }
    function gallery(y,r,h) {
        bar(-r,y,r*2+1,h,'415274','47426b');
        bar(1-r,y,r,h-1,'91aec1','ffb977');
        for(let x=1-r;x<r;x+=3) {
            bar(x,y,1,h-1,x<2?'d4d7d4':'82909d','9e653c');
            bar(x+1,y+1,2,h-2,x<2?'668caa':'434f71',x%2?'ffe7ac':'ffbe69',.48);
        }
        bar(-r-1,y+h-1,r*2+3,1,pale,'e6f4fb');
    }
    bar(-11,60,23,19,'b4bfcb');
    gallery(60,9,5); gallery(66,12,5); gallery(72,12,5);
    ledge(59,10);ledge(66,13);ledge(78,13);
    bar(-8,55,17,3,'d9d4d0','9cbbf1');
    // Stepped red and ivory broadcast antenna, service galleries and beacons.
    for(let y=0;y<57;y++){
        const w=y<6?1:y<18?2:y<32?3:y<44?4:5;
        const x=-Math.floor(w/2);
        const red=Math.floor(y/6)%2===0;
        bar(x,y,w,1,red?'c14544':'f8efe2',red?'e35053':'e8e2d7');
        if(w>=3)bar(x+w-1,y,1,1,red?'903f5b':'8995af','665d8a');
    }
    for(const [y,r] of [[31,3],[39,4],[45,5],[50,6],[55,7]])ledge(y,r);
    for(const s of [-1,1]) {
        bar(s*5,45,1,5,steel,'617ab4');
        bar(s*7,53,1,5,'d6c6bf','de8070');
        bar(s*10,57,1,2,'c24b46','ff4941');
    }
    bar(-1,0,3,1,'db3f3c','ff382d',.15);
    // Tie the terrace into Namsan with layered tree crowns, a retaining wall
    // and a descending path. Use a separate noise table for the hillside.
    const tree=(x,y,n)=>{
        const palette=[['355965','456e68','829657'],['376166','4f8178','79a074'],['3d5969','4b7473','91a474']][n%3];
        p.oval(cx+x,y,4,4,palette[0]);
        p.oval(cx+x-1,y-2,3,3,palette[1]);
        bar(x-3,y-top-4,2,1,palette[2]);
    };
    for(let i=0;i<20;i++) {
        const d=19+i;
        const y=ground-1+Math.round(.49*i+.01*i*i);
        p.r(cx-d,y,1,16,'42646a');
        p.r(cx+d,y,1,16,'47636a');
    }
    let seed=233;
    const random=()=>((seed=(Math.imul(seed,1664525)+1013904223)>>>0)/4294967296);
    for(let i=0;i<460;i++){
        const x=Math.floor(random()*206)-103;
        const slope=Math.max(0,Math.abs(x)-18);
        const y=ground+Math.round(slope*.73+random()**1.5*74+5*Math.sin(x*.15)**2);
        // Keep clearings for the hillside apartment groups.
        if (y<ground+21+slope*.78 || random()<.32)tree(x,y+3,i);
    }
    bar(-16,139,32,1,'4c616d');
    for(let i=0;i<19;i++) {
        let x=-16+i,y=ground+7+Math.floor(i*.69);
        bar(x,y-top,2,2,'82918a');
        if(i%5===0)bar(x,y-top-1,1,1,'d6c69b','ffcd82',.31);
    }
    for(let k=0;k<8;k++){
        tree(16+3*k,ground+3+2*k,k);
        tree(-18-3*k,ground+2+2*k,k+1);
    }
    for(let i=-1;i<4;i++)tree(i*4,ground+12+(i%2),i+2);
};

// 63 Building, Yeouido. Narrow return, broad reflective glass, curved lower
// corners and three mechanical bands. Windows are sampled in adjacent banks.
exports.sixtyThree=function sixtyThree(p,cx,ground) {
    const top=ground-176;
    function bar(x,y,w,h,color,light,threshold=.4) {
        p.r(cx+x,top+y,w,h,color);
        if(light) p.light(cx+x,top+y,w,h,light,threshold);
    }
    const bronze='905333',pale='ffe4a3';
    const panes=['b06d37','ce8637','e6a544','f7bd55','f7ce75','f9dc91','f7c861','d9933b','ca8038'];
    const edges=['8f5637','995735','a26136','ac6936','8f553c','744740'];
    for(let y=0;y<176;y++) {
        const f=y/175;
        const flare=Math.round(6*f**4);
        const left=-20-flare, right=21+flare;
        const k=9+Math.round(2*f**3);
        // Gold glazing carries one drift of sky reflection across the blocks.
        const band=Math.floor(3.1*Math.sin(y*.037)-y*.022);
        const course=y%3===0;
        for(let x=left;x<=right;x++){
            const main=x<k;
            const idx=Math.floor((x-left)*9/(k-left));
            const offset=Math.min(8,Math.max(0,idx+Math.floor(band*.48)+1));
            const side=Math.floor((x-k)*6/(right-k+1));
            const frame=(x-left)%3===0;
            const tint=main ? (course?'c18844':frame?'e6af5d':panes[offset])
                            : (course?'774334':frame?'b4793d':edges[side]);
            bar(x,y,1,1,tint);
        }
        bar(left,y,1,1,pale,'e2903a',.41);
        bar(k,y,1,1,'ffe8a5','ffdf77',.35);
        bar(right,y,1,1,'754744','b6642c');
        if(y>=6 && y%3===1 && y<168){
            for(let x=left+1;x<right-2;x+=3){
                const bank=Math.floor((x-left)/6);
                const r=Math.sin(bank*217+y*57)*471.91;
                const chance=r-Math.floor(r);
                if(chance<.52) p.light(cx+x,top+y,2,1,chance<.24?'ffda88':'ffc365',.19+chance*1.21);
            }
        }
        if(y===5 || y===57 || y===111 || y===161) {
            bar(left,y,right-left+1,1,bronze,'c78038',.53);
            bar(left,y-1,k-left,1,'f2c56b','ffdc83',.49);
        }
    }
    bar(-20,0,42,3,'bc8136','df8941');
    bar(-20,0,30,1,pale,'ffdf89',.26);
    bar(-18,3,37,1,'78533f');
    bar(-17,-2,32,2,'a17854','986739');
    bar(-7,-3,19,1,'cfb47d');
    for(const x of [-18,9,20])bar(x,-1,1,1,'af4739','ff4136');
    bar(-28,168,56,8,bronze);
    bar(-28,168,56,2,pale,'ffdf9a');
    for(let x=-26;x<=25;x+=4)bar(x,171,3,5,'755143','f7be68',.56);
};
