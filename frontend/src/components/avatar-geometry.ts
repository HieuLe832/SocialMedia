import type { AvatarPaint } from "./avatar-texture";

// Height measured down from the top and radius as a fraction of half-width.
// Each adjacent pair describes one band of the curved surface.
type Profile = readonly [height: number, radius: number][];
const profiles = {
  head: [
    [0, 0],
    [0.015, 0.26],
    [0.06, 0.51],
    [0.14, 0.73],
    [0.25, 0.89],
    [0.39, 0.97],
    [0.48, 0.991],
    [0.56, 1],
    [0.68, 0.99],
    [0.78, 0.94],
    [0.83, 0.89],
    [0.87, 0.83],
    [0.91, 0.74],
    [0.94, 0.64],
    [0.965, 0.51],
    [0.985, 0.34],
    [0.997, 0.16],
    [1, 0],
  ],
  ball: Array.from({ length: 17 }, (_, i): [number, number] => [
    (1 - Math.cos((i * Math.PI) / 16)) / 2,
    Math.sin((i * Math.PI) / 16),
  ]),
  shirt: [
    [0, 0],
    [0.01, 0.35],
    [0.05, 0.62],
    [0.12, 0.81],
    [0.23, 0.9],
    [0.4, 0.91],
    [0.66, 0.97],
    [0.85, 1],
    [0.93, 0.99],
    [0.97, 0.94],
    [1, 0.69],
    [1, 0],
  ],
  sleeve: [
    [0, 0],
    [0.04, 0.39],
    [0.14, 0.71],
    [0.29, 0.91],
    [0.5, 1],
    [0.85, 0.99],
    [0.96, 0.92],
    [1, 0.72],
    [1, 0],
  ],
  tube: [
    [0, 0],
    [0, 0.83],
    [0.04, 0.96],
    [0.13, 1],
    [0.87, 1],
    [0.96, 0.96],
    [1, 0.83],
    [1, 0],
  ],
  leg: [
    [0, 0],
    [0.02, 0.74],
    [0.11, 0.96],
    [0.24, 1],
    [0.74, 0.92],
    [0.93, 0.89],
    [0.99, 0.81],
    [1, 0],
  ],
  tip: [
    [0, 0],
    [0.05, 0.18],
    [0.23, 0.43],
    [0.65, 0.88],
    [0.84, 1],
    [0.95, 0.87],
    [1, 0],
  ],
  cap: [
    [0, 0],
    [0.04, 0.34],
    [0.15, 0.62],
    [0.34, 0.83],
    [0.58, 0.95],
    [0.82, 1],
    [0.95, 0.99],
    [1, 0.86],
    [1, 0],
  ],
  soft: [
    [0, 0],
    [0, 0.72],
    [0.025, 0.86],
    [0.08, 0.96],
    [0.2, 1],
    [0.8, 1],
    [0.92, 0.96],
    [0.975, 0.86],
    [1, 0.72],
    [1, 0],
  ],
} satisfies Record<string, Profile>;

export type Part = {
  x: number;
  y: number;
  z: number;
  w: number;
  h: number;
  d: number;
  color: string;
  shape?: keyof typeof profiles;
  lean?: number;
  reach?: number;
  paint?: AvatarPaint;
  paintBack?: AvatarPaint;
  paintSide?: AvatarPaint;
};

type Vertex = {
  x: number;
  y: number;
  depth: number;
  u: number;
  v: number;
  light: number;
  shine: number;
};

type Frame = {
  image: ImageData;
  depths: Float32Array;
  scale: number;
  mid: number;
  sin: number;
  cos: number;
};

// Reuse a single scratch canvas for the catalog's normalized paint functions.
let brush: CanvasRenderingContext2D | null = null;
function texture(paint: AvatarPaint, color: string, size: number) {
  if (!brush) {
    const canvas = document.createElement("canvas");
    canvas.width = canvas.height = 512;
    brush = canvas.getContext("2d", { willReadFrequently: true });
  }
  if (!brush) return;
  brush.save();
  brush.scale(size, size);
  brush.fillStyle = color;
  brush.fillRect(0, 0, 1, 1);
  paint(brush);
  brush.restore();
  return brush.getImageData(0, 0, size, size);
}

