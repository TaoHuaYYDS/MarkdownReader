import { build } from 'esbuild';
import { mkdir, readFile, writeFile } from 'node:fs/promises';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.dirname(fileURLToPath(import.meta.url));
const outDir = path.resolve(root, '../../MarkdownReader.App/Assets/Reader');
await mkdir(outDir, { recursive: true });

await build({
  entryPoints: [path.join(root, 'src/main.js')],
  bundle: true,
  format: 'iife',
  minify: true,
  sourcemap: false,
  target: ['es2020'],
  outdir: outDir,
  entryNames: 'reader',
  assetNames: 'fonts/[name]-[hash]',
  loader: { '.woff2': 'file', '.woff': 'file', '.ttf': 'file' },
  logLevel: 'info',
});

await build({
  entryPoints: [path.join(root, 'src/mermaid-entry.js')],
  bundle: true,
  format: 'iife',
  minify: true,
  sourcemap: false,
  target: ['es2020'],
  outfile: path.join(outDir, 'mermaid-lazy.js'),
  logLevel: 'info',
});

const template = await readFile(path.join(root, 'src/index.template.html'), 'utf8');
const builtAt = new Date().toISOString();
await writeFile(path.join(outDir, 'index.html'), template.replaceAll('__BUILD_TIME__', builtAt), 'utf8');

console.log(`Reader assets written to ${outDir} at ${builtAt}`);
