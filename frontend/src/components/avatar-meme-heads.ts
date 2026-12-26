import { hamsterExpression, illustration } from "./avatar-expressions";
import type { AvatarPaint, AvatarPiece } from "./avatar-texture";

type Head = { name: string; pieces: AvatarPiece[]; showFace?: boolean };

const white = "#faf8ed";
const salmon = "#e68087";
const charcoal = "#302634";

function hamsterMask(color: string, paint?: AvatarPaint): AvatarPiece[] {
  return [
    [-1.29, 3.16, -0.86, 2.58, 2.16, 1.88, color, paint, "head"],
    ...[-1, 1].flatMap((side): AvatarPiece[] => [
      [
        side * 0.81 - 0.26,
        4.77,
        -0.28,
        0.52,
        0.53,
        0.58,
        color,
        undefined,
        "ball",
      ],
      [
        side * 0.81 - 0.15,
        4.92,
        0.13,
        0.3,
        0.25,
        0.18,
        "#eeafb5",
        undefined,
        "ball",
      ],
    ]),
  ];
}

const sadHamster = illustration(({ line, oval, eye, mirror }) => {
  mirror(() => {
    line("M7 25 Q23 28 34 17", 3);
    eye(23, 44, 17);
    oval(17, 49, 3, 4, white);
    oval(22, 63, 12, 2, "#9abcd5");
    oval(16, 70, 3, 6, "#accde3");
  });
  oval(50, 57, 6, 4, salmon);
  line("M42 72 Q50 65 58 72 M46 78 L54 78", 2.3);
});

const huhCat = illustration(({ line, oval, eye, mirror }) => {
  mirror(() => {
    line("M6 18 L15 25 M5 27 L10 30", 4, "#847970");
    eye(25, 44, 7);
    line("M6 67 L24 63 M7 73 L23 69", 1.4);
  });
  oval(50, 70, 10, 13);
  oval(50, 76, 6, 3, salmon);
  oval(50, 56, 6, 4, salmon);
  line("M14 32 L32 34 M62 30 Q72 24 80 27", 3);
});

const sleepyCat = illustration(({ line, oval, fill, mirror }) => {
  mirror(() => {
    line("M8 43 Q24 54 39 43", 4);
    line("M6 66 L26 62 M6 73 L21 70", 1.6);
    line("M19 24 L25 32 M9 29 L17 34", 4, "#9d573b");
    oval(31, 64, 19, 12, "#f5d3a7");
  });
  fill("M40 57 L60 57 L50 65Z", "#a8615a");
  line("M31 67 Q42 74 50 65 Q58 74 69 67", 2.5);
  oval(62, 77, 3, 9, "#79c4d9");
});

function cat(color: string, paint: AvatarPaint): AvatarPiece[] {
  return [
    [-1.19, 3.19, -0.87, 2.38, 1.91, 1.78, color, paint, "head"],
    ...[-1, 1].flatMap((side): AvatarPiece[] => [
      [
        side * 0.8 - 0.38,
        4.52,
        -0.43,
        0.76,
        1,
        0.96,
        color,
        undefined,
        "tip",
        -side * 0.38,
      ],
      [
        side * 0.8 - 0.19,
        4.78,
        0.25,
        0.4,
        0.53,
        0.2,
        salmon,
        undefined,
        "tip",
        -side * 0.22,
      ],
    ]),
  ];
}

const suspicious = illustration(({ oval, line, eye }) => {
  for (const x of [24, 73]) {
    oval(x, 42, 15, 13, white);
    eye(x + 7, 42, 9);
  }
  line("M10 30 L39 36 M58 29 Q69 20 87 25", 5, "#59372a");
  line("M12 57 L27 59 M63 58 L79 56", 2, "#6b453b");
});

const monkey = illustration(({ oval, eye, line }) => {
  oval(50, 50, 42, 46, "#e9b88a");
  oval(50, 71, 46, 24, "#edbf94");
  for (const x of [29, 71]) {
    oval(x, 40, 17, 20, white);
    eye(x - 7, 40, 8);
  }
  line("M45 59 L46 61 M55 59 L54 61", 3);
  line("M14 74 Q50 79 86 74", 4);
});

