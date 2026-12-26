import { type AvatarPaint, pixelArt, pixelRect } from "./avatar-texture";

type Skin = {
  name: string;
  color: string;
  background: string;
  lightInk?: boolean;
  paint?: AvatarPaint;
};

function skinMarks(rows: string[], color: string): AvatarPaint {
  return (ctx) => {
    pixelArt(ctx, rows, [color], 1, 9);
    pixelArt(
      ctx,
      rows.map((row) => [...row].reverse().join("")),
      [color],
      12,
      9,
    );
  };
}

// Array positions are stored in avatar URLs. Append new entries.
export const avatarSkinTones: readonly Skin[] = [
  { name: "Vàng cổ điển", color: "#ffcb47", background: "#cee3f6" },
  { name: "Kem", color: "#f5c6a0", background: "#f9dcbd" },
  { name: "Caramel", color: "#c78c5a", background: "#bde5cc" },
  { name: "Nâu", color: "#855538", background: "#e7d1f6" },
  { name: "Người ngoài hành tinh", color: "#a9df80", background: "#f6e3a9" },
  { name: "Sứ sáng", color: "#fbe5d9", background: "#e6def5" },
  { name: "Hồng đào nhạt", color: "#f6d6c1", background: "#e8e6fa" },
  { name: "Be sáng", color: "#ebcdad", background: "#d7ebdd" },
  { name: "Be ô liu", color: "#dbc099", background: "#dee8c9" },
  { name: "Hạnh nhân", color: "#d4a585", background: "#f1dceb" },
  { name: "Mật ong", color: "#dda974", background: "#f2dfbf" },
  { name: "Nâu đất nung", color: "#bb805e", background: "#eadff1" },
  { name: "Nâu đồng", color: "#ac754f", background: "#e1e8ce" },
  {
    name: "Nâu hạt dẻ",
    color: "#9c634e",
    background: "#f2dcd0",
    lightInk: true,
  },
  { name: "Nâu gỗ", color: "#775039", background: "#e2e9cd", lightInk: true },
  {
    name: "Nâu óc chó",
    color: "#624335",
    background: "#f2ded1",
    lightInk: true,
  },
  {
    name: "Nâu cacao",
    color: "#53392e",
    background: "#e1dcef",
    lightInk: true,
  },
  {
    name: "Nâu cà phê",
    color: "#44302a",
    background: "#dedcf4",
    lightInk: true,
  },
  { name: "Nâu mun", color: "#322923", background: "#eadacc", lightInk: true },
  { name: "Xanh bạc hà", color: "#93d9bb", background: "#e0def5" },
  {
    name: "Xanh băng",
    color: "#99d6f7",
    background: "#e2ecfb",
    paint: skinMarks([".1.", "111", ".1."], "#e5faff"),
  },
  { name: "Tím hoa cà", color: "#c5aceb", background: "#eedce8" },
  { name: "Hồng san hô", color: "#ee97a9", background: "#f5dfca" },
  {
    name: "Xanh ngọc trai",
    color: "#79b9c6",
    background: "#d9ebed",
    paint: skinMarks(["1.1", ".1."], "#caf3ed"),
  },
  {
    name: "Xám rô-bốt",
    color: "#9faabd",
    background: "#dbe5ee",
    paint: skinMarks(["1..", "111", "..1"], "#596b85"),
  },
  {
    name: "Xanh rêu đốm",
    color: "#83ad69",
    background: "#e3e8c5",
    paint: skinMarks(["1.1", "..1", ".1."], "#407e59"),
  },
  {
    name: "Đỏ dung nham",
    color: "#a44346",
    background: "#f2cfbd",
    lightInk: true,
    paint: skinMarks(["1..", "11.", ".11"], "#ffae65"),
  },
  {
    name: "Tím vũ trụ",
    color: "#50437c",
    background: "#ddd7f4",
    lightInk: true,
    paint: skinMarks([".1.", "1.1", "..1"], "#bfa9f4"),
  },
  {
    name: "Xanh đêm sao",
    color: "#2c4975",
    background: "#d9eafa",
    lightInk: true,
    paint: skinMarks([".1.", "111", ".1."], "#72e1ef"),
  },
  { name: "Trắng giấy", color: "#faf8ed", background: "#c3d4eb" },
  { name: "Xanh võ sĩ", color: "#78af65", background: "#ecd6fd" },
  {
    name: "Đỏ ngượng chín mặt",
    color: "#f16853",
    background: "#fae7bd",
    paint: skinMarks(["1.1", "1.1"], "#f2a675"),
  },
  { name: "Xám phim cũ", color: "#aaa8a9", background: "#d2d7df" },
];

