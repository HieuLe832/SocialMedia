// @vitest-environment jsdom
import {
  cleanup,
  fireEvent,
  render,
  screen,
  waitFor,
  within,
} from "@testing-library/react";
import { MemoryRouter } from "react-router-dom";
import { QueryClient, QueryClientProvider } from "@tanstack/react-query";
import { afterEach, beforeEach, expect, it, vi } from "vitest";
import { AuthProvider } from "../src/app/auth";
import { AppRoutes } from "../src/app/App";
import { api } from "../src/api/client";
import { AvatarModel } from "../src/components/AvatarModel";
import { avatarOutfits } from "../src/components/avatar-catalog";
import { Avatar } from "../src/components/ui";
import { HubConnectionBuilder, type HubConnection } from "@microsoft/signalr";

const user = {
  id: "me",
  username: "hieu",
  displayName: "Hiếu",
  email: "h@example.com",
  bio: "",
  avatarUrl: null,
  createdAt: "",
};
const login = {
  accessToken: "token",
  accessTokenExpiresAt: "2099-01-01",
  user,
};
const post = {
  id: "p1",
  author: user,
  content: "Bài viết thử",
  createdAt: "2026-12-23T12:00:00Z",
  updatedAt: null,
  likeCount: 0,
  commentCount: 0,
  isLikedByMe: false,
  isBookmarkedByMe: false,
  bookmarkedAt: null,
  isPinned: false,
  hasImage: false,
};

function renderApp(path = "/") {
  const query = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  });
  return render(
    <QueryClientProvider client={query}>
      <AuthProvider>
        <MemoryRouter
          initialEntries={[path]}
          future={{ v7_startTransition: true, v7_relativeSplatPath: true }}
        >
          <AppRoutes />
        </MemoryRouter>
      </AuthProvider>
    </QueryClientProvider>,
  );
}
beforeEach(() => {
  vi.spyOn(HTMLCanvasElement.prototype, "getContext").mockReturnValue(null);
  vi.spyOn(HubConnectionBuilder.prototype, "build").mockReturnValue({
    on: vi.fn(),
    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    start: vi.fn().mockResolvedValue(undefined),
    stop: vi.fn().mockResolvedValue(undefined),
  } as unknown as HubConnection);
});
afterEach(() => {
  cleanup();
  vi.restoreAllMocks();
  api.clear();
});

it("draws a deferred catalog thumbnail only when it scrolls into view", () => {
  let visible: () => void;
  const disconnect = vi.fn();
  vi.stubGlobal(
    "IntersectionObserver",
    class {
      constructor(callback: IntersectionObserverCallback) {
        visible = () =>
          callback(
            [{ isIntersecting: true } as IntersectionObserverEntry],
            this as unknown as IntersectionObserver,
          );
      }
      observe() {}
      disconnect = disconnect;
    },
  );
  try {
    const view = render(
      <AvatarModel appearance={avatarOutfits[0].appearance} lazy />,
    );
    expect(HTMLCanvasElement.prototype.getContext).not.toHaveBeenCalled();
    visible!();
    expect(HTMLCanvasElement.prototype.getContext).toHaveBeenCalledTimes(1);
    expect(disconnect).toHaveBeenCalled();
    view.unmount();
  } finally {
    vi.unstubAllGlobals();
  }
});

it("uses the updated default avatar when a stored avatar is a one-pixel placeholder", () => {
  const { container } = render(
    <Avatar user={{ ...user, avatarUrl: "/uploads/avatars/pixel.png" }} />,
  );
  const avatar = container.querySelector("img")!;
  Object.defineProperty(avatar, "naturalWidth", { value: 1 });
  fireEvent.load(avatar);
  expect(container.querySelector("img")).toBeNull();
  expect(
    container.querySelector(".avatar-illustration")?.getAttribute("style"),
  ).toContain(".webp?v=3");
});

