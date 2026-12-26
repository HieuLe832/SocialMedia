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

type Point = [number, number, number];
type Box = {
  x: number;
  y: number;
  z: number;
  w: number;
  h: number;
  d: number;
  color: string;
  paint?: Paint;
  paintBack?: Paint;
  paintSide?: Paint;
  bias?: number;
};
type Surface = {
  corners: Point[];
  color: string;
  highlight: string;
  shadow: string;
  paint?: Paint;
  depth: number;
};

const shirtColors = ["#58a6e9", "#a68aed", "#ffce46", "#f2a8bc", "#37425c"];
const pantsColors = ["#47699e", "#6b8c54", "#9d72db", "#f1b2d0", "#42495a"];
const legacyHairHeights = [4.97, 5.54, 5.38, 5.51, 5.46];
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

function model(look: AvatarAppearance): Box[] {
  const boxes: Box[] = [];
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
    bias = 0,
  ) => boxes.push({ x, y, z, w, h, d, color, paint, bias });
  if (costumeBottom) {
    for (const [x, y, z, w, h, d, color, paint] of costumeBottom.pieces) {
      add(x, y, z, w, h, d, color, paint);
    }
  } else {
    const shorts = look.pants === 1 || pantsDesign?.shorts;
    for (const x of [-0.9, 0.07]) {
      add(
        x,
        0.12,
        -0.58,
        0.83,
        0.37,
        1.26,
        pantsDesign?.shoe ?? (look.pants === 2 ? "#f4aa50" : "#f4f0e7"),
        pantsDesign && shoeTexture(pantsDesign),
      );
      if (shorts) add(x, 0.48, -0.48, 0.81, 0.43, 0.95, color);
      const y = shorts ? 0.91 : 0.48;
      const paint = pantsDesign
        ? pantsTexture(pantsDesign, x > 0)
        : shorts
          ? undefined
          : pants(look);
      boxes.push({
        x,
        y,
        z: -0.48,
        w: 0.81,
        h: shorts ? 0.57 : 0.94,
        d: 0.95,
        color: bottoms,
        paint,
        paintSide: pantsDesign && paint,
      });
    }
  }
  boxes.push({
    x: -0.98,
    y: 1.43,
    z: -0.58,
    w: 1.96,
    h: 1.62,
    d: 1.19,
    color: top,
    paint: shirtDesign ? shirtTexture(shirtDesign, "front") : shirt(look),
    paintBack: shirtDesign && shirtTexture(shirtDesign, "back"),
    paintSide: shirtDesign && shirtTexture(shirtDesign, "sleeve"),
  });
  for (const x of [-1.64, 1.04]) {
    add(x, 1.58, -0.42, 0.58, 0.85, 0.84, color);
    const sleeve = shirtDesign && shirtTexture(shirtDesign, "sleeve");
    boxes.push({
      x,
      y: 2.42,
      z: -0.46,
      w: 0.58,
      h: 0.58,
      d: 0.92,
      color: shirtDesign?.pattern === "varsity" ? shirtDesign.trim : top,
      paint: sleeve,
      paintSide: sleeve,
      paintBack: sleeve,
    });
  }
  add(-0.33, 3, -0.25, 0.66, 0.39, 0.69, color);
  let hairTop = legacyHairHeights[look.hair];
  if (costumeHead) {
    hairTop = 0;
    for (const [index, piece] of costumeHead.pieces.entries()) {
      const [x, y, z, w, h, d, color, paint] = piece;
      hairTop = Math.max(hairTop, y + h);
      const texture =
        costumeHead.showFace && index === 0 ? face(look, true) : paint;
      add(x, y, z, w, h, d, color, texture, z >= 0.61 ? 0.1 : 0);
    }
  } else {
    add(-1, 3.32, -0.72, 2, 1.65, 1.53, color, face(look));
    if (look.hair === 1) {
      add(-1.04, 4.7, -0.78, 2.08, 0.4, 1.58, "#69432d");
      add(-0.92, 5.05, -0.68, 0.77, 0.37, 1.17, "#80563b");
      add(-0.11, 5.04, -0.55, 0.8, 0.5, 1.02, "#674433");
      add(0.61, 4.48, -0.76, 0.43, 0.54, 1.58, "#69432d");
      add(-0.99, 4.59, 0.6, 0.68, 0.34, 0.29, "#80563b");
    } else if (look.hair === 2) {
      add(-1.06, 4.71, -0.8, 2.12, 0.42, 1.66, "#e95b62");
      add(-0.62, 5.12, -0.56, 1.24, 0.26, 1.13, "#e95b62");
      add(-0.94, 4.71, 0.85, 1.86, 0.12, 0.62, "#f17c6e");
    } else if (look.hair === 3) {
      add(-1.04, 4.75, -0.77, 2.08, 0.28, 1.6, "#363746");
      for (const x of [-0.95, 0.48]) {
        add(x, 5.03, -0.35, 0.47, 0.48, 0.56, "#363746");
        add(x + 0.1, 5.08, 0.21, 0.28, 0.32, 0.07, "#ed96b8");
      }
    } else if (look.hair === 4) {
      add(-1.02, 4.73, -0.78, 2.04, 0.43, 1.59, "#ec81b0");
      add(-0.72, 5.12, -0.4, 0.61, 0.31, 0.8, "#f4a7cb");
      add(0.25, 5.12, -0.42, 0.54, 0.34, 0.82, "#f4a7cb");
      add(-1.27, 4.23, -0.53, 0.39, 0.73, 0.85, "#ec81b0");
      add(0.9, 4.23, -0.53, 0.39, 0.73, 0.85, "#ec81b0");
    }
    if (hairstyle) {
      const hair = hairstylePieces(hairstyle);
      hairTop = Math.max(...hair.map(({ y, h }) => y + h));
      boxes.push(...hair);
    }
  }
  if (look.accessory === 2) {
    const bandTop =
      hairstyle || costumeHead
        ? hairTop + 0.05
        : look.hair === 0
          ? 5.02
          : look.hair === 2
            ? 5.42
            : 5.58;
    add(-1.22, 3.88, -0.25, 0.27, 0.78, 0.79, "#3a4667");
    add(0.95, 3.88, -0.25, 0.27, 0.78, 0.79, "#3a4667");
    add(-1.13, bandTop, -0.22, 2.26, 0.15, 0.39, "#535f85", undefined, 0.25);
    add(-1.13, 4.63, -0.22, 0.13, bandTop - 4.63 + 0.02, 0.39, "#535f85");
    add(1, 4.63, -0.22, 0.13, bandTop - 4.63 + 0.02, 0.39, "#535f85");
  } else if (look.accessory === 3) {
    add(1.02, 3, -0.35, 0.66, 0.47, 0.71, "#ffcd3e");
    add(1.12, 3.4, -0.23, 0.45, 0.44, 0.51, "#ffdc48", (ctx) => {
      ellipse(ctx, 0.3, 0.43, 0.07, 0.1, "#35282d");
      ellipse(ctx, 0.7, 0.43, 0.07, 0.1, "#35282d");
    });
    add(1.21, 3.42, 0.28, 0.29, 0.14, 0.21, "#ff8a36");
  } else if (look.accessory === 4) {
    add(-0.62, 2.63, 0.61, 0.55, 0.36, 0.22, "#f15076");
    add(0.07, 2.63, 0.61, 0.55, 0.36, 0.22, "#f15076");
    add(-0.1, 2.69, 0.78, 0.2, 0.23, 0.14, "#ce315b");
  }
  const accessory = avatarAccessories[look.accessory];
  const headOffset = accessory?.group === accessoryGroups.head ? hairTop : 0;
  for (const [x, y, z, w, h, d, color, paint] of accessory?.pieces ?? []) {
    boxes.push({
      x,
      y: y + headOffset,
      z,
      w,
      h,
      d,
      color,
      paint,
      paintBack: accessory?.view === "back" ? paint : undefined,
      bias: z >= 0.61 ? 0.1 : 0,
    });
  }
  return boxes;
}

