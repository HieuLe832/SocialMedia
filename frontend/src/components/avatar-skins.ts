export const avatarSkins = [
  { id: "sunny", name: "Noob" },
  { id: "skater", name: "Cười xỉu" },
  { id: "gamer", name: "Hết pin" },
  { id: "explorer", name: "Mèo ngố" },
  { id: "robot", name: "Alien" },
  { id: "astronaut", name: "Hội vịt" },
  { id: "forest", name: "Sếp lêu lêu" },
  { id: "street", name: "Nơ hồng" },
] as const;

export type AvatarSkin = (typeof avatarSkins)[number]["id"];

export function avatarSkinUrl(skin: AvatarSkin) {
  return `/uploads/avatar-skins/${skin}.webp`;
}

export function avatarSkinFromUrl(url: string | null) {
  return avatarSkins.find((skin) => avatarSkinUrl(skin.id) === url)?.id;
}

export function defaultAvatarSkin(identity: string) {
  const hash = Array.from(identity).reduce(
    (value, character) => Math.imul(31, value) + character.charCodeAt(0),
    0,
  );
  return avatarSkins[(hash >>> 0) % avatarSkins.length].id;
}
