// Simplifica malhas e gera tangentes. Lê um pedido JSON por linha: {file, nv, ni, targets, foliage}; o arquivo traz pos, normal, uv (float32) e índices (uint32).
// Precisa de: npm i --prefix tools/_cache/node meshoptimizer
import { createInterface } from 'node:readline'; import { readFileSync, writeFileSync } from 'node:fs'; import { pathToFileURL } from 'node:url';
const { MeshoptSimplifier: S, MeshoptTangents: T, MeshoptEncoder: E } = await import(pathToFileURL(process.argv[2]).href);
await Promise.all([S.ready, T.ready, E.ready]);
for await (const line of createInterface({ input: process.stdin })) {
  const q = JSON.parse(line), b = readFileSync(q.file), f = new Float32Array(b.buffer.slice(b.byteOffset, b.byteOffset + q.nv * 32)), idx = new Uint32Array(b.buffer.slice(b.byteOffset + q.nv * 32, b.byteOffset + b.byteLength));
  const pos = f.subarray(0, q.nv * 3), nor = f.subarray(q.nv * 3, q.nv * 6), uv = f.subarray(q.nv * 6), at = new Float32Array(q.nv * 5);
  for (let i = 0; i < q.nv; i++) { at.set(nor.subarray(i * 3, i * 3 + 3), i * 5); at.set(uv.subarray(i * 2, i * 2 + 2), i * 5 + 3); }
  const scale = S.getScale(pos, 3), out = [], w = q.w ?? [0.5, 0.5, 0.5, 0.6, 0.6]; let cur = idx, err = 0;
  for (const t of q.targets) {
    if (t * 3 < cur.length) {
      // Do mais fiel ao mais solto; para no primeiro que chega perto do alvo. O teto de erro impede sumir com peças inteiras.
      const lvl = out.length, cap = [0.004, 0.02, 0.06][Math.min(lvl, 2)]; let r = cur, e = 0;
      for (const [k, lim, fl] of [[1, cap, ['Prune']], [0.4, cap * 1.5, ['Prune', 'Permissive']], [0.1, cap * 1.5, ['Permissive']]]) {
        const [r2, e2] = S.simplifyWithAttributes(cur, pos, 3, at, 5, w.map((x) => x * k), null, t * 3, lim, fl);
        if (r2.length < r.length && r2.length > t * 1.5) [r, e] = [r2, e2];
        if (r.length <= t * 3 * 1.15) break;
      }
      cur = r; err = Math.max(err, e * scale);
    }
    const tan = T.generateTangents(cur, pos, 3, nor, 3, uv, 2);
    out.push({ n: cur.length, err }); writeFileSync(`${q.file}.${out.length - 1}`, Buffer.concat([Buffer.from(cur.buffer, cur.byteOffset, cur.byteLength), Buffer.from(tan.buffer, tan.byteOffset, tan.byteLength)]));
  }
  console.log(JSON.stringify(out));
}
