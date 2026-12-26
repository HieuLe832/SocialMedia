import { type AvatarPaint, pixelArt, pixelRect } from "./avatar-texture";

const motifs = {
  sixSeven: [
    "..111..22222",
    ".11.......22",
    "11.......22.",
    "11111....22.",
    "11..11..22..",
    "11..11..22..",
    ".1111...22..",
  ],
  buttons: [
    "333333333333",
    "311113322223",
    "311113322223",
    "311113322223",
    "333333333333",
    "............",
    "..11....22..",
  ],
  cinema: [
    "113311331133",
    "331133113311",
    "............",
    "111111111111",
    "122222222221",
    "133333333331",
    "122222222221",
    "111111111111",
  ],
  bones: [
    ".........1..",
    "....1.1..11.",
    "111.1.1..111",
    "121111111111",
    "111.1.1..111",
    "....1.1..11.",
    ".........1..",
  ],
  offline: [
    "...111111...",
    "211......111",
    ".22.........",
    "..2211111...",
    "...22....1..",
    "....22......",
    ".....22.....",
    ".....122....",
    ".......22...",
  ],
  loading: [
    "111111111111",
    "1..........1",
    "1.22.......1",
    "1.22.......1",
    "1..........1",
    "111111111111",
  ],
  application: [
    "11111111",
    "1221...1",
    "12211111",
    "11111111",
    "1......1",
    "11111111",
    "1....111",
    "11111111",
    "1..22221",
    "11111111",
  ],
  chickenShop: [
    "1...1.111.111",
    "11.11.1...1..",
    "1.1.1.111.1..",
    "1...1.1...1..",
    "1...1.1...111",
    ".............",
    "2222222222222",
  ],
  muted: [
    "..111.2",
    "..1112.",
    "1.112.1",
    "1..2..1",
    ".12111.",
    ".2.1...",
    "2.111..",
  ],
  lightning: [
    "....11.",
    "...11..",
    "..11...",
    ".11111.",
    "...11..",
    "..11...",
    "..1....",
  ],
  strawberry: ["..22..", "222221", "111111", "131311", ".1111.", "..13.."],
  moon: [
    "..11...",
    ".11....",
    "11...2.",
    "11....2",
    "11.....",
    ".11111.",
    "..111..",
  ],
  planet: ["..111..", ".11111.", "2111212", "122211.", ".1111..", "...2..."],
  ghost: ["..111..", ".11111.", "1121211", "1111111", "1112111", "11.1.11"],
  cactus: [
    "..11...",
    "..11.11",
    "1.11.11",
    "111111.",
    ".111...",
    "..11...",
    ".2222..",
    ".2222..",
  ],
  wave: [
    "....11..",
    "...1111.",
    "..111.1.",
    ".111..1.",
    "111.22..",
    "2222..22",
  ],
  mountain: ["...22...", "..2222..", ".221122.", "11111111", "11111111"],
  heart: [".11.11.", "1111111", "1111111", ".11111.", "..111..", "...1..."],
  flower: ["..11..", ".1111.", "112211", "112211", ".1111.", "..11.."],
  circuit: [
    "11..222.",
    ".1...2..",
    ".11112..",
    "....12..",
    ".22211..",
    ".2...111",
  ],
  drumstick: [
    ".....111",
    "....1111",
    "...11111",
    "..21111.",
    ".22.11..",
    "22......",
    "22......",
  ],
  warning: [
    "...222...",
    "..2.1.2..",
    ".2..1..2.",
    "2...1...2",
    "2.......2",
    "2...1...2",
    ".2222222.",
  ],
  shrug: [
    "..1111..",
    ".11..11.",
    ".....11.",
    "....11..",
    "...11...",
    "........",
    "...11...",
  ],
  key: [".111...", "11.11..", "11.11..", ".111111", "....1.1"],
};

type ShirtPattern =
  | "graphic"
  | "stripe"
  | "checker"
  | "hoodie"
  | "work"
  | "varsity"
  | "sailor"
  | "jersey"
  | "raincoat"
  | "bib"
  | "knit"
  | "armor"
  | "flannel"
  | "blazer"
  | "lab"
  | "polo"
  | "strong"
  | "belly";
type Shirt = {
  name: string;
  pattern: ShirtPattern;
  base: string;
  trim: string;
  accent: string;
  motif?: keyof typeof motifs;
};

