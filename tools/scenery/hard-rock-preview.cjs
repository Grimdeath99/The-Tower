'use strict';
// node tools/scenery/hard-rock-preview.cjs after the Godot RGB8 reel capture.
const preview=require('./reel-preview.cjs')('hard-rock','Hard Rock',184,280,360);
if(require.main===module) preview.write();
module.exports=preview.encode;
