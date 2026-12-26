import type { AvatarPaint } from "./avatar-texture";

// A 100-unit drawing surface keeps small details legible on the angled face.
export function illustration(
  draw: (tools: ReturnType<typeof brushes>) => void,
): AvatarPaint {
  return (ctx) => {
    ctx.save();
    ctx.scale(0.01, 0.01);
    ctx.lineJoin = ctx.lineCap = "round";
    draw(brushes(ctx));
    ctx.restore();
  };
}

const ink = "#241e29";
const paper = "#fffaf3";
const pink = "#ee879d";
function brushes(ctx: CanvasRenderingContext2D) {
  function fill(path: string, color: string) {
    ctx.fillStyle = color;
    ctx.fill(new Path2D(path));
  }
  function line(path: string, width = 2, color = ink) {
    ctx.strokeStyle = color;
    ctx.lineWidth = width;
    ctx.stroke(new Path2D(path));
  }
  function oval(x: number, y: number, rx: number, ry: number, color = ink) {
    ctx.fillStyle = color;
    ctx.beginPath();
    ctx.ellipse(x, y, rx, ry, 0, 0, Math.PI * 2);
    ctx.fill();
  }
  function eye(x: number, y: number, r: number) {
    oval(x, y, r, r * 1.13);
    oval(x - r * 0.28, y - r * 0.44, r * 0.32, r * 0.3, paper);
    oval(x + r * 0.45, y + r * 0.44, r * 0.16, r * 0.18, "#b4cbda");
  }
  function mirror(paint: () => void) {
    paint();
    ctx.save();
    ctx.translate(100, 0);
    ctx.scale(-1, 1);
    paint();
    ctx.restore();
  }
  return { fill, line, oval, eye, mirror };
}

const holdingLaugh = illustration(({ fill, line, oval, mirror }) => {
  const shadow = "#401c1f85";
  const light = "#fff2ce7a";
  mirror(() => {
    oval(24, 57, 21, 20, "#ffbc8738");
    oval(25, 53, 12, 6, "#fff1cb47");
    fill("M6 29 Q18 13 45 34 L44 39 Q26 28 6 29", ink);
    line("M10 42 Q24 45 42 39", 4);
    line("M12 37 Q22 43 39 39 M16 48 Q27 45 35 46 M35 27 L44 35", 1.7, shadow);
    line("M40 47 C20 57 18 72 38 81", 3, shadow);
    line("M39 50 Q25 56 26 66", 2, light);
    line("M36 57 Q42 53 47 58", 3);
    line("M13 68 Q17 78 29 82", 2, shadow);
    line("M44 35 L47 28 M44 38 L37 42", 2, shadow);
  });
  line("M33 20 Q50 13 67 20 M38 24 Q50 19 62 24", 1.7, shadow);
  oval(50, 50, 11, 7, "#ffcf9566");
  line("M45 49 Q50 46 55 49", 3, light);
  const lips =
    "M31 68 Q38 61 46 64 L50 67 L54 64 Q62 61 69 68 C65 75 61 86 50 86 C39 86 35 75 31 68Z";
  fill(lips, "#a94b53");
  line(lips, 2);
  fill("M37 72 Q50 82 63 72 Q50 93 37 72", "#ef8d91");
  line("M32 68 Q42 67 50 74 Q58 67 68 68", 2.8);
  line("M43 78 Q48 82 54 80", 1.8, "#ffd0b6");
  line("M42 90 Q50 93 58 90", 2, shadow);
});

const composure = illustration(({ line, fill, mirror }) => {
  mirror(() => {
    fill("M10 31 Q26 23 45 34 L43 39 Q23 30 10 31", ink);
    line("M12 42 Q25 52 39 42", 4);
    line("M16 50 L21 52 M34 57 Q29 64 31 70", 2, "#311a265e");
  });
  line("M46 43 L42 57 L50 60 L57 56", 2.3);
  fill("M22 63 Q53 78 77 63 Q55 91 22 63", ink);
  fill("M32 69 Q53 75 68 69 Q52 79 32 69", paper);
  line("M41 82 Q50 85 59 82", 2, "#3a202785");
});

const judgement = illustration(({ line, oval, eye }) => {
  for (const x of [26, 73]) {
    oval(x, 44, 17, 12);
    oval(x, 44, 15, 10, paper);
    eye(x + 8, 43, 8);
  }
  line("M10 32 L42 37 M56 33 Q71 23 90 28", 5);
  line("M34 73 Q47 67 62 71 L69 69", 3);
});

const confused = illustration(({ line, oval, eye }) => {
  eye(26, 47, 6);
  eye(72, 38, 9);
  line("M14 32 L36 37 M59 24 Q70 12 86 21", 4);
  oval(47, 70, 9, 11);
  oval(47, 75, 5, 3, pink);
  line("M83 59 C80 48 101 50 92 62 L87 68 M87 75 L87 76", 3.5);
});

const jaw = illustration(({ fill, line, mirror }) => {
  mirror(() => {
    fill("M7 29 L42 35 L45 41 L12 37Z", ink);
    line("M15 42 L37 43 M23 45 L28 46", 3);
    fill("M9 49 L35 54 L22 62 L32 80 L15 70Z", "#39213466");
    line("M9 54 L15 74 L39 89 L50 90", 3);
    line("M19 52 L31 55", 2, "#fff1d3a6");
  });
  line("M47 40 L43 56 L52 58 M32 67 Q50 71 69 65 L72 62 M43 76 L57 75", 3);
});

