'use strict'

// Parallel projection looking west from Queens, without perspective scaling.
// One scale for vertical elevations and facade widths. Round only once, at
// absolute coordinates, so stacking many short floors never accumulates drift.
const metres = m=>Math.round(m*.631)
const feet = ft=>metres(ft*.3048)
module.exports = {metres,feet}