it("mixes catalog parts and saves the rendered avatar with the selected appearance", async () => {
  api.setSession(login);
  let account = { ...user, avatarUrl: null as string | null };
  vi.spyOn(api, "get").mockImplementation(async (path) =>
    path === "/users/me" ? account : { items: [], unreadCount: 0 },
  );
  vi.spyOn(HTMLCanvasElement.prototype, "toBlob").mockImplementation(
    (callback) => callback(new Blob(["avatar"], { type: "image/png" })),
  );
  const request = vi
    .spyOn(api, "request")
    .mockImplementation(async (path, init) => {
      expect(path).toBe("/users/me/avatar");
      const data = init?.body as FormData;
      expect(data.get("image")).toBeInstanceOf(File);
      account = {
        ...account,
        avatarUrl: `/uploads/avatars/catalog-${data.get("catalog")}-${"a".repeat(32)}.png`,
      };
      return account;
    });
  renderApp("/settings");
  const studio = within(
    await screen.findByRole("region", { name: "Ảnh đại diện" }),
  );
  fireEvent.click(studio.getByRole("button", { name: "Lêu lêu" }));
  fireEvent.click(studio.getByRole("button", { name: "Tóc & đầu" }));
  fireEvent.click(studio.getByRole("button", { name: "Tai mèo" }));
  expect(
    studio.getByRole("button", { name: "Tai mèo", pressed: true }),
  ).toBeTruthy();
  fireEvent.click(studio.getByRole("button", { name: "Khuôn mặt" }));
  expect(
    studio.getByRole("button", { name: "Lêu lêu", pressed: true }),
  ).toBeTruthy();
  expect(request).not.toHaveBeenCalled();
  fireEvent.click(studio.getByRole("button", { name: "Lưu avatar" }));
  await studio.findByText("Đã cập nhật ảnh đại diện.");
  expect(api.session?.user.avatarUrl).toMatch(/catalog-[0-4]43[0-4]{3}-/);
  expect(
    studio.getByRole("button", { name: "Lêu lêu", pressed: true }),
  ).toBeTruthy();
});

it("saves an expanded accessory and reopens its group with the accessory selected", async () => {
  const avatarUrl = (code: string) =>
    `/uploads/avatars/catalog-${code}-${"a".repeat(32)}.png`;
  let account = { ...user, avatarUrl: avatarUrl("012342") };
  api.setSession({ ...login, user: account });
  vi.spyOn(api, "get").mockImplementation(async (path) =>
    path === "/users/me" ? account : { items: [], unreadCount: 0 },
  );
  vi.spyOn(HTMLCanvasElement.prototype, "toBlob").mockImplementation(
    (callback) => callback(new Blob(["avatar"], { type: "image/png" })),
  );
  vi.spyOn(api, "request").mockImplementation(async (path, init) => {
    expect(path).toBe("/users/me/avatar");
    const data = init?.body as FormData;
    expect(data.get("image")).toBeInstanceOf(File);
    expect(data.get("catalog")).toBe("0123440");
    account = { ...account, avatarUrl: avatarUrl("0123440") };
    return account;
  });

  const openAccessories = async () => {
    const studio = within(
      await screen.findByRole("region", { name: "Ảnh đại diện" }),
    );
    fireEvent.click(studio.getByRole("button", { name: "Phụ kiện" }));
    return studio;
  };
  const view = renderApp("/settings");
  const studio = await openAccessories();
  expect(
    studio.getByRole("button", { name: "Tai nghe", pressed: true }),
  ).toBeTruthy();
  // Re-selecting the current part lets an older portrait be rendered again.
  fireEvent.click(studio.getByRole("button", { name: "Tai nghe" }));
  expect(
    (studio.getByRole("button", { name: "Lưu avatar" }) as HTMLButtonElement)
      .disabled,
  ).toBe(false);
  fireEvent.click(studio.getByRole("button", { name: "Vai & lưng" }));
  fireEvent.click(studio.getByRole("button", { name: "Đôi cánh băng" }));
  fireEvent.click(studio.getByRole("button", { name: "Lưu avatar" }));
  await studio.findByText("Đã cập nhật ảnh đại diện.");
  view.unmount();

  renderApp("/settings");
  const reopened = await openAccessories();
  expect(
    reopened.getByRole("button", { name: "Đôi cánh băng", pressed: true }),
  ).toBeTruthy();
  expect(
    (reopened.getByRole("button", { name: "Lưu avatar" }) as HTMLButtonElement)
      .disabled,
  ).toBe(true);
});