const shark = illustration(({ fill, line, eye, mirror }) => {
  fill("M0 60 Q50 42 100 60 L100 100 H0Z", "#e3e8e5");
  mirror(() => {
    eye(17, 38, 6);
    line("M7 25 L25 32", 3);
  });
  fill("M10 60 Q50 48 90 60 Q54 123 10 60", "#522e43");
  fill("M32 82 Q50 69 68 82 Q50 93 32 82", "#d66375");
  for (let i = 0; i < 6; i++) {
    const x = 14 + i * 12;
    const y = 54 + Math.abs(i - 2.5) * 2;
    fill(`M${x} ${y} l6 12 6 -12Z`, white);
  }
});

const log = illustration(({ line, oval, eye }) => {
  for (const x of [6, 19, 31, 48, 57, 70, 85, 94]) {
    line(`M${x} 1 q-5 16 0 35 t0 62`, 2, "#78381565");
  }
  for (const x of [28, 72]) {
    oval(x, 40, 17, 18, "#854420");
    oval(x, 40, 14, 15, white);
    eye(x + 3, 43, 8);
  }
  line("M10 20 Q22 10 40 20 M60 20 Q78 10 90 20", 5);
  line("M18 66 Q46 93 82 63", 6);
  line("M26 71 Q46 85 74 69", 2, white);
});

const pigeon = illustration(({ eye, oval, mirror, line }) => {
  mirror(() => {
    oval(17, 42, 15, 20, charcoal);
    oval(17, 42, 13, 17, "#ee8e32");
    eye(17, 42, 9);
    line("M4 20 L30 24", 3, "#394252");
  });
});

const shrimp = illustration(({ line, eye, mirror }) => {
  mirror(() => {
    eye(23, 43, 11);
    line("M5 30 Q15 26 36 33", 4);
    line("M39 61 Q16 59 2 78", 2, "#7d3c37");
  });
  line("M42 72 L58 72", 3);
});

