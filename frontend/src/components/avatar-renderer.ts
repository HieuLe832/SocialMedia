import {
  type AvatarAppearance,
  firstCostumeBottom,
  firstCostumeHead,
  legacyPartCount,
} from "./avatar-catalog";
import { accessoryGroups, avatarAccessories } from "./avatar-accessories";
import {
  pantsTexture,
  shirtTexture,
  shoeTexture,
  texturedPants,
  texturedShirts,
} from "./avatar-clothing";
import {
  avatarHairstyles,
  avatarSkinTones,
  hairstylePieces,
  paintPixelFace,
  pixelFaces,
} from "./avatar-features";
import { costumeBottoms, costumeHeads } from "./avatar-meme-costumes";
import { illustratedFaces } from "./avatar-expressions";
import { paintReaction, reactionFaces } from "./avatar-reactions";
import type { AvatarPaint as Paint } from "./avatar-texture";
import { type Part, renderParts } from "./avatar-geometry";

const shirtColors = ["#58a6e9", "#a68aed", "#ffce46", "#f2a8bc", "#37425c"];
const pantsColors = ["#47699e", "#6b8c54", "#9d72db", "#f1b2d0", "#42495a"];
const legacyHairHeights = [5.06, 5.46, 5.4, 5.57, 5.54];
export type AvatarFocus = "shirt" | "pants";

