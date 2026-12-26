import { illustration } from "./avatar-expressions";
import type { AvatarPiece } from "./avatar-texture";

const steel = "#96a4ae";
const red = "#e04440";
const tire = "#303440";
const white = "#fff4e3";
const gold = "#ffb93c";

function cart(): AvatarPiece[] {
  const pieces: AvatarPiece[] = [
    [-1.22, 0.57, -0.96, 2.44, 0.12, 2.32, steel],
    [-1.28, 1.53, 1.27, 2.56, 0.12, 0.13, red],
    [-1.28, 1.53, -0.96, 2.56, 0.12, 0.13, steel],
    [-1.36, 1.92, -1.18, 2.72, 0.16, 0.17, red],
    [-0.92, 0.69, -0.51, 1.84, 0.78, 1.1, "#3d5879"],
    [-0.87, 0.69, 0.55, 0.72, 0.32, 0.61, white],
    [0.15, 0.69, 0.55, 0.72, 0.32, 0.61, white],
  ];
  for (const x of [-1.24, 1.14]) {
    pieces.push(
      [x, 1.53, -1.05, 0.1, 0.12, 2.45, steel],
      [x, 0.64, -1.05, 0.1, 1.32, 0.14, steel],
      [x, 1.08, -0.98, 0.1, 0.07, 2.31, steel],
    );
    for (let i = 0; i < 7; i++)
      pieces.push([x, 0.65, -0.83 + i * 0.35, 0.08, 0.91, 0.07, steel]);
  }
  for (let i = 0; i < 9; i++)
    pieces.push([-1.24 + i * 0.3, 0.65, 1.29, 0.08, 0.91, 0.07, steel]);
  pieces.push([-1.25, 1.06, 1.31, 2.5, 0.08, 0.08, steel]);
  for (const x of [-1.08, 0.81]) {
    for (const z of [-0.85, 0.95]) {
      pieces.push([x, 0.33, z, 0.25, 0.25, 0.26, steel]);
      if (x > 0 && z > 0)
        pieces.push([x - 0.03, 0.09, z, 0.58, 0.25, 0.27, tire]);
      else pieces.push([x, 0.06, z - 0.05, 0.25, 0.38, 0.38, tire]);
    }
  }
  return pieces;
}

function sneakers(): AvatarPiece[] {
  const shoes: AvatarPiece[] = [];
  for (const x of [-1.21, 0.06]) {
    shoes.push(
      [x + 0.26, 0.6, -0.47, 0.64, 0.92, 0.92, "#699abb", undefined, "leg"],
      [x, 0.08, -0.72, 1.15, 0.24, 2.14, white, undefined, "leg"],
      [
        x,
        0.31,
        -0.72,
        1.15,
        0.41,
        2.14,
        "#2859b8",
        illustration(({ line }) => {
          line("M16 62 H84 M25 30 H75", 8, white);
        }),
        "sleeve",
      ],
      [x + 0.05, 0.7, -0.64, 1.05, 0.26, 1.26, "#457be1", undefined, "cap"],
      [x + 0.24, 0.74, 0.59, 0.67, 0.11, 0.4, "#8db5fc"],
    );
  }
  return shoes;
}

const flames = illustration(({ fill }) => {
  fill(
    "M0 100 L0 52 Q8 55 12 72 Q10 45 27 6 Q28 40 41 57 L52 22 Q65 34 66 65 Q79 42 79 2 Q105 41 100 100Z",
    "#ff7b23",
  );
  fill(
    "M9 100 Q28 78 24 55 L45 85 L54 53 Q71 72 68 90 L87 48 L95 100Z",
    "#ffe071",
  );
});

const ramen = illustration(({ fill, line, oval }) => {
  fill("M0 10 H100 V80 H0Z", "#bc3d36");
  oval(50, 47, 28, 30, white);
  fill("M28 45 H72 Q66 76 50 75 Q34 76 28 45", "#c74e35");
  line(
    "M33 53 H67 M41 26 Q36 32 42 39 M52 25 Q46 31 51 38 M61 26 Q57 30 62 39",
    3,
    gold,
  );
});

