'use strict';
// Original side elevations. Local cabs and buses share the same street grid.
// Atlas cells are 48 pixels wide and start at (192,192). Vehicles face right.
const styles = {
    // body, roof, bus, stripe, watercraft
    tokyo:          ['233748','344963','f2eddb','69a965','cruise'],
    dubai:          ['f7dfb3','bb3427','e8e7d8','c94739','dhow'],
    hawaii:         ['f4bd45','fcda69','efeee1','efaf38','outrigger'],
    osaka:          ['283646','354b62','e8edde','54aa78','canal'],
    seoul:          ['ea783a','ff9255','3173b7','ededda','cruise'],
    'abu-dhabi':    ['bdc6c5','d4d8cd','b8d8dd','409b9e','dhow'],
    'new-york':     ['f6ad19','ffd24a','edf0e7','315291','launch'],
    shanghai:       ['54c2be','b6eef1','e9eadf','379dbb','barge'],
    'hong-kong':    ['ce342e','d3dbdb','d6ac6c','9e4133','harbour'],
    beijing:        ['377e70','428e7e','f2eedd','80ad57'],
    'las-vegas':    ['ffbf49','ffda74','d5bc8d','975937'],
    'san-francisco':['eeb530','ffd157','c5c6bf','c84938','catamaran'],
    chicago:        ['eaba38','f3cf5a','e7eaeb','3676a7','sail']
};
module.exports=function transport(atlas,profiles){
    const used=new Set();
    for(const {id,fleet,crossing} of profiles){
        if(!Number.isInteger(fleet)||used.has(fleet)||fleet<0||fleet>16||!styles[id]) throw Error('Invalid fleet '+id);
        used.add(fleet);
        const [paint,roof,bus,stripe,ship]=styles[id];
        if(!!ship!==!!crossing) throw Error('Watercraft route mismatch '+id);
        const start=192+48*fleet, ink='203248', glass='34546c',shine='93b8c5',cream='fff4d7';
        const r=(x,y,w,h,c)=>atlas.r(start+x,y+192,w,h,c);
        const line=(x,y,u,v,c)=>atlas.line(start+x,y+192,start+u,v+192,c);
        const poly=(points,c)=>atlas.poly(points.map(([x,y])=>[x+start,y+192]),c);
        function wheel(x,y) {r(x,y,3,2,ink);r(x+1,y,1,1,'889497');}
        // Road traffic. The last row is a private estate car.
        for(const y of [44,52]){
            const cab=y===44, body=cab?paint:'748ba0';
            r(0,y+3,15,3,body);r(1,y+6,13,1,ink);
            r(cab?3:1,y+1,cab?8:10,1,cab?roof:shine);r(cab?2:1,y+2,10,2,body);
            r(cab?3:2,y+2,4,2,glass);r(8,y+2,3,2,glass);r(10,y+2,1,1,shine);
            r(11,y+3,2,1,shine);r(12,y+4,3,1,cab?roof:shine);
            if(cab) {
                r(6,y,3,1,'ffe686');r(6,y+4,2,1,cream);
                if(id==='beijing')r(1,y+4,13,1,'e8c15d');
                if(id==='new-york')r(7,y+4,1,2,ink);
            }
            wheel(2,y+6);wheel(10,y+6);r(0,y+4,1,1,'ff5434');r(14,y+4,1,1,cream);
        }
        const doubleDeck=id==='hong-kong'||id==='las-vegas';
        const y=doubleDeck?32:34;
        r(0,y+1,28,42-y,bus);r(1,y,26,1,cream);
        r(0,39,28,2,stripe);r(0,42,27,1,ink);
        for(let x=1;x<26;x+=4) {
            r(x,36,3,3,glass);r(x,36,3,1,shine);
            if(doubleDeck) r(x,33,3,2,glass);
        }
        r(24,36,4,3,glass);r(21,36,2,6,ink);r(11,36,2,6,ink);
        wheel(3,42);wheel(17,42);r(0,40,1,1,'fb603e');r(27,40,1,1,cream);
        if(!ship) continue;
        // Keels are on line 30. A one-pixel highlight picks out the waterline.
        const hull=(a,b,c)=>{
            poly([[a,26],[b,26],[b-4,31],[a+3,31]],c);
            r(a+3,30,b-a-6,1,ink);r(a+2,31,b-a-4,1,'bdd6d088');
        };
        function cabin(a,b,y,c) {
            r(a,y,b-a,5,c);r(a-1,y,b-a+2,1,cream);
            for(let x=a+1;x<b-1;x+=3)r(x,y+1,2,2,glass);
        }
        switch(ship){
            case 'harbour':
                hull(1,46,'1f6855');
                cabin(5,42,22,'e8e3cf');cabin(6,41,18,'f4f3df');
                r(3,26,42,1,'276451');r(3,22,42,1,'267866');
                for(const x of [7,33])cabin(x,x+6,14,'f1f0dc');
                r(20,12,5,6,'26725c');r(20,12,5,1,ink);r(28,11,1,7,ink);
                break;
            case 'outrigger': case 'sail':
                hull(5,42,ship==='sail'?'f6e8cb':'e9903d');
                r(24,2,1,25,ink);
                for(let row=0;row<21;row++){
                    const reach=Math.floor(row*.84);
                    const band=ship==='sail'?cream:['bf4557','f68833','ffd75b','62b477','428db0','5366b4'][Math.floor(row/4)];
                    r(23-reach,3+row,reach+1,1,band);
                }
                poly([[26,7],[38,25],[26,24]],'fffbe6');
                r(20,25,8,2,cream);r(24,2,4,1,'ee714e');
                break;
            case 'dhow':
                hull(3,44,'89402e');r(20,9,1,17,ink);line(9,24,20,10,glass);
                r(7,20,22,5,'b57746');r(5,20,26,1,cream);
                for(let x=8;x<29;x+=4)r(x,21,3,3,ink);
                line(30,26,42,24,'a96a42');break;
            case 'barge':
                hull(0,47,'883f36');r(1,26,44,2,ink);
                cabin(3,12,20,'ddd7bc');r(7,16,1,4,glass);
                for(let x=13;x<40;x+=8)r(x,22,7,4,x%3?'a36149':'487485');
                break;
            case 'launch':
                hull(3,45,'fec43f');cabin(7,38,22,'ecae2c');cabin(23,34,18,'f5cb4e');
                r(7,26,34,1,ink);break;
            case 'catamaran':
                hull(1,46,'f0f3e7');cabin(5,39,22,'eee7db');cabin(12,33,18,'e3dbcf');
                r(5,27,37,2,'be4637');r(22,13,1,5,glass);r(20,14,5,1,ink);break;
            case 'canal':
                hull(6,42,'ebb949');cabin(8,33,22,'df6548');break;
            case 'cruise':
                hull(0,47,'d3e2e4');cabin(6,38,22,'c6e1e4');
                r(3,26,42,1,'307da9');r(17,20,15,2,shine);break;
        }
    }
};
