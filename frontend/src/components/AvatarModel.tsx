import { useEffect, useRef } from "react";
import type { AvatarAppearance } from "./avatar-catalog";
import { type AvatarFocus, drawAvatar } from "./avatar-renderer";

export function AvatarModel({
  appearance,
  portrait = false,
  angle = 20,
  size = 360,
  focus,
  lazy = false,
}: {
  appearance: AvatarAppearance;
  portrait?: boolean;
  angle?: number;
  size?: number;
  focus?: AvatarFocus;
  lazy?: boolean;
}) {
  const ref = useRef<HTMLCanvasElement>(null);
  const { skin, face, hair, shirt, pants, accessory } = appearance;
  useEffect(() => {
    const canvas = ref.current;
    if (!canvas) return;
    const draw = () =>
      drawAvatar(
        canvas,
        { skin, face, hair, shirt, pants, accessory },
        portrait,
        angle,
        focus,
      );
    if (!lazy || typeof IntersectionObserver === "undefined") return draw();
    const observer = new IntersectionObserver(([entry]) => {
      if (!entry.isIntersecting) return;
      observer.disconnect();
      draw();
    });
    observer.observe(canvas);
    return () => observer.disconnect();
  }, [
    lazy,
    skin,
    face,
    hair,
    shirt,
    pants,
    accessory,
    portrait,
    angle,
    focus,
    size,
  ]);
  return <canvas ref={ref} width={size} height={size} aria-hidden="true" />;
}