it("redirects guests to login and supports navigation to registration", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/bookmarks");
  expect(
    await screen.findByRole("heading", { name: "Đăng nhập" }),
  ).toBeTruthy();
  fireEvent.click(screen.getByRole("link", { name: "Đăng ký" }));
  expect(
    await screen.findByRole("heading", { name: "Tạo tài khoản" }),
  ).toBeTruthy();
});

it("shows the login and system pages without an app identity", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  const { container } = renderApp("/login");
  await screen.findByRole("heading", { name: "Đăng nhập" });
  expect(container.textContent).not.toMatch(/mạch/i);
  expect(container.querySelector('[data-mach-icon="brand"]')).toBeNull();
  expect(
    container.querySelector(".auth-illustration [data-activity-face]"),
  ).toBeTruthy();
  fireEvent.click(screen.getByRole("link", { name: "Kiến trúc hệ thống" }));
  await screen.findByRole("heading", { name: "Kiến trúc hệ thống" });
  expect(container.textContent).not.toMatch(/mạch/i);
  expect(container.querySelector('[data-mach-icon="brand"]')).toBeNull();
  expect(
    screen.getByRole("link", { name: "Về trang chủ" }).getAttribute("href"),
  ).toBe("/");
});

it("opens the system map from login and explores its architecture and request flows", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/login");
  fireEvent.click(
    await screen.findByRole("link", { name: "Kiến trúc hệ thống" }),
  );
  expect(
    screen.getByRole("heading", { name: "Kiến trúc hệ thống" }),
  ).toBeTruthy();
  expect(screen.getByText("PostgreSQL 17")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Clean Architecture" }));
  fireEvent.click(screen.getByRole("button", { name: /Infrastructure/ }));
  expect(screen.getByText("ServiceRegistration.cs")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Luồng request" }));
  expect(screen.getByText("GET /api/v1/feed")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Kiểm duyệt" }));
  expect(
    screen.getByText("PATCH /api/v1/moderation/reports/{id}"),
  ).toBeTruthy();
  expect(screen.getByText("ReportDecisionPolicy")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Đăng bài" }));
  expect(screen.getByText("POST /api/v1/posts")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Đăng nhập" }));
  expect(screen.getByText("POST /api/v1/auth/login")).toBeTruthy();
});

it("uses a consistent illustrated system icon for each component across the system views", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/system");
  const nav = within(
    await screen.findByRole("navigation", { name: "Sơ đồ hệ thống" }),
  );
  function hasIcon(element: HTMLElement, name: string) {
    const icon = element.querySelector(`svg[data-mach-icon="${name}"]`);
    expect(icon).toBeTruthy();
    expect(icon?.getAttribute("aria-hidden")).toBe("true");
  }
  for (const [label, icon] of [
    ["Hoạt động", "metrics"],
    ["Triển khai", "network"],
    ["Clean Architecture", "layers"],
    ["Luồng request", "flow"],
  ]) {
    hasIcon(nav.getByRole("button", { name: label }), icon);
  }
  for (const [label, icon] of [
    ["React", "browser"],
    ["HTTP proxy", "server"],
    ["Application", "layers"],
    ["Domain", "shield"],
    ["Infrastructure", "adapter"],
    ["PostgreSQL 17", "database"],
    ["Avatar volume", "storage"],
    ["Prometheus", "metrics"],
    ["Grafana", "dashboard"],
    ["Blackbox", "probe"],
  ]) {
    hasIcon(screen.getByRole("button", { name: label }), icon);
  }
  const face = screen
    .getByRole("button", { name: "ASP.NET API" })
    .querySelector("[data-activity-face]")!;
  expect(face.getAttribute("aria-hidden")).toBe("true");
  expect(face.getAttribute("data-expression")).toBe("idle");
  fireEvent.pointerEnter(screen.getByRole("button", { name: "PostgreSQL 17" }));
  expect(Number(face.getAttribute("data-look-x"))).toBeGreaterThan(0);
  fireEvent.pointerLeave(screen.getByRole("button", { name: "PostgreSQL 17" }));
  expect(Number(face.getAttribute("data-look-x"))).toBe(0);
  fireEvent.click(screen.getByRole("button", { name: "PostgreSQL 17" }));
  expect(
    screen.getByRole("button", { name: "PostgreSQL 17", pressed: true }),
  ).toBeTruthy();
  hasIcon(screen.getByRole("heading", { name: "PostgreSQL 17" }), "database");
  fireEvent.click(nav.getByRole("button", { name: "Triển khai" }));
  hasIcon(
    screen.getByText("PostgreSQL 17").closest(".system-node") as HTMLElement,
    "database",
  );
  fireEvent.click(nav.getByRole("button", { name: "Clean Architecture" }));
  hasIcon(screen.getByRole("button", { name: /Application/ }), "layers");
  hasIcon(screen.getByRole("button", { name: /Domain/ }), "shield");
  fireEvent.click(screen.getByRole("button", { name: "Khi đăng bài" }));
  hasIcon(screen.getByRole("button", { name: /API/ }), "api");
  fireEvent.click(nav.getByRole("button", { name: "Luồng request" }));
  hasIcon(screen.getByText("Frontend").closest("li")!, "browser");
});

it("shows direct project references and isolates Domain from outer layers", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/system");
  fireEvent.click(
    await screen.findByRole("button", { name: "Clean Architecture" }),
  );
  expect(
    screen.getByRole("button", { name: /Application/, pressed: true }),
  ).toBeTruthy();
  expect(screen.getByText("Lõi nghiệp vụ")).toBeTruthy();
  const references = screen.getAllByRole("img", { name: /tham chiếu/ });
  expect(references.map((edge) => edge.getAttribute("aria-label"))).toEqual([
    "API tham chiếu Infrastructure",
    "API tham chiếu Application",
    "Infrastructure tham chiếu Application",
    "Infrastructure tham chiếu Domain",
    "Application tham chiếu Domain",
  ]);
  expect(screen.getByText("Posts/PostCommands.cs")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: /Domain/ }));
  expect(screen.getByText("Không tham chiếu project nào")).toBeTruthy();
  expect(screen.getByText("Application, Infrastructure")).toBeTruthy();
});

