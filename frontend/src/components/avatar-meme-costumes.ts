import { memeBottoms } from "./avatar-meme-props";
import { memeHeads } from "./avatar-meme-heads";
import {
  type AvatarPaint,
  type AvatarPiece,
  pixelArt,
  pixelRect,
} from "./avatar-texture";

type CostumePart = { name: string; pieces: AvatarPiece[] };

function oval(
  ctx: CanvasRenderingContext2D,
  x: number,
  y: number,
  rx: number,
  ry: number,
  color: string,
) {
  ctx.fillStyle = color;
  ctx.beginPath();
  ctx.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2);
  ctx.fill();
}

function stroke(
  ctx: CanvasRenderingContext2D,
  points: readonly [number, number][],
  color: string,
  width: number,
) {
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.lineCap = ctx.lineJoin = "round";
  ctx.beginPath();
  ctx.moveTo(...points[0]);
  for (const point of points.slice(1)) ctx.lineTo(...point);
  ctx.stroke();
}

function fur(ctx: CanvasRenderingContext2D, color: string) {
  for (let y = 1; y < 15; y++) {
    for (let x = 1 + ((y * 3) % 4); x < 15; x += 4) {
      pixelRect(ctx, color, x, y, (x + y) % 3 === 0 ? 2 : 1, 0.45);
    }
  }
}

function hamsterFace(happy: boolean): AvatarPaint {
  return (ctx) => {
    fur(ctx, happy ? "#8d502438" : "#38425738");
    for (const x of [0.3, 0.7]) {
      if (happy) {
        stroke(
          ctx,
          [
            [x - 0.11, 0.42],
            [x - 0.06, 0.34],
            [x + 0.03, 0.33],
            [x + 0.1, 0.4],
          ],
          "#432b24",
          0.047,
        );
        oval(ctx, x, 0.58, 0.105, 0.054, "#c56e5c");
      } else {
        oval(ctx, x, 0.45, 0.126, 0.072, "#514f60");
        oval(ctx, x, 0.467, 0.108, 0.045, "#c9c7c4");
        oval(ctx, x + 0.018, 0.467, 0.053, 0.044, "#3d70a4");
        oval(ctx, x + 0.021, 0.468, 0.025, 0.039, "#15253d");
        oval(ctx, x + 0.035, 0.451, 0.012, 0.011, "#a4cde4");
        stroke(
          ctx,
          [
            [x - 0.11, 0.44],
            [x - 0.02, 0.417],
            [x + 0.11, 0.448],
          ],
          "#4b4655",
          0.033,
        );
        stroke(
          ctx,
          [
            [x - 0.1, 0.35],
            [x - 0.025, 0.329],
            [x + 0.085, 0.351],
          ],
          "#5c5261",
          0.031,
        );
      }
    }
    oval(ctx, 0.5, 0.634, 0.096, 0.062, happy ? "#67404a" : "#6e5e69");
    oval(ctx, 0.495, 0.611, 0.053, 0.016, "#b19597");
    for (const y of [0.67, 0.72, 0.77]) {
      stroke(
        ctx,
        [
          [0.39, 0.68],
          [0.22, y],
          [0.06, y - 0.025],
        ],
        "#56494a",
        0.009,
      );
      stroke(
        ctx,
        [
          [0.61, 0.68],
          [0.78, y],
          [0.94, y - 0.025],
        ],
        "#56494a",
        0.009,
      );
    }
    if (happy) {
      oval(ctx, 0.5, 0.79, 0.16, 0.15, "#4e2c31");
      pixelRect(ctx, "#fff3d6", 6.5, 10.9, 2.9, 1.15);
      pixelRect(ctx, "#a18172", 7.85, 10.9, 0.28, 1.2);
      oval(ctx, 0.5, 0.875, 0.085, 0.033, "#e6868a");
    } else {
      oval(ctx, 0.5, 0.792, 0.145, 0.069, "#b89c96");
      stroke(
        ctx,
        [
          [0.355, 0.797],
          [0.46, 0.786],
          [0.52, 0.8],
          [0.645, 0.786],
        ],
        "#604e58",
        0.024,
      );
      stroke(
        ctx,
        [
          [0.43, 0.827],
          [0.51, 0.835],
          [0.57, 0.825],
        ],
        "#e1c6b8",
        0.014,
      );
    }
  };
}

