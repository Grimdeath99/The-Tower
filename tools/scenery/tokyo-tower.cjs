'use strict';

// Tokyo Tower, looking towards a corner of the four-legged truss. Coordinates
// run down from the lightning rod. The two decks use 250/333 and 150/333 of the
// total elevation. Three steel colours keep the sunlit edges legible at 1x.
module.exports=function tokyoTower(p,cx,ground) {
    const top=ground-274;
    const red=['923942','df4324','ff7c42'], white=['788498','e8e5da','fff7df'];
    const lamp=['cf4324','ff8423','ffe493'];
    const round=Math.round;
    function rect(x,y,w,h,body,lit,delay=.36) {
        p.r(cx+x,top+y,w,h,body);
        if(lit) p.light(cx+x,top+y,w,h,lit,delay);
    }
    function wire(x1,y1,x2,y2,body,lit,delay=.36) {
        const n=Math.max(Math.abs(x2-x1),Math.abs(y2-y1),1);
        for(let i=0;i<=n;i++) {
            rect(round(x1+(x2-x1)*i/n),round(y1+(y2-y1)*i/n),1,1,body,lit,delay);
        }
    }
    function beacon(x,y) {
        rect(x,y,1,1,'ff3b32','ff3c28',.16);
        rect(x,y+1,1,1,'9d4c4a','ff6339',.27);
    }
    function girder(a,b,y,u,v,z,c) {
        // Rear diagonal, front diagonal, crossmember and highlight.
        wire(a,y,v,z,c[0],lamp[0],.46);
        wire(b,y,u,z,c[1],lamp[1],.35);
        wire(a,y,b,y,c[0],lamp[0],.42);
        wire(a,y-1,b,y-1,c[1],lamp[1],.3);
    }
    function rail(a,y,b,z,c,w,lit) {
        for(let i=0;i<w;i++){
            const l=i===w-1?0:i===0?2:1;
            wire(a+i,y,b+i,z,c[l],lit&&i===0?lamp[2]:lamp[l===2?1:l],.28+.055*i);
        }
    }

    // FootTown and its roofline are visible through the open central arch.
    rect(-42,250,86,44,'605469');
    rect(-40,252,62,42,'bd9890');
    for(let i=0;i<4;i++) {
        rect(-41,254+i*6,84,3,'614e60');
        rect(-41,253+i*6,64,1,'f6dcc0');
        for(let x=-38;x<=20;x+=5)
            rect(x,254+i*6,3,2,'608397',((x+i)%3)?'f4b65f':'ffda92',.45+i*.08);
    }
    rect(-44,249,88,2,'f1dfcf','ffb654',.44);
    rect(-19,245,30,4,'a89894');
    rect(-15,243,21,2,'eee0c7');
    // Rear legs turn away from the viewer. A compact stair and lift core
    // passes up through the X-bracing and stops below the smaller deck.
    for(const s of [-1,1]){
        for(let j=0;j<3;j++)
            wire(s*6+j,156,s*24+j,250,red[0],'b63217',.57);
    }
    rect(-3,74,7,172,'89413e','9a3223',.48);
    rect(-2,75,3,171,'c75238','e75316',.37);
    for(let y=79;y<245;y+=5){
        wire(-2,y,2,y+3,'f3a570','ffb540',.3);
        rect(-2,y+4,5,1,'663e4d');
    }
    // A row gives the top and bottom chord widths measured from the centre.
    // The tight waist splays into individual legs below the lowest cross tie.
    const joints=[[68,3],[77,4],[87,4],[98,5],[108,6],[119,6],[130,7],
        [140,8],[151,9],[162,10],[173,11],[184,13],[196,15],[208,18],[220,22]];
    for(let i=1;i<joints.length;i++){
        const [y,a]=joints[i-1],[z,b]=joints[i];
        const high=(y+z)*.5;
        const tint=high<151 ? (Math.floor(high*7/151)%2?white:red) : (high>=173&&high<208?white:red);
        const center=-round(a*.21),next=-round(b*.21);
        if(a<6) girder(-a,a,y,-b,b,z,tint);
        else {
            girder(-a,center,y,-b,next,z,tint);
            girder(center,a,y,next,b,z,tint);
            wire(center,y,next,z,tint[0],lamp[0],.47);
        }
        rail(-a-1,y,-b-1,z,tint,a<7?2:3,true);
        rail(a-1,y,b-1,z,tint,a<7?2:3,false);
        if (a>=10) {
            wire(-a+2,y,-b+2,z,tint[1],lamp[1]);
            wire(a-3,y,b-3,z,tint[0],lamp[0]);
        }
    }

    // The lower face is open. Curving inner chords meet at the arch crown.
    for(const s of [-1,1]){
        const feet=[[220,22,1],[230,26,13],[241,31,20],[252,37,26],[263,44,32],[274,52,40]];
        for(let i=1;i<feet.length;i++){
            const [y,a,b]=feet[i-1],[z,u,v]=feet[i];
            girder(s*a,s*b,y,s*u,s*v,z,red);
            rail(s*a-1,y,s*u-1,z,red,4,true);
            rail(s*b-1,y,s*v-1,z,red,3,true);
            wire(s*(a-4),y,s*(u-4),z,red[0],lamp[0]);
        }
        const foot=s*46;
        rect(foot-8,273,17,5,'746870');
        rect(foot-9,272,18,2,'e6bca0','ff9646');
        rect(foot-6,278,12,16,'a17c70');
        beacon(s*19,209);
    }
    // Observation glazing with two parallel rows of windows, cut corners
    // and a continuous band of warm downlights under the cantilever.
    function deck(y,w,h) {
        const a=Math.floor(w/2);
        rect(-a+2,y-2,w-4,2,'924032','e3622d');
        rect(-a-2,y,w+4,2,'e5e0d9','fbab61',.38);
        rect(-a-1,y+2,w+2,h,'763545','9c341c');
        rect(-a,y+2,w,2,'eb5528','ff7824',.32);
        for(let j=0;j<(h>8?2:1);j++){
            const v=y+4+j*4;
            rect(-a,v,w,3,'303c55','663226',.6);
            for(let x=-a+1;x<a;x+=3){
                const window=x>a*.45?'35496a':x<0?'7297ab':'455e80';
                rect(x,v,2,2,window,j?'ffc57b':'ffe8ac',.26+.08*((x+a)%5));
                rect(x,v,1,1,'c0e0e1','fff4c4');
            }
            rect(-a,v+3,w,1,'de4f2b','e86517',.36);
        }
        rect(-a,y+h+1,w,1,'ffcab2','fff0b0',.29);
        rect(-a+2,y+h+2,w-4,2,'762d30','eb5814',.38);
        for(const s of [-1,1]) {
            wire(s*(a-2),y+h+4,s*round(w*.25),y+h+8,red[0],'ff8034');
            beacon(s*a,y-2);
        }
    }
    // Seven aviation paint bands above the main deck. Steel platforms,
    // small aerials and the upper antenna keep the mast visibly stepped.
    for(let y=0;y<69;y++){
        const i=Math.floor(y*7/151),c=i%2?white:red;
        const width=y<6?1:y<18?2:y<37?3:y<57?4:5;
        const x=-Math.floor(width/2);
        rect(x,y,width,1,c[1],i%2?'ffe7ab':'ff5a20',.27);
        if(width>=3)rect(x+width-1,y,1,1,c[0],i%2?'ffa85e':'c14222',.43);
        if(width>=4)rect(x,y,1,1,c[2],'ffe195',.32);
    }
    for(const y of [37,55,64,87,104,121,139]){
        const a=round(2+y*.047);
        rect(-a,y,2*a+1,1,'863735','fa6729',.36);
        rect(-a,y-1,2*a+1,1,'e8caba','ffbd64',.29);
        if(y>=87) for(let x=-a;x<=a;x+=3)rect(x,y-3,1,2,'b7553d','ff7b32');
    }
    for(const s of [-1,1]){
        for(const y of [88,109,125]){
            wire(s*4,y+1,s*7,y+1,'8f5344','ef7827');
            rect(s*7,y,2,6,'e0dcda','ffb657');
        }
        rect(s*13,136,1,9,'9c6563','ff8c43');
        rect(s*10,139,1,6,'d5c6c1');
    }
    deck(64,15,7);
    deck(145,35,11);
    rect(-13,163,27,2,'d64a2b','ff7138',.29);
    rect(-11,166,23,1,'e8dad3','ffcb7a');
    beacon(0,0);
};
