export const avatarSkins = [
  { id: "sunny", name: "Sunny" },
  { id: "skater", name: "Skater" },
  { id: "gamer", name: "Gamer" },
  { id: "explorer", name: "Explorer" },
  { id: "robot", name: "Robot" },
  { id: "astronaut", name: "Astronaut" },
  { id: "forest", name: "Forest" },
  { id: "street", name: "Street" },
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