const eyes = {
  dots: [".1", "11", "11"],
  happy: [".11.", "1..1"],
  sleepy: ["111", "..1"],
  side: ["111", "121", "121"],
  wide: [".11.", "1211", "1111", ".11."],
  wink: ["...1", "111."],
  cross: ["1.1", ".1.", "1.1"],
  stars: ["..3..", ".333.", "33333", ".3.3."],
  hearts: ["3.3", "333", ".3."],
  blocks: ["111", "111", "111"],
  glitch: ["333", "131", "333"],
  tear: [".11", "111", "111", "..4", "..4"],
  brow: ["1...", ".11.", "..11"],
  closed: ["1..1", ".11."],
  diamond: [".1.", "121", ".1."],
  lashes: ["1..1", "1111", ".11."],
};

const mouths = {
  smile: ["1...1", ".111."],
  grin: ["111111", "122221", ".1111."],
  gasp: [".11.", "1111", "1111", ".11."],
  smirk: ["...11", "1111."],
  flat: ["1111"],
  frown: [".111.", "1...1"],
  pout: [".33.", "3333", ".33."],
  tooth: ["111111", "112211", ".1111."],
  fang: ["111111", "121121", ".1111."],
  cat: ["1.1.1", ".1.1."],
  zigzag: [".11.11", "1..1.."],
  laugh: ["111111", "122221", "111111", ".3333."],
  whistle: [".11.", "1..1", ".11."],
  tongue: ["111111", ".1331.", "..33."],
  braces: ["111111", "122221", "144441", ".1111."],
};

type PixelFace = {
  name: string;
  left: keyof typeof eyes;
  right: keyof typeof eyes;
  mouth: keyof typeof mouths;
  cheek?: "blush" | "freckles" | "whiskers" | "sparkle" | "patch";
  accent?: string;
};

export const pixelFaces: readonly PixelFace[] = [
  {
    name: "Cười tít mắt",
    left: "happy",
    right: "happy",
    mouth: "grin",
    cheek: "blush",
  },
  { name: "Nháy mắt", left: "wide", right: "wink", mouth: "smirk" },
  { name: "Ngái ngủ", left: "sleepy", right: "sleepy", mouth: "flat" },
  {
    name: "Mắt long lanh",
    left: "wide",
    right: "wide",
    mouth: "gasp",
    cheek: "sparkle",
  },
  {
    name: "Má tàn nhang",
    left: "dots",
    right: "dots",
    mouth: "smile",
    cheek: "freckles",
  },
  {
    name: "Phồng má",
    left: "dots",
    right: "wide",
    mouth: "pout",
    cheek: "blush",
  },
  { name: "Liếc nhẹ", left: "side", right: "side", mouth: "smirk" },
  { name: "Giận dỗi", left: "brow", right: "brow", mouth: "frown" },
  { name: "Khóc nhè", left: "tear", right: "tear", mouth: "frown" },
  { name: "Cười ra nước mắt", left: "happy", right: "tear", mouth: "laugh" },
  {
    name: "Mắt trái tim",
    left: "hearts",
    right: "hearts",
    mouth: "smile",
    accent: "#ed638a",
  },
  {
    name: "Mắt ngôi sao",
    left: "stars",
    right: "stars",
    mouth: "grin",
    accent: "#ffae3e",
  },
  {
    name: "Mèo ria mép",
    left: "closed",
    right: "closed",
    mouth: "cat",
    cheek: "whiskers",
  },
  { name: "Răng thỏ", left: "wide", right: "dots", mouth: "tooth" },
  { name: "Nanh tí hon", left: "brow", right: "brow", mouth: "fang" },
  { name: "Mắt chữ X", left: "cross", right: "cross", mouth: "zigzag" },
  {
    name: "Mặt rô-bốt",
    left: "glitch",
    right: "glitch",
    mouth: "flat",
    accent: "#30b0a0",
  },
  {
    name: "Lỗi màn hình",
    left: "cross",
    right: "glitch",
    mouth: "zigzag",
    accent: "#b867ed",
  },
  {
    name: "Mắt kim cương",
    left: "diamond",
    right: "diamond",
    mouth: "smile",
    cheek: "sparkle",
  },
  {
    name: "Băng cá nhân",
    left: "sleepy",
    right: "wink",
    mouth: "smirk",
    cheek: "patch",
  },
  { name: "Huýt sáo", left: "closed", right: "closed", mouth: "whistle" },
  { name: "Cười niềng răng", left: "blocks", right: "blocks", mouth: "braces" },
  {
    name: "Lè lưỡi tinh nghịch",
    left: "lashes",
    right: "wink",
    mouth: "tongue",
  },
  {
    name: "Cười ma mị",
    left: "diamond",
    right: "side",
    mouth: "fang",
    cheek: "freckles",
  },
];