function hamster(happy: boolean): AvatarPiece[] {
  const coat = happy ? "#c98a4f" : "#777786";
  const cheek = happy ? "#ecc28a" : "#ababaf";
  const cream = happy ? "#f2d5a8" : "#c8c1b4";
  const ear = happy ? "#ad6957" : "#83616c";
  return [
    [
      -1.4,
      3.17,
      -0.9,
      2.8,
      2.04,
      1.99,
      coat,
      (ctx) => {
        oval(ctx, 0.5, 0.94, 0.64, 0.27, cheek);
        oval(ctx, 0.5, 0.98, 0.56, 0.17, cream);
        hamsterFace(happy)(ctx);
      },
      "head",
    ],
    ...[-1, 1].flatMap((side): AvatarPiece[] => [
      [
        side * 0.94 - 0.35,
        4.64,
        -0.34,
        0.7,
        0.75,
        0.68,
        coat,
        undefined,
        "ball",
      ],
      [
        side * 0.94 - 0.22,
        4.81,
        0.14,
        0.44,
        0.46,
        0.23,
        ear,
        undefined,
        "ball",
      ],
    ]),
  ];
}

const pigeonGaze: AvatarPaint = (ctx) => {
  for (const x of [0.23, 0.77]) {
    oval(ctx, x, 0.435, 0.15, 0.22, "#292f40");
    oval(ctx, x, 0.435, 0.127, 0.17, "#bbc5c9");
    oval(ctx, x + 0.018, 0.462, 0.069, 0.108, "#f49f47");
    oval(ctx, x + 0.032, 0.46, 0.035, 0.091, "#242632");
    oval(ctx, x + 0.044, 0.421, 0.011, 0.02, "#fce6bb");
    stroke(
      ctx,
      [
        [x - 0.115, 0.36],
        [x + 0.116, 0.414],
      ],
      "#384354",
      0.09,
    );
  }
  stroke(
    ctx,
    [
      [0.37, 0.392],
      [0.63, 0.392],
    ],
    "#292f40",
    0.053,
  );
  for (const y of [0.68, 0.78, 0.88])
    pixelRect(ctx, "#55667a", 2, y * 16, 3, 0.7);
};

const dinoGaze: AvatarPaint = (ctx) => {
  for (const x of [0.2, 0.8]) {
    oval(ctx, x, 0.45, 0.125, 0.17, "#d7bc63");
    oval(ctx, x, 0.45, 0.039, 0.106, "#27352c");
    oval(ctx, x + 0.025, 0.406, 0.018, 0.025, "#fff1be");
    stroke(
      ctx,
      [
        [x - 0.1, 0.295],
        [x + 0.115, 0.36],
      ],
      "#48633c",
      0.077,
    );
  }
  fur(ctx, "#3f673734");
};

const chickenSeal: AvatarPaint = (ctx) => {
  for (const x of [0, 6, 12]) pixelRect(ctx, "#f4e6cc", x, 0, 3, 16);
  oval(ctx, 0.5, 0.5, 0.27, 0.34, "#92373d");
  pixelArt(
    ctx,
    [
      "..111..",
      "..111..",
      "..1112.",
      ".111...",
      "1111...",
      "111....",
      ".1.....",
    ],
    ["#f5bb59", "#fff2cb"],
    5,
    4,
  );
};

const crtFace: AvatarPaint = (ctx) => {
  for (const y of [1, 3, 5, 7, 9, 11, 13, 15])
    pixelRect(ctx, "#a3d5b224", 0, y, 16, 0.45);
  pixelArt(
    ctx,
    [
      "1.......1",
      "11.....11",
      "111111111",
      "1..1.1..1",
      "1.......1",
      "1...1...1",
      ".1111111.",
    ],
    ["#9bf0a8"],
    4,
    3,
  );
  pixelArt(ctx, ["11.1.11", "1..1.1.", "11.1.11"], ["#e9ad7c"], 5, 12);
};

