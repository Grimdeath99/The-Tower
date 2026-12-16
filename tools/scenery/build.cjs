'use strict';
const fs=require('node:fs'), path=require('node:path');
const {Pixels,png}=require('./paint.cjs');
const city=require('./city.cjs'), {terrain,shore,sprites}=require('./nature.cjs');
const {profiles}=require('../../Data/backgrounds.json');
const {locations}=require('../../Data/locations.json');
const ids=locations.map(l=>l.id);
if(profiles.length!==new Set(ids).size || ids.some(id=>!profiles.some(p=>p.id===id)))
    throw Error('Every selectable location needs one scenery profile.');
const folder=path.join(__dirname,'../../Assets/Scenery');
fs.mkdirSync(folder,{recursive:true});
const targets=process.argv.slice(2);
if(targets.some(id=>!ids.includes(id))) throw Error('Unknown location in '+targets.join(', '));
for(const {id,seed,water,framingHeight,headroom=0} of profiles){
    if(targets.length && !targets.includes(id)) continue;
    const width=id==='las-vegas'?require('./vegas-scale.cjs').plateWidth:2560;
    const land=new Pixels(width,320),far=new Pixels(width,320),mid=new Pixels(width,320),near=new Pixels(width,72);
    terrain(id,land,seed);
    city(id,far,mid,seed);
    shore(id,near,seed);
    const layers=[land,far,mid,near];
    if(layers.some(p=>!p.base.some(Boolean)) || !far.mask.some(Boolean) && !mid.mask.some(Boolean))
        throw Error('Incomplete artwork: '+id);
    if(mid.height!==320+headroom) throw Error('Headroom mismatch for '+id);
    const tip=Math.min(Math.floor(far.base.findIndex(Boolean)/far.width),Math.floor(mid.base.findIndex(Boolean)/mid.width)-headroom);
    if(framingHeight<334+water-tip) throw Error('Increase framingHeight to at least '+(334+water-tip)+' for '+id);
    for(const layer of layers) {
        if(layer.mask.some((v,i)=>v!==0 && !layer.base[i])) throw Error('Detached lights in '+id);
    }
    png(path.join(folder,id+'.png'),layers);
    png(path.join(folder,id+'-lights.png'),layers,'mask');
    console.log(id, 'pixels per band',...layers.map(p=>p.base.reduce((n,v)=>n+(v!==0),0)));
}
if(!targets.length || targets.includes('las-vegas')) {
    png(path.join(folder,'vegas-sign.png'),[require('./vegas-sign.cjs')()]);
    png(path.join(folder,'resorts-world.png'),[require('./resorts-reel.cjs')()]);
    const globe=new Pixels(512,256);
    require('./sphere-earth.cjs')(globe);
    png(path.join(folder,'sphere-earth.png'),[globe]);
}
const atlas=new Pixels(1024,256);
sprites(atlas);
require('./traffic.cjs')(atlas,profiles);
if(!targets.length && !atlas.base.some(Boolean))throw Error('Missing ambient sprites');
png(path.join(folder,'ambient.png'),[atlas]);
