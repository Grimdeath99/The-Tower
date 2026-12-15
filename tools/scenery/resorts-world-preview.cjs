'use strict';
// node tools/scenery/resorts-world-preview.cjs after the Godot RGB8 reel capture.
const preview=require('./reel-preview.cjs')('resorts-world','Resorts World',224,240,360);
if(require.main===module) preview.write();
module.exports=preview.encode;