export const texturedShirts: readonly Shirt[] = [
  {
    name: "Áo tia chớp",
    pattern: "graphic",
    base: "#323955",
    trim: "#ffd35e",
    accent: "#f58a52",
    motif: "lightning",
  },
  {
    name: "Áo dâu sữa",
    pattern: "graphic",
    base: "#f8c5cc",
    trim: "#db5069",
    accent: "#579b69",
    motif: "strawberry",
  },
  {
    name: "Áo trăng non",
    pattern: "graphic",
    base: "#414373",
    trim: "#fce5a6",
    accent: "#ada9ea",
    motif: "moon",
  },
  {
    name: "Áo sao Thổ",
    pattern: "graphic",
    base: "#426a8e",
    trim: "#ffcb81",
    accent: "#fff3c7",
    motif: "planet",
  },
  {
    name: "Áo ma nhỏ",
    pattern: "graphic",
    base: "#2b5c55",
    trim: "#ecf5de",
    accent: "#526862",
    motif: "ghost",
  },
  {
    name: "Áo xương rồng",
    pattern: "graphic",
    base: "#f1c698",
    trim: "#489268",
    accent: "#b66751",
    motif: "cactus",
  },
  {
    name: "Áo sọc thủy triều",
    pattern: "stripe",
    base: "#e8f1ef",
    trim: "#3a7f9e",
    accent: "#22546c",
  },
  {
    name: "Áo sọc kem đào",
    pattern: "stripe",
    base: "#f7dfc1",
    trim: "#d9796f",
    accent: "#9f5255",
  },
  {
    name: "Áo caro xanh kẹo",
    pattern: "checker",
    base: "#d0f1de",
    trim: "#53a99d",
    accent: "#24535a",
  },
  {
    name: "Áo caro tím",
    pattern: "checker",
    base: "#d5b6f1",
    trim: "#9168ba",
    accent: "#5a4081",
  },
  {
    name: "Hoodie núi sương",
    pattern: "hoodie",
    base: "#73928c",
    trim: "#4c6d6c",
    accent: "#eef4de",
    motif: "mountain",
  },
  {
    name: "Hoodie tim hồng",
    pattern: "hoodie",
    base: "#d57d9d",
    trim: "#ac527a",
    accent: "#ffe0e5",
    motif: "heart",
  },
  {
    name: "Áo khoác denim",
    pattern: "work",
    base: "#466f9b",
    trim: "#8cacc8",
    accent: "#e6cf9a",
  },
  {
    name: "Áo khoác thợ máy",
    pattern: "work",
    base: "#776f55",
    trim: "#a59a75",
    accent: "#efd9a4",
  },
  {
    name: "Áo khoác bóng chày đỏ",
    pattern: "varsity",
    base: "#a94757",
    trim: "#f5dfc0",
    accent: "#71334b",
  },
  {
    name: "Áo khoác bóng chày xanh",
    pattern: "varsity",
    base: "#416096",
    trim: "#e1ebea",
    accent: "#314c71",
  },
  {
    name: "Áo thủy thủ",
    pattern: "sailor",
    base: "#edf0e7",
    trim: "#38527b",
    accent: "#da6b67",
  },
  {
    name: "Áo bóng rổ số 8",
    pattern: "jersey",
    base: "#6c56a2",
    trim: "#f2c866",
    accent: "#fff2be",
  },
  {
    name: "Áo mưa vàng",
    pattern: "raincoat",
    base: "#eebc48",
    trim: "#ae793f",
    accent: "#fff1a1",
  },
  {
    name: "Yếm làm vườn",
    pattern: "bib",
    base: "#cf9b74",
    trim: "#638b65",
    accent: "#f8db9c",
    motif: "flower",
  },
  {
    name: "Áo len bông tuyết",
    pattern: "knit",
    base: "#426e92",
    trim: "#b1cfd4",
    accent: "#f2f2e4",
  },
  {
    name: "Giáp mạch điện",
    pattern: "armor",
    base: "#3c5267",
    trim: "#59768d",
    accent: "#6ee3b9",
    motif: "circuit",
  },
  {
    name: "Áo flannel đỏ rượu",
    pattern: "flannel",
    base: "#a4515a",
    trim: "#682f4a",
    accent: "#eda482",
  },
  {
    name: "Blazer khóa vàng",
    pattern: "blazer",
    base: "#3b5149",
    trim: "#254641",
    accent: "#e6be68",
    motif: "key",
  },
  {
    name: "Bộ lông hamster xám",
    pattern: "belly",
    base: "#777786",
    trim: "#c5b9aa",
    accent: "#a29387",
  },
  {
    name: "Bộ lông hamster vàng",
    pattern: "belly",
    base: "#c98a4f",
    trim: "#eed1a3",
    accent: "#cfac7b",
  },
  {
    name: "Áo blouse trực đêm",
    pattern: "lab",
    base: "#e9e7d9",
    trim: "#a5bac1",
    accent: "#688389",
  },
  {
    name: "Đồng phục ca gà rán",
    pattern: "graphic",
    base: "#a84947",
    trim: "#f7c872",
    accent: "#fff0cf",
    motif: "drumstick",
  },
  {
    name: "Áo bụng T-Rex",
    pattern: "belly",
    base: "#729a53",
    trim: "#ceca7b",
    accent: "#92a455",
  },
  {
    name: "Áo mạng lag",
    pattern: "graphic",
    base: "#384657",
    trim: "#f67767",
    accent: "#f6d580",
    motif: "warning",
  },
  {
    name: "Áo dấu hỏi",
    pattern: "graphic",
    base: "#62539a",
    trim: "#f9e3bc",
    accent: "#e3b59b",
    motif: "shrug",
  },
  {
    name: "Polo thu ngân",
    pattern: "polo",
    base: "#16796d",
    trim: "#154947",
    accent: "#ffcf52",
  },
  {
    name: "Hoodie tắt mic",
    pattern: "hoodie",
    base: "#374458",
    trim: "#222d41",
    accent: "#e9e8e3",
    motif: "muted",
  },
  {
    name: "Bụng hamster giấy",
    pattern: "belly",
    base: "#faf8ed",
    trim: "#fffefa",
    accent: "#e8b7b1",
  },
  {
    name: "Áo sáu bảy",
    pattern: "graphic",
    base: "#27386b",
    trim: "#ffc640",
    accent: "#62dffa",
    motif: "sixSeven",
  },
  {
    name: "Áo hai nút khó chọn",
    pattern: "graphic",
    base: "#575275",
    trim: "#de413e",
    accent: "#4589ec",
    motif: "buttons",
  },
  {
    name: "Cơ bụng vẽ tay",
    pattern: "strong",
    base: "#dea679",
    trim: "#8f533e",
    accent: "#f9c993",
  },
  {
    name: "Áo điện ảnh tuyệt đối",
    pattern: "graphic",
    base: "#28262b",
    trim: "#99999e",
    accent: "#36343b",
    motif: "cinema",
  },
  {
    name: "Áo cá hết thịt",
    pattern: "graphic",
    base: "#374745",
    trim: "#f3f1db",
    accent: "#dc6a51",
    motif: "bones",
  },
  {
    name: "Áo mất Wi-Fi",
    pattern: "graphic",
    base: "#352c42",
    trim: "#e8dbfc",
    accent: "#f65c62",
    motif: "offline",
  },
  {
    name: "Áo tải mãi không xong",
    pattern: "graphic",
    base: "#25333e",
    trim: "#d5e5dd",
    accent: "#6ae9a2",
    motif: "loading",
  },
  {
    name: "Áo đơn xin việc",
    pattern: "graphic",
    base: "#54708d",
    trim: "#fff6e5",
    accent: "#d95f5b",
    motif: "application",
  },
  {
    name: "Áo tiệm gà MFC",
    pattern: "graphic",
    base: "#b13130",
    trim: "#fff1ce",
    accent: "#ffb536",
    motif: "chickenShop",
  },
];