function shade(hex: string, amount: number) {
  const rgb = [1, 3, 5].map((index) =>
    Math.max(
      0,
      Math.min(
        255,
        Math.round(parseInt(hex.slice(index, index + 2), 16) * amount),
      ),
    ),
  );
  return `rgb(${rgb.join(",")})`;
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
  const yaw = (angle * Math.PI) / 180;
  const sin = Math.sin(yaw),
    cos = Math.cos(yaw);
  const tilt = 0.29;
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
  const scale = size * zoom;
  const project = ([x, y, z]: Point): [number, number] => [
    size / 2 + (x * cos - z * sin) * scale,
    size * 0.51 + (-y + mid + (x * sin + z * cos) * tilt) * scale,
  ];
  const depth = ([x, y, z]: Point) => x * sin + z * cos + y * tilt;
  const bg = avatarSkinTones[look.skin].background;
  const gradient = ctx.createRadialGradient(
    size * 0.35,
    size * 0.19,
    0,
    size * 0.5,
    size * 0.5,
    size * 0.72,
  );
  gradient.addColorStop(0, "#fff9ed");
  gradient.addColorStop(1, bg);
  ctx.fillStyle = gradient;
  ctx.fillRect(0, 0, size, size);
  if (!portrait) {
    const [sx, sy] = project([0, 0, 0]);
    ctx.save();
    ctx.filter = `blur(${size * 0.011}px)`;
    ellipse(ctx, sx, sy + size * 0.018, size * 0.29, size * 0.042, "#37445b29");
    ctx.restore();
  }
  const surfaces: Surface[] = [];
  for (const {
    x,
    y,
    z,
    w,
    h,
    d,
    color,
    paint,
    paintBack,
    paintSide,
    bias = 0,
  } of model(look)) {
    const a: Point = [x, y + h, z + d],
      b: Point = [x + w, y + h, z + d],
      c: Point = [x + w, y, z + d],
      e: Point = [x, y, z + d];
    const backA: Point = [x, y + h, z],
      backB: Point = [x + w, y + h, z],
      backC: Point = [x + w, y, z],
      backE: Point = [x, y, z];
    const add = (corners: Point[], light: number, paint?: Paint) =>
      surfaces.push({
        corners,
        color: shade(color, light),
        highlight: shade(color, light * 1.08),
        shadow: shade(color, light * 0.91),
        paint,
        depth:
          corners.reduce((sum, p) => sum + depth(p), 0) / corners.length + bias,
      });
    if (cos >= 0) add([a, b, c, e], 0.99, paint);
    else add([backB, backA, backE, backC], 0.9, paintBack);
    add([backA, backB, b, a], 1.15);
    if (sin >= 0) add([b, backB, backC, c], 0.76, paintSide);
    else add([backA, a, e, backE], 0.8, paintSide);
  }
  surfaces.sort((a, b) => a.depth - b.depth);
  for (const surface of surfaces) {
    const points = surface.corners.map(project);
    const [first, , opposite] = points;
    const finish = ctx.createLinearGradient(
      first[0],
      first[1],
      opposite[0],
      opposite[1],
    );
    finish.addColorStop(0, surface.highlight);
    finish.addColorStop(1, surface.shadow);
    ctx.fillStyle = finish;
    ctx.strokeStyle = surface.color;
    ctx.lineWidth = 1;
    ctx.beginPath();
    points.forEach(([x, y], i) => (i ? ctx.lineTo(x, y) : ctx.moveTo(x, y)));
    ctx.closePath();
    ctx.fill();
    ctx.stroke();
    if (surface.paint) {
      const [tl, tr, , bl] = points;
      ctx.save();
      ctx.transform(
        tr[0] - tl[0],
        tr[1] - tl[1],
        bl[0] - tl[0],
        bl[1] - tl[1],
        tl[0],
        tl[1],
      );
      surface.paint(ctx);
      ctx.restore();
    }
  }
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