// Orthographic projection lets depth, texture coordinates and light all use
// the same barycentric weights. Test depth per pixel so interlocking parts
// stay in order even when seen from the side.
function triangle(
  frame: Frame,
  a: Vertex,
  b: Vertex,
  c: Vertex,
  rgb: number,
  map?: ImageData,
) {
  const bx = b.x - a.x,
    by = b.y - a.y,
    cx = c.x - a.x,
    cy = c.y - a.y;
  const area = bx * cy - cx * by;
  if (area <= 0.00001) return;
  const { image, depths } = frame;
  const { width, data } = image;
  const left = Math.max(0, Math.ceil(Math.min(a.x, b.x, c.x)));
  const right = Math.min(width - 1, Math.floor(Math.max(a.x, b.x, c.x)));
  const top = Math.max(0, Math.ceil(Math.min(a.y, b.y, c.y)));
  const bottom = Math.min(width - 1, Math.floor(Math.max(a.y, b.y, c.y)));
  const red = rgb >> 16,
    green = (rgb >> 8) & 255,
    blue = rgb & 255;
  for (let y = top; y <= bottom; y++) {
    for (let x = left; x <= right; x++) {
      const t = ((x - a.x) * cy - (y - a.y) * cx) / area;
      const s = ((y - a.y) * bx - (x - a.x) * by) / area;
      const r = 1 - t - s;
      if (r < -1e-6 || t < -1e-6 || s < -1e-6) continue;
      const z = r * a.depth + t * b.depth + s * c.depth;
      const index = y * width + x;
      if (z < depths[index]) continue;
      depths[index] = z;
      const light = r * a.light + t * b.light + s * c.light;
      const shine = r * a.shine + t * b.shine + s * c.shine;
      let R = red,
        G = green,
        B = blue;
      if (map) {
        const u = Math.min(
          map.width - 1,
          Math.max(0, Math.floor((r * a.u + t * b.u + s * c.u) * map.width)),
        );
        const v = Math.min(
          map.height - 1,
          Math.max(0, Math.floor((r * a.v + t * b.v + s * c.v) * map.height)),
        );
        const pixel = (v * map.width + u) * 4;
        R = map.data[pixel];
        G = map.data[pixel + 1];
        B = map.data[pixel + 2];
      }
      const i = index * 4;
      data[i] = R * light + shine;
      data[i + 1] = G * light + shine * 0.94;
      data[i + 2] = B * light + shine * 0.96 + (1.1 - light) * 12;
      data[i + 3] = 255;
    }
  }
}

const tilt = 0.18;