const fishEyes: AvatarPaint = (ctx) => {
  for (const [x, y] of [
    [0.26, 0.39],
    [0.72, 0.32],
  ]) {
    oval(ctx, x, y, 0.2, 0.31, "#365b76");
    oval(ctx, x, y, 0.174, 0.275, "#f3e9d7");
    oval(ctx, x + 0.057, y + 0.07, 0.07, 0.12, "#26394a");
    oval(ctx, x + 0.076, y + 0.018, 0.026, 0.05, "#fff7da");
  }
  for (const y of [11, 13, 15]) pixelRect(ctx, "#358b99", 2, y, 6, 0.65);
};

const cookerPanel: AvatarPaint = (ctx) => {
  pixelRect(ctx, "#444b58", 1, 2, 14, 12);
  pixelRect(ctx, "#253948", 3, 4, 10, 6);
  pixelArt(ctx, ["11.11", "1..1.", "11.11"], ["#83e6b8"], 5, 5);
  pixelRect(ctx, "#ea795f", 7, 12, 2, 1);
};

export const costumeHeads: readonly (CostumePart & { showFace?: boolean })[] = [
  {
    name: "Đầu hamster mặt lạnh",
    pieces: hamster(false),
  },
  {
    name: "Đầu hamster cười xỉu",
    pieces: hamster(true),
  },
  {
    name: "Đầu bồ câu đeo kính",
    pieces: [
      [-0.99, 3.44, -0.83, 1.98, 1.79, 1.72, "#758292", pigeonGaze, "head"],
      [-0.69, 3.11, -0.51, 1.38, 0.76, 1.25, "#547e7a", undefined, "ball"],
      [-0.52, 3.29, 0.26, 1.04, 0.21, 0.57, "#806780", undefined, "ball"],
      [-0.23, 4.045, 0.82, 0.46, 0.19, 0.38, "#d8b183", undefined, "ball"],
      [-0.18, 4.02, 1.2, 0.36, 0.13, 0.28, "#97745d", undefined, "ball"],
    ],
  },
  {
    name: "Đầu T-Rex",
    pieces: [
      [-1.17, 3.21, -0.92, 2.34, 1.9, 1.83, "#729a53", dinoGaze, "head"],
      ...[-0.55, 0, 0.55].map((x): AvatarPiece => [
        x - 0.26,
        4.74,
        -0.69,
        0.52,
        0.65,
        0.56,
        "#51753f",
        undefined,
        "tip",
        0,
        0.18,
      ]),
      [
        -0.76,
        3.87,
        0.5,
        1.52,
        0.54,
        1.19,
        "#80a354",
        (ctx) => {
          for (const x of [3, 11]) pixelRect(ctx, "#3c5339", x, 4, 2, 4);
        },
        "sleeve",
      ],
      [
        -0.69,
        3.58,
        0.53,
        1.38,
        0.31,
        1.15,
        "#583942",
        (ctx) => {
          pixelArt(
            ctx,
            ["1.1.1.1.1.1.1.", ".1.1.1.1.1.1.1"],
            ["#fff1bb"],
            1,
            3,
          );
          pixelRect(ctx, "#c06465", 4, 12, 8, 3);
        },
        "tube",
      ],
      [-0.69, 3.38, 0.45, 1.38, 0.21, 1.26, "#789744", undefined, "tube"],
    ],
  },
  {
    name: "Đội xô gà rán",
    pieces: [
      [-0.85, 3.39, -0.62, 1.7, 0.23, 1.36, "#efddc7", undefined, "tube"],
      [-1, 3.61, -0.75, 2, 1.29, 1.58, "#c75849", chickenSeal, "tube"],
      [-1.06, 4.87, -0.8, 2.12, 0.17, 1.69, "#f4e4cd", undefined, "tube"],
      [-0.81, 5.04, -0.36, 1.62, 0.09, 0.91, "#723a2f", undefined, "tube"],
      [
        -0.77,
        5.08,
        -0.45,
        0.62,
        0.43,
        0.56,
        "#c77a40",
        (ctx) => fur(ctx, "#864c344e"),
        "ball",
      ],
      [-0.53, 5.5, -0.29, 0.17, 0.22, 0.21, "#f0dcb6"],
      [
        -0.15,
        5.08,
        -0.1,
        0.65,
        0.35,
        0.52,
        "#d99249",
        (ctx) => fur(ctx, "#864c344e"),
        "ball",
      ],
      [0.4, 5.13, 0.03, 0.44, 0.16, 0.22, "#f6e5bf"],
    ],
  },
  {
    name: "Màn hình mèo mất sóng",
    pieces: [
      [-1.12, 3.42, -0.71, 2.24, 1.55, 1.47, "#65506c"],
      [-0.94, 3.61, 0.76, 1.84, 1.14, 0.14, "#31434a", crtFace],
      [-0.94, 4.94, -0.1, 0.5, 0.44, 0.59, "#765c7e"],
      [0.44, 4.94, -0.1, 0.5, 0.44, 0.59, "#765c7e"],
      [-0.84, 4.99, 0.49, 0.3, 0.25, 0.035, "#be8da6"],
      [0.54, 4.99, 0.49, 0.3, 0.25, 0.035, "#be8da6"],
      [0.67, 3.47, 0.77, 0.11, 0.08, 0.04, "#a3e4ad"],
    ],
  },
  {
    name: "Đầu cá ngơ ngác",
    pieces: [
      [-1.1, 3.35, -0.72, 2.35, 1.54, 1.44, "#5daeb7", fishEyes, "head"],
      [-0.81, 3.16, -0.46, 1.61, 0.44, 1.14, "#9bc6b0", undefined, "ball"],
      [-0.19, 4.81, -0.29, 0.88, 0.25, 0.53, "#e59565", undefined, "ball"],
      [0.28, 5.06, -0.19, 0.42, 0.17, 0.32, "#df7c5d", undefined, "ball"],
      [1.04, 3.85, -0.41, 0.81, 0.58, 0.39, "#e48b65", undefined, "ball"],
      [1.75, 3.79, -0.43, 0.25, 0.86, 0.43, "#ce735c", undefined, "ball"],
      [
        -0.29,
        3.65,
        0.68,
        0.68,
        0.32,
        0.33,
        "#d08381",
        (ctx) => oval(ctx, 0.5, 0.52, 0.35, 0.27, "#543e58"),
        "ball",
      ],
    ],
  },
  {
    name: "Đội nồi cơm điện",
    pieces: [
      [-1.09, 3.4, -0.71, 2.18, 1.44, 1.6, "#d9dfe2", undefined, "tube"],
      [-1.04, 3.36, -0.62, 2.08, 0.24, 1.47, "#657186", undefined, "tube"],
      [-1.18, 4.77, -0.77, 2.36, 0.28, 1.75, "#7c98a4", undefined, "tube"],
      [-0.56, 4.99, -0.25, 0.17, 0.36, 0.49, "#58677a"],
      [0.39, 4.99, -0.25, 0.17, 0.36, 0.49, "#58677a"],
      [-0.56, 5.3, -0.25, 1.12, 0.14, 0.49, "#7f9ba5"],
      [-0.66, 3.63, 0.89, 1.32, 0.92, 0.08, "#a3b2b8", cookerPanel],
    ],
  },
  ...memeHeads,
];

