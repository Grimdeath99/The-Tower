'use strict'

// Elevations and facade dimensions share a single pixel grid across the
// harbour. Round absolute dimensions once to avoid drift between stories.
const px=metres=>Math.round(metres*.6)
module.exports={px}
