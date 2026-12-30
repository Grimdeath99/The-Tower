'use strict';

// Copy only the opaque front faces and top lips of the day sprites.
// The demo merchandise, card readers and monitors stay behind shoppers' hands.
module.exports = function specialist(id, index, compact, stamp) {
  if (id === 'computer-store') {
    // Laptop benches and the demonstration desk stand in front of the aisle.
    const width = compact ? 213 : 267, center = width >> 1;
    const top = compact ? 59 : 71;
    stamp(center - 12, 36, 21, 3);
    stamp(center + 10, 37, 5, 2);
    stamp(center - (top >> 1), 39, top, 12);
    stamp(compact ? 30 : 27 + index % 3 * 13, 39, compact ? 34 : 37, 12);
    if (!compact && index % 4 !== 1) stamp(177 + index % 2 * 5, 39, 35, 12);
    stamp(width - 45, 38, 44, 13);
    return;
  }
  if (id === 'video-games') {
    // draw-video-games.cjs: display(), the controller island and register().
    const width = compact ? 159 : 213;
    const top = compact ? 41 : 53;
    const start = (width - top) / 2;
    stamp(start, 40, top, 4);
    stamp(start + 3, 44, top - 6, 7);

    function display(x, y, w) {
      stamp(x + 2, y - 1, w - 4, 1);
      stamp(x, y, w, 11);
    }
    if (!compact) {
      display(index % 2 ? 34 : 29, 40, index % 3 === 0 ? 32 : 27);
      if (index % 2 === 0) display(142, 39, 26);
    }
    const till = compact ? 31 : 38;
    stamp(width - till - 3, 38, till + 2, 13);
    return;
  }

  if (id === 'sporting-goods') {
    // draw-sporting-goods.cjs: showcase(), island() and till(). The wood
    // tops overhang the cabinets. Leave the floor shadows around them clear.
    const width = compact ? 213 : 267;
    const span = compact ? 55 : 67;
    const start = (width - span) / 2;
    stamp(start + 2, 41, span - 4, 2);
    stamp(start + 5, 43, span - 10, 7);

    function island(x, w) {
      stamp(x - 1, 40, w + 2, 2);
      stamp(x, 42, w, 9);
    }
    if (compact) island(36, 26);
    else {
      island(31 + index % 3 * 13, 30);
      if (index % 3 !== 2) island(173 + index % 2 * 13, 29);
    }
    const till = compact ? 37 : 41;
    stamp(width - till - 1, 38, till + 1, 2);
    stamp(width - till - 1, 40, till, 11);
  }
};