const cheeks = {
  blush: ["33", "33"],
  freckles: ["1.1", ".1."],
  whiskers: ["11.", "...", "11."],
  sparkle: [".2.", "232", ".2."],
  patch: ["444", "424"],
};

export function paintPixelFace(
  ctx: CanvasRenderingContext2D,
  face: PixelFace,
  ink: string,
) {
  const colors = [ink, "#fff8e9", face.accent ?? "#e67587", "#638ed0"];
  const left = eyes[face.left];
  const right = eyes[face.right];
  const mouth = mouths[face.mouth];
  pixelArt(ctx, left, colors, Math.ceil(5 - left[0].length / 2), 5);
  pixelArt(ctx, right, colors, Math.floor(11 - right[0].length / 2), 5);
  pixelArt(ctx, mouth, colors, Math.floor((16 - mouth[0].length) / 2), 11);
  if (face.cheek) {
    const mark = cheeks[face.cheek];
    pixelArt(ctx, mark, colors, 1, 9);
    if (face.cheek !== "patch") pixelArt(ctx, mark, colors, 13, 9);
  }
}

type HairBlock = [
  x: number,
  y: number,
  z: number,
  w: number,
  h: number,
  d: number,
  tone?: "light" | "dark",
];
const hairShapes = {
  crop: [
    [-1.03, 4.65, -0.76, 2.06, 0.43, 1.59],
    [-0.91, 5.08, -0.66, 1.63, 0.15, 1.37, "light"],
    [-1.04, 4.22, -0.71, 0.19, 0.43, 1.37, "dark"],
    [0.85, 4.36, -0.71, 0.19, 0.36, 1.37, "dark"],
  ],
  sweep: [
    [-1.04, 4.69, -0.78, 2.08, 0.4, 1.57],
    [-0.95, 5.09, -0.61, 1.1, 0.31, 1.37, "light"],
    [0.15, 5.09, -0.66, 0.72, 0.18, 1.27],
    [-0.98, 4.48, 0.72, 0.9, 0.32, 0.24, "light"],
    [0.74, 4.37, -0.72, 0.34, 0.44, 0.91, "dark"],
  ],
  bob: [
    [-1.1, 4.63, -0.85, 2.2, 0.48, 1.7],
    [-1.16, 3.59, -0.86, 0.39, 1.33, 1.5, "dark"],
    [0.79, 3.59, -0.86, 0.39, 1.33, 1.5, "dark"],
    [-0.83, 3.62, -0.9, 1.66, 1.06, 0.25, "dark"],
    [-0.88, 4.5, 0.76, 1.74, 0.29, 0.17, "light"],
  ],
  bun: [
    [-1.03, 4.64, -0.76, 2.06, 0.49, 1.57],
    [-0.57, 5.12, -0.75, 1.14, 0.14, 1.2, "dark"],
    [-0.43, 5.26, -0.51, 0.86, 0.49, 0.88],
    [-0.32, 5.75, -0.42, 0.64, 0.12, 0.72, "light"],
    [-0.91, 4.42, 0.69, 0.38, 0.33, 0.25, "light"],
  ],
  twin: [
    [-1.05, 4.66, -0.76, 2.1, 0.41, 1.59],
    [-1.18, 4.67, -0.61, 0.67, 0.65, 1.12, "light"],
    [0.51, 4.67, -0.61, 0.67, 0.65, 1.12, "light"],
    [-1.33, 3.93, -0.44, 0.39, 0.92, 0.58, "dark"],
    [0.94, 3.93, -0.44, 0.39, 0.92, 0.58, "dark"],
    [-0.62, 4.48, 0.73, 0.57, 0.31, 0.17],
  ],
  braids: [
    [-1.06, 4.67, -0.78, 2.12, 0.46, 1.61],
    [-0.9, 5.13, -0.67, 0.8, 0.17, 1.29, "light"],
    [-1.16, 3.72, 0.32, 0.43, 1.14, 0.48],
    [0.73, 3.72, 0.32, 0.43, 1.14, 0.48],
    [-1.11, 3.38, 0.42, 0.34, 0.4, 0.38, "dark"],
    [0.77, 3.38, 0.42, 0.34, 0.4, 0.38, "dark"],
  ],
  spikes: [
    [-1.01, 4.74, -0.74, 2.02, 0.36, 1.55, "dark"],
    [-0.94, 5.1, -0.62, 0.53, 0.39, 1.23],
    [-0.36, 5.1, -0.66, 0.53, 0.68, 1.29, "light"],
    [0.24, 5.1, -0.58, 0.6, 0.5, 1.28],
    [0.61, 4.66, 0.64, 0.34, 0.63, 0.3],
  ],
  curls: [
    [-1.07, 4.68, -0.82, 2.14, 0.53, 1.66],
    [-1.12, 4.31, -0.61, 0.35, 0.66, 1.16, "dark"],
    [0.77, 4.41, -0.69, 0.37, 0.59, 1.08, "dark"],
    [-0.91, 5.13, -0.61, 0.63, 0.37, 1.12, "light"],
    [-0.24, 5.17, -0.75, 0.63, 0.48, 1.13],
    [0.41, 5.11, -0.54, 0.53, 0.3, 1.16, "light"],
    [-0.46, 4.5, 0.78, 0.58, 0.41, 0.16, "light"],
  ],
} satisfies Record<string, HairBlock[]>;

