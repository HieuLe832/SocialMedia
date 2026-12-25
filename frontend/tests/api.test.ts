import { afterEach, describe, expect, it, vi } from "vitest";
import { ApiClient, ApiError } from "../src/api/client";

const account = {
  id: "me",
  username: "me",
  displayName: "Me",
  email: "me@example.com",
  bio: "",
  avatarUrl: null,
  createdAt: "",
};
const auth = (accessToken: string) => ({
  accessToken,
  accessTokenExpiresAt: "2099-01-01",
  user: account,
});
const json = (data: unknown, status = 200) =>
  new Response(JSON.stringify(data), { status });

afterEach(() => vi.restoreAllMocks());

it("observes HTTP responses without recording private request data", async () => {
  const observe = vi.fn();
  const client = new ApiClient(
    async () => json({ private: "response" }, 403),
    observe,
  );
  await expect(
    client.write("/posts/private-id/comments?query=secret", "POST", {
      content: "secret",
    }),
  ).rejects.toMatchObject({ status: 403 });
  expect(observe).toHaveBeenCalledWith({
    method: "POST",
    route: "/api/v1/posts/{id}/comments",
    status: 403,
    durationMs: expect.any(Number),
    timestamp: expect.any(Number),
  });
  expect(JSON.stringify(observe.mock.calls)).not.toMatch(/private|secret/);
});

it("observes connection errors while preserving the API error contract", async () => {
  const observe = vi.fn();
  const client = new ApiClient(async () => {
    throw new Error("private message");
  }, observe);
  await expect(client.get("/feed")).rejects.toMatchObject({ status: 0 });
  expect(observe).toHaveBeenCalledWith(
    expect.objectContaining({
      method: "GET",
      route: "/api/v1/feed",
      status: 0,
    }),
  );
});

describe("API session", () => {
  it("uses a single cookie refresh for simultaneous unauthorized requests", async () => {
    const fetch = vi.fn(async (url: string, init?: RequestInit) => {
      if (url.endsWith("/login")) return json(auth("old"));
      if (url.endsWith("/refresh")) {
        expect(new Headers(init?.headers).get("X-CSRF-Protection")).toBe("1");
        expect(init?.credentials).toBe("include");
        return json(auth("new"));
      }
      return new Headers(init?.headers).get("Authorization") === "Bearer new"
        ? json({ ok: true })
        : json({}, 401);
    });
    const client = new ApiClient(fetch);
    await client.login({ login: "me", password: "Password1" });
    expect(
      await Promise.all([client.get("/feed"), client.get("/notifications")]),
    ).toEqual([{ ok: true }, { ok: true }]);
    expect(
      fetch.mock.calls.filter(([url]) => url.endsWith("/refresh")),
    ).toHaveLength(1);
  });

  it("does not refresh on a login failure and surfaces validation messages", async () => {
    const fetch = vi.fn(async () =>
      json({ errors: { Password: ["Password is invalid."] } }, 401),
    );
    const client = new ApiClient(fetch);
    await expect(
      client.login({ login: "me", password: "invalid" }),
    ).rejects.toMatchObject({ status: 401, message: "Password is invalid." });
    expect(fetch).toHaveBeenCalledTimes(1);
  });

  it("clears the in-memory session when refresh is rejected", async () => {
    const fetch = vi.fn(async (url: string) =>
      url.endsWith("/login") ? json(auth("old")) : json({}, 401),
    );
    const client = new ApiClient(fetch);
    await client.login({ login: "me", password: "Password1" });
    await expect(client.get("/feed")).rejects.toBeInstanceOf(ApiError);
    expect(client.session).toBeNull();
  });

  it("handles empty responses and does not add JSON headers to avatar data", async () => {
    const fetch = vi.fn(async (_url: string, init?: RequestInit) => {
      expect(new Headers(init?.headers).has("Content-Type")).toBe(false);
      return new Response(null, { status: 204 });
    });
    const client = new ApiClient(fetch);
    await expect(
      client.request("/users/me/avatar", {
        method: "PUT",
        body: new FormData(),
      }),
    ).resolves.toBeUndefined();
  });
});

it("ignores a late profile response from a previous account", () => {
  const client = new ApiClient();
  const other = { ...account, id: "other", username: "other" };
  client.setSession({ ...auth("other"), user: other });
  client.updateAccount({ ...account, displayName: "Updated previous account" });
  expect(client.session?.user).toEqual(other);
});

it("honors Retry-After for reads without replaying writes or clearing a session", async () => {
  vi.useFakeTimers();
  try {
    const fetch = vi.fn(async (url: string) => {
      if (url.endsWith("/login")) return json(auth("old"));
      return new Response(JSON.stringify({ code: "rate_limited" }), {
        status: 429,
        headers: { "Retry-After": "30" },
      });
    });
    const client = new ApiClient(fetch);
    await client.login({ login: "me", password: "Password1" });
    await expect(client.get("/users/suggestions")).rejects.toMatchObject({
      status: 429,
      retryAfterSeconds: 30,
    });
    await expect(client.get("/users/suggestions")).rejects.toMatchObject({
      status: 429,
    });
    expect(fetch).toHaveBeenCalledTimes(2);
    vi.advanceTimersByTime(30_000);
    await expect(client.get("/users/suggestions")).rejects.toMatchObject({
      status: 429,
    });
    expect(fetch).toHaveBeenCalledTimes(3);
    await expect(client.refresh()).rejects.toMatchObject({ status: 429 });
    expect(client.session?.accessToken).toBe("old");
    expect(fetch).toHaveBeenCalledTimes(4);
  } finally {
    vi.useRealTimers();
  }
});