it("contrasts post creation calls with source dependencies and remembers the inspected project", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/system");
  fireEvent.click(
    await screen.findByRole("button", { name: "Clean Architecture" }),
  );
  fireEvent.click(screen.getByRole("button", { name: /Infrastructure/ }));
  fireEvent.click(screen.getByRole("button", { name: "Khi đăng bài" }));
  expect(screen.queryByRole("img", { name: /tham chiếu/ })).toBeNull();
  expect(
    screen.getByRole("img", {
      name: "Application gọi Infrastructure qua IPostWrites",
    }),
  ).toBeTruthy();
  expect(screen.getByText("PostsController.Create")).toBeTruthy();
  for (const method of [
    "PostCommands.CreateAsync",
    "ContentRules.TryNormalize",
    "EfPostWrites.CreateAsync",
  ]) {
    fireEvent.click(screen.getByRole("button", { name: /Bước tiếp/ }));
    expect(screen.getByText(method)).toBeTruthy();
  }
  fireEvent.click(screen.getByRole("button", { name: "Bước trước" }));
  expect(
    screen.getByRole("button", { name: /Domain/, pressed: true }),
  ).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Mã nguồn" }));
  expect(
    screen.getByRole("button", { name: /Infrastructure/, pressed: true }),
  ).toBeTruthy();
  expect(screen.getByText("ServiceRegistration.cs")).toBeTruthy();
});

it("keeps the system map available even if the API cannot restore a session", async () => {
  vi.spyOn(api, "refresh").mockRejectedValue(new Error("API unavailable"));
  vi.spyOn(HubConnectionBuilder.prototype, "build").mockReturnValue({
    on: vi.fn(),
    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    start: vi.fn().mockRejectedValue(new Error("API unavailable")),
    stop: vi.fn().mockResolvedValue(undefined),
  } as unknown as HubConnection);
  renderApp("/system");
  expect(await screen.findByText("Mất kết nối")).toBeTruthy();
  expect(
    await screen.findByRole("heading", { name: "Kiến trúc hệ thống" }),
  ).toBeTruthy();
  expect(screen.getByText("PostgreSQL 17")).toBeTruthy();
});

