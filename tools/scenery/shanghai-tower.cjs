'use strict'

// Shanghai Tower. Project a rotating, softly triangular curtain wall into a
// 314-pixel elevation. The rounded corners and their lighting use the same
// projection. The scale of the top section is 55 percent of the base.
module.exports = function shanghaiTower(p,cx,ground=320) {
  const {abs, sin, cos, PI, exp, floor, round, max, min} = Math
  const apex = ground - 314
  const glass = ['30426a','364f7b','405f8b','4a77a1','578db0','699ebc',
    '82b3cc','9ec6d5','bbdce5','d4e4e6','fff0d9']
  const dusk = ['141b41','172454','1c306b','1d3c7c','1e4b93','215aa8',
    '236cba','2787d3','4da6f6','8ad8fa','d3faff']
  const warm = ['ffcf8c','fff1c9','ffc174','a9cff4','ecab79']
  const belts = [21,48,82,117,154,192,232,272]
  const px=(i,y,c,g,t=.34)=>{
    p.r(cx+i,y,1,1,c)
    if(g) p.light(cx+i,y,1,1,g,t)
  }

  for (let j=0;j<314;j++) {
    const y=apex+j, t=(313-j)/313, scale=25*exp(-.598*t)
    const twist=(t-.5)*2*PI/3
    const depth=[], angle=[]
    let left=32,right=-32
    // Select the nearest curtain-wall sample in each column. The third
    // harmonic creates the three convex corners with rounded fillets.
    for(let k=-160;k<=160;k++) {
      const a=k*PI/270
      const r=scale*(1+.15*cos(3*(a-twist)))
      const i=round(r*sin(a)), z=r*cos(a)
      if(z>(depth[i]??-Infinity)) {
        depth[i]=z
        angle[i]=a
        left=min(left,i)
        right=max(right,i)
      }
    }

    const level=floor((j-19)*.424)
    const sill=level!==floor((j-20)*.424)
    const band=belts.find(v=>j>=v && j<=v+2)
    const seam=round(scale*1.15*sin(twist))
    const offset=round(scale*.92*sin(twist-.36))
    for (let i=left;i<=right;i++) {
      const silhouette=min(i-left,right-i)
      const u=(i-left)/(right-left)
      // The glass lip is cut on a diagonal. The rear rim peeks through the
      // lower end while the forward rim unwinds into the long facade fold.
      const crest=round(11*(1-u)**1.85+1.6*u)
      const lip=crest-2
      if(j<lip) continue
      const a=angle[i], section=a-twist
      const normal=a+.32*sin(3*section)
      const rib=abs(((section+6.283)*scale)%3)<.8
      const spec=max(0,cos(normal+.65))
      const face=spec**3
      let value=round(2+4*face+1.4*cos(3*section))
      if (abs(i-offset)<=1) value+=2
      if (rib) value++
      if (sill) value--
      if (j>250-27*sin(a+.45)) value--
      if (j>293-35*cos(a*3)) value--
      const tone=max(0,min(10,value))
      let day=glass[tone], night=dusk[tone], threshold=.42

      // Behind the curved outer skin the inner offices have straight sills.
      // Light adjacent bays together and vary their dusk thresholds by floor.
      const bay=floor(i/3)
      const key=((level*157+bay*71+level*bay*19)>>>0)%103
      if(!sill && !rib && silhouette>1 && i%3!==0 && key<42){
        night=warm[key%warm.length]
        threshold=.23+key*.012
      }
      if(band) {
        const k=j-band
        day=glass[k===1?max(0,tone-3):min(10,tone+1)]
        night=k===1?(key%3===0?'ffbe73':'4081bd'):'31558a'
        threshold=.36
      }
      if(j<21) {
        const grille=(i+j)%4===0 || (i-j)%4===0
        day=grille?'86abbe':glass[max(1,tone-1)]
        night=grille?'82ddef':j<11?'1985cd':'4151b6'
        threshold=.23
        if(j===lip || j===lip+1) {
          day=j===lip?'588097':'eef9ee'
          night=j===lip?'3d85e9':'b1fcff'
        }
      }
      if(silhouette===0){
        day=i===left?'8baabb':'334e78'
        night=i===left?'4d73b6':'10316c'
      }
      if(silhouette===1) {
        day=glass[i===left+1?9:6]
        night=i===left+1?'76e7ff':'158ad1'
      }
      // A silver vertical corner turns from one face to the next over the
      // full height of the tower. Adjacent dark panes give the fold depth.
      const fold=i-seam
      if(fold>=-2 && fold<=3) {
        day=['84b6d0','bbdce5','fcf1d8','3a638b','496e95','7498b5'][fold+2]
        night=['3574da','5bc2ff','cefeff','4267e2','2843ab','173580'][fold+2]
        threshold=.23
      }
      // The next two triangular corners come into view at opposite ends.
      if(j>191 || j<115) {
        const alt=twist+(j>191?2:-2)*PI/3
        const flank=round(scale*1.14*sin(alt))
        if(silhouette>1 && abs(alt)<1.43 && i===flank) {
          day='aaccd9'
          night='74ddff'
        }
      }
      if(i===offset && j>20 && silhouette>1) {
        day='b7d5d9'
        night='6fbbef'
      }
      px(i,y,day,night,threshold)
    }
  }
}
