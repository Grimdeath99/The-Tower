'use strict';
// Run node tools/scenery/vegas-sign-preview.cjs after check-scenery.ps1 -VegasSignReel.
const preview=require('./reel-preview.cjs')('vegas-sign','Las Vegas welcome sign',128,160,120);
if(require.main===module) preview.write();
module.exports=preview.encode;
