// Extracts the base game's SoftwareType and CompanyType definitions from
// resources.assets. Read-only on the game. The TyD sources are Unity TextAssets:
//   int32 nameLen, name, pad to 4, int32 textLen, text, pad to 4
//
// Usage: node tools/extract-base.mjs "<game folder>" <output folder>
import fs from 'node:fs';
import path from 'node:path';

const [game, outDir] = process.argv.slice(2);
if (!game || !outDir) {
  console.error('usage: node tools/extract-base.mjs "<game folder>" <output folder>');
  process.exit(2);
}
const buf = fs.readFileSync(path.join(game, 'Software Inc_Data', 'resources.assets'));
const counts = {};

for (const kind of ['SoftwareType', 'CompanyType']) {
  const dir = path.join(outDir, kind + 's');
  for (let p = buf.indexOf(kind); p >= 0; p = buf.indexOf(kind, p + 1)) {
    // Text may start with a UTF-8 BOM; the length prefix sits right before it.
    const start = buf[p - 3] === 0xef && buf[p - 2] === 0xbb && buf[p - 1] === 0xbf ? p - 3 : p;
    const textLen = buf.readInt32LE(start - 4);
    if (textLen < 40 || start + textLen > buf.length) continue;
    const text = buf.subarray(start, start + textLen).toString('utf8').replace(/^\uFEFF/, '');
    if (!new RegExp(`^${kind}\\s*\\{`).test(text) || !text.trimEnd().endsWith('}')) continue;

    // Walk back over the padded asset name to its length prefix.
    let name = null;
    for (let n = 1; n <= 64 && !name; n++) {
      const at = start - 4 - Math.ceil(n / 4) * 4;
      if (buf.readInt32LE(at - 4) !== n) continue;
      const s = buf.subarray(at, at + n).toString('utf8');
      if (/^[\x20-\x7e]+$/.test(s)) name = s;
    }
    if (!name) throw new Error(`${kind} at ${p}: asset name not found`);
    fs.mkdirSync(dir, { recursive: true });
    const file = path.join(dir, name.replace(/[<>:"/\\|?*]/g, '_') + '.tyd');
    fs.writeFileSync(file, text);
    counts[kind] = (counts[kind] || 0) + 1;
  }
}
console.log(counts);
if (!counts.SoftwareType || !counts.CompanyType) process.exit(1);
