'use strict';
// Shared by the skyline previews captured as RGB8 frames in Godot.
const fs=require('node:fs'),path=require('node:path'),zlib=require('node:zlib');
const {word,chunk}=require('./paint.cjs');
const fps=12,scale=3;

// The first frame fills the canvas. Later frames overlay only changed pixels,
// so a stationary skyline costs nothing even inside the bounding rectangle.
function delta(raw,start,width,height) {
    const frameBytes=width*height*3;
    const pixels=Buffer.alloc(width*height*4);
    let left=width,top=height,right=-1,bottom=-1;
    for(let y=0,i=start;y<height;y++) {
        for(let x=0;x<width;x++,i+=3) {
            const rgb=raw.readUIntLE(i,3);
            if(start && rgb===raw.readUIntLE(i-frameBytes,3)) continue;
            pixels.writeUInt32LE(rgb+0xff000000,4*(width*y+x));
            left=Math.min(left,x); right=Math.max(right,x);
            top=Math.min(top,y); bottom=y;
        }
    }
    // Preserve the timing of identical frames with a transparent patch.
    if(right<0) left=top=right=bottom=0;
    const w=scale*(right+1-left),h=scale*(bottom+1-top);
    const stride=1+4*w,scan=Buffer.alloc(h*stride);
    for(let y=top;y<=bottom;y++) {
        const row=(y-top)*scale*stride;
        // PNG Sub leaves two zero pixels per enlarged pixel. Up makes the
        // repeated scanlines entirely zero after each filter byte.
        scan[row]=1;
        for(let x=left;x<=right;x++) {
            const pos=4*(width*y+x),dst=row+1+4*scale*(x-left);
            for(let c=0;c<4;c++)
                scan[dst+c]=pixels[pos+c]-(x===left?0:pixels[pos-4+c]);
        }
        for(let j=1;j<scale;j++) scan[row+j*stride]=2;
    }
    return {w,h,x:left*scale,y:top*scale,data:zlib.deflateSync(scan,{level:9})};
}

function encode(raw,width,height,count) {
    const frameBytes=width*height*3;
    if(raw.length!==count*frameBytes)
        throw Error(`Expected ${count} RGB8 frames of ${width}x${height} (${count*frameBytes} bytes), got ${raw.length} bytes.`);
    const chunks=[
        Buffer.from('89504e470d0a1a0a','hex'),
        chunk('IHDR',Buffer.concat([word(width*scale),word(height*scale),Buffer.from([8,6,0,0,0])])),
        chunk('acTL',Buffer.concat([word(count),word(0)]))
    ];
    let seq=0;
    for(let i=0;i<count;i++) {
        const {w,h,x,y,data}=delta(raw,i*frameBytes,width,height);
        // Delay 1/12 s. Keep the composed frame and blend subsequent deltas over it.
        chunks.push(chunk('fcTL',Buffer.concat([word(seq++),word(w),word(h),word(x),word(y),
            Buffer.from([0,1,0,fps,0,i===0?0:1])])));
        chunks.push(i===0?chunk('IDAT',data):chunk('fdAT',Buffer.concat([word(seq++),data])));
    }
    chunks.push(chunk('IEND',Buffer.alloc(0)));
    return Buffer.concat(chunks);
}

module.exports=function preview(id,label,width,height,count) {
    const render=raw=>encode(raw,width,height,count);
    function write() {
        const root=path.resolve(__dirname,'../..');
        const data=render(fs.readFileSync(path.join(root,`artifacts/${id}-reel.rgb`)));
        fs.writeFileSync(path.join(root,`docs/scenery-${id}.png`),data);
        console.log(`${label} preview: ${width*scale}x${height*scale}, ${count} frames at ${fps} fps, ${data.length} bytes.`);
    }
    return {encode:render,write};
};