export function shirtTexture(
  shirt: Shirt,
  surface: "front" | "sleeve" | "back",
): AvatarPaint {
  return (ctx) => {
    const { base, trim, accent, pattern, motif } = shirt;
    const fill = (color: string, x: number, y: number, w: number, h: number) =>
      pixelRect(ctx, color, x, y, w, h);
    const art = (
      rows: readonly string[],
      x: number,
      y: number,
      colors = [accent, trim],
    ) => pixelArt(ctx, rows, colors, x, y);

    fill("#00000014", 0, 15, 16, 1);
    if (pattern === "stripe") {
      for (const y of [2, 6, 10, 14]) fill(trim, 0, y, 16, 2);
    }
    if (pattern === "checker") {
      for (let y = 0; y < 16; y += 4) {
        for (let x = y % 8; x < 16; x += 8) fill(trim, x, y, 4, 4);
      }
    }
    if (pattern === "flannel") {
      for (const stripe of [3, 10]) {
        fill(trim, stripe, 0, 3, 16);
        fill(trim, 0, stripe, 16, 3);
        fill(accent + "80", stripe + 1, 0, 1, 16);
        fill(accent + "80", 0, stripe + 1, 16, 1);
      }
    }
    if (pattern === "knit") {
      for (const y of [3, 12]) {
        art(["1.1.1.1.1.1.1.1.", ".1.1.1.1.1.1.1.1"], 0, y);
      }
    }
    if (surface === "sleeve") {
      fill(pattern === "varsity" ? accent : trim, 0, 13, 16, 2);
      return;
    }
    fill(pattern === "graphic" ? "#00000024" : trim, 5, 0, 6, 2);
    if (surface === "back") {
      if (pattern === "graphic" && motif) {
        const mark = motifs[motif];
        art(mark, Math.floor((16 - mark[0].length) / 2), 4, [
          trim,
          accent,
          "#fff2dc",
        ]);
      } else {
        fill("#00000020", 2, 4, 12, 1);
      }
      return;
    }

    switch (pattern) {
      case "polo":
        art(["22......22", "222....222", ".222..222.", "..22..22.."], 3, 0);
        fill(trim, 7, 2, 2, 5);
        for (const y of [3, 5]) fill(accent, 7, y, 1, 1);
        ctx.save();
        ctx.translate(0.61, 0.39);
        ctx.rotate(-0.14);
        fill("#fff4d6", 0, 0, 6, 4);
        fill(accent, 0, 0, 6, 1);
        fill(trim, 1, 2, 4, 1);
        ctx.restore();
        fill(trim, 0, 13, 16, 3);
        fill(accent, 0, 13, 16, 0.6);
        break;
      case "strong":
        art(
          [
            ".11111..11111.",
            "1.....22.....1",
            "......22......",
            ".222222222222.",
          ],
          1,
          3,
        );
        for (const y of [8, 11, 14]) {
          fill(trim, 4, y, 8, 0.65);
          fill(accent, 5, y + 0.7, 6, 0.55);
        }
        fill(trim, 7.65, 6, 0.7, 8);
        break;
      case "lab":
        art(
          [
            "...2222...",
            "..222222..",
            ".12..21...",
            ".112211...",
            "..1111....",
          ],
          3,
          0,
        );
        fill(accent, 7, 4, 2, 12);
        fill(trim, 1, 8, 5, 1);
        fill(trim, 10, 7, 5, 6);
        fill(base, 11, 8, 3, 4);
        fill("#a76167", 12, 9, 1, 2);
        fill("#a76167", 11, 10, 3, 1);
        break;
      case "belly":
        art(
          [
            "....1111....",
            "..11111111..",
            ".1111111111.",
            ".1111111111.",
            "111111111111",
            "111111111111",
            "111111111111",
            "111111111111",
            ".1111111111.",
            ".1111111111.",
            "..11111111..",
          ],
          2,
          4,
          [trim],
        );
        for (const y of [7, 10, 13]) fill(accent, 5, y, 6, 0.55);
        break;
      case "graphic":
        if (motif) {
          const mark = motifs[motif];
          art(mark, Math.floor((16 - mark[0].length) / 2), 4, [
            trim,
            accent,
            "#fff2dc",
          ]);
        }
        break;
      case "stripe":
      case "checker":
        fill(accent, 10, 5, 4, 4);
        fill(trim, 11, 6, 2, 1);
        break;
      case "hoodie":
        fill(trim, 3, 11, 10, 3);
        fill("#00000020", 4, 13, 8, 1);
        for (const x of [4, 11]) {
          fill(accent, x, 2, 1, 4);
          fill(trim, x, 6, 1, 1);
        }
        if (motif === "muted") art(motifs.muted, 4.5, 4, [accent, "#ff6968"]);
        else if (motif) art(motifs[motif], 4, 5);
        break;
      case "work":
      case "flannel":
        fill(trim, 7, 1, 2, 15);
        for (const x of [2, 10]) {
          fill(trim, x, 5, 4, 4);
          fill(base, x, 6, 4, 2);
          fill(accent, x + 1, 8, 2, 1);
        }
        for (const y of [5, 9, 13]) fill(accent, 7, y, 1, 1);
        break;
      case "varsity":
        fill(accent, 0, 13, 16, 2);
        fill(trim, 7, 2, 1, 13);
        art(["111", "1.1", "111", "1.1"], 10, 4, [trim]);
        for (const x of [2, 11]) fill(trim, x, 10, 3, 1);
        break;
      case "sailor":
        art(
          [
            "1111111111",
            "111....111",
            ".111..111.",
            "..111111..",
            "....22....",
            "...2222...",
          ],
          3,
          0,
          [trim, accent],
        );
        fill(trim, 0, 12, 16, 1);
        fill(trim, 0, 14, 16, 1);
        break;
      case "jersey":
        for (const x of [0, 14]) fill(trim, x, 2, 2, 14);
        art(
          [".111.", "11.11", "11.11", ".111.", "11.11", "11.11", ".111."],
          5,
          5,
        );
        break;
      case "raincoat":
        fill(trim, 7, 1, 2, 15);
        fill(accent, 7, 4, 2, 2);
        for (const x of [2, 10]) {
          fill(trim, x, 10, 4, 4);
          fill(accent, x, 10, 4, 1);
        }
        break;
      case "bib":
        fill(trim, 0, 8, 16, 8);
        fill(trim, 2, 0, 2, 8);
        fill(trim, 12, 0, 2, 8);
        fill(trim, 4, 4, 8, 4);
        fill(accent, 2, 7, 2, 1);
        fill(accent, 12, 7, 2, 1);
        if (motif) art(motifs[motif], 5, 8, [accent, "#e8855c"]);
        break;
      case "knit":
        art(
          [
            "...1...",
            "1..1..1",
            ".1.1.1.",
            "..111..",
            ".1.1.1.",
            "1..1..1",
            "...1...",
          ],
          4,
          5,
        );
        break;
      case "armor":
        fill(trim, 1, 3, 14, 10);
        fill(base, 3, 4, 10, 8);
        if (motif) art(motifs[motif], 4, 5, [accent, "#b5f1d8"]);
        fill(accent, 2, 12, 12, 1);
        break;
      case "blazer":
        art(
          ["11111111", "111..111", ".11..11.", "..1111..", "...11..."],
          4,
          0,
          [trim],
        );
        fill(trim, 7, 5, 1, 11);
        for (const y of [8, 11, 14]) fill(accent, 8, y, 1, 1);
        if (motif) art(motifs[motif], 9, 5);
        break;
    }
  };
}

