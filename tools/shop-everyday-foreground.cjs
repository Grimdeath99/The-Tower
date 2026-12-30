'use strict';

// Grocery island bounds from the day sprites, in the same order as day-0…19.
// Each triplet is [left edge, top edge, width]. The tile shadow sits below it.
const markets = [
  [[35,35,37], [112,34,40]], [[41,35,41], [111,35,45]],
  [[33,36,41], [115,35,48]], [[32,34,45], [110,36,40]],
  [[41,35,48], [113,36,46]], [[38,34,48], [114,34,39]],
  [[32,35,43], [113,34,41]], [[45,34,44], [116,36,48]],
  [[40,36,40], [107,36,37]], [[44,34,45], [116,35,42]],
  [[32,36,44], [113,35,41]], [[37,36,43], [108,36,40]],
  [[36,36,41], [114,36,47]], [[44,36,42], [102,34,38]],
  [[41,34,47], [106,35,37]], [[46,35,44], [108,35,42]],
  [[44,34,45], [111,34,48]], [[42,35,47], [115,35,37]],
  [[44,34,42], [109,35,43]], [[40,34,40], [103,36,38]]
];

// Electronics tables use five floor plans with alternating depths.
const showrooms = [
  [[64,43], [127,42], [217,46]], [[74,37], [153,39], [208,38]],
  [[65,47], [143,44], [222,40]], [[84,43], [165,45], [230,36]],
  [[69,37], [135,39], [193,48]]
];
const displays = [
  'LPH','PLG','HGP','GLC','CLP', 'GPH','PLC','HPL','LHG','CGL',
  'LCP','PHL','GLP','CHG','PCH', 'HGL','GPC','LGH','HLC','PCG'
];

module.exports = function everyday(id, index, compact, stamp) {
  if (id === 'shop') {
    const width = compact ? 105 : 213;
    for (const [x, y, w] of compact ? [[30,35,29]] : markets[index]) {
      stamp(x + 4, y - 4, 9, 4); // raised price card
      stamp(x, y, w, 15);
    }
    stamp(width - 42, 38, 38, 12);
    return;
  }
  if (id === 'electronics') {
    const width = compact ? 213 : 321;
    const tables = compact ? [[63,40], [120,39]] : showrooms[index % 5];
    tables.forEach(([x, w], i) => {
      const y = 39 + (index + i) % 3;
      stamp(x, y, w, 11);
      // Include only the individual feet resting on the table. The screens
      // and merchandise above them stay clear of shopping gestures.
      switch (displays[index][i]) {
        case 'L': // laptops
          stamp(x + 2, y - 1, 15, 1);
          stamp(x + w - 17, y - 1, 15, 1);
          break;
        case 'G': // demo laptop, phone and console
          stamp(x + 3, y - 1, 15, 1);
          if (w > 36) stamp(x + 21, y - 1, Math.min(7, w - 31), 1);
          stamp(x + w - 10, y - 1, 7, 1);
          break;
        case 'P': // phone cradles
          for (let dx = 4; dx < w - 5; dx += 9) stamp(x + dx - 1, y - 1, 7, 1);
          break;
        case 'H': // headphone stands
          for (let dx = 3; dx < w - 7; dx += 12) stamp(x + dx + 1, y - 1, 6, 1);
          break;
        // Cameras have no pedestal.
      }
    });
    stamp(width - 45, 37, 41, 13);
  }
};