function drawPart(frame: Frame, part: Part) {
  const {
    x,
    y,
    z,
    w,
    h,
    d,
    lean = 0,
    reach = 0,
    shape = "soft",
    color,
    paint,
    paintBack,
    paintSide,
  } = part;
  const { scale, mid, cos, sin, image } = frame;
  // Skip parts entirely outside cropped catalog and profile views.
  const centerDepth = (x + w / 2) * sin + (z + d / 2) * cos;
  const depthRange =
    (Math.abs(sin) * (w + Math.abs(lean)) +
      Math.abs(cos) * (d + Math.abs(reach))) /
    2;
  const centerY =
    image.height * 0.51 + (mid - y - h / 2 + tilt * centerDepth) * scale;
  const halfHeight = (h / 2 + tilt * depthRange) * scale;
  if (centerY + halfHeight < 0 || centerY - halfHeight >= image.height) return;
  const diameter = Math.max(w, d) * scale;
  const profile: Profile = profiles[shape];
  const power =
    shape === "soft" ? 0.43 : shape === "shirt" || shape === "leg" ? 0.75 : 1;
  const rgb = parseInt(color.slice(1), 16);
  const resolution = Math.min(
    512,
    Math.max(32, Math.ceil((Math.max(w, h) * scale) / 16) * 16),
  );
  const maps = new Map<AvatarPaint, ImageData | undefined>();
  const bands = diameter > 120 ? 9 : diameter > 48 ? 6 : 3;
  const height = image.height;
  // Four arcs wrap around the vertical axis. The wider front arc keeps eyes,
  // shirt prints and labels readable while turning the model.
  const arcs = [-60, 60, 120, 240, 300];
  const paints = [paint, paintSide, paintBack, paintSide];
  for (let side = 0; side < 4; side++) {
    const start = arcs[side],
      sweep = arcs[side + 1] - start;
    const count = (bands * sweep) / 60;
    const painter = paints[side];
    if (painter && !maps.has(painter))
      maps.set(painter, texture(painter, color, resolution));
    const map = painter && maps.get(painter);
    let last: Vertex[] = [];
    for (let i = 0; i <= count; i++) {
      const u = i / count,
        angle = ((start + u * sweep) * Math.PI) / 180;
      const sx = Math.sin(angle),
        cz = Math.cos(angle);
      const dx = (Math.sign(sx) * Math.abs(sx) ** power * w) / 2;
      const dz = (Math.sign(cz) * Math.abs(cz) ** power * d) / 2;
      // The normal to a superellipse accounts for non-circular cross sections.
      const nx = (Math.sign(sx) * Math.abs(sx) ** (2 - power) * 2) / w;
      const nz = (Math.sign(cz) * Math.abs(cz) ** (2 - power) * 2) / d;
      const column: Vertex[] = [];
      for (let j = 0; j < profile.length; j++) {
        const [v, r] = profile[j];
        const [v0, r0] = profile[Math.max(j - 1, 0)];
        const [v1, r1] = profile[Math.min(j + 1, profile.length - 1)];
        const X = x + w * 0.5 + dx * r + lean * (v - 0.5);
        const Y = y + h * (1 - v);
        const Z = z + d * 0.5 + dz * r + reach * (v - 0.5);
        const depth = X * sin + Z * cos;
        const slope = (r1 - r0) / Math.max(0.00001, v1 - v0);
        const ny = (slope + nx * lean + nz * reach) / h;
        const length = Math.sqrt(nx * nx + ny * ny + nz * nz);
        const right = (nx * cos - nz * sin) / length;
        const up = ny / length;
        const front = (nx * sin + nz * cos) / length;
        const key = -0.46 * right + 0.64 * up + 0.62 * front;
        const glint = Math.max(0, -0.27 * right + 0.45 * up + 0.85 * front);
        const rim = Math.max(0, 1 - Math.abs(front + tilt * up));
        const point = {
          x: height * 0.5 + (X * cos - Z * sin) * scale,
          y: height * 0.51 + (mid - Y + depth * tilt) * scale,
          depth: depth + tilt * Y,
          u,
          v,
          light: 0.753 + 0.32 * key + 0.04 * front,
          shine: 21 * glint ** 16 + rim ** 3 * (26 + 13 * up),
        };
        column.push(point);
        if (i && j) {
          triangle(frame, last[j - 1], column[j - 1], point, rgb, map);
          triangle(frame, last[j - 1], point, last[j], rgb, map);
        }
      }
      last = column;
    }
  }
}

// Sample the visible depth above each point to gently shade areas under
// overhangs, e.g. a fringe on the forehead, the chin and the shirt hem.
function contactShadows({ depths, image, scale }: Frame) {
  const { width, data } = image;
  const step = Math.max(1, Math.round(scale * 0.055));
  const offsets = [
    -width * step,
    -width * step * 2 - step,
    -width * step * 3 + step,
    -width * step * 5,
  ];
  const minDepth = step / scale;
  for (let i = 0; i < depths.length; i++) {
    const depth = depths[i];
    if (depth === -Infinity) continue;
    let factor = 1;
    for (let k = 0; k < offsets.length; k++) {
      const near = depths[i + offsets[k]] - depth;
      if (near > 0)
        factor -=
          0.065 *
          Math.min(1, Math.max(0, near - minDepth * (k + 1)) * 3) *
          Math.max(0, 1 - near * 0.49);
    }
    if (factor < 1) {
      data[i * 4] *= factor;
      data[i * 4 + 1] *= factor;
      data[i * 4 + 2] *= factor;
    }
  }
}

export function renderParts(
  ctx: CanvasRenderingContext2D,
  parts: Part[],
  angle: number,
  zoom: number,
  mid: number,
) {
  const size = ctx.canvas.width;
  const width = size > 200 ? size * 2 : size;
  const target = document.createElement("canvas");
  target.width = target.height = width;
  const layer = target.getContext("2d");
  if (!layer) return;
  const yaw = (angle * Math.PI) / 180;
  const image = layer.createImageData(width, width);
  const frame: Frame = {
    image,
    depths: new Float32Array(width * width).fill(-Infinity),
    scale: width * zoom,
    mid,
    sin: Math.sin(yaw),
    cos: Math.cos(yaw),
  };
  for (const part of parts) drawPart(frame, part);
  contactShadows(frame);
  layer.putImageData(image, 0, 0);
  ctx.drawImage(target, 0, 0, size, size);
}
