import { expect, test } from "@playwright/test";

test("the bare head curves in at the crown in both views", async ({ page }) => {
  await page.goto("/register");
  const views = await page.evaluate(async () => {
    const renderer = "/src/components/avatar-renderer.ts";
    const { drawAvatar } = await import(/* @vite-ignore */ renderer);
    const canvas = document.createElement("canvas");
    canvas.width = canvas.height = 360;
    const ctx = canvas.getContext("2d")!;
    // The classic yellow skin stands out against the blue backdrop and shirt.
    const look = {
      skin: 0,
      face: 0,
      hair: 0,
      shirt: 0,
      pants: 0,
      accessory: 0,
    };
    return [false, true].map((portrait) => {
      drawAvatar(canvas, look, portrait, 0);
      const { data } = ctx.getImageData(0, 0, 360, 360);
      const widths: number[] = [];
      for (let y = 0; y < (portrait ? 260 : 150); y++) {
        let left = 360;
        let right = -1;
        for (let x = 0; x < 360; x++) {
          const i = (y * 360 + x) * 4;
          if (data[i] - data[i + 2] > 75) {
            left = Math.min(x, left);
            right = x;
          }
        }
        if (right >= left) widths.push(right - left + 1);
      }
      return {
        crown: widths[4],
        widest: Math.max(...widths),
        middle: widths[Math.floor(widths.length / 2)],
      };
    });
  });
  for (const { crown, widest, middle } of views) {
    expect(widest).toBeGreaterThan(90);
    expect(middle).toBeGreaterThan(widest * 0.85);
    expect(crown).toBeLessThan(widest * 0.75);
  }
});

test("two-handed props replace the hanging hands", async ({ page }) => {
  await page.goto("/register");
  const hands = await page.evaluate(async () => {
    const renderer = "/src/components/avatar-renderer.ts";
    const { drawAvatar } = await import(/* @vite-ignore */ renderer);
    const canvas = document.createElement("canvas");
    canvas.width = canvas.height = 360;
    const ctx = canvas.getContext("2d")!;
    return [0, 63, 64].map((accessory) => {
      drawAvatar(
        canvas,
        { skin: 0, face: 0, hair: 0, shirt: 0, pants: 0, accessory },
        false,
        0,
      );
      // Test for yellow skin beside the hips, below the raised arms.
      return [102, 244].map((x) => {
        const [red, , blue] = ctx.getImageData(x, 249, 1, 1).data;
        return red - blue > 75;
      });
    });
  });
  expect(hands).toEqual([
    [true, true],
    [false, false],
    [false, false],
  ]);
});