it("renders server activity in Live mode and keeps request events out of Replay", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  let receive: ((event: unknown) => void) | undefined;
  const start = vi.fn().mockResolvedValue(undefined);
  const stop = vi.fn().mockResolvedValue(undefined);
  vi.spyOn(HubConnectionBuilder.prototype, "build").mockReturnValue({
    on: (name: string, callback: (event: unknown) => void) => {
      if (name === "Activity") receive = callback;
    },
    onreconnecting: vi.fn(),
    onreconnected: vi.fn(),
    onclose: vi.fn(),
    start,
    stop,
  } as unknown as HubConnection);
  const { unmount } = renderApp("/system");
  expect(await screen.findByText("Trực tuyến")).toBeTruthy();
  await waitFor(() => expect(start).toHaveBeenCalled());
  const event = {
    requestId: "abc",
    method: "POST",
    route: "/api/v1/posts",
    timestamp: 123456789,
    phase: "entered",
    layer: "application",
    operation: "PostCommands.CreateAsync",
    from: "api",
    sequence: 1,
  };
  receive?.(event);
  expect(await screen.findByText("PostCommands.CreateAsync")).toBeTruthy();
  expect(screen.getByText("POST /api/v1/posts")).toBeTruthy();
  const face = screen
    .getByRole("button", { name: "ASP.NET API" })
    .querySelector("[data-activity-face]")!;
  expect(face.getAttribute("data-expression")).toBe("focused");
  expect(Number(face.getAttribute("data-look-x"))).toBeGreaterThan(0);
  receive?.({
    ...event,
    sequence: 2,
    phase: "completed",
    layer: "api",
    from: null,
    status: 500,
  });
  await waitFor(() =>
    expect(face.getAttribute("data-expression")).toBe("error"),
  );
  fireEvent.click(screen.getByRole("button", { name: "Diễn tập" }));
  expect(face.getAttribute("data-expression")).toBe("idle");
  expect(screen.queryByText("PostCommands.CreateAsync")).toBeNull();
  unmount();
  expect(stop).toHaveBeenCalled();
});

it("explores the activity graph and runs a clearly labeled request replay", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  renderApp("/system");
  expect(
    await screen.findByRole("heading", { name: "Bản đồ hoạt động" }),
  ).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "PostgreSQL 17" }));
  expect(screen.getByText("AppDbContext · Npgsql")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Diễn tập" }));
  fireEvent.click(screen.getByRole("button", { name: "Đăng bài" }));
  fireEvent.click(screen.getByRole("button", { name: "Chạy diễn tập" }));
  expect(screen.getByText("POST /api/v1/posts")).toBeTruthy();
  expect(screen.getByText("Post composer")).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Dừng diễn tập" }));
  expect(screen.getByRole("button", { name: "Chạy diễn tập" })).toBeTruthy();
});

it("uses the same illustrated navigation on desktop and mobile with accessible active and reaction states", async () => {
  api.setSession(login);
  vi.spyOn(api, "get").mockImplementation(async (path) => {
    if (path.startsWith("/feed"))
      return { items: [post], nextCursor: null } as never;
    if (path.startsWith("/notifications"))
      return { items: [], nextCursor: null, unreadCount: 3 } as never;
    return { items: [], hasMore: false, nextCursor: null } as never;
  });
  const { container } = renderApp();
  await screen.findByText("Bài viết thử");
  expect(container.textContent).not.toMatch(/mạch/i);
  expect(container.querySelector('[data-mach-icon="brand"]')).toBeNull();
  const desktop = within(
    screen.getByRole("navigation", { name: "Điều hướng chính" }),
  );
  const mobile = within(
    screen.getByRole("navigation", { name: "Điều hướng mobile" }),
  );
  for (const [label, name] of [
    ["Bảng tin", "home"],
    ["Khám phá", "explore"],
    ["Thông báo", "bell"],
    ["Tin nhắn", "chat"],
    ["Đã lưu", "bookmark"],
    ["Cài đặt", "settings"],
  ]) {
    for (const nav of [desktop, mobile]) {
      const icon = nav
        .getByRole("link", { name: label })
        .querySelector(`svg[data-mach-icon="${name}"]`);
      expect(icon).toBeTruthy();
      expect(icon?.getAttribute("aria-hidden")).toBe("true");
    }
  }
  expect(
    desktop
      .getByRole("link", { name: "Bảng tin" })
      .getAttribute("aria-current"),
  ).toBe("page");
  expect(
    desktop.getByRole("link", { name: "Thông báo" }).textContent,
  ).toContain("3");
  const actions = within(screen.getByRole("article"));
  for (const [label, name] of [
    ["Thích", "heart"],
    ["Lưu bài", "bookmark"],
  ]) {
    const button = actions.getByRole("button", { name: label });
    expect(button.querySelector(`svg[data-mach-icon="${name}"]`)).toBeTruthy();
    expect(button.getAttribute("aria-pressed")).toBe("false");
  }
  expect(
    actions
      .getByRole("link", { name: "Bình luận" })
      .querySelector('svg[data-mach-icon="chat"]'),
  ).toBeTruthy();
  fireEvent.click(desktop.getByRole("link", { name: "Thông báo" }));
  expect(
    await screen.findByRole("heading", { name: "Thông báo" }),
  ).toBeTruthy();
  expect(
    mobile
      .getByRole("link", { name: "Thông báo" })
      .getAttribute("aria-current"),
  ).toBe("page");
});

