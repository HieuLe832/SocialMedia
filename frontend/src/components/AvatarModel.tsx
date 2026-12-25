import { useEffect, useRef } from "react";
import type { AvatarAppearance } from "./avatar-catalog";
import { drawAvatar } from "./avatar-renderer";

export function AvatarModel({
  appearance,
  portrait = false,
  angle = 20,
  size = 360,
}: {
  appearance: AvatarAppearance;
  portrait?: boolean;
  angle?: number;
  size?: number;
}) {
  const ref = useRef<HTMLCanvasElement>(null);
  const { skin, face, hair, shirt, pants, accessory } = appearance;
  useEffect(() => {
    if (ref.current)
      drawAvatar(
        ref.current,
        { skin, face, hair, shirt, pants, accessory },
        portrait,
        angle,
      );
  }, [skin, face, hair, shirt, pants, accessory, portrait, angle]);
  return <canvas ref={ref} width={size} height={size} aria-hidden="true" />;
}
