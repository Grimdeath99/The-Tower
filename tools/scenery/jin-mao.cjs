'use strict';

// Jin Mao Tower. The short upper setbacks compress towards the open metal crown.
// Full elevation is 209 pixels, to scale with the 314-pixel Shanghai Tower.
module.exports=function jinMao(p,cx,ground=320) {
    const top=ground-209;
    function bar(dx,y,w,h,body,lum,phase=.38) {
        p.r(cx+dx,top+y,w,h,body);
        if(lum) p.light(cx+dx,top+y,w,h,lum,phase);
    }
    function line(dx,y,u,v,body,lum) {
        const d=Math.max(1,Math.abs(dx-u),Math.abs(y-v));
        for(let i=0;i<=d;i++)
            bar(Math.round(dx+(u-dx)*i/d),Math.round(y+(v-y)*i/d),1,1,body,lum);
    }
    const steel='728596',lit='ffe397',ice='eceadf',bronze='b87534';
    // Stainless steel fins wrap a dark glass octagon. Row, half-width.
    const tiers=[[21,4],[25,5],[29,6],[33,7],[37,8],[42,9],[48,10],
        [55,11],[63,12],[72,13],[83,14],[96,15],[111,16],
        [129,17],[150,18],[176,19],[209,20]];
    for(let i=0;i<tiers.length-1;i++){
        const [y,r]=tiers[i],h=tiers[i+1][0]-y;
        const bevel=Math.floor(.56*r);
        bar(-r,y,r*2+1,h,'404f62');
        bar(1-r,y,r+bevel,h,'687f92');
        bar(1-r,y,r-bevel,h,'859bac');
        bar(-bevel,y,bevel,h,'afbec2');
        bar(-bevel+2,y,bevel-2,h,'718697');
        for(let dy=2;dy<h;dy+=2){
            bar(1-r,y+dy,2*r-1,1,'4c6172');
            bar(2-r,y+dy,r-2,1,'58748a');
            for(let c=2-r;c<r-1;c+=3){
                const seed=(i*173+dy*17+c*c*7)%29;
                if(seed<14)
                    p.light(cx+c,top+y+dy,2,1,seed<5?'ffe49b':'df923d',.25+seed*.035);
            }
        }
        for(const s of [-1,1]) {
            // Alternating corner columns and recesses continue across the setbacks.
            bar(s*r,y,1,h,s<0?ice:steel,s<0?'ffcf68':'b97442');
            bar(s*(r-2),y,1,h,s<0?'b1c2cd':'94a0a9','b06730',.52);
            bar(s*bevel,y,1,h,s>0?'807f83':'ccd1d0',s>0?'d28a3d':'f5b960');
            if(i>8) {
                bar(s*(bevel-2),y+1,1,h-1,'405373');
                bar(s*(bevel-3),y+1,1,h-1,steel,'ad662a');
            }
            if(h>=6) {
                line(s*r,y+3,s*(r-2),y,steel,bronze);
                bar(s*r,y-2,1,3,'b5c3c6','ffce65');
            }
        }
        bar(-1,y,2,h,'a9b5b7','bd7832');
        bar(0,y,1,h,steel,'e2a543');
        bar(-r-1,y,2*r+3,1,ice,lit,.28);
        bar(-r,y+1,2*r+1,1,'5a6274',bronze,.33);
        bar(-bevel,y-1,bevel*2+1,1,'9c9b9b','f5ad4b');
    }
    // The upper viewing gallery, crown trusses and tapered spire.
    bar(-7,28,15,3,'314660');
    bar(-7,28,15,1,ice,'fff5bd');
    for(let j=-5;j<7;j+=2)bar(j,29,1,1,'a2c3cc','ffe78c');
    for(const s of [-1,1]){
        line(0,9,s*4,22,steel,'ffdd84');
        line(s,14,s*3,21,ice,'ffcc52');
        line(s*4,16,s*4,24,steel,'ec8e25');
        line(0,17,s*4,20,'c4c6c6','ea9527');
        bar(s*2,15,1,7,'82919f','ffe399');
    }
    bar(0,0,1,23,'525675','ffbf49');
    bar(-1,7,3,7,'a4b1b8','ffd271');
    bar(-2,12,5,1,ice,'ffe4a8');
    bar(0,0,1,2,'ca5446','ff4941',.14);
};