export const costumeBottoms: readonly CostumePart[] = [
  {
    name: "Bồn cầu di động",
    pieces: [
      // Tank, porcelain base, bowl rim, and the dark opening.
      [-1.26, 1.06, -1.7, 2.94, 1.84, 0.66, "#e2e9eb"],
      [-1.36, 2.89, -1.8, 3.14, 0.16, 0.86, "#f5f4e8"],
      [1.69, 2.58, -1.41, 0.12, 0.16, 0.3, "#a2b5c1"],
      [1.79, 2.62, -1.38, 0.12, 0.08, 0.37, "#c6dddf"],
      [-0.63, 0.05, -0.93, 1.26, 0.21, 1.72, "#d7e2e5", undefined, "tube"],
      [-0.5, 0.26, -0.9, 1, 0.57, 1.48, "#cbd9df", undefined, "tube"],
      [-0.91, 0.79, -0.98, 1.82, 0.32, 2.49, "#dee5e6", undefined, "tube"],
      [-1.17, 1.06, -1.04, 2.34, 0.29, 2.71, "#eaf0ea", undefined, "tube"],
      [-1.24, 1.31, -1.07, 2.48, 0.18, 2.8, "#f5f4ea", undefined, "tube"],
      [-1.04, 1.38, -0.86, 2.08, 0.12, 2.36, "#486674", undefined, "tube"],
    ],
  },
  {
    name: "Ghế nhựa đỏ",
    pieces: [
      [-1.09, 1.14, -0.89, 2.18, 0.3, 1.96, "#c84947"],
      [-1.12, 1.38, -0.91, 2.24, 0.1, 2.02, "#de6553"],
      [-1.04, 0.12, 0.67, 0.24, 1.03, 0.32, "#ad3d3f"],
      [0.8, 0.12, 0.67, 0.24, 1.03, 0.32, "#ad3d3f"],
      [-1.04, 0.12, -0.82, 0.24, 1.03, 0.32, "#a43b3d"],
      [0.8, 0.12, -0.82, 0.24, 1.03, 0.32, "#a43b3d"],
      [-0.85, 0.46, 0.75, 1.7, 0.14, 0.13, "#b64643"],
      [-0.84, 1.47, 0.4, 0.69, 0.48, 1, "#385c80", undefined, "head"],
      [0.15, 1.47, 0.41, 0.69, 0.48, 1, "#385c80", undefined, "head"],
      [-0.84, 0.81, 0.9, 0.67, 0.84, 0.55, "#385c80", undefined, "leg"],
      [0.15, 0.81, 0.9, 0.67, 0.84, 0.55, "#385c80", undefined, "leg"],
      [-0.87, 0.59, 1.1, 0.74, 0.32, 0.69, "#e6ded0", undefined, "cap"],
      [0.12, 0.59, 1.1, 0.74, 0.32, 0.69, "#e6ded0", undefined, "cap"],
    ],
  },
  ...memeBottoms,
];

