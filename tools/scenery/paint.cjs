// Original game artwork. Rebuild with Node and no package downloads.
const fs = require('node:fs'), zlib = require('node:zlib');
const colours = new Map();
function rgba(hex) {
    if (colours.has(hex)) return colours.get(hex);
    if (!/^[\da-f]{6}([\da-f]{2})?$/i.test(hex)) throw Error('Bad colour '+hex);
    const v = Buffer.from(hex.length===6?hex+'ff':hex,'hex').readUInt32LE();
    colours.set(hex,v);
    return v;
}
class Pixels {
    constructor(width,height) {
        this.width=width; this.height=height;
        this.base=new Uint32Array(width*height);
        this.mask=new Uint32Array(width*height);
    }
    padTop(rows) {
        const offset=rows*this.width;
        this.height+=rows;
        for (const channel of ['base','mask']) {
            const old=this[channel];
            this[channel]=new Uint32Array(this.width*this.height);
            this[channel].set(old,offset);
        }
    }
    r(x,y,w,h,hex) {
        const a=Math.max(0,Math.round(x)),b=Math.min(this.width,Math.round(x+w));
        const bottom=Math.min(this.height,Math.round(y+h));
        if (a>=b) return;
        const c=rgba(hex);
        for(let j=Math.max(0,Math.round(y));j<bottom;j++) {
            const start=j*this.width+a, end=j*this.width+b;
            this.base.fill(c,start,end);
            this.mask.fill(0,start,end);
        }
    }
    light(x,y,w,h,hex,threshold=.45) {
        const a=Math.max(0,Math.round(x)),b=Math.min(this.width,Math.round(x+w));
        const bottom=Math.min(this.height,Math.round(y+h));
        if (a>=b) return;
        const alpha=Math.max(1,Math.min(255,Math.round(255*threshold)));
        const c=(rgba(hex)&0xffffff)|(alpha<<24);
        for(let j=Math.max(0,Math.round(y));j<bottom;j++)
            this.mask.fill(c,j*this.width+a,j*this.width+b);
    }
    line(x,y,u,v,c) {
        const n=Math.max(1,Math.ceil(Math.abs(x-u)),Math.ceil(Math.abs(y-v)));
        for(let i=0;i<=n;i++) this.r(x+(u-x)*i/n,y+(v-y)*i/n,1,1,c);
    }
    oval(x,y,rx,ry,c) {
        for(let j=-Math.floor(ry);j<=ry;j++) {
            const half=Math.round(rx*Math.sqrt(1-j*j/(ry*ry||1)));
            this.r(x-half,y+j,2*half+1,1,c);
        }
    }
    poly(points,c) {
        const ys=points.map(a=>a[1]);
        for(let j=Math.ceil(Math.min(...ys));j<=Math.max(...ys);j++) {
            let hits=[];
            for(let i=0;i<points.length;i++) {
                let [x,y]=points[i], [u,v]=points[(i+1)%points.length];
                if((j>=y)!==(j>=v)) hits.push(x+(j-y)*(u-x)/(v-y));
            }
            hits.sort((a,b)=>a-b);
            for(let i=1;i<hits.length;i+=2) this.r(hits[i-1],j,hits[i]-hits[i-1]+1,1,c);
        }
    }
}
// Save unpremultiplied RGBA. Alpha of the lighting atlas encodes activation order.
function word(n) {const b=Buffer.alloc(4);b.writeUInt32BE(n>>>0);return b;}
function chunk(name,data) {
    let crc=-1;
    const payload=Buffer.concat([Buffer.from(name),data]);
    for (let b of payload) {
        crc ^= b;
        for(let i=0;i<8;i++) crc=(crc>>>1)^((crc&1)?0xedb88320:0);
    }
    return Buffer.concat([word(data.length),payload,word(crc^-1)]);
}
function png(path,layers,channel='base') {
    const w=layers[0].width, h=layers.reduce((a,p)=>a+p.height,0);
    const scan=Buffer.alloc((w*4+1)*h);
    let at=0;
    for(const layer of layers){
        const src=Buffer.from(layer[channel].buffer);
        for(let j=0;j<layer.height;j++,at+=4*w+1)
            src.copy(scan,at+1,j*w*4,(j+1)*w*4);
    }
    const hdr=Buffer.concat([word(w),word(h),Buffer.from([8,6,0,0,0])]);
    const data=Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),chunk('IHDR',hdr),
        chunk('IDAT',zlib.deflateSync(scan,{level:9})),chunk('IEND',Buffer.alloc(0))]);
    if(!fs.existsSync(path)||!data.equals(fs.readFileSync(path))) fs.writeFileSync(path,data);
}
module.exports={Pixels,png,word,chunk};