it("renders feed, publishes a post and updates the like state through the API", async () => {
  api.setSession(login);
  let items = [post];
  const get = vi.spyOn(api, "get").mockImplementation(async (path) => {
    if (path.startsWith("/feed")) return { items, nextCursor: null } as never;
    if (path.startsWith("/notifications"))
      return { items: [], nextCursor: null, unreadCount: 0 } as never;
    return { items: [], hasMore: false, nextCursor: null } as never;
  });
  const write = vi
    .spyOn(api, "write")
    .mockImplementation(async (path, method, body) => {
      if (path === "/posts") {
        const result = {
          ...post,
          id: "new",
          content: (body as { content: string }).content,
        };
        items = [result, ...items];
        return result as never;
      }
      if (path === "/posts/p1/like" && method === "PUT")
        items = items.map((p) =>
          p.id === "p1" ? { ...p, isLikedByMe: true, likeCount: 1 } : p,
        );
      return undefined as never;
    });
  renderApp();
  expect(await screen.findByText("Bài viết thử")).toBeTruthy();
  fireEvent.change(screen.getByRole("textbox", { name: "Nội dung bài viết" }), {
    target: { value: "Xin chào" },
  });
  fireEvent.click(screen.getByRole("button", { name: "Đăng bài" }));
  expect(await screen.findByText("Xin chào")).toBeTruthy();
  fireEvent.click(screen.getAllByRole("button", { name: "Thích" }).at(-1)!);
  await waitFor(() =>
    expect(write).toHaveBeenCalledWith("/posts/p1/like", "PUT"),
  );
  expect(await screen.findByRole("button", { name: "Bỏ thích" })).toBeTruthy();
  expect(get).toHaveBeenCalled();
});

