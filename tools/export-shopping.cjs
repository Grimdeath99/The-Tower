// Run Godot with -- --construction-smoke --shop-motion-capture, logging to
// .build/sports-art/preview/test.log. Then run node tools/export-shopping.cjs
// with optional input and output directories.
'use strict';
const fs = require('node:fs'), path = require('node:path');
const {execFileSync} = require('node:child_process');
const {raster, readFrame, encode} = require('./room-motion-raster.cjs');
const {facilities} = require('../Data/construction.catalog.json');
const input = process.argv[2] || '.build/sports-art/preview';
const output = process.argv[3] || 'docs';
const log = fs.readFileSync(path.join(input, 'test.log'), 'utf8');
const frames = 120;
const fashion = ['clothing-store', 'shoe-store', 'childrens-clothing', 'bags-luggage'];
const stores = [...fashion, 'computer-store', 'sporting-goods', 'video-games', 'shop', 'electronics'];
const colors = ['ff9caf', '9db8ff', 'ffcb77', '61e3dc', '69ecff', 'ffc059', 'd4a2ff', '79ebc8', '78ceff'];
const labels = ['FIRST ARRIVALS', 'FULL STORES', 'CHECKOUT'];

// Main.ShoppingPreview checks the middle group against the store capacity.
// The first and last groups vary with buyer preferences and completed sales.
const shops = stores.map((id, i) => {
  const {name, width, operations} = facilities.find(room => room.id === id);
  const first = log.match(new RegExp('SHOP_MOTION_SAMPLE ' + id + ' .*? (\\d+) shoppers,'));
  const last = log.match(new RegExp('SHOP_CHECKOUT_SAMPLE ' + id + ' (\\d+) shoppers,'));
  if (!first || !last) throw Error('Missing shopper counts for ' + id + ' in ' + input + '/test.log');
  return {id, label: id === 'childrens-clothing' ? 'KIDS CLOTHING' : name,
    width: width * 27 - 3, color: colors[i], counts: [+first[1], operations.capacity, +last[1]]};
});
if (!log.includes(`SHOP_MOTION_CAPTURE_PASS: ${shops.length} shops, ${frames} frames each at 12 fps.`))
  throw Error('Run the complete shop motion capture before exporting.');

// Godot records at 3x. Sample the center of each native pixel for the 2x overview.
function portrait({id, width}, frame, scale) {
  const image = readFrame(path.join(input, `${id}-${frame}.png`), [0, 0, 0, width * 3, 168]);
  if (scale === 3) return image;
  const small = raster(width * 2, 112);
  const src = new Uint32Array(image.data.buffer, image.data.byteOffset, image.w * image.h);
  const dst = new Uint32Array(small.data.buffer, small.data.byteOffset, small.w * small.h);
  for (let y = 0; y < 56; y++) for (let x = 0; x < width; x++) {
    const color = src[(3*y + 1) * image.w + 3*x + 1], p = 2*y * small.w + 2*x;
    dst[p] = dst[p+1] = dst[p+small.w] = dst[p+small.w+1] = color;
  }
  return small;
}

function render(file, list, scale, columns) {
  const folder = path.join(input, file);
  fs.mkdirSync(folder, {recursive:true});
  const colWidth = 267 * scale + 44, rowHeight = 56 * scale + 43;
  const w = colWidth * columns + 16, h = 74 + Math.ceil(list.length / columns) * rowHeight;
  for (let frame = 0; frame < frames; frame++) {
    const phase = frame < 48 ? 0 : frame < 84 ? 1 : 2;
    const sheet = raster(w, h), {box, text} = sheet;
    box(0, 0, w, h, '091320');
    [10, 23, 30, 17].forEach((n, i) => box(27 + i*8, 43-n, 5, n, '8edaff'));
    text('VERTICAL DISTRICT', 73, 19, 'eaf3ff', 4);
    text(columns === 1 ? 'FASHION' : 'SHOPPERS', 371, 24, '85cafa', 3);
    text(labels[phase], w - 28 - labels[phase].length*12, 22, '79ebc8', 3);
    list.forEach((shop, i) => {
      const {color, label, counts} = shop, count = counts[phase], capacity = counts[1];
      const img = portrait(shop, frame, scale);
      const span = i === list.length - 1 && list.length % columns ? columns : 1;
      const left = 8 + (i % columns)*colWidth, top = 60 + Math.floor(i / columns)*rowHeight;
      const x = left + Math.floor((span*colWidth - img.w)/2), y = top + 35;
      box(left+7, top, span*colWidth-14, rowHeight-4, '112033');
      box(left+7, top, span*colWidth-14, 2, '294259');
      box(x, top+12, 5, 14, color);
      text(label, x+15, top+11, 'eaf3ff', 3);
      const value = count + ' / ' + capacity;
      text(value, x + img.w - value.length*12 + 3, top+11, color, 3);
      for (let j = 0; j < capacity; j++)
        box(x + img.w - 97 - (capacity-j)*scale*2, top+14, scale*2-2, 9, j < count ? color : '344c65');
      box(x-2, y-2, img.w+4, img.h+4, '344c65');
      sheet.paste(img, x, y);
    });
    fs.writeFileSync(path.join(folder, 'frame-' + String(frame).padStart(2, '0') + '.png'), encode(sheet));
  }
  execFileSync(process.execPath, [path.join(__dirname, 'export-room-animation.cjs'),
    folder, path.join(output, file + '.gif'), String(frames)], {stdio:'inherit'});
}
render('shops-motion', shops, 2, 2);
render('fashion-shoppers', shops.slice(0, fashion.length), 3, 1);