export const memeBottoms = [
  { name: "Xe đẩy lệch bánh", pieces: cart() },
  { name: "Giày cá mập quá khổ", pieces: sneakers() },
  {
    name: "Vẫn ổn giữa biển lửa",
    pieces: [
      [-0.87, 0.22, -0.59, 1.74, 1.22, 1.1, "#59473d"],
      [-1.46, 0.1, -0.96, 2.92, 0.24, 1.99, "#773628"],
      [-1.39, 0.31, 0.72, 2.78, 0.98, 0.27, "#bd3326", flames],
      [-1.46, 0.31, -0.87, 0.58, 1.54, 1.57, "#d34224", flames],
      [0.88, 0.31, -0.87, 0.58, 1.54, 1.57, "#d34224", flames],
      [-1.13, 0.32, -0.9, 0.32, 1.84, 0.36, gold],
      [1.03, 0.32, -0.9, 0.32, 1.94, 0.36, gold],
    ],
  },
  {
    name: "Ghế xoay tăng ca",
    pieces: [
      [-1.06, 1.41, -0.94, 2.12, 2.41, 0.4, tire],
      [-1.14, 1.38, -0.91, 0.21, 2.28, 0.43, red],
      [0.93, 1.38, -0.91, 0.21, 2.28, 0.43, red],
      [-1.13, 1.05, -0.92, 2.26, 0.39, 1.99, tire],
      [-1.17, 1.09, 1.04, 2.34, 0.18, 0.09, red],
      [-0.15, 0.27, -0.15, 0.3, 0.8, 0.3, steel],
      [-1.03, 0.18, -0.17, 2.06, 0.15, 0.34, tire],
      [-0.16, 0.18, -0.92, 0.32, 0.15, 1.84, tire],
      ...[-0.89, 0.12].flatMap((x): AvatarPiece[] => [
        [x, 1.33, 0.41, 0.77, 0.47, 1.16, "#435578", undefined, "head"],
        [x, 0.65, 1.13, 0.77, 0.85, 0.48, "#435578", undefined, "leg"],
        [x, 0.42, 1.15, 0.77, 0.33, 0.7, white, undefined, "cap"],
        [x < 0 ? -1 : 0.73, 0.02, -0.17, 0.27, 0.21, 0.34, "#262636"],
      ]),
    ],
  },
  {
    name: "Mì ly khổng lồ",
    pieces: [
      [-0.94, 0.08, -0.74, 1.88, 0.25, 1.54, white, undefined, "tube"],
      [-1.09, 0.31, -0.86, 2.18, 1.09, 1.86, white, ramen, "tube"],
      [-1.23, 1.37, -0.98, 2.46, 0.17, 2.11, white, undefined, "tube"],
      [-1.12, 1.53, 0.63, 2.24, 0.07, 0.36, gold],
      [0.69, 1.57, 0.76, 0.09, 0.65, 0.1, "#995635"],
      [0.88, 1.57, 0.76, 0.09, 0.81, 0.1, "#995635"],
    ],
  },
] satisfies { name: string; pieces: AvatarPiece[] }[];

const candy = illustration(({ line, oval }) => {
  oval(50, 50, 49, 49, white);
  const spiral =
    "M48 48 C67 37 68 65 49 68 C16 72 11 23 46 15 C72 9 94 24 96 51";
  line(spiral, 10, "#ee5667");
  line("M42 45 Q32 60 49 61 C78 59 74 25 50 26 Q18 27 8 50", 8, "#37b1c2");
  line("M77 53 Q67 93 26 71 M85 51 Q82 88 48 94", 7, gold);
});

const bouquet = illustration(({ oval, line }) => {
  for (const [x, y, color] of [
    [21, 35, "#de4642"],
    [45, 17, "#f8a93c"],
    [78, 29, "#ed719e"],
    [40, 49, "#af69bf"],
    [68, 51, "#e44c4b"],
  ] as const) {
    line(`M${x} ${y} L50 92`, 4, "#498156");
    for (let i = 0; i < 6; i++)
      oval(
        x + 10 * Math.cos((i * Math.PI) / 3),
        y + 10 * Math.sin((i * Math.PI) / 3),
        7,
        8,
        color,
      );
    oval(x, y, 6, 6, "#ffd764");
  }
  line("M35 77 L65 75", 7, "#c63548");
});

const application = illustration(({ fill, line, oval }) => {
  fill("M8 8 H92 V20 H8Z", "#455376");
  oval(22, 34, 8, 9, steel);
  fill("M11 55 Q20 28 34 55", steel);
  line("M41 31 H85 M41 41 H75 M41 52 H85 M11 65 H88 M11 74 H80", 3, "#475573");
  line("M51 90 Q55 78 60 88 L69 83 L71 89 L88 85", 3, "#e34c4b");
});

