import {
  avatarSkinFromUrl,
  avatarSkins,
  defaultAvatarSkin,
} from "./avatar-skins";
import { avatarAccessories } from "./avatar-accessories";
import {
  avatarHairstyles,
  avatarSkinTones,
  pixelFaces,
} from "./avatar-features";
import { texturedPants, texturedShirts } from "./avatar-clothing";

import { costumeBottoms, costumeHeads } from "./avatar-meme-costumes";
import { illustratedFaces } from "./avatar-expressions";
import { reactionFaces } from "./avatar-reactions";

export const legacyPartCount = 5;
export const firstCostumeHead = legacyPartCount + avatarHairstyles.length;
export const firstCostumeBottom = legacyPartCount + texturedPants.length;

export function coversFace(hair: number) {
  const head = costumeHeads[hair - firstCostumeHead];
  return !!head && !head.showFace;
}

const lastLegacyAccessory = 40;
const expandedPrefix = "v2";

export const catalog = [
  {
    key: "skin",
    label: "Màu da",
    items: avatarSkinTones.map(({ name }) => name),
  },
  {
    key: "face",
    label: "Khuôn mặt",
    items: [
      "Mặt ngố",
      "Cười hết cỡ",
      "Hết pin",
      "Hốt hoảng",
      "Lêu lêu",
      ...pixelFaces.map(({ name }) => name),
      ...reactionFaces.map(({ name }) => name),
      ...illustratedFaces.map(({ name }) => name),
    ],
  },
  {
    key: "hair",
    label: "Tóc & đầu",
    items: [
      "Đầu trơn",
      "Tóc rối",
      "Mũ lưỡi trai",
      "Tai mèo",
      "Tóc hồng",
      ...avatarHairstyles.map(({ name }) => name),
      ...costumeHeads.map(({ name }) => name),
    ],
  },
  {
    key: "shirt",
    label: "Áo",
    items: [
      "Áo xanh",
      "Hoodie",
      "Vịt vàng",
      "Pijama",
      "Vest tí hon",
      ...texturedShirts.map(({ name }) => name),
    ],
  },
  {
    key: "pants",
    label: "Quần & giày",
    items: [
      "Jean",
      "Quần short",
      "Quần tím",
      "Chấm bi",
      "Quần đen",
      ...texturedPants.map(({ name }) => name),
      ...costumeBottoms.map(({ name }) => name),
    ],
  },
  {
    key: "accessory",
    label: "Phụ kiện",
    items: avatarAccessories.map(({ name }) => name),
  },
] as const;

export type AvatarCategory = (typeof catalog)[number]["key"];
export type AvatarAppearance = Record<AvatarCategory, number>;

const looks = {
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
  const parts = catalog.map(({ key }) => appearance[key]);
  const basicParts = parts.slice(0, -1);
  const accessory = appearance.accessory;
  if (
    basicParts.every((id) => id < legacyPartCount) &&
    accessory <= lastLegacyAccessory
  ) {
    return `${basicParts.join("")}${accessory}`;
  }
  return (
    expandedPrefix + parts.map((id) => String(id).padStart(2, "0")).join("")
  );
}

function decodeAppearance(code: string): AvatarAppearance {
  const expanded = code.startsWith(expandedPrefix);
  return Object.fromEntries(
    catalog.map(({ key }, index) => {
      const digits = expanded
        ? code.slice(2 + index * 2, 4 + index * 2)
        : key === "accessory"
          ? code.slice(index)
          : code[index];
      return [key, Number(digits)];
    }),
  ) as AvatarAppearance;
}

export function catalogCodeFromUrl(url: string | null) {
  const code = url?.match(
    /^\/uploads\/avatars\/catalog-([0-4]{5}(?:[0-4]|[0-9]{2})|v2[0-9]{12})-[a-f0-9]{32}\.(?:png|webp|jpg)$/,
  )?.[1];
  if (!code) return;
  const appearance = decodeAppearance(code);
  if (catalog.some(({ key, items }) => appearance[key] >= items.length)) return;
  if (encodeAppearance(appearance) === code) return code;
}

export function appearanceFromUrl(url: string | null, identity: string) {
  const code = catalogCodeFromUrl(url);
  if (code) return decodeAppearance(code);
  return decodeAppearance(
    looks[avatarSkinFromUrl(url) ?? defaultAvatarSkin(identity)],
  );
}

