// Converts EXT_texture_webp textures in a GLB to PNG so Unity's glTFast can import it.
import { NodeIO } from '@gltf-transform/core';
import { ALL_EXTENSIONS } from '@gltf-transform/extensions';
import sharp from 'sharp';

const [, , inp, out] = process.argv;
const io = new NodeIO().registerExtensions(ALL_EXTENSIONS);
const doc = await io.read(inp);
let n = 0;
for (const tex of doc.getRoot().listTextures()) {
  if (tex.getMimeType() !== 'image/webp') continue;
  const png = await sharp(Buffer.from(tex.getImage())).png().toBuffer();
  tex.setImage(new Uint8Array(png)).setMimeType('image/png');
  if (tex.getURI()) tex.setURI(tex.getURI().replace(/\.webp$/i, '.png'));
  n++;
}
for (const ext of doc.getRoot().listExtensionsUsed()) {
  if (ext.extensionName === 'EXT_texture_webp') ext.dispose();
}
await io.write(out, doc);
console.log(`converted ${n} textures -> ${out}`);