export const gagAccessories: readonly CostumePart[] = [
  {
    name: "Bảng khám bệnh",
    pieces: [
      [0.98, 1.69, 0.61, 0.72, 0.83, 0.14, "#674d47"],
      [
        1.06,
        1.77,
        0.74,
        0.55,
        0.63,
        0.03,
        "#efe1bf",
        (ctx) => {
          for (const y of [5, 8, 11]) pixelRect(ctx, "#7b7681", 3, y, 10, 1);
        },
      ],
      [1.21, 2.35, 0.78, 0.28, 0.13, 0.06, "#879ba1"],
    ],
  },
  {
    name: "Ngỗng giật bánh mì",
    pieces: [
      [1.03, 2.87, -0.42, 1.1, 0.64, 1.04, "#e3e2d7", undefined, "ball"],
      [
        1.3,
        3.18,
        0.09,
        0.35,
        1.16,
        0.5,
        "#ebe8dc",
        undefined,
        "tube",
        0.06,
        -0.48,
      ],
      [
        1.08,
        3.99,
        0.38,
        0.74,
        0.6,
        0.81,
        "#f5eddb",
        (ctx) => oval(ctx, 0.32, 0.39, 0.07, 0.1, "#36303b"),
        "head",
      ],
      [1.04, 3.99, 1.02, 0.5, 0.2, 0.38, "#e89942", undefined, "ball"],
      [
        -0.03,
        3.81,
        1.14,
        1.52,
        0.19,
        0.24,
        "#c78a51",
        (ctx) => {
          for (const x of [2, 6, 10, 14])
            pixelRect(ctx, "#f1c58b", x, 2, 1, 11);
        },
        "ball",
      ],
      [1.14, 2.83, 0.08, 0.61, 0.15, 0.39, "#e89a45"],
    ],
  },
];
