import { avatarSkinFromUrl, defaultAvatarSkin } from "./avatar-skins";

export const catalog = [
  {
    key: "skin",
    label: "Màu da",
    items: ["Vàng cổ điển", "Kem", "Caramel", "Nâu", "Người ngoài hành tinh"],
  },
  {
    key: "face",
    label: "Khuôn mặt",
    items: ["Mặt ngố", "Cười hết cỡ", "Hết pin", "Hốt hoảng", "Lêu lêu"],
  },
  {
    key: "hair",
    label: "Tóc & mũ",
    items: ["Đầu trơn", "Tóc rối", "Mũ lưỡi trai", "Tai mèo", "Tóc hồng"],
  },
  {
    key: "shirt",
    label: "Áo",
    items: ["Áo xanh", "Hoodie", "Vịt vàng", "Pijama", "Vest tí hon"],
  },
  {
    key: "pants",
    label: "Quần & giày",
    items: ["Jean", "Quần short", "Quần tím", "Chấm bi", "Quần đen"],
  },
  {
    key: "accessory",
    label: "Phụ kiện",
    items: ["Không", "Kính ngố", "Tai nghe", "Vịt trên vai", "Nơ siêu to"],
  },
] as const;

export type AvatarCategory = (typeof catalog)[number]["key"];
export type AvatarAppearance = Record<AvatarCategory, number>;

const looks: Record<string, string> = {
  sunny: "001000",
  skater: "112110",
  gamer: "121202",
  explorer: "243011",
  robot: "430221",
  astronaut: "131303",
  forest: "241402",
  street: "342144",
};

export function encodeAppearance(appearance: AvatarAppearance) {
  return catalog.map(({ key }) => appearance[key]).join("");
}

export function decodeAppearance(code: string): AvatarAppearance {
  return Object.fromEntries(
    catalog.map(({ key }, index) => [key, Number(code[index])]),
  ) as AvatarAppearance;
}

export function catalogCodeFromUrl(url: string | null) {
  return url?.match(
    /^\/uploads\/avatars\/catalog-([0-4]{6})-[a-f0-9]{32}\.(?:png|webp|jpg)$/,
  )?.[1];
}

export function appearanceFromUrl(url: string | null, identity: string) {
  const code = catalogCodeFromUrl(url);
  if (code) return decodeAppearance(code);
  return decodeAppearance(
    looks[avatarSkinFromUrl(url) ?? defaultAvatarSkin(identity)],
  );
}

export function randomAppearance() {
  return Object.fromEntries(
    catalog.map(({ key, items }) => [
      key,
      Math.floor(Math.random() * items.length),
    ]),
  ) as AvatarAppearance;
}
