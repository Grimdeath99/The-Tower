// RGBA sprite layers at native resolution. No runtime image processing or external packages.
'use strict';
const fs = require('node:fs');
const {inflateSync,deflateSync,crc32}=require('node:zlib');
const fonts={
  A:'25755', B:'65656', C:'74447', D:'65556', E:'74647', F:'74644', G:'74557', H:'55755',
  I:'72227', J:'71152', K:'55655', L:'44447', M:'57755', N:'57775', O:'25552', P:'65644',
  Q:'25573', R:'65655', S:'74217', T:'72222', U:'55557', V:'55552', W:'55775', X:'55255',
  Y:'55222', Z:'71247', '-':'00700', '.':'00002', '&':'25257', '/':'11244', 0:'75557', 1:'26227',
  2:'71747', 3:'71717', 4:'55711', 5:'74717', 6:'74757', 7:'71122', 8:'75757', 9:'75711'
};
function uint(n){const p=Buffer.alloc(4);p.writeUInt32BE(n);return p}
function chunk(type,payload){
  const block=Buffer.concat([Buffer.from(type),payload]);
  return Buffer.concat([uint(payload.length),block,uint(crc32(block))]);
}
function encode({w,h,data}) {
  const pitch=4*w, raw=Buffer.alloc((pitch+1)*h);
  for(let i=0;i<h;i++) data.copy(raw,i*(pitch+1)+1,i*pitch,(i+1)*pitch);
  return Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
    chunk('IHDR',Buffer.concat([uint(w),uint(h),Buffer.from([8,6,0,0,0])])),
    chunk('IDAT',deflateSync(raw,{level:7})),chunk('IEND',Buffer.alloc(0))]);
}
function paeth(a,b,c){
  const prediction=a+b-c, l=Math.abs(prediction-a), t=Math.abs(prediction-b), d=Math.abs(prediction-c);
  return l<=t&&l<=d?a:t<=d?b:c;
}
// All source art in this project is non-interlaced RGB or RGBA.
function readFrame(path,[,left,top,w,h]){
  const buf=fs.readFileSync(path), width=buf.readUInt32BE(16),height=buf.readUInt32BE(20);
  if(buf[24]!==8||![2,6].includes(buf[25])||buf[28]||left+w>width||top+h>height)
    throw Error('Unsupported PNG format or region in '+path);
  let parts=[];
  for(let i=8;i<buf.length;){
    const len=buf.readUInt32BE(i);
    if(buf.toString('ascii',i+4,i+8)==='IDAT')parts.push(buf.subarray(i+8,i+8+len));
    i+=len+12;
  }
  const bytes=inflateSync(Buffer.concat(parts)),stride=buf[25]===6?4:3,row=width*stride+1;
  const result=raster(w,h);
  for(let y=0;y<top+h;y++){
    const offset=y*row+1,filter=bytes[offset-1];
    if(filter>4)throw Error('PNG filter '+filter);
    if(filter)for(let x=0;x<(left+w)*stride;x++){
      const i=offset+x, a=x>=stride?bytes[i-stride]:0,b=y?bytes[i-row]:0,c=y&&x>=stride?bytes[i-row-stride]:0;
      bytes[i]+=filter===1?a:filter===2?b:filter===3?((a+b)>>1):paeth(a,b,c);
    }
    if(y<top) continue;
    const start=offset+left*stride;
    if(stride===4)bytes.copy(result.data,(y-top)*w*4,start,start+w*4);
    else for(let j=0;j<w;j++)result.data.writeUInt32BE(bytes.readUIntBE(start+j*3,3)*256+255,((y-top)*w+j)*4);
  }
  return result;
}
const colors=new Map();
function raster(w,h,base){
  const data=Buffer.alloc(w*h*4);
  function box(x,y,a,b,color){
    if(!colors.has(color)){
      if(!/^(?:[0-9a-f]{6}|[0-9a-f]{8})$/i.test(color))throw Error('Invalid RGBA color '+color);
      colors.set(color,Buffer.from(color.length===6?color+'ff':color,'hex'));
    }
    const p=colors.get(color);
    x=Math.round(x);y=Math.round(y);
    const l=Math.max(0,x),r=Math.min(w,x+Math.round(a)),end=Math.min(h,y+Math.round(b));
    if(r<=l||!p[3])return;
    if(p[3]===255){
      for(let j=Math.max(0,y);j<end;j++)data.fill(p,(j*w+l)*4,(j*w+r)*4);
    }else{
      for(let j=Math.max(0,y);j<end;j++)for(let i=l;i<r;i++){
        const k=(j*w+i)*4;
        if(!data[k+3]){data.writeUInt32BE(p.readUInt32BE(),k);continue}
        const back=data[k+3]*(1-p[3]/255),alpha=p[3]+back;
        for(let c=0;c<3;c++)data[k+c]=Math.round((p[c]*p[3]+data[k+c]*back)/alpha);
        data[k+3]=Math.round(alpha);
      }
    }
  }
  function line(x,y,x2,y2,c){
    const n=Math.max(Math.abs(x2-x),Math.abs(y2-y),1);
    for(let i=0;i<=n;i++)box(x+(x2-x)*i/n,y+(y2-y)*i/n,1,1,c);
  }
  function oval(x,y,rx,ry,c){
    for(let j=-ry;j<=ry;j++){
      const r=Math.round(rx*Math.sqrt(1-j*j/(ry*ry+.25)));
      box(x-r,y+j,2*r+1,1,c);
    }
  }
  function text(label,x,y,c,size=1){
    for(const letter of label.normalize('NFD').replace(/[\u0300-\u036f]/g,'').toUpperCase()){
      const code=fonts[letter]||'00000';
      for(let j=0;j<5;j++)for(let i=0;i<3;i++)if(code[j]&(4>>i))
        box(x+i*size,y+j*size,size,size,c);
      x+=4*size;
    }
  }
  function sample(x,y){
    x=Math.max(0,Math.min(w-1,Math.round(x)));y=Math.max(0,Math.min(h-1,Math.round(y)));
    const k=(y*w+x)*4;
    return (base?.data||data).toString('hex',k,k+3);
  }
  function paste(source,x,y){
    if(x<0||y<0||x+source.w>w||y+source.h>h)throw Error('Outside sheet');
    for(let j=0;j<source.h;j++)
      source.data.copy(data,((j+y)*w+x)*4,j*source.w*4,(j+1)*source.w*4);
  }
  return {w,h,data,sample,box,line,oval,text,paste};
}
module.exports={raster,encode,readFrame};