function ellipse(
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

function line(
  ctx: CanvasRenderingContext2D,
  points: [number, number][],
  color: string,
  width: number,
) {
  ctx.strokeStyle = color;
  ctx.lineWidth = width;
  ctx.lineCap = ctx.lineJoin = "round";
  ctx.beginPath();
  points.forEach(([x, y], index) =>
    index === 0 ? ctx.moveTo(x, y) : ctx.lineTo(x, y),
  );
  ctx.stroke();
}

function paintLegacyFace(
  ctx: CanvasRenderingContext2D,
  face: number,
  ink: string,
) {
  if (face === 2) {
    line(
      ctx,
      [
        [0.23, 0.48],
        [0.36, 0.5],
      ],
      ink,
      0.045,
    );
    line(
      ctx,
      [
        [0.64, 0.5],
        [0.77, 0.48],
      ],
      ink,
      0.045,
    );
  } else {
    ellipse(
      ctx,
      0.3,
      0.44,
      face === 3 ? 0.083 : 0.045,
      face === 3 ? 0.104 : 0.073,
      ink,
    );
    ellipse(
      ctx,
      0.7,
      face === 4 ? 0.48 : 0.44,
      face === 4 ? 0.07 : 0.045,
      face === 3 ? 0.104 : 0.073,
      ink,
    );
    if (face === 3) {
      ellipse(ctx, 0.28, 0.411, 0.018, 0.023, "#fff");
      ellipse(ctx, 0.68, 0.411, 0.018, 0.023, "#fff");
    }
  }
  if (face === 0 || face === 2) {
    ctx.strokeStyle = ink;
    ctx.lineWidth = 0.045;
    ctx.lineCap = "round";
    ctx.beginPath();
    ctx.moveTo(0.39, 0.64);
    ctx.quadraticCurveTo(0.5, face === 2 ? 0.67 : 0.78, 0.64, 0.63);
    ctx.stroke();
  } else if (face === 3) {
    ellipse(ctx, 0.5, 0.69, 0.082, 0.102, ink);
  } else {
    ctx.fillStyle = ink;
    ctx.beginPath();
    ctx.moveTo(0.3, 0.6);
    ctx.quadraticCurveTo(0.5, 0.68, 0.72, 0.58);
    ctx.quadraticCurveTo(0.68, 0.87, 0.5, 0.85);
    ctx.quadraticCurveTo(0.34, 0.85, 0.3, 0.6);
    ctx.fill();
    if (face === 1) {
      ctx.fillStyle = "#fffaf0";
      ctx.fillRect(0.36, 0.64, 0.3, 0.065);
    } else {
      ellipse(ctx, 0.55, 0.79, 0.09, 0.105, "#f68199");
      line(
        ctx,
        [
          [0.55, 0.78],
          [0.55, 0.86],
        ],
        "#c85d7a",
        0.012,
      );
    }
  }
  if (face === 1 || face === 4) {
    ellipse(ctx, 0.15, 0.61, 0.055, 0.034, "#e99a91");
    ellipse(ctx, 0.85, 0.61, 0.055, 0.034, "#e99a91");
  }
}

function face(appearance: AvatarAppearance, whiteMask = false): Paint {
  const skin = avatarSkinTones[appearance.skin];
  const expression = pixelFaces[appearance.face - legacyPartCount];
  const reaction =
    reactionFaces[appearance.face - legacyPartCount - pixelFaces.length];
  const illustration =
    illustratedFaces[
      appearance.face -
        legacyPartCount -
        pixelFaces.length -
        reactionFaces.length
    ];
  const ink = skin.lightInk && !whiteMask ? "#fff0db" : "#2b232e";
  return (ctx) => {
    if (!whiteMask) skin.paint?.(ctx);
    ctx.save();
    // Leave room for bangs and hat brims above the eyes.
    if (!whiteMask && appearance.hair) {
      ctx.translate(0, 0.095);
      ctx.scale(1, 0.87);
    }
    if (illustration) {
      ctx.save();
      if (skin.lightInk && !whiteMask) {
        // Lift dark linework off deep skin tones at both thumbnail and export size.
        ctx.shadowColor = "#ffecd6c9";
        ctx.shadowBlur = Math.max(1, Math.abs(ctx.getTransform().a) * 0.025);
      }
      illustration.paint(ctx);
      ctx.restore();
    } else if (reaction) paintReaction(ctx, reaction, ink);
    else if (expression) paintPixelFace(ctx, expression, ink);
    else paintLegacyFace(ctx, appearance.face, ink);

    ctx.restore();
    if (appearance.accessory === 1) {
      ctx.fillStyle = "#252b37";
      ctx.fillRect(0.105, 0.32, 0.34, 0.24);
      ctx.fillRect(0.555, 0.32, 0.34, 0.24);
      ctx.fillRect(0.43, 0.375, 0.14, 0.045);
      line(
        ctx,
        [
          [0.145, 0.4],
          [0.255, 0.355],
        ],
        "#a7e8fa",
        0.034,
      );
      line(
        ctx,
        [
          [0.595, 0.4],
          [0.705, 0.355],
        ],
        "#a7e8fa",
        0.034,
      );
    }
  };
}

function shirt(look: AvatarAppearance): Paint {
  return (ctx) => {
    if (look.shirt === 1) {
      line(
        ctx,
        [
          [0.33, 0.04],
          [0.5, 0.27],
          [0.67, 0.04],
        ],
        "#7d62ac",
        0.044,
      );
      line(
        ctx,
        [
          [0.44, 0.24],
          [0.4, 0.55],
        ],
        "#f7eef9",
        0.029,
      );
      line(
        ctx,
        [
          [0.56, 0.24],
          [0.6, 0.5],
        ],
        "#f7eef9",
        0.029,
      );
      ctx.fillStyle = "#8d75cc";
      ctx.fillRect(0.23, 0.69, 0.54, 0.21);
    } else if (look.shirt === 2) {
      ellipse(ctx, 0.48, 0.52, 0.21, 0.19, "#fff6c2");
      ellipse(ctx, 0.55, 0.34, 0.12, 0.13, "#fff6c2");
      ellipse(ctx, 0.59, 0.31, 0.018, 0.022, "#342b2c");
      ellipse(ctx, 0.68, 0.39, 0.095, 0.042, "#f08031");
    } else if (look.shirt === 3) {
      for (const [x, y] of [
        [0.22, 0.22],
        [0.68, 0.18],
        [0.45, 0.48],
        [0.19, 0.76],
        [0.72, 0.78],
      ]) {
        ellipse(ctx, x, y, 0.087, 0.07, "#fff7c2");
        ellipse(ctx, x + 0.032, y - 0.025, 0.078, 0.064, "#f2a8bc");
      }
    } else if (look.shirt === 4) {
      ctx.fillStyle = "#f6f2eb";
      ctx.beginPath();
      ctx.moveTo(0.3, 0);
      ctx.lineTo(0.7, 0);
      ctx.lineTo(0.5, 0.7);
      ctx.fill();
      ctx.fillStyle = "#ec626e";
      ctx.fillRect(0.465, 0.18, 0.07, 0.36);
      for (const y of [0.72, 0.86])
        ellipse(ctx, 0.52, y, 0.024, 0.025, "#e0d4aa");
    } else {
      ctx.fillStyle = "#fff6e1";
      ctx.fillRect(0.32, 0.36, 0.36, 0.24);
      ctx.fillStyle = "#ef8b5c";
      ctx.fillRect(0.39, 0.42, 0.08, 0.12);
      ctx.fillRect(0.53, 0.42, 0.08, 0.12);
    }
  };
}

function pants(look: AvatarAppearance): Paint {
  return (ctx) => {
    if (look.pants === 3) {
      for (const y of [0.21, 0.51, 0.81]) {
        ellipse(ctx, 0.3, y, 0.07, 0.06, "#fce9ae");
        ellipse(ctx, 0.73, y + 0.09, 0.07, 0.06, "#f9f0f5");
      }
    } else if (look.pants === 0) {
      line(
        ctx,
        [
          [0.82, 0.02],
          [0.82, 0.95],
        ],
        "#7290ba",
        0.023,
      );
    }
  };
}

function model(look: AvatarAppearance): Part[] {
  const parts: Part[] = [];
  const accessory = avatarAccessories[look.accessory];
  const color = avatarSkinTones[look.skin].color;
  const shirtDesign = texturedShirts[look.shirt - legacyPartCount];
  const pantsDesign = texturedPants[look.pants - legacyPartCount];
  const costumeBottom = costumeBottoms[look.pants - firstCostumeBottom];
  const costumeHead = costumeHeads[look.hair - firstCostumeHead];
  const hairstyle = avatarHairstyles[look.hair - legacyPartCount];
  const top = shirtDesign?.base ?? shirtColors[look.shirt];
  const bottoms = pantsDesign?.base ?? pantsColors[look.pants];
  const add = (
    x: number,
    y: number,
    z: number,
    w: number,
    h: number,
    d: number,
    color: string,
    paint?: Paint,
    shape: Part["shape"] = "soft",
    lean = 0,
    reach = 0,
  ) => parts.push({ x, y, z, w, h, d, color, paint, shape, lean, reach });
  if (costumeBottom) {
    for (const piece of costumeBottom.pieces) add(...piece);
  } else {
    const shorts = look.pants === 1 || pantsDesign?.shorts;
    for (const side of [-1, 1]) {
      const x = side * 0.47;
      const shoe =
        pantsDesign?.shoe ?? (look.pants === 2 ? "#f4aa50" : "#f4f0e7");
      add(
        x - 0.46,
        0.085,
        -0.52,
        0.92,
        0.17,
        1.36,
        "#e9e5dc",
        undefined,
        "leg",
      );
      add(
        x - 0.46,
        0.17,
        -0.51,
        0.92,
        0.43,
        1.34,
        shoe,
        pantsDesign && shoeTexture(pantsDesign),
        "cap",
        0,
        0.19,
      );
      if (shorts)
        add(x - 0.34, 0.38, -0.36, 0.68, 0.78, 0.76, color, undefined, "leg");
      const paint = pantsDesign
        ? pantsTexture(pantsDesign, side > 0)
        : shorts
          ? undefined
          : pants(look);
      const y = shorts ? 0.89 : 0.49;
      parts.push({
        x: x - 0.46,
        y,
        z: -0.49,
        w: 0.92,
        h: 1.68 - y,
        d: 1,
        color: bottoms,
        shape: "leg",
        lean: side * 0.09,
        paint,
        paintSide: pantsDesign && paint,
      });
    }
  }
  parts.push({
    x: -1,
    y: 1.36,
    z: -0.65,
    w: 2,
    h: 1.78,
    d: 1.34,
    shape: "shirt",
    color: top,
    paint: shirtDesign ? shirtTexture(shirtDesign, "front") : shirt(look),
    paintBack: shirtDesign && shirtTexture(shirtDesign, "back"),
  });
  const sleeve = shirtDesign && shirtTexture(shirtDesign, "sleeve");
  for (const side of [-1, 1]) {
    parts.push({
      x: side * 1.02 - 0.4,
      y: 2.23,
      z: -0.45,
      w: 0.8,
      h: 0.84,
      d: 0.94,
      shape: "sleeve",
      lean: side * 0.29,
      color: shirtDesign?.pattern === "varsity" ? shirtDesign.trim : top,
      paint: sleeve,
      paintSide: sleeve,
      paintBack: sleeve,
    });
    // The two-handed props supply their own palms. Bend the forearms towards them.
    if (accessory.pose) {
      const balance = accessory.pose === "balance";
      const wrist = balance ? (side < 0 ? 2.21 : 2.63) : 2.09;
      add(
        side * 1.21 - 0.265,
        1.96,
        -0.15,
        0.53,
        0.62,
        0.8,
        color,
        undefined,
        "ball",
      );
      add(
        side * 1.27 - 0.235,
        2.03,
        0.13,
        0.47,
        wrist - 1.8,
        0.83,
        color,
        undefined,
        "ball",
        balance ? -side * 0.14 : side * 0.22,
        -0.32,
      );
      continue;
    }
    // Arms slope from the shoulders into mitten hands with separate thumbs.
    add(
      side * 1.19 - 0.28,
      1.71,
      -0.255,
      0.56,
      1.02,
      0.62,
      color,
      undefined,
      "leg",
      side * 0.21,
      0.23,
    );
    add(
      side * 1.31 - 0.325,
      1.43,
      -0.1,
      0.65,
      0.68,
      0.71,
      color,
      undefined,
      "ball",
    );
    add(
      side * 1.13 - 0.13,
      1.65,
      0.36,
      0.26,
      0.37,
      0.3,
      color,
      undefined,
      "ball",
      side * 0.07,
    );
  }
  add(-0.39, 2.92, -0.36, 0.78, 0.75, 0.79, color, undefined, "leg");
  add(-0.54, 2.96, -0.44, 1.08, 0.19, 0.97, top, undefined, "ball");
  let hairTop = legacyHairHeights[look.hair];
  if (costumeHead) {
    hairTop = 0;
    for (const [index, piece] of costumeHead.pieces.entries()) {
      const [x, y, z, w, h, d, color, paint, shape, lean, reach] = piece;
      hairTop = Math.max(hairTop, y + h);
      const texture =
        costumeHead.showFace && index === 0 ? face(look, true) : paint;
      add(x, y, z, w, h, d, color, texture, shape, lean, reach);
    }
  } else {
    add(-1.09, 3.14, -0.92, 2.18, 1.92, 1.91, color, face(look), "head");
    for (const side of [-1, 1]) {
      add(
        side * 1.06 - 0.185,
        3.75,
        -0.08,
        0.37,
        0.54,
        0.39,
        color,
        undefined,
        "ball",
      );
      add(
        side * 1.1 - 0.085,
        3.88,
        0.185,
        0.17,
        0.26,
        0.12,
        color,
        undefined,
        "ball",
      );
    }
    if (look.hair === 1) {
      add(-1.14, 4.44, -0.99, 2.28, 0.88, 1.96, "#69432d", undefined, "cap");
      add(
        -1.07,
        4.48,
        0.35,
        1.36,
        0.9,
        0.74,
        "#80563b",
        undefined,
        "ball",
        -0.53,
      );
      add(
        0.04,
        4.7,
        0.29,
        0.99,
        0.76,
        0.77,
        "#674433",
        undefined,
        "tip",
        -0.56,
      );
      add(
        0.68,
        4.08,
        -0.37,
        0.51,
        0.96,
        1.07,
        "#69432d",
        undefined,
        "ball",
        0.14,
      );
    } else if (look.hair === 2) {
      add(-1.14, 4.49, -1, 2.28, 0.85, 2, "#e95b62", undefined, "cap");
      add(-0.14, 5.26, -0.1, 0.28, 0.14, 0.28, "#b93754", undefined, "ball");
      add(-1.04, 4.47, 0.43, 2.08, 0.15, 1.14, "#f17c6e", undefined, "ball");
    } else if (look.hair === 3) {
      add(-1.12, 4.5, -0.96, 2.24, 0.68, 1.91, "#363746", undefined, "cap");
      for (const side of [-1, 1]) {
        add(
          side * 0.79 - 0.33,
          4.8,
          -0.34,
          0.66,
          0.77,
          0.73,
          "#363746",
          undefined,
          "tip",
          -side * 0.3,
        );
        add(
          side * 0.79 - 0.19,
          4.92,
          0.19,
          0.38,
          0.45,
          0.18,
          "#ed96b8",
          undefined,
          "tip",
          -side * 0.18,
        );
      }
    } else if (look.hair === 4) {
      add(-1.16, 4.4, -0.97, 2.32, 0.97, 1.98, "#ec81b0", undefined, "cap");
      for (const side of [-1, 1]) {
        add(
          side * 0.8 - 0.4,
          4.79,
          -0.47,
          0.8,
          0.75,
          0.93,
          "#f4a7cb",
          undefined,
          "ball",
        );
        add(
          side * 0.99 - 0.29,
          3.96,
          -0.55,
          0.58,
          1.03,
          1.23,
          "#ec81b0",
          undefined,
          "ball",
          side * 0.19,
        );
      }
    }
    if (hairstyle) {
      const hair = hairstylePieces(hairstyle);
      hairTop = Math.max(...hair.map(({ y, h }) => y + h));
      parts.push(...hair);
    }
  }
  if (look.accessory === 2) {
    const bandTop = hairTop + 0.08;
    for (const side of [-1, 1]) {
      add(
        side * 1.14 - 0.22,
        3.64,
        -0.38,
        0.44,
        0.98,
        0.99,
        "#242942",
        undefined,
        "ball",
      );
      add(
        side * 1.28 - 0.17,
        3.73,
        -0.3,
        0.34,
        0.84,
        0.83,
        "#465379",
        undefined,
        "ball",
      );
      add(
        side * 1.39 - 0.095,
        3.87,
        -0.17,
        0.19,
        0.55,
        0.56,
        "#7280a1",
        undefined,
        "ball",
      );
      add(
        side * 1.2 - 0.075,
        4.28,
        -0.12,
        0.15,
        bandTop - 4.61,
        0.36,
        "#535f85",
        undefined,
        "leg",
        side * 0.12,
      );
      add(
        side * 0.98 - 0.12,
        bandTop - 0.52,
        -0.12,
        0.24,
        0.53,
        0.36,
        "#535f85",
        undefined,
        "leg",
        side * 0.43,
      );
    }
    add(-0.88, bandTop - 0.14, -0.12, 1.76, 0.18, 0.36, "#535f85");
  } else if (look.accessory === 3) {
    add(1.02, 2.84, -0.35, 0.71, 0.57, 0.78, "#ffcd3e", undefined, "ball");
    add(
      1.08,
      3.24,
      -0.23,
      0.58,
      0.51,
      0.68,
      "#ffdc48",
      (ctx) => {
        ellipse(ctx, 0.3, 0.43, 0.07, 0.1, "#35282d");
        ellipse(ctx, 0.7, 0.43, 0.07, 0.1, "#35282d");
      },
      "head",
    );
    add(1.21, 3.36, 0.4, 0.32, 0.14, 0.24, "#ff8a36", undefined, "ball");
  } else if (look.accessory === 4) {
    add(-0.62, 2.63, 0.61, 0.55, 0.36, 0.22, "#f15076", undefined, "ball");
    add(0.07, 2.63, 0.61, 0.55, 0.36, 0.22, "#f15076", undefined, "ball");
    add(-0.1, 2.69, 0.78, 0.2, 0.23, 0.14, "#ce315b", undefined, "ball");
  }
  const headOffset =
    accessory?.group === accessoryGroups.head ? hairTop - 0.15 : 0;
  for (const [
    x,
    y,
    z,
    w,
    h,
    d,
    color,
    paint,
    shape,
    lean,
    reach,
  ] of accessory?.pieces ?? []) {
    parts.push({
      x,
      y: y + headOffset,
      shape,
      lean,
      reach,
      z: accessory.group === accessoryGroups.face ? z + 0.14 : z,
      w,
      h,
      d,
      color,
      paint,
      paintBack: accessory?.view === "back" ? paint : undefined,
    });
  }
  return parts;
}

export function drawAvatar(
  canvas: HTMLCanvasElement,
  look: AvatarAppearance,
  portrait = false,
  angle = 20,
  focus?: AvatarFocus,
) {
  const ctx = canvas.getContext("2d");
  if (!ctx) return;
  const size = canvas.width;
  const accessory = avatarAccessories[look.accessory];
  const tallHat = accessory?.group === accessoryGroups.head;
  const tallHair = look.hair >= legacyPartCount;
  const costumeHead = look.hair >= firstCostumeHead;
  const costumeBottom = look.pants >= firstCostumeBottom;
  let zoom = portrait ? 0.29 : 0.151;
  let mid = portrait ? 4.12 : 2.82;
  if (focus === "shirt") {
    [zoom, mid] = [0.265, 2.18];
  } else if (focus === "pants") {
    [zoom, mid] = costumeBottom ? [0.214, 1.55] : [0.29, 1.02];
  } else if (portrait && costumeBottom) {
    [zoom, mid] = tallHat ? [0.125, 3.3] : [0.145, 2.92];
  } else if (portrait && accessory?.group === accessoryGroups.props) {
    // Include both hands and the prop in the saved profile image.
    [zoom, mid] = [0.19, 3.55];
  } else if (tallHat) {
    [zoom, mid] = tallHair
      ? portrait
        ? [0.2, 4.7]
        : [0.125, 3.3]
      : portrait
        ? [0.22, 4.5]
        : [0.135, 3.15];
  } else if (
    portrait &&
    (accessory?.group === accessoryGroups.neck || accessory?.view === "back")
  ) {
    [zoom, mid] = [0.215, 3.83];
  } else if (costumeHead) {
    [zoom, mid] = portrait ? [0.215, 4.23] : [0.144, 2.96];
  } else if (tallHair) {
    [zoom, mid] = portrait ? [0.255, 4.35] : [0.145, 2.98];
  }
  const bg = avatarSkinTones[look.skin].background;
  const gradient = ctx.createRadialGradient(
    size * 0.35,
    size * 0.19,
    0,
    size * 0.5,
    size * 0.5,
    size * 0.72,
  );
  gradient.addColorStop(
    0,
    avatarSkinTones[look.skin].color === "#faf8ed" ? "#e1ecfa" : "#fff9ed",
  );
  gradient.addColorStop(1, bg);
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, size, size);
  if (!portrait && !focus) {
    const sy = size * (0.51 + mid * zoom);
    ctx.save();
    ctx.translate(size / 2, sy);
    ctx.scale(size * zoom * 1.95, size * zoom * 0.41);
    const shadow = ctx.createRadialGradient(0, 0, 0, 0, 0, 1);
    shadow.addColorStop(0, "#37274559");
    shadow.addColorStop(1, "#37274500");
    ctx.fillStyle = shadow;
    ctx.fillRect(-1, -1, 2, 2);
    ctx.restore();
  }
  renderParts(ctx, model(look), angle, zoom, mid);
}

export function renderAvatarFile(look: AvatarAppearance) {
  const canvas = document.createElement("canvas");
  canvas.width = 360;
  canvas.height = 360;
  drawAvatar(canvas, look, true);
  return new Promise<File>((resolve, reject) =>
    canvas.toBlob(
      (blob) =>
        blob
          ? resolve(new File([blob], "avatar.png", { type: "image/png" }))
          : reject(new Error("Không thể tạo ảnh avatar.")),
      "image/png",
    ),
  );
}
