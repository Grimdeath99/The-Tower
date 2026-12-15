'use strict';
// node tools/scenery/sphere-preview.cjs after the Godot RGB8 reel capture.
const preview=require('./reel-preview.cjs')('sphere','Sphere',208,136,480);
if(require.main===module) preview.write();
module.exports=preview.encode;
