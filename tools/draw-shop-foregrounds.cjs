'use strict';
// Reuse exact day-sprite pixels for the counters and freestanding furniture.
// No duplicate artwork to maintain. Keep Motion last for draw-room-motion.cjs.
const fs = require('node:fs');
const {raster, readFrame, encode} = require('./room-motion-raster.cjs');
const everyday = require('./shop-everyday-foreground.cjs');
const specialist = require('./shop-specialist-foreground.cjs');
const fashion = require('./fashion-layout.cjs');

function buildForeground(id) {
  const root = 'Assets/Rooms/', file = root + 'frames.json';
  const json = fs.readFileSync(file, 'utf8'), entry = JSON.parse(json)[id];
  const base = entry.sheets[0], path = base.replace('.png', '-foreground.png');
  const sheets = [base, path, 'Motion/' + id + '.png'];
  const stride = entry.frames['day-0'][3], sheet = raster(4 * stride, 10 * 56);
  const frames = {}, motion = {};
  for (const [key, rect] of Object.entries(entry.frames)) {
    if (key.includes('foreground-')) continue;
    const page = sheets.indexOf(entry.sheets[rect[0]]);
    if (page === -1) throw Error('Unknown store sheet ' + id);
    rect[0] = page;
    (key.startsWith('motion-') ? motion : frames)[key] = rect;
  }
  const mask = fashion.stores[id] ? fashion.foreground :
    id === 'shop' || id === 'electronics' ? everyday : specialist;
  for (const compact of [false, true]) for (let n = 0; n < 20; n++) {
    const rect = frames[(compact ? 'compact-' : 'day-') + n];
    const day = readFrame(root + base, rect), front = raster(day.w, day.h);
    mask(id, n, compact, (x, y, w, h) => {
      if (x < 0 || y < 30 || x + w > day.w || y + h > day.h) throw Error('Invalid counter ' + id + n);
      for (let row = y; row < y + h; row++) {
        const offset = (row * day.w + x) * 4;
        day.data.copy(front.data, offset, offset, offset + w * 4);
      }
    });
    if (!front.data.some(v => v)) throw Error('Missing shop foreground ' + id);
    const x = n % 4 * stride, y = (Math.floor(n / 4) + (compact ? 5 : 0)) * 56;
    sheet.paste(front, x, y);
    frames[(compact ? 'compact-foreground-' : 'foreground-') + n] = [1, x, y, day.w, day.h];
  }
  const nl = json.includes('\r\n') ? '\r\n' : '\n';
  const section = json.indexOf('  "' + id + '": {');
  const start = json.indexOf('    "sheets": ', section), end = json.indexOf('\n  },', start);
  if (section < 0 || start < 0 || end < 0) throw Error('Missing store ' + id);
  const rows = Object.entries({...frames, ...motion}).map(([k, v]) => '      "' + k + '": ' + JSON.stringify(v));
  const body = ['    "sheets": ' + JSON.stringify(sheets) + ',', '    "frames": {', rows.join(',' + nl), '    }'].join(nl);
  const updated = json.slice(0, start) + body + nl + json.slice(end + 1);
  JSON.parse(updated);
  fs.writeFileSync(root + path, encode(sheet));
  if (updated !== json) fs.writeFileSync(file, updated);
}
module.exports = buildForeground;
if (require.main === module)
  for (const id of ['shop', 'electronics', 'video-games', 'sporting-goods', 'computer-store', ...Object.keys(fashion.stores)]) buildForeground(id);