export const memeHeads: readonly Head[] = [
  { name: "Đầu hamster giấy", showFace: true, pieces: hamsterMask(white) },
  {
    name: "Hamster mắt ướt",
    pieces: [
      ...hamsterMask("#a39692", sadHamster),
      [0.18, 4.73, 0.53, 0.46, 0.44, 0.37, "#f2789e", undefined, "ball", 0.12],
      [0.75, 4.73, 0.48, 0.46, 0.44, 0.37, "#f2789e", undefined, "ball", -0.12],
      [0.58, 4.8, 0.61, 0.29, 0.31, 0.39, "#d94b7a", undefined, "ball"],
    ],
  },
  {
    name: "Hamster đội dưa",
    pieces: [
      ...hamsterMask(white, hamsterExpression("pout")),
      [
        -1.19,
        4.76,
        -0.91,
        2.38,
        0.82,
        1.94,
        "#85b74f",
        illustration(({ line }) => {
          for (const x of [8, 29, 50, 71, 92])
            line(`M${x} 0 l-3 40 6 20 -3 40`, 8, "#386343");
        }),
        "cap",
      ],
      [-0.08, 5.6, -0.09, 0.16, 0.16, 0.18, "#556331"],
    ],
  },
  { name: "Mèo hả?", pieces: cat(white, huhCat) },
  {
    name: "Chó liếc ngang",
    pieces: [
      [-1.11, 3.17, -0.8, 2.22, 1.95, 1.73, "#c8945e", suspicious, "head"],
      [
        -1.39,
        3.7,
        -0.37,
        0.65,
        1.29,
        0.96,
        "#8f593b",
        undefined,
        "ball",
        -0.18,
      ],
      [0.74, 3.7, -0.37, 0.65, 1.29, 0.96, "#8f593b", undefined, "ball", 0.18],
      [
        -0.72,
        3.38,
        0.59,
        1.25,
        0.68,
        0.93,
        "#edd0a0",
        illustration(({ line }) => line("M8 66 L84 72", 6)),
        "head",
      ],
      [-0.44, 3.85, 1.26, 0.54, 0.28, 0.33, charcoal, undefined, "ball"],
    ],
  },
  {
    name: "Khỉ giả vờ vô tội",
    pieces: [
      [-1.14, 3.17, -0.8, 2.28, 2, 1.8, "#884b38", monkey, "head"],
      [-1.36, 3.91, -0.12, 0.48, 0.74, 0.61, "#dca274", undefined, "ball"],
      [0.88, 3.91, -0.12, 0.48, 0.74, 0.61, "#dca274", undefined, "ball"],
      [
        -0.54,
        4.99,
        -0.35,
        0.87,
        0.36,
        0.82,
        "#7f4331",
        undefined,
        "tip",
        -0.39,
      ],
    ],
  },
  {
    name: "Capybara mặc kệ",
    pieces: [
      [
        -1.09,
        3.17,
        -0.8,
        2.18,
        1.82,
        1.71,
        "#bb8454",
        illustration(({ line }) => line("M7 38 L26 39 M74 39 L93 38", 5)),
        "head",
      ],
      [-0.91, 4.59, -0.18, 0.36, 0.51, 0.42, "#875135", undefined, "ball"],
      [0.55, 4.59, -0.18, 0.36, 0.51, 0.42, "#875135", undefined, "ball"],
      [
        -0.61,
        3.28,
        0.65,
        1.22,
        0.81,
        0.56,
        "#896044",
        illustration(({ oval, line }) => {
          oval(30, 25, 7, 6);
          oval(70, 25, 7, 6);
          line("M50 35 V70 M27 73 L73 73", 4);
        }),
        "head",
      ],
      [-0.35, 4.84, -0.28, 0.7, 0.49, 0.65, "#f59a34", undefined, "ball"],
      [0, 5.31, -0.08, 0.31, 0.1, 0.17, "#738950"],
    ],
  },
  {
    name: "Cá mập lên bờ",
    pieces: [
      [-1.29, 3.2, -0.92, 2.58, 1.81, 1.95, "#6699bc", shark, "head"],
      [
        -0.2,
        4.78,
        -0.71,
        0.4,
        0.86,
        1.03,
        "#5587ac",
        undefined,
        "tip",
        0,
        0.52,
      ],
      ...[-1, 1].map((side): AvatarPiece => [
        side * 1.36 - 0.33,
        3.79,
        -0.61,
        0.66,
        0.44,
        0.85,
        "#507aa5",
        undefined,
        "tip",
        side * -0.55,
      ]),
    ],
  },
  {
    name: "Khúc gỗ thức đêm",
    pieces: [
      [-0.83, 3.33, -0.72, 1.66, 2.09, 1.51, "#bc723c", log, "tube"],
      [-0.76, 5.41, -0.66, 1.52, 0.09, 1.38, "#edbf7a", undefined, "tube"],
      [0.18, 5.5, -0.13, 0.15, 0.17, 0.16, "#875130"],
      [0.31, 5.6, -0.12, 0.29, 0.09, 0.19, "#91ac54"],
    ],
  },
  {
    name: "Bồ câu nhìn thấu",
    pieces: [
      [-0.99, 3.47, -0.83, 1.98, 1.78, 1.7, "#7e8c9f", pigeon, "head"],
      [-0.7, 3.12, -0.59, 1.4, 0.72, 1.27, "#407f79", undefined, "ball"],
      [-0.62, 3.43, 0.57, 1.24, 0.16, 0.08, "#906991"],
      [-0.26, 4.04, 0.77, 0.52, 0.24, 0.49, "#494651", undefined, "ball"],
      [-0.16, 4.03, 1.23, 0.32, 0.14, 0.32, "#343341", undefined, "ball"],
      [-0.13, 4.27, 0.8, 0.26, 0.1, 0.23, "#e3dfd2"],
    ],
  },
  {
    name: "Tôm tăng ca",
    pieces: [
      [-1.12, 3.18, -0.79, 2.24, 1.96, 1.73, "#f38861", shrimp, "head"],
      [-0.57, 5.04, 0.11, 0.12, 0.52, 0.12, "#b84f42", undefined, "tube"],
      [0.47, 5.04, 0.11, 0.12, 0.52, 0.12, "#b84f42", undefined, "tube"],
      [-1.18, 5.46, 0.1, 0.62, 0.11, 0.12, "#d76749"],
      [0.57, 5.46, 0.1, 0.62, 0.11, 0.12, "#d76749"],
      [-0.46, 3.16, 0.22, 0.92, 0.24, 0.51, "#ffcca1", undefined, "ball"],
    ],
  },
  { name: "Mèo cam ngủ gật", pieces: cat("#e5a35e", sleepyCat) },
];