export const memeProps = [
  {
    name: "Kẹo mút cầu vồng",
    pieces: [
      [1.35, 1.69, 0.49, 0.1, 1.54, 0.1, white],
      [0.88, 2.57, 0.6, 1.1, 1.1, 0.17, "#ffcca7", candy, "ball"],
    ],
  },
  {
    name: "Bó hoa xin lỗi",
    pieces: [
      [1.21, 1.63, 0.56, 0.18, 0.72, 0.16, "#427957"],
      [0.66, 2.01, 0.69, 1.31, 1.24, 0.17, "#ecd1ab", bouquet],
    ],
  },
  {
    name: "Đơn xin việc khẩn",
    pieces: [[0.79, 1.71, 0.67, 1.17, 1.46, 0.08, white, application]],
  },
  {
    name: "Mic đang bật",
    pieces: [
      [-1.53, 1.64, 0.58, 0.19, 1.21, 0.22, tire],
      [
        -1.73,
        2.44,
        0.56,
        0.62,
        0.54,
        0.5,
        red,
        illustration(({ oval }) => oval(50, 50, 26, 30, white)),
      ],
      [
        -1.65,
        2.96,
        0.57,
        0.46,
        0.45,
        0.45,
        tire,
        illustration(({ line }) =>
          line("M20 12 V88 M50 12 V88 M80 12 V88", 6, steel),
        ),
      ],
    ],
  },
] satisfies { name: string; pieces: AvatarPiece[] }[];

export const memeHats = [
  {
    name: "Mũ chong chóng",
    pieces: [
      [-0.91, 0, -0.61, 1.82, 0.17, 1.39, "#4892c7", undefined, "tube"],
      [-0.71, 0.16, -0.51, 0.71, 0.32, 1.08, red],
      [0, 0.16, -0.51, 0.71, 0.32, 1.08, gold],
      [-0.07, 0.46, -0.05, 0.14, 0.27, 0.14, tire],
      [-0.84, 0.72, -0.12, 0.86, 0.09, 0.25, "#65bb7a"],
      [0, 0.72, -0.12, 0.84, 0.09, 0.25, red],
    ],
  },
  {
    name: "Cọc tiêu giao thông",
    pieces: [
      [-0.92, 0, -0.75, 1.84, 0.1, 1.5, tire],
      ...[1.21, 1.04, 0.85, 0.65, 0.44].map((w, i): AvatarPiece => [
        -w / 2,
        0.1 + i * 0.21,
        -w / 2,
        w,
        0.21,
        w,
        i % 2 ? white : "#f5722c",
        undefined,
        "tube",
      ]),
    ],
  },
  {
    name: "Vương miện bồn cầu",
    pieces: [
      [-0.96, 0, -0.74, 1.92, 0.18, 0.24, white],
      [-0.96, 0, 0.54, 1.92, 0.18, 0.26, white],
      [-0.96, 0, -0.5, 0.24, 0.18, 1.04, white],
      [0.72, 0, -0.5, 0.24, 0.18, 1.04, white],
      [
        -0.75,
        0.18,
        -0.75,
        1.5,
        0.83,
        0.14,
        "#dfe4ea",
        illustration(({ oval }) => oval(50, 51, 39, 39, "#f9f7ef")),
      ],
      [-0.6, 1, -0.75, 1.2, 0.13, 0.14, "#dfe4ea"],
    ],
  },
] satisfies { name: string; pieces: AvatarPiece[] }[];

export const balanceHands: AvatarPiece[] = [-1, 1].flatMap(
  (side): AvatarPiece[] => {
    const x = side < 0 ? -2.07 : 1.08;
    const y = side < 0 ? 2.21 : 2.63;
    return [
      [x, y, 0.65, 0.99, 0.32, 0.64, "#f5bd66", undefined, "ball"],
      [
        x + (side < 0 ? 0.7 : 0.08),
        y + 0.15,
        0.55,
        0.25,
        0.36,
        0.48,
        "#f5bd66",
        undefined,
        "ball",
      ],
      [
        x + 0.19,
        y + 0.37,
        0.62,
        0.61,
        0.71,
        0.12,
        side < 0 ? "#41559d" : "#bd413b",
        illustration(({ line }) => {
          line(
            side < 0
              ? "M72 19 Q25 9 25 61 C25 95 77 95 77 61 Q77 36 25 55"
              : "M21 20 H80 L38 84",
            13,
            white,
          );
        }),
      ],
    ];
  },
);

export const heartGift: AvatarPiece[] = [
  [-0.41, 1.96, 0.73, 0.82, 0.79, 0.2, "#da4862"],
  [-0.61, 2.23, 0.71, 0.54, 0.65, 0.23, "#ef5571", undefined, "ball"],
  [0.07, 2.23, 0.71, 0.54, 0.65, 0.23, "#ef5571", undefined, "ball"],
  [-0.22, 1.78, 0.73, 0.44, 0.18, 0.19, "#c53c54"],
  [-0.46, 2.66, 0.95, 0.18, 0.09, 0.03, "#ffd5dc"],
  [-1.41, 1.94, 0.59, 0.94, 0.42, 0.53, white, undefined, "ball"],
  [0.47, 1.94, 0.59, 0.94, 0.42, 0.53, white, undefined, "ball"],
];