const clown = illustration(({ fill, oval, line, mirror }) => {
  oval(50, 55, 42, 40, paper);
  mirror(() => {
    fill("M26 21 L36 41 L28 60 L18 43Z", "#3586bf");
    oval(27, 42, 5, 7);
    line("M17 29 Q23 21 32 24", 3);
  });
  line("M21 63 Q47 97 78 63", 11, "#d53d4b");
  line("M21 63 Q47 92 78 63", 3);
  oval(50, 54, 12, 12, "#d93440");
  oval(46, 50, 4, 3, "#ffb4a0");
});

const skull = illustration(({ oval, line, fill, mirror }) => {
  fill("M14 60 C-7 0 106 0 86 60 L71 68 L68 87 L32 87 L29 68Z", "#fff1cf");
  mirror(() => {
    oval(29, 46, 13, 15);
    line("M36 72 L36 84 M43 74 L43 86", 2.5);
  });
  fill("M50 53 L58 66 L42 66Z", ink);
  line("M32 77 L68 77 M50 73 L50 86", 2.5);
});

const melting = illustration(({ line, oval, fill }) => {
  fill(
    "M8 30 Q45 12 91 28 L90 68 Q83 97 76 66 Q67 54 59 86 Q51 104 47 81 Q45 70 24 73 Q12 90 8 62Z",
    "#f6c344",
  );
  oval(29, 40, 5, 8);
  oval(70, 49, 5, 8);
  line("M20 53 Q45 80 75 60", 4);
  oval(83, 87, 4, 6, "#f6c344");
});

type HamsterMood =
  "laugh" | "sob" | "pout" | "tongue" | "stare" | "scream" | "blush" | "smug";

export function hamsterExpression(mood: HamsterMood) {
  return illustration(({ fill, line, eye, oval, mirror }) => {
    mirror(() => {
      if (mood === "laugh" || mood === "smug") {
        line("M12 39 Q22 24 34 39 M13 36 L10 35 M19 31 L18 28", 2.8);
        line("M15 43 Q23 36 31 41", 1.6);
      } else if (mood === "sob") {
        line("M10 37 Q24 41 33 29", 3);
        fill("M13 38 Q23 44 28 34 L22 89 Q16 100 15 82Z", "#73c8ed");
        line("M19 44 L17 77", 2, paper);
      } else {
        eye(24, 36, mood === "stare" ? 4 : 9);
        if (mood === "scream") line("M11 24 Q19 19 29 17", 2.3);
        if (mood === "blush") line("M12 29 Q23 26 30 20", 2);
      }
      oval(20, 53, 12, 5, mood === "blush" ? "#eb789cbf" : "#ed9aac5c");
      line("M13 53 L16 50 M19 54 L22 50 M25 54 L28 50", 1.3, "#bf596988");
      line("M7 58 L18 56 M9 62 L19 59", 1.2);
    });
    fill("M40 48 Q50 32 60 48 L50 55Z", pink);
    line("M41 49 L50 55 L59 49", 1.6, "#9f586a");
    oval(49, 45, 3, 1.5, "#ffd8e2");
    switch (mood) {
      case "laugh":
      case "sob":
      case "scream": {
        const mouth =
          mood === "laugh"
            ? "M20 58 Q50 65 80 58 C75 100 26 100 20 58Z"
            : "M33 69 C34 52 65 51 67 69 C72 104 27 104 33 69Z";
        fill(mouth, "#1c141c");
        fill(
          "M43 61 L49 61 L49 71 L43 70Z M51 61 L57 61 L57 70 L51 71Z",
          paper,
        );
        oval(50, 84, 10, 4, "#db7189");
        if (mood === "laugh")
          line("M27 58 L21 56 L17 60 M73 58 L79 56 L83 60", 2);
        if (mood === "scream") line("M38 21 L47 19 M52 19 L64 21", 2);
        break;
      }
      case "pout":
        line("M11 46 Q24 84 45 64 M89 46 Q76 84 55 64", 2);
        oval(50, 65, 7, 6, pink);
        line("M44 65 L56 65 M44 79 L56 79", 2);
        break;
      case "tongue":
        fill("M35 61 Q50 70 65 61 C65 95 35 95 35 61Z", pink);
        line("M32 59 Q40 69 50 61 Q60 69 68 59 M50 65 L50 76", 2);
        break;
      case "stare":
        line("M39 71 L61 71 M42 78 L58 78", 3);
        break;
      case "blush":
        line("M29 62 Q50 79 71 62", 2.7);
        fill("M50 91 C26 77 44 69 50 78 C56 69 74 77 50 91", "#e84770");
        break;
      case "smug":
        line(
          "M15 56 Q31 75 50 63 Q68 73 85 56 M39 78 Q50 81 61 78 M44 84 L56 84",
          2.6,
        );
        break;
    }
  });
}

export const illustratedFaces = [
  { name: "Nín cười phồng má", paint: holdingLaugh },
  { name: "Cười trong lòng", paint: composure },
  { name: "Liếc cháy màn hình", paint: judgement },
  { name: "Hả cơ?", paint: confused },
  { name: "Góc hàm thép", paint: jaw },
  { name: "Tự làm hề", paint: clown },
  { name: "Cười bay màu", paint: skull },
  { name: "Tan chảy tại chỗ", paint: melting },
  { name: "Hamster cười hở răng", paint: hamsterExpression("laugh") },
  { name: "Hamster khóc thành sông", paint: hamsterExpression("sob") },
  { name: "Hamster nhét đầy má", paint: hamsterExpression("pout") },
  { name: "Hamster thè lưỡi", paint: hamsterExpression("tongue") },
  { name: "Hamster đứng hình", paint: hamsterExpression("stare") },
  { name: "Hamster hét thất thanh", paint: hamsterExpression("scream") },
  { name: "Hamster thả tim", paint: hamsterExpression("blush") },
  { name: "Hamster cười đắc ý", paint: hamsterExpression("smug") },
];