// The six numbers follow catalog order: skin, face, hair, shirt, pants, accessory.
const themedOutfits: readonly [
  string,
  readonly [number, number, number, number, number, number],
][] = [
  ["Ngày mưa", [6, 7, 7, 23, 8, 9]],
  ["Tiệm bánh dâu", [9, 10, 13, 6, 12, 49]],
  ["Đêm ngắm sao", [28, 16, 10, 7, 10, 48]],
  ["Nhà thám hiểm", [11, 9, 5, 18, 7, 34]],
  ["Phi công sao Thổ", [24, 21, 6, 8, 16, 44]],
  ["Ngày ở bến cảng", [8, 25, 8, 21, 6, 41]],
  ["Buổi diễn bí mật", [17, 28, 18, 28, 13, 27]],
  ["Vườn xương rồng", [25, 17, 12, 10, 8, 38]],
  ["Nhân viên tiệm hoa", [10, 5, 15, 24, 7, 42]],
  ["Đường trượt băng", [20, 8, 6, 25, 19, 40]],
  ["Tay trượt ván", [13, 11, 17, 19, 5, 51]],
  ["Bữa tiệc pixel", [22, 22, 20, 14, 14, 45]],
  ["Rô-bốt sân tập", [24, 26, 0, 26, 15, 36]],
  ["Cáo cuối thu", [12, 23, 19, 27, 16, 46]],
  ["Bướm hoàng hôn", [21, 15, 14, 16, 18, 52]],
  ["Cuối tuần ở biển", [19, 27, 16, 11, 17, 0]],
  ["Hamster mặt lạnh", [24, 30, 21, 29, 20, 0]],
  ["Hamster cười xỉu", [10, 37, 22, 30, 11, 0]],
  ["Bác sĩ bồ câu", [24, 38, 23, 31, 4, 53]],
  ["T-Rex ngồi bồn cầu", [25, 33, 24, 33, 21, 0]],
  ["Ca đêm ở quán gà", [0, 29, 25, 32, 6, 0]],
  ["Mèo mất tín hiệu", [27, 35, 26, 34, 10, 0]],
  ["Cá đang tải", [23, 32, 27, 35, 17, 0]],
  ["Chủ tịch ghế nhựa", [10, 29, 5, 32, 22, 0]],
  ["Ngỗng cướp bữa trưa", [8, 34, 10, 35, 5, 54]],
  ["Sếp nồi cơm", [24, 38, 28, 17, 15, 0]],
  ["Hamster trúng số", [29, 47, 29, 38, 11, 55]],
  ["Hamster thất tình", [29, 48, 29, 38, 22, 56]],
  ["Đang trực tiếp, đừng cười", [12, 39, 0, 37, 26, 2]],
  ["Cố giữ bình tĩnh", [30, 40, 0, 41, 2, 2]],
  ["Thu ngân hết ca", [29, 42, 32, 36, 23, 57]],
  ["Sáu hay bảy?", [10, 41, 1, 39, 6, 63]],
  ["Khỉ không biết gì", [11, 41, 34, 40, 22, 0]],
  ["Sếp nhìn thấy rồi", [10, 41, 33, 17, 26, 58]],
  ["Bác sĩ quên đeo kính", [24, 38, 38, 31, 4, 53]],
  ["Cá mập chạy bộ", [20, 33, 36, 43, 24, 0]],
  ["Bình thường mà", [10, 40, 35, 44, 25, 0]],
  ["Tôm chờ tan ca", [22, 32, 39, 45, 26, 0]],
  ["Mì tôm chính hiệu", [22, 42, 39, 43, 27, 0]],
  ["Gõ cửa lúc ba giờ", [11, 33, 37, 46, 4, 57]],
  ["Mèo ngủ trong xe", [10, 38, 40, 32, 23, 59]],
  ["Chủ tiệm gà MFC", [0, 38, 25, 47, 22, 0]],
  ["Đỉnh cao điện ảnh", [32, 43, 0, 42, 4, 62]],
  ["Khóc hết nước mắt", [29, 48, 30, 38, 27, 64]],
  ["Dưa hấu biết đi", [29, 49, 31, 38, 24, 0]],
  ["Hề kẹt xe", [29, 44, 0, 40, 23, 60]],
];

export const avatarOutfits = [
  ...avatarSkins.map(({ id, name }) => ({
    name,
    appearance: decodeAppearance(looks[id]),
  })),
  ...themedOutfits.map(([name, parts]) => ({
    name,
    appearance: Object.fromEntries(
      catalog.map(({ key }, index) => [key, parts[index]]),
    ) as AvatarAppearance,
  })),
];

export function randomAppearance() {
  return Object.fromEntries(
    catalog.map(({ key, items }) => [
      key,
      Math.floor(Math.random() * items.length),
    ]),
  ) as AvatarAppearance;
}
