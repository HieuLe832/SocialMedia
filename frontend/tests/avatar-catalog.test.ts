import { expect, it } from "vitest";
import {
  appearanceFromUrl,
  avatarOutfits,
  catalog,
  catalogCodeFromUrl,
  encodeAppearance,
} from "../src/components/avatar-catalog";

const avatarUrl = (code: string) =>
  `/uploads/avatars/catalog-${code}-${"a".repeat(32)}.png`;

it("round-trips new catalog options in every slot", () => {
  const appearance = {
    skin: 28,
    face: 28,
    hair: 20,
    shirt: 28,
    pants: 20,
    accessory: 52,
  };
  const code = encodeAppearance(appearance);
  expect(code).toBe("v2282820282052");
  expect(catalogCodeFromUrl(avatarUrl(code))).toBe(code);
  expect(appearanceFromUrl(avatarUrl(code), "alice")).toEqual(appearance);
});

it.each(["012344", "0123440"])("keeps saved code %s compatible", (code) => {
  expect(encodeAppearance(appearanceFromUrl(avatarUrl(code), "alice"))).toBe(
    code,
  );
});

it.each([
  "0123404",
  "0123441",
  "v2332820282052",
  "v2285520282052",
  "v2282841282052",
  "v2282820482052",
  "v2282820282852",
  "v2282820282065",
  "v228282028205",
  "v22828202820x2",
  "v2000000000000",
])("rejects invalid or noncanonical catalog code %s", (code) => {
  expect(catalogCodeFromUrl(avatarUrl(code))).toBeUndefined();
});

it("uses the six catalog categories and offers valid, distinct outfits", () => {
  expect(catalog.map(({ items }) => items.length)).toEqual([
    33, 55, 41, 48, 28, 65,
  ]);
  expect(avatarOutfits).toHaveLength(54);
  const codes = avatarOutfits.map(({ appearance }) => {
    const code = encodeAppearance(appearance);
    expect(appearanceFromUrl(avatarUrl(code), "alice")).toEqual(appearance);
    return code;
  });
  expect(new Set(codes).size).toBe(avatarOutfits.length);
});

it("mixes the hamster head, T-Rex shirt, toilet and doctor prop independently", () => {
  const appearance = {
    skin: 25,
    face: 33,
    hair: 21,
    shirt: 33,
    pants: 21,
    accessory: 53,
  };
  const code = encodeAppearance(appearance);
  expect(code).toBe("v2253321332153");
  expect(appearanceFromUrl(avatarUrl(code), "alice")).toEqual(appearance);
  expect(avatarOutfits.some(({ name }) => name === "T-Rex ngồi bồn cầu")).toBe(
    true,
  );
});

it("keeps the last option in every slot wearable with the other new parts", () => {
  const look = {
    skin: 32,
    face: 54,
    hair: 40,
    shirt: 47,
    pants: 27,
    accessory: 64,
  };
  expect(appearanceFromUrl(avatarUrl("v2325440472764"), "alice")).toEqual(look);
  for (const { items } of catalog)
    expect(new Set(items).size).toBe(items.length);
});