type Pants = {
  name: string;
  pattern:
    | "denim"
    | "cargo"
    | "track"
    | "patch"
    | "plaid"
    | "utility"
    | "wave"
    | "snow";
  base: string;
  trim: string;
  shoe: string;
  sole: string;
  shorts?: boolean;
};

export const texturedPants: readonly Pants[] = [
  {
    name: "Jean bạc màu",
    pattern: "denim",
    base: "#759bbb",
    trim: "#c1d3d8",
    shoe: "#f1eee0",
    sole: "#6f8494",
  },
  {
    name: "Jean chàm đậm",
    pattern: "denim",
    base: "#3b5275",
    trim: "#92aaba",
    shoe: "#dfdad3",
    sole: "#374356",
  },
  {
    name: "Quần túi hộp ô liu",
    pattern: "cargo",
    base: "#738166",
    trim: "#a3ad80",
    shoe: "#595744",
    sole: "#d6c99f",
  },
  {
    name: "Quần túi hộp đất cát",
    pattern: "cargo",
    base: "#b49774",
    trim: "#dec6a0",
    shoe: "#805b50",
    sole: "#d2be98",
  },
  {
    name: "Quần thể thao đỏ",
    pattern: "track",
    base: "#a84c63",
    trim: "#f3d4bc",
    shoe: "#f5e1da",
    sole: "#773949",
  },
  {
    name: "Quần thể thao xanh đêm",
    pattern: "track",
    base: "#384e7c",
    trim: "#8ed9db",
    shoe: "#68b3b6",
    sole: "#d3e8de",
  },
  {
    name: "Short vá cầu vồng",
    pattern: "patch",
    base: "#a47cbd",
    trim: "#fac874",
    shoe: "#ed93ab",
    sole: "#ffdfaa",
    shorts: true,
  },
  {
    name: "Jean vá miếng",
    pattern: "patch",
    base: "#547896",
    trim: "#e4a382",
    shoe: "#b87363",
    sole: "#e5c4a4",
  },
  {
    name: "Quần caro than",
    pattern: "plaid",
    base: "#5a536b",
    trim: "#90869e",
    shoe: "#3a324d",
    sole: "#bbafc8",
  },
  {
    name: "Quần caro kẹo hồng",
    pattern: "plaid",
    base: "#df99b2",
    trim: "#a65a84",
    shoe: "#f3c8be",
    sole: "#a45b7e",
  },
  {
    name: "Quần thợ máy",
    pattern: "utility",
    base: "#76737c",
    trim: "#e6ba72",
    shoe: "#46505e",
    sole: "#e5b36b",
  },
  {
    name: "Quần phản quang",
    pattern: "utility",
    base: "#4f665f",
    trim: "#d5e684",
    shoe: "#4a5556",
    sole: "#98ae64",
  },
  {
    name: "Short lướt sóng",
    pattern: "wave",
    base: "#3f82a3",
    trim: "#ace2d2",
    shoe: "#de8b77",
    sole: "#f6d7a3",
    shorts: true,
  },
  {
    name: "Short hoàng hôn",
    pattern: "wave",
    base: "#a75b91",
    trim: "#fbad79",
    shoe: "#6f4a83",
    sole: "#f5c5a3",
    shorts: true,
  },
  {
    name: "Quần đi tuyết",
    pattern: "snow",
    base: "#78a7c6",
    trim: "#dfecf2",
    shoe: "#51728e",
    sole: "#e9eef0",
  },
  {
    name: "Quần dã ngoại mùa đông",
    pattern: "snow",
    base: "#526778",
    trim: "#a4cbb6",
    shoe: "#788775",
    sole: "#d9dcca",
  },
];

