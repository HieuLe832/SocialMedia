import type { Part } from "./avatar-geometry";
export type AvatarPaint = (ctx: CanvasRenderingContext2D) => void;
export type AvatarPiece = [
  x: number,
  y: number,
  z: number,
  width: number,
  height: number,
  depth: number,
  color: string,
  paint?: AvatarPaint,
  shape?: Part["shape"],
  lean?: number,
  reach?: number,
];

export function pixelRect(
  ctx: CanvasRenderingContext2D,
  color: string,
  x: number,
  y: number,
  width: number,
  height: number,
) {
  ctx.fillStyle = color;
  ctx.fillRect(x / 16, y / 16, width / 16, height / 16);
}

export function pixelArt(
  ctx: CanvasRenderingContext2D,
  rows: readonly string[],
  colors: readonly string[],
  x: number,
  y: number,
) {
  rows.forEach((row, dy) => {
    for (let dx = 0; dx < row.length; dx++) {
      const color = colors[Number(row[dx]) - 1];
      if (color) pixelRect(ctx, color, x + dx, y + dy, 1, 1);
    }
  });
}
