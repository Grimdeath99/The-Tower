'use strict'

// Shanghai • Oriental Pearl, viewed from across the Huangpu. Survey heights
// determine the centers. Slightly broader glass shells keep the gallery rows
// legible on a 320-pixel plate. All emissive texels share the daylight geometry.
module.exports = function pearl(p, x, base = 320) {
  const { abs, max, min, round, sqrt, floor } = Math
  const at = metres => base - round(metres * 260 / 468)
  const lower = at(93), upper = at(272.5), capsule = at(342), tip = at(468)

  function bar(dx, y, w, h, color, glow, threshold = .33) {
    p.r(x+dx,y,w,h,color)
    if (glow) p.light(x+dx,y,w,h,glow,threshold)
  }

  // Polished aluminium and the cool shadow between the concrete tubes.
  const metal = ['495571','9ca9bb','f6eddb','d4d6db','afbdd0','8590ac','586681','424968']
  const led = ['242669','5367af','acc8ff','779ff9','4b71d7','445abb','353790','251c58']
  function tube(dx, foot, y0, y1, width) {
    for(let y=y0; y<y1; y++) {
      const left = round(dx + (foot-dx)*(y-y0)/(y1-y0)) - floor(width/2)
      const seam = (y-y0)%11 === 0
      for(let i=0; i<width; i++) {
        const k=round(i*7/(width-1))
        bar(left+i,y,1,1,seam ? metal[max(0,k-1)] : metal[k],seam ? led[6] : led[k],.49)
      }
    }
  }

  // The five smaller globes sit between the columns. The three broad
  // diagonal supports terminate at individual pearl-shaped footings.
  tube(0,0,upper,base,6)
  for(const height of [130,157,184,211,238]) {
    const y=at(height)
    bar(-11,y-1,23,4,'5e6689','5562bb')
    bar(-11,y,23,1,'dadcea','96ecff')
    bar(-11,y+2,23,1,'484166','e275ce')
    globe(0,y,5,'silver')
  }
  tube(-8,-8,upper,base,7)
  tube(8,8,upper,base,7)
  tube(-4,-15,lower,base,7)
  for (const dir of [-1,1]) {
    tube(6*dir,44*dir,lower-2,base,9)
    globe(37*dir,base-10,8,'foot')
  }
  globe(-14,base-8,7,'foot')
  bar(-49,base-4,99,4,'58637d','2b3e8b')
  bar(-49,base-4,99,1,'dfdae2','86ddff')

  // Four tapered mast segments and a narrow red/white lattice antenna.
  tube(0,0,capsule+2,upper,9)
  for(let i=0; i<3; i++){
    const y=capsule+10+i*6
    bar(-5,y,11,2,'746788','7530a8')
    bar(-5,y,11,1,'dccfce','f69dff')
  }
  bar(0,tip,1,capsule-tip,'5b4c6b','ec81c1')
  for(let y=tip+7;y<capsule;y++) {
    const d=y<tip+32 ? 1 : y<tip+58 ? 2 : 3
    const light=(y-tip)%10<5
    bar(-d,y,d*2+1,1,light?'b54c71':'717b98',light?'f760b8':'8662e0')
    bar(-d,y,1,1,light?'ffab8b':'ede7ef',light?'ffa89d':'e6c6ff')
    if(d>1) bar(0,y,1,1,light?'e48089':'adb3c7',light?'cc3885':'6063c0')
  }
  for(const h of [9,28,49,61]){
    const d=1+floor(h/20)
    bar(-d,tip+h,d*2+1,1,'6e617a','ff81c3')
  }
  bar(-1,tip,3,2,'dc3457','ff4256',.08)
  globe(0,capsule,7,'capsule')
  globe(0,upper,19,'upper')
  globe(0,lower,22,'lower')

  function globe(cx, cy, r, kind) {
    const silver = kind==='silver'
    const big = kind==='lower' || kind==='upper'
    const opal = ['443857','693665','91365d','b33260','c94472','e4557b','ed6686','f98396','fda7ac','ffe1d1']
    const night = ['3e196b','631377','9b197f','c12787','da278f','f33f91','fc51a0','ff72ac','ff97bd','ffc9bf']
    for(let dy=-r;dy<=r;dy++){
      const extent=round(sqrt((r+.15)**2-dy*dy))
      for(let dx=-extent;dx<=extent;dx++){
        const u=dx/(r+.25), v=dy/(r+.25)
        const z=sqrt(max(0,1-u*u-v*v))
        const facing = -.44*u-.6*v+.59*z
        const flare = (u+.39)**2+(v+.52)**2
        let tone = min(9,max(0,floor((facing+.26)*6.8)))
        if(dx===-extent || dx===extent || abs(dy)===r)
          tone = u+v<0 ? 6 : 0
        let color = opal[tone], glow=night[tone]
        if (silver) {
          const index = round((9-tone)*7/9)
          color=metal[index]
          glow=led[index]
        } else if (big) {
          // A triangular mullion grid follows the glass curvature, with a
          // broader arc of reflected sky descending from the upper left.
          const row = dy+round(1.7*u*u)
          const line = round(r*Math.asin(min(1,max(-1,dx/(extent+.5)))))
          const frame = (line+row)%6===0 || (line-row)%6===0
          if(frame) {
            color=opal[max(0,tone-2)]
            glow=night[max(0,tone-3)]
          }
          if(flare<.032 && !frame) {
            color=flare<.009 ? 'fff8df':'ffd4c2'
            glow='ffd3d2'
          }
          if(abs(dy)===round(.67*r) && abs(dx)<extent) {
            color=dy<0?'ffbac0':'7b355b'
            glow=kind==='upper'?'ffadce':'ff79b2'
          }
        }
        bar(cx+dx,cy+dy,1,1,color,glow,.21+.17*abs(u))
      }
    }
    if(!big) {
      bar(cx-r,cy,r*2+1,1,'5a4d75','e088f0')
      bar(cx-r+1,cy+1,r*2-1,1,'dad4d8','a4e8ff')
      return
    }

    // Dark glass observation galleries with white frames and blue soffits.
    // The upper sphere has a wider, double-height public observation band.
    function gallery(y,d,height) {
      bar(-d,y,d*2+1,height,'434167','282369')
      bar(-d,y,d*2+1,1,'e8dee3','ffdde2',.19)
      bar(-d,y+height-1,d*2+1,1,'84839e','79dbff',.31)
      for(let j=1;j<height-1;j++){
        for(let i=1-d;i<d;i++) {
          const mullion=(i+d)%4===0
          const shine=i< -2 && i> -d+3
          const lit=(floor((i+d)/4)+j)%3===0
          const c=mullion?'93819a':shine?'777b9d':'383658'
          const e=mullion?'464385':lit?'ffdc99':shine?'9da6ef':'7467cf'
          bar(i,y+j,1,1,c,e,.29+(i+d)%3*.07)
        }
      }
    }
    if(kind==='upper'){
      gallery(cy-2,r,4)
      gallery(cy+3,r-1,4)
      gallery(cy+8,r-2,3)
    } else {
      gallery(cy-2,r,4)
      gallery(cy+3,r-1,3)
    }
  }
}