export function pantsTexture(pants: Pants, right: boolean): AvatarPaint {
  return (ctx) => {
    const { trim, pattern, shorts } = pants;
    const outer = right ? 14 : 1;
    const fill = (color: string, x: number, y: number, w: number, h: number) =>
      pixelRect(ctx, color, x, y, w, h);

    fill("#00000024", 0, 0, 16, 2);
    fill(shorts ? trim : "#00000024", 0, 14, 16, 2);
    switch (pattern) {
      case "denim":
        fill(trim, outer, 1, 1, 13);
        pixelArt(ctx, ["1111", "1..1", ".11."], [trim], right ? 9 : 3, 3);
        for (const y of [8, 10, 12]) fill("#ffffff35", 4, y, 8, 1);
        break;
      case "cargo":
        fill("#00000030", 3, 5, 10, 7);
        fill(trim, 3, 5, 10, 2);
        fill(trim, 6, 10, 4, 1);
        break;
      case "track":
        fill(trim, right ? 12 : 1, 2, 3, 13);
        fill("#ffffff80", right ? 12 : 3, 2, 1, 13);
        break;
      case "patch":
        pixelArt(
          ctx,
          ["111111", "122221", "123221", "122231", "111111"],
          [trim, "#ead3a6", "#c16fa0"],
          right ? 7 : 3,
          right ? 7 : 4,
        );
        break;
      case "plaid":
        for (const stripe of [3, 10]) {
          fill(trim, stripe, 0, 2, 16);
          fill(trim, 0, stripe, 16, 2);
        }
        break;
      case "utility":
        fill(trim, 0, 10, 16, 2);
        fill("#ffffff60", 0, 11, 16, 1);
        fill("#00000030", 3, 3, 10, 4);
        break;
      case "wave":
        pixelArt(ctx, motifs.wave, [trim, "#fff3ca"], right ? 5 : 3, 6);
        break;
      case "snow":
        fill(trim, outer, 2, 1, 13);
        pixelArt(ctx, ["1.1.1.1", ".1.1.1.", "1.1.1.1"], [trim], 4, 6);
        break;
    }
  };
}

export function shoeTexture(pants: Pants): AvatarPaint {
  return (ctx) => {
    pixelRect(ctx, pants.sole, 0, 10, 16, 6);
    pixelRect(ctx, "#ffffff80", 0, 10, 16, 1);
    for (const y of [3, 6]) pixelRect(ctx, "#f6eee1", 5, y, 6, 1);
  };
}