it("previews a selected post image, publishes it and displays the saved photo", async () => {
  api.setSession(login);
  let items = [post];
  vi.stubGlobal(
    "URL",
    class extends URL {
      static createObjectURL = () => "blob:post-photo";
      static revokeObjectURL = () => {};
    },
  );
  try {
    vi.spyOn(api, "get").mockImplementation(async (path) =>
      path.startsWith("/feed")
        ? ({ items, nextCursor: null } as never)
        : ({ items: [], nextCursor: null, unreadCount: 0 } as never),
    );
    vi.spyOn(api, "getImage").mockResolvedValue(
      new Blob(["photo"], { type: "image/png" }),
    );
    const write = vi.spyOn(api, "write").mockImplementation(async () => {
      const created = {
        ...post,
        id: "photo",
        content: "Có ảnh",
        hasImage: true,
      };
      items = [created, ...items];
      return created as never;
    });
    renderApp();
    await screen.findByText("Bài viết thử");
    fireEvent.change(
      screen.getByRole("textbox", { name: "Nội dung bài viết" }),
      {
        target: { value: "Có ảnh" },
      },
    );
    fireEvent.change(screen.getByLabelText("Chọn ảnh bài viết"), {
      target: {
        files: [new File(["photo"], "photo.png", { type: "image/png" })],
      },
    });
    expect(await screen.findByAltText("Ảnh xem trước")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Đăng bài" }));
    expect(await screen.findByAltText("Ảnh đính kèm bài viết")).toBeTruthy();
    expect(write).toHaveBeenCalledWith("/posts", "POST", {
      content: "Có ảnh",
      image: "cGhvdG8=",
      removeImage: undefined,
    });
  } finally {
    cleanup();
    vi.unstubAllGlobals();
  }
});

it("keeps search input synchronized when navigation changes the query", async () => {
  api.setSession(login);
  vi.spyOn(api, "get").mockResolvedValue({
    items: [],
    hasMore: false,
    nextCursor: null,
  } as never);
  renderApp("/search?q=one");
  const sideSearch = await screen.findByRole("textbox", { name: "Tìm kiếm" });
  fireEvent.change(sideSearch, { target: { value: "two" } });
  fireEvent.submit(sideSearch.closest("form")!);
  await waitFor(() =>
    expect(
      (
        screen.getByRole("textbox", {
          name: "Từ khóa tìm kiếm",
        }) as HTMLInputElement
      ).value,
    ).toBe("two"),
  );
});

it("restores a failed optimistic like and presents the API error", async () => {
  api.setSession(login);
  vi.spyOn(api, "get").mockImplementation(async (path) =>
    path.startsWith("/feed")
      ? ({ items: [post], nextCursor: null } as never)
      : ({ items: [], hasMore: false, nextCursor: null } as never),
  );
  vi.spyOn(api, "write").mockRejectedValue(
    new Error("Không thể thích bài viết."),
  );
  renderApp();
  fireEvent.click(await screen.findByRole("button", { name: "Thích" }));
  expect(await screen.findByText("Không thể thích bài viết.")).toBeTruthy();
  expect(screen.getByRole("button", { name: "Thích" })).toBeTruthy();
});

it("closes the post options when the edit form opens", async () => {
  api.setSession(login);
  vi.spyOn(api, "get").mockImplementation(async (path) =>
    path.startsWith("/feed")
      ? ({ items: [post], nextCursor: null } as never)
      : ({ items: [], hasMore: false, nextCursor: null } as never),
  );
  renderApp();
  await screen.findByText("Bài viết thử");
  const menu = screen.getByLabelText("Tùy chọn bài viết").closest("details")!;
  menu.open = true;
  fireEvent.click(screen.getByRole("button", { name: "Chỉnh sửa" }));
  expect(
    await screen.findByRole("textbox", { name: "Chỉnh sửa bài viết" }),
  ).toBeTruthy();
  expect(menu.open).toBe(false);
});

it("retries marking a conversation as read after a temporary failure", async () => {
  api.setSession(login);
  const conversation = {
    id: "chat",
    otherUser: { ...user, id: "other", displayName: "An" },
    lastMessage: null,
    lastActivityAt: "2026-12-23T12:00:00Z",
    unreadCount: 1,
  };
  const message = {
    id: "message",
    sequence: 1,
    conversationId: "chat",
    senderId: "other",
    content: "Xin chào",
    createdAt: "2026-12-23T12:00:00Z",
  };
  vi.spyOn(api, "get").mockImplementation(async (path) => {
    if (path.startsWith("/conversations/chat/messages"))
      return { items: [message], nextBefore: null } as never;
    if (path.startsWith("/conversations"))
      return { items: [conversation], nextCursor: null } as never;
    return { items: [], nextCursor: null } as never;
  });
  const write = vi
    .spyOn(api, "write")
    .mockRejectedValueOnce(new Error("Không thể đánh dấu đã đọc."))
    .mockResolvedValue(undefined);
  const scroll = Element.prototype.scrollIntoView;
  Element.prototype.scrollIntoView = vi.fn();
  try {
    renderApp("/messages/chat");
    expect(await screen.findByText("Không thể đánh dấu đã đọc.")).toBeTruthy();
    fireEvent.click(screen.getByRole("button", { name: "Thử lại" }));
    await waitFor(() => expect(write).toHaveBeenCalledTimes(2));
    await waitFor(() =>
      expect(screen.queryByText("Không thể đánh dấu đã đọc.")).toBeNull(),
    );
  } finally {
    Element.prototype.scrollIntoView = scroll;
  }
});

it("opens the concurrency article from the changelog and lets guests retry a failed run", async () => {
  vi.spyOn(api, "refresh").mockResolvedValue(null);
  const write = vi
    .spyOn(api, "write")
    .mockRejectedValueOnce(new Error("offline"));
  renderApp("/system");
  fireEvent.click(
    await screen.findByRole("button", { name: "Nhật ký thay đổi" }),
  );
  fireEvent.click(screen.getByRole("button", { name: "Mở thí nghiệm" }));
  expect(screen.getByRole("article", { name: /Vì sao/ })).toBeTruthy();
  expect(screen.getByText(/ON CONFLICT/)).toBeTruthy();
  expect(write).not.toHaveBeenCalled();
  fireEvent.click(screen.getByRole("button", { name: "8 tác vụ" }));
  fireEvent.click(screen.getByRole("button", { name: "Chạy thí nghiệm" }));
  expect((await screen.findByRole("alert")).textContent).toContain("thử lại");
  expect(write).toHaveBeenCalledWith("/system/concurrency", "POST", {
    workers: 8,
  });
  expect(
    (
      screen.getByRole("button", {
        name: "Chạy thí nghiệm",
      }) as HTMLButtonElement
    ).disabled,
  ).toBe(false);
});

it("opens the RabbitMQ walkthrough from the educational changelog", async () => {
  renderApp("/system");
  fireEvent.click(
    await screen.findByRole("button", { name: "Nhật ký thay đổi" }),
  );
  const entry = screen.getByRole("article", { name: /RabbitMQ/ });
  expect(entry.textContent).toContain("Transactional Outbox");
  expect(entry.textContent).toContain("gửi trùng");
  fireEvent.click(
    within(entry).getByRole("button", { name: "Xem minh họa RabbitMQ" }),
  );
  expect(
    screen.getByRole("heading", { name: "Từ lượt thích đến chuông thông báo" }),
  ).toBeTruthy();
});

it("opens the two-worker outbox scenario directly from the changelog", async () => {
  renderApp("/system");
  fireEvent.click(
    await screen.findByRole("button", { name: "Nhật ký thay đổi" }),
  );
  fireEvent.click(
    screen.getByRole("button", { name: "Xem hai worker chia việc" }),
  );
  expect(
    screen.getByRole("button", { name: "Hai worker", pressed: true }),
  ).toBeTruthy();
  expect(screen.getByText(/SKIP LOCKED/)).toBeTruthy();
  expect(screen.getByText(/hết hạn/)).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Bình thường" }));
  expect(screen.queryByText(/SKIP LOCKED/)).toBeNull();
});

it("explains RabbitMQ recovery on the public system page", async () => {
  renderApp("/system");
  fireEvent.click(await screen.findByRole("button", { name: "RabbitMQ" }));
  expect(screen.getByText(/Transactional Outbox/i)).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Mất kết nối" }));
  expect(screen.getByText(/30 giây/)).toBeTruthy();
  fireEvent.click(screen.getByRole("button", { name: "Gửi trùng" }));
  expect(screen.getByText(/không cộng thêm/i)).toBeTruthy();
});

it("refreshes both notification queries on a burst without incrementing locally", async () => {
  api.setSession(login);
  let unreadCount = 0;
  const get = vi
    .spyOn(api, "get")
    .mockImplementation(
      async () => ({ items: [], nextCursor: null, unreadCount }) as never,
    );
  renderApp("/notifications");
  await screen.findByText("Chưa có thông báo");
  const hub: HubConnection = vi.mocked(HubConnectionBuilder.prototype.build)
    .mock.results[0].value;
  const listener = vi
    .mocked(hub.on)
    .mock.calls.find(([event]) => event === "NotificationsChanged")?.[1];
  expect(listener).toBeDefined();
  get.mockClear();
  unreadCount = 1;
  listener!();
  listener!();
  await screen.findByText("Chưa đọc (1)");
  expect(get.mock.calls.map(([path]) => path).sort()).toEqual([
    "/notifications?limit=1",
    "/notifications?unreadOnly=false",
  ]);
});