type Hairstyle = {
  name: string;
  shape: keyof typeof hairShapes;
  color: string;
  light: string;
  dark: string;
};
export const avatarHairstyles: readonly Hairstyle[] = [
  {
    name: "Tóc ngắn đen",
    shape: "crop",
    color: "#37323d",
    light: "#595066",
    dark: "#24212c",
  },
  {
    name: "Tóc ngắn bạch kim",
    shape: "crop",
    color: "#d3cbd5",
    light: "#f6edf2",
    dark: "#a89eb1",
  },
  {
    name: "Tóc vuốt caramel",
    shape: "sweep",
    color: "#98613c",
    light: "#c48e56",
    dark: "#6c432d",
  },
  {
    name: "Tóc vuốt xanh biển",
    shape: "sweep",
    color: "#2d608e",
    light: "#4a96b7",
    dark: "#224361",
  },
  {
    name: "Tóc bob hạt dẻ",
    shape: "bob",
    color: "#693b37",
    light: "#995754",
    dark: "#512e36",
  },
  {
    name: "Tóc bob tím khói",
    shape: "bob",
    color: "#8461ad",
    light: "#bb8dc7",
    dark: "#614787",
  },
  {
    name: "Búi cao đen",
    shape: "bun",
    color: "#383240",
    light: "#625364",
    dark: "#252330",
  },
  {
    name: "Búi cao đỏ gạch",
    shape: "bun",
    color: "#9d4846",
    light: "#cd655a",
    dark: "#783538",
  },
  {
    name: "Tóc buộc đôi vàng mật",
    shape: "twin",
    color: "#bc823f",
    light: "#e7ac62",
    dark: "#9a6038",
  },
  {
    name: "Tóc buộc đôi bạc hà",
    shape: "twin",
    color: "#50a394",
    light: "#83d2b1",
    dark: "#337a76",
  },
  {
    name: "Bím dài nâu sẫm",
    shape: "braids",
    color: "#593a34",
    light: "#88604e",
    dark: "#412b2b",
  },
  {
    name: "Bím dài tím mận",
    shape: "braids",
    color: "#72416c",
    light: "#a86691",
    dark: "#4d3060",
  },
  {
    name: "Tóc dựng đen xanh",
    shape: "spikes",
    color: "#36435e",
    light: "#65789d",
    dark: "#222f49",
  },
  {
    name: "Tóc dựng cam san hô",
    shape: "spikes",
    color: "#e97659",
    light: "#ffae74",
    dark: "#ad4c52",
  },
  {
    name: "Tóc xoăn sô-cô-la",
    shape: "curls",
    color: "#6a4337",
    light: "#96664b",
    dark: "#492d2c",
  },
  {
    name: "Tóc xoăn tím kẹo",
    shape: "curls",
    color: "#8966be",
    light: "#c5a1ec",
    dark: "#624996",
  },
];

export function hairstylePieces(style: Hairstyle) {
  const blocks: readonly HairBlock[] = hairShapes[style.shape];
  return blocks.map(([x, y, z, w, h, d, tone]) => {
    const color = tone ? style[tone] : style.color;
    const paint: AvatarPaint = (ctx) => {
      pixelRect(ctx, style.light, 2, 3, 9, 1);
      pixelRect(ctx, style.light, 3, 5, 5, 1);
      pixelRect(ctx, style.dark, 5, 13, 9, 1);
    };
    // Keep overlapping crown surfaces above the scalp when their depths nearly match.
    return { x, y, z, w, h, d, color, paint, bias: y >= 4.6 ? 0.08 : 0 };
  });
}
