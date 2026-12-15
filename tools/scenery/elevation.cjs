'use strict'
const assert=require('node:assert/strict')
const {Pixels}=require('./paint.cjs')

// A 3 by 5 lettering grid keeps the source diagram dependency free.
const glyphs={
  0:'75557',1:'26227',2:'71747',3:'71717',4:'55711',5:'74717',6:'74757',7:'71111',
  8:'75757',9:'75717',A:'25755',B:'65656',C:'74447',D:'65556',E:'74647',F:'74644',
  G:'74557',H:'55755',I:'72227',J:'71152',K:'55655',L:'44447',M:'57755',N:'65755',
  O:'25552',P:'75744',Q:'25573',R:'75655',S:'74717',T:'72222',U:'55557',W:'55775',X:'55255',
  V:'55552',Y:'55222',Z:'71247','.':'00002','-':'00700',"'":'22000','/':'11244',' ':'00000'
}
function letter(plate,x,v,s,c,size=1) {
  for(const ch of s) {
    const rows=glyphs[ch]
    assert(rows,ch)
    for(let i=0;i<5;i++) for(let j=0;j<3;j++)
      if(rows[i]&(4>>j)) plate.r(x+j*size,v+i*size,size,size,c)
    x+=4*size
  }
}

function enlarge(plate,scale) {
  const out=new Pixels(plate.width*scale,plate.height*scale)
  for(let v=0;v<out.height;v++) for(let u=0;u<out.width;u++)
    out.base[v*out.width+u]=plate.base[Math.floor(v/scale)*plate.width+Math.floor(u/scale)]
  return out
}
module.exports={letter,enlarge}
