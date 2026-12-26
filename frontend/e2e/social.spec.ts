import { expect, test, type Page } from "@playwright/test";

const password = "ValidPassword123";

async function register(page: Page, username: string, name: string) {
  await page.goto("/register");
  await page.getByLabel("Tên hiển thị").fill(name);
  await page.getByLabel("Tên người dùng").fill(username);
  await page
    .getByLabel("Email", { exact: true })
    .fill(username + "@example.test");
  await page.getByLabel("Mật khẩu").fill(password);
  const registration = page.waitForResponse("**/api/v1/auth/register");
  await page.getByRole("button", { name: "Đăng ký" }).click();
  expect((await registration).status(), "POST /api/v1/auth/register").toBe(201);
  await expect(page.getByRole("heading", { name: "Bảng tin" })).toBeVisible();
}

test("saves a textured accessory as a profile avatar and restores the selection", async ({
  page,
}) => {
  await register(page, "e2e_avatar", "Avatar tester");
  await page.goto("/settings");
  const studio = page.getByRole("region", { name: "Ảnh đại diện" });
  await studio.getByRole("button", { name: "Phụ kiện" }).click();
  await studio.getByRole("button", { name: "Vai & lưng" }).click();
  await expect(studio.locator(".avatar-skin-card")).toHaveCount(12);
  const wings = studio.getByRole("button", { name: "Đôi cánh băng" });
  const stage = studio.locator(".avatar-stage > canvas");
  const before = await stage.evaluate((canvas: HTMLCanvasElement) =>
    canvas.toDataURL(),
  );
  await wings.click();
  await expect(wings).toHaveAttribute("aria-pressed", "true");
  await expect
    .poll(() =>
      stage.evaluate((canvas: HTMLCanvasElement) => canvas.toDataURL()),
    )
    .not.toBe(before);

  await studio.getByRole("button", { name: "Lưu avatar" }).click();
  await expect(studio.getByText("Đã cập nhật ảnh đại diện.")).toBeVisible();
  await page.reload();
  await studio.getByRole("button", { name: "Phụ kiện" }).click();
  await expect(wings).toHaveAttribute("aria-pressed", "true");
  await expect(
    studio.getByRole("button", { name: "Lưu avatar" }),
  ).toBeDisabled();
  const image = studio.locator(".avatar-studio-header img");
  await expect(image).toHaveAttribute(
    "src",
    /catalog-[0-4]{5}40-[a-f0-9]{32}\.png$/,
  );
  await expect
    .poll(() =>
      image.evaluate((avatar: HTMLImageElement) => avatar.naturalWidth),
    )
    .toBe(360);
});

test("mixes the new catalog parts and keeps them after reload", async ({
  page,
}) => {
  await register(page, "e2e_catalog", "Catalog tester");
  await page.goto("/settings");
  const studio = page.getByRole("region", { name: "Ảnh đại diện" });

  await studio.getByRole("button", { name: "Phối sẵn" }).click();
  const outfits = studio.locator(".avatar-skin-card");
  await expect(outfits).toHaveCount(54);
  const clippedOutfits = await outfits.evaluateAll((cards) =>
    cards
      .filter((card) => card.scrollHeight > card.clientHeight)
      .map((card) => card.textContent),
  );
  expect(clippedOutfits).toEqual([]);
  await studio.getByRole("button", { name: "Bướm hoàng hôn" }).click();

  const selections = [
    ["Màu da", "Xanh đêm sao"],
    ["Khuôn mặt", "Cười ma mị"],
    ["Tóc & đầu", "Tóc xoăn tím kẹo"],
    ["Áo", "Blazer khóa vàng"],
    ["Quần & giày", "Quần dã ngoại mùa đông"],
  ] as const;
  const stage = studio.locator(".avatar-stage > canvas");
  for (const [category, name] of selections) {
    await studio.getByRole("button", { name: category, exact: true }).click();
    const before = await stage.evaluate((canvas: HTMLCanvasElement) =>
      canvas.toDataURL(),
    );
    const option = studio.getByRole("button", { name, exact: true });
    await option.click();
    await expect(option).toHaveAttribute("aria-pressed", "true");
    await expect
      .poll(() =>
        stage.evaluate((canvas: HTMLCanvasElement) => canvas.toDataURL()),
      )
      .not.toBe(before);
  }

  await studio.getByRole("button", { name: "Lưu avatar" }).click();
  await expect(studio.getByText("Đã cập nhật ảnh đại diện.")).toBeVisible();
  await page.reload();
  for (const [category, name] of selections) {
    await studio.getByRole("button", { name: category, exact: true }).click();
    await expect(
      studio.getByRole("button", { name, exact: true }),
    ).toHaveAttribute("aria-pressed", "true");
  }
  await studio.getByRole("button", { name: "Phụ kiện" }).click();
  await expect(
    studio.getByRole("button", { name: "Cánh bướm hoa cà" }),
  ).toHaveAttribute("aria-pressed", "true");
  await expect(
    studio.getByRole("button", { name: "Lưu avatar" }),
  ).toBeDisabled();
  await expect(studio.locator(".avatar-studio-header img")).toHaveAttribute(
    "src",
    /catalog-v2282820282052-[a-f0-9]{32}\.png$/,
  );
});

test("saves a costume head, shirt, toilet and prop from separate catalog categories", async ({
  page,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await register(page, "e2e_costume_mix", "Costume tester");
  await page.goto("/settings");
  const studio = page.getByRole("region", { name: "Ảnh đại diện" });
  await studio.getByRole("button", { name: "Phối sẵn" }).click();
  await studio.getByRole("button", { name: "T-Rex ngồi bồn cầu" }).click();

  const selections = [
    ["Tóc & đầu", "Đầu hamster mặt lạnh"],
    ["Áo", "Áo blouse trực đêm"],
  ] as const;
  for (const [category, item] of selections) {
    await studio.getByRole("button", { name: category, exact: true }).click();
    await studio.getByRole("button", { name: item, exact: true }).click();
  }
  await studio.getByRole("button", { name: "Phụ kiện" }).click();
  await studio.getByRole("button", { name: "Đạo cụ", exact: true }).click();
  await studio.getByRole("button", { name: "Bảng khám bệnh" }).click();
  await studio.getByRole("button", { name: "Lưu avatar" }).click();
  await expect(studio.getByText("Đã cập nhật ảnh đại diện.")).toBeVisible();

  await page.reload();
  for (const [category, item] of [
    ...selections,
    ["Quần & giày", "Bồn cầu di động"],
  ]) {
    await studio.getByRole("button", { name: category, exact: true }).click();
    await expect(studio.getByRole("button", { name: item })).toHaveAttribute(
      "aria-pressed",
      "true",
    );
  }
  await studio.getByRole("button", { name: "Phụ kiện" }).click();
  await expect(
    studio.getByRole("button", { name: "Bảng khám bệnh" }),
  ).toHaveAttribute("aria-pressed", "true");
  await expect(studio.locator(".avatar-studio-header img")).toHaveAttribute(
    "src",
    /catalog-v2253321312153-[a-f0-9]{32}\.png$/,
  );
  await expect(
    studio.getByRole("button", { name: "Lưu avatar" }),
  ).toBeDisabled();
});

test("system map is accessible without signing in and supports mobile exploration", async ({
  page,
  browser,
}, testInfo) => {
  const sockets: string[] = [];
  page.on("websocket", (socket) => sockets.push(socket.url()));
  await page.goto("/login");
  await expect(page.getByRole("heading", { name: "Đăng nhập" })).toBeVisible();
  await expect(
    page.locator(".auth-illustration [data-activity-face]"),
  ).toBeVisible();
  await expect(page.locator("body")).not.toContainText(/mạch/i);
  await page.screenshot({ path: testInfo.outputPath("desktop-login.png") });
  await page.getByRole("link", { name: "Kiến trúc hệ thống" }).click();
  await expect(page).toHaveURL(/\/system$/);
  await expect(page.getByText("PostgreSQL 17")).toBeVisible();
  await expect(
    page.getByRole("heading", { name: "Bản đồ hoạt động" }),
  ).toBeVisible();
  await expect(page.getByText("Trực tuyến", { exact: true })).toBeVisible();
  expect(sockets.some((url) => url.includes("/api/system/activity"))).toBe(
    true,
  );
  const graph = page.locator(".activity-graph");
  await expect(graph).toHaveCSS("background-color", "rgb(247, 248, 250)");
  const face = page
    .getByRole("button", { name: "ASP.NET API" })
    .locator("[data-activity-face]");
  await expect(face).toBeVisible();
  await expect(face.locator(".face-eyes")).toHaveCSS(
    "animation-name",
    "face-blink",
  );
  await page.emulateMedia({ reducedMotion: "reduce" });
  await expect(face.locator(".face-eyes")).toHaveCSS("animation-name", "none");
  await page.emulateMedia({ reducedMotion: "no-preference" });
  await expect(page.locator("body")).not.toContainText(/mạch/i);
  const originalViewport = page.viewportSize()!;
  for (const width of [320, 390, 650, 768, 960, 1024, 1280, 1440]) {
    await page.setViewportSize({ width, height: 900 });
    // Wait for ResizeObserver to position the diagram after each resize.
    await expect
      .poll(
        () =>
          graph.evaluate((element) => {
            const canvas = element.getBoundingClientRect();
            const cards = Array.from(
              element.querySelectorAll(".activity-node"),
              (node) => {
                const card = node.getBoundingClientRect();
                const label = node.matches(".api")
                  ? node.querySelector("span")?.getBoundingClientRect()
                  : undefined;
                return label
                  ? {
                      left: Math.min(card.left, label.left),
                      right: Math.max(card.right, label.right),
                      top: Math.min(card.top, label.top),
                      bottom: Math.max(card.bottom, label.bottom),
                    }
                  : card;
              },
            );
            return cards.every(
              (card, index) =>
                card.left >= canvas.left &&
                card.right <= canvas.right &&
                card.top >= canvas.top &&
                card.bottom <= canvas.bottom &&
                cards
                  .slice(index + 1)
                  .every(
                    (other) =>
                      card.right <= other.left ||
                      other.right <= card.left ||
                      card.bottom <= other.top ||
                      other.bottom <= card.top,
                  ),
            );
          }),
        { message: `System nodes fit at ${width}px` },
      )
      .toBe(true);
    expect(
      await page.evaluate(
        () => document.documentElement.scrollWidth <= innerWidth,
      ),
    ).toBe(true);
  }
  await page.setViewportSize(originalViewport);
  await page.getByRole("button", { name: "PostgreSQL 17" }).hover();
  await expect
    .poll(async () => Number(await face.getAttribute("data-look-x")))
    .toBeGreaterThan(0);
  await page.getByRole("heading", { name: "Bản đồ hoạt động" }).hover();
  // A separate browser context has no shared BroadcastChannel or cookies.
  const other = await browser.newContext();
  const app = await other.newPage();
  try {
    await register(app, "e2e_observed", "Observed");
    await expect(
      page.getByText("POST /api/v1/auth/register", { exact: true }),
    ).toBeVisible();
    await app
      .getByRole("textbox", { name: "Nội dung bài viết" })
      .fill("Post from another browser context");
    await app.getByRole("button", { name: "Đăng bài" }).click();
    await expect(
      page.getByText("POST /api/v1/posts", { exact: true }),
    ).toBeVisible();
    for (const operation of [
      "PostsController.Create",
      "PostCommands.CreateAsync",
      "ContentRules.TryNormalize",
      "EfPostWrites.CreateAsync",
    ]) {
      await expect(page.getByText(operation, { exact: true })).toBeVisible();
    }
    await expect(
      page.getByText("PostgreSQL command", { exact: true }).first(),
    ).toBeVisible();
  } finally {
    await other.close();
  }
  await page.screenshot({
    path: testInfo.outputPath("system-overview.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Diễn tập" }).click();
  await page.getByRole("button", { name: "Đăng bài" }).click();
  await page.getByRole("button", { name: "Chạy diễn tập" }).click();
  await expect(page.getByText("Post composer", { exact: true })).toBeVisible();
  await expect(
    page.getByText("PostsController.Create", { exact: true }),
  ).toBeVisible();
  await page.getByRole("button", { name: "Dừng diễn tập" }).click();
  await page.getByRole("button", { name: "Triển khai" }).click();
  await expect(page.getByText("PostgreSQL 17")).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath("system-deployment.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Clean Architecture" }).click();
  await page.getByRole("button", { name: /Infrastructure/ }).click();
  await expect(page.getByText("ServiceRegistration.cs")).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath("system-architecture.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Luồng request" }).click();
  await page.getByRole("button", { name: "Kiểm duyệt" }).click();
  await expect(page.getByText("ReportDecisionPolicy")).toBeVisible();
  await page.screenshot({
    path: testInfo.outputPath("system-requests.png"),
    fullPage: true,
  });
  await page.setViewportSize({ width: 390, height: 844 });
  await page.reload();
  await expect(
    page.getByRole("heading", { name: "Kiến trúc hệ thống" }),
  ).toBeVisible();
  const hasOverflow = () =>
    page.evaluate(() => document.documentElement.scrollWidth > innerWidth);
  expect(await hasOverflow()).toBe(false);
  await page.screenshot({
    path: testInfo.outputPath("system-mobile.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Clean Architecture" }).click();
  await page.getByRole("button", { name: "Khi đăng bài" }).click();
  await page.getByRole("button", { name: /Infrastructure/ }).press("Enter");
  await expect(page.getByText("EfPostWrites.CreateAsync")).toBeVisible();
  expect(await hasOverflow()).toBe(false);
  await page.screenshot({
    path: testInfo.outputPath("system-architecture-mobile.png"),
    fullPage: true,
  });
  await page.getByRole("button", { name: "Xem lại" }).click();
  await expect(page.getByText("PostsController.Create")).toBeVisible();
  await expect(page.getByRole("button", { name: "Bước trước" })).toBeDisabled();
  await page.getByRole("button", { name: "Mã nguồn" }).click();
  await page.getByRole("button", { name: /Domain/ }).click();
  await expect(page.getByText("Không tham chiếu project nào")).toBeVisible();
  expect(await hasOverflow()).toBe(false);
  await page.getByRole("button", { name: "Luồng request" }).click();
  await page.getByRole("button", { name: "Kiểm duyệt" }).click();
  expect(await hasOverflow()).toBe(false);
});

test("desktop layout fills the available width on profile and messages pages", async ({
  page,
}, testInfo) => {
  await page.setViewportSize({ width: 1440, height: 900 });
  await register(page, "e2e_layout", "Layout");
  await page
    .getByRole("navigation", { name: "Điều hướng chính" })
    .getByRole("link", { name: "Trang cá nhân" })
    .click();
  await expect(
    page.getByRole("heading", { name: "Trang cá nhân" }),
  ).toBeVisible();

  const measure = () =>
    page.locator(".app-layout").evaluate((layout) => {
      const bounds = layout.getBoundingClientRect();
      return {
        left: bounds.left,
        right: document.documentElement.clientWidth - bounds.right,
        contentWidth: layout.querySelector("main")!.getBoundingClientRect()
          .width,
        overflow:
          document.documentElement.scrollWidth >
          document.documentElement.clientWidth,
      };
    });

  const laptop = await measure();
  await page.setViewportSize({ width: 1920, height: 900 });
  const desktop = await measure();
  expect(desktop.left).toBeLessThanOrEqual(32);
  expect(desktop.right).toBeLessThanOrEqual(32);
  expect(desktop.contentWidth - laptop.contentWidth).toBeGreaterThan(450);
  expect(desktop.overflow).toBe(false);
  await expect(page.locator(".rightbar")).toBeVisible();
  await page.screenshot({ path: testInfo.outputPath("desktop-profile.png") });

  for (const width of [1280, 1111, 1024, 768, 390]) {
    await page.setViewportSize({ width, height: 900 });
    expect((await measure()).overflow).toBe(false);
  }

  await page.setViewportSize({ width: 1920, height: 900 });
  await page
    .getByRole("navigation", { name: "Điều hướng chính" })
    .getByRole("link", { name: "Tin nhắn" })
    .click();
  await expect(page.locator(".app-layout.wide-content")).toBeVisible();
  const messages = await measure();
  expect(messages.left).toBeLessThanOrEqual(32);
  expect(messages.right).toBeLessThanOrEqual(32);
  expect(messages.contentWidth).toBeGreaterThan(desktop.contentWidth);
  expect(messages.overflow).toBe(false);
});

test("two accounts follow, interact, exchange messages, reload and enforce blocking", async ({
  page,
  browser,
}, testInfo) => {
  const second = await browser.newContext();
  const other = await second.newPage();
  try {
    await register(page, "e2e_mai", "Mai");
    await register(other, "e2e_an", "An");
    await page
      .getByRole("textbox", { name: "Nội dung bài viết" })
      .fill("Chào mọi người từ Mai!");
    await page.getByRole("button", { name: "Đăng bài" }).click();
    await expect(page.getByText("Chào mọi người từ Mai!")).toBeVisible();

    await other.goto("/search?q=e2e_mai");
    await other
      .getByRole("main")
      .getByRole("button", { name: "Theo dõi", exact: true })
      .click();
    await expect(
      other.getByRole("main").getByRole("button", { name: "Đang theo dõi" }),
    ).toBeVisible();
    await other
      .getByRole("navigation", { name: "Điều hướng chính" })
      .getByText("Bảng tin")
      .click();
    const card = other
      .locator("article")
      .filter({ hasText: "Chào mọi người từ Mai!" });
    await expect(card).toBeVisible();
    await other.screenshot({ path: testInfo.outputPath("desktop-feed.png") });
    await card.getByRole("button", { name: "Thích", exact: true }).click();
    await expect(card.getByRole("button", { name: "Bỏ thích" })).toBeVisible();
    await card.getByRole("button", { name: "Lưu bài" }).click();
    await expect(card.getByRole("button", { name: "Bỏ lưu" })).toBeVisible();

    await card.getByRole("link", { name: "Bình luận", exact: true }).click();
    await other
      .getByRole("textbox", { name: "Bình luận", exact: true })
      .fill("Chào Mai!");
    await other.getByRole("button", { name: "Gửi", exact: true }).click();
    await expect(other.getByText("Chào Mai!", { exact: true })).toBeVisible();

    await other.goto("/bookmarks");
    await expect(other.getByText("Chào mọi người từ Mai!")).toBeVisible();
    await other.reload();
    await expect(other.getByText("Chào mọi người từ Mai!")).toBeVisible();

    await other
      .getByRole("main")
      .getByRole("link", { name: /Mai @e2e_mai/ })
      .click();
    await other.getByRole("button", { name: "Nhắn tin", exact: true }).click();
    await other
      .getByRole("textbox", { name: "Nội dung tin nhắn" })
      .fill("Xin chào qua tin nhắn");
    await other.getByRole("button", { name: "Gửi", exact: true }).click();
    await expect(
      other.getByText("Xin chào qua tin nhắn", { exact: true }).first(),
    ).toBeVisible();

    await page.goto("/messages");
    await page.getByRole("link", { name: /An.*Xin chào qua tin nhắn/ }).click();
    await expect(
      page.locator(".chat-message").getByText("Xin chào qua tin nhắn"),
    ).toBeVisible();
    await page
      .getByRole("textbox", { name: "Nội dung tin nhắn" })
      .fill("Mình đã nhận!");
    await page.getByRole("button", { name: "Gửi", exact: true }).click();
    await expect(
      other.locator(".chat-message").getByText("Mình đã nhận!"),
    ).toBeVisible({ timeout: 15_000 });

    await page.goto("/notifications");
    await expect(
      page.getByText("đã bình luận về bài viết của bạn.", { exact: false }),
    ).toBeVisible();
    await page.getByRole("button", { name: "Đọc tất cả" }).click();
    await expect(
      page.getByRole("button", { name: "Đọc tất cả" }),
    ).toBeDisabled();

    await other.goto("/search?q=e2e_mai");
    await other
      .getByRole("main")
      .getByRole("link", { name: /Mai @e2e_mai/ })
      .click();
    await other.getByRole("button", { name: "Chặn", exact: true }).click();
    await other.getByRole("button", { name: "Chặn tài khoản" }).click();
    await expect(
      other.getByRole("heading", { name: "Bảng tin" }),
    ).toBeVisible();
    await expect(other.getByText("Chào mọi người từ Mai!")).toHaveCount(0);
    await other.goto("/settings");
    await other.getByRole("button", { name: "Đã chặn" }).click();
    await expect(other.getByText("@e2e_mai")).toBeVisible();
    await other.getByRole("button", { name: "Bỏ chặn" }).click();
    await expect(other.getByText("Bạn chưa chặn tài khoản nào.")).toBeVisible();
  } finally {
    await second.close();
  }
});

test("mobile registration and feed layout remain usable", async ({
  browser,
}, testInfo) => {
  const mobile = await browser.newContext({
    viewport: { width: 390, height: 844 },
    isMobile: true,
    hasTouch: true,
  });
  const page = await mobile.newPage();
  try {
    await page.goto("/login");
    await expect(
      page.locator(".auth-illustration [data-activity-face]"),
    ).toBeVisible();
    await expect(page.locator("body")).not.toContainText(/mạch/i);
    await page.screenshot({ path: testInfo.outputPath("mobile-login.png") });
    await register(page, "e2e_mobile", "Mobile");
    await expect(
      page.getByRole("navigation", { name: "Điều hướng mobile" }),
    ).toBeVisible();
    const nav = page.getByRole("navigation", { name: "Điều hướng mobile" });
    await expect(
      nav
        .getByRole("link", { name: "Bảng tin" })
        .locator('[data-mach-icon="home"]'),
    ).toBeVisible();
    await expect(nav.getByRole("link", { name: "Bảng tin" })).toHaveAttribute(
      "aria-current",
      "page",
    );
    await page.getByRole("link", { name: "Bài viết mới" }).click();
    await expect(
      page.getByRole("textbox", { name: "Nội dung bài viết" }),
    ).toBeFocused();
    const overflow = await page.evaluate(
      () => document.documentElement.scrollWidth > innerWidth,
    );
    expect(overflow).toBe(false);
    await page
      .getByRole("textbox", { name: "Nội dung bài viết" })
      .fill("Bài viết trên điện thoại");
    await page.getByRole("button", { name: "Đăng bài" }).click();
    const article = page
      .locator("article")
      .filter({ hasText: "Bài viết trên điện thoại" });
    await expect(article).toBeVisible();
    await expect(
      page.getByRole("textbox", { name: "Nội dung bài viết" }),
    ).toHaveValue("");
    await page.screenshot({ path: testInfo.outputPath("mobile-feed.png") });
    await article.getByLabel("Tùy chọn bài viết").click();
    await article.getByRole("button", { name: "Chỉnh sửa" }).click();
    await article
      .getByRole("textbox", { name: "Chỉnh sửa bài viết" })
      .fill("Đã sửa trên điện thoại");
    await page.getByRole("button", { name: "Lưu thay đổi" }).click();
    const edited = page
      .locator("article")
      .filter({ hasText: "Đã sửa trên điện thoại" });
    await expect(edited.locator(".post-content")).toHaveText(
      "Đã sửa trên điện thoại",
    );
    await edited.getByLabel("Tùy chọn bài viết").click();
    await edited.getByRole("button", { name: "Xóa bài viết" }).click();
    await edited.getByRole("button", { name: "Xóa bài", exact: true }).click();
    await expect(page.getByText("Bảng tin còn trống")).toBeVisible();
  } finally {
    await mobile.close();
  }
});

test("profile updates, pinned posts, reports and moderator decisions", async ({
  page,
  browser,
}) => {
  await register(page, "e2e_writer", "Writer");
  await page.goto("/settings");
  await page.getByLabel("Tên hiển thị").fill("Người viết");
  await page.getByLabel("Giới thiệu").fill("Một người yêu công nghệ.");
  await page.getByRole("button", { name: "Lưu thay đổi" }).click();
  await expect(page.getByText("Đã lưu thay đổi.")).toBeVisible();
  await page
    .getByRole("navigation", { name: "Điều hướng chính" })
    .getByRole("link", { name: "Trang cá nhân" })
    .click();
  await expect(page.getByText("Một người yêu công nghệ.")).toBeVisible();

  await page.goto("/");
  await page
    .getByRole("textbox", { name: "Nội dung bài viết" })
    .fill("Bài cần kiểm duyệt");
  await page.getByRole("button", { name: "Đăng bài" }).click();
  const card = page
    .locator("article")
    .filter({ hasText: "Bài cần kiểm duyệt" });
  await expect(card).toBeVisible();
  await card.getByLabel("Tùy chọn bài viết").click();
  await card.getByRole("button", { name: "Ghim vào hồ sơ" }).click();
  await expect(card.getByText("Bài viết đã ghim")).toBeVisible();

  const reviewerContext = await browser.newContext();
  const moderatorContext = await browser.newContext();
  try {
    const reviewer = await reviewerContext.newPage();
    await register(reviewer, "e2e_reviewer", "Reviewer");
    await reviewer.goto("/search?q=e2e_writer");
    await reviewer
      .getByRole("main")
      .getByRole("link", { name: /Người viết @e2e_writer/ })
      .click();
    const reported = reviewer
      .locator("article")
      .filter({ hasText: "Bài cần kiểm duyệt" });
    await reported.getByLabel("Tùy chọn bài viết").click();
    await reported.getByRole("button", { name: "Báo cáo bài viết" }).click();
    await reported
      .getByRole("textbox", { name: "Lý do báo cáo" })
      .fill("Kiểm tra quy trình báo cáo.");
    await reported.getByRole("button", { name: "Gửi báo cáo" }).click();
    await expect(reported.getByText("Đã gửi báo cáo.")).toBeVisible();

    const moderator = await moderatorContext.newPage();
    await moderator.goto("/login");
    await moderator
      .getByLabel("Tên người dùng hoặc email")
      .fill("e2e_moderator");
    await moderator.getByLabel("Mật khẩu").fill(password);
    await moderator.getByRole("button", { name: "Đăng nhập" }).click();
    await moderator
      .getByRole("navigation", { name: "Điều hướng chính" })
      .getByRole("link", { name: "Kiểm duyệt" })
      .click();
    const report = moderator
      .locator("article")
      .filter({ hasText: "Bài cần kiểm duyệt" });
    await expect(report).toBeVisible();
    await report.getByLabel("Quyết định").selectOption("hide");
    await report.getByLabel("Ghi chú").fill("Đã xem xét.");
    await report.getByRole("button", { name: "Xác nhận xử lý" }).click();
    await expect(
      moderator.getByText("Không có báo cáo trong danh sách này."),
    ).toBeVisible();
    await moderator.getByRole("button", { name: "Đã xử lý" }).click();
    await expect(report.getByText("Đã xem xét.")).toBeVisible();
    await reviewer.reload();
    await expect(
      reviewer.getByText("Chưa có bài viết", { exact: true }),
    ).toBeVisible();
    await expect(reviewer.getByText("Bài cần kiểm duyệt")).toHaveCount(0);

    await page.goto("/settings");
    await page.getByRole("button", { name: "Bảo mật" }).click();
    await expect(page.getByText("Phiên hiện tại")).toBeVisible();
    await page.getByLabel("Mật khẩu hiện tại").fill(password);
    await page.getByLabel("Mật khẩu mới").fill("NewPassword123");
    await page.getByRole("button", { name: "Đổi mật khẩu" }).click();
    await expect(
      page.getByRole("heading", { name: "Đăng nhập" }),
    ).toBeVisible();
  } finally {
    await reviewerContext.close();
    await moderatorContext.close();
  }
});

test("changes the white hamster's expression and saves a mixed shopping cart outfit", async ({
  page,
}) => {
  await page.setViewportSize({ width: 390, height: 844 });
  await register(page, "e2e_hamster_mix", "Hamster tester");
  await page.goto("/settings");
  const studio = page.getByRole("region", { name: "Ảnh đại diện" });
  const choose = async (name: string) =>
    studio.getByRole("button", { name, exact: true }).click();
  await choose("Phối sẵn");
  await choose("Hamster trúng số");
  await choose("Khuôn mặt");
  await expect(
    studio.getByText("Đầu hóa trang đang che khuôn mặt."),
  ).toHaveCount(0);
  const stage = studio.locator(".avatar-stage > canvas");
  const readPreview = () =>
    stage.evaluate((canvas: HTMLCanvasElement) => canvas.toDataURL());
  const laughing = await readPreview();
  await choose("Hamster khóc thành sông");
  await expect.poll(readPreview).not.toBe(laughing);
  await choose("Áo");
  await choose("Polo thu ngân");
  await choose("Quần & giày");
  await choose("Xe đẩy lệch bánh");
  await choose("Lưu avatar");
  await expect(studio.getByText("Đã cập nhật ảnh đại diện.")).toBeVisible();
  await page.reload();
  await expect(studio.locator(".avatar-studio-header img")).toHaveAttribute(
    "src",
    /catalog-v2294829362355-[a-f0-9]{32}\.png$/,
  );
  await choose("Khuôn mặt");
  await expect(
    studio.getByRole("button", { name: "Hamster khóc thành sông" }),
  ).toHaveAttribute("aria-pressed", "true");
});

test("guests compare measured counter updates on the system page", async ({
  page,
}) => {
  await page.goto("/system");
  await page.getByRole("button", { name: "Xử lý đồng thời" }).click();
  await page.getByRole("button", { name: "Chạy thí nghiệm" }).click();
  await expect(page.getByRole("status")).toContainText("Mất 3 lượt");
  await expect(page.getByText("4 / 4", { exact: true })).toHaveCount(2);
  await expect(page.getByText("1 / 4", { exact: true })).toBeVisible();
  await page.setViewportSize({ width: 360, height: 800 });
  await page.getByRole("button", { name: "2 tác vụ" }).click();
  await expect(page.getByText("1 / 4", { exact: true })).toHaveCount(0);
  await page.getByRole("button", { name: "Chạy thí nghiệm" }).click();
  await expect(page.getByRole("status")).toContainText("Mất 1 lượt");
  await expect(page.getByText("2 / 2", { exact: true })).toHaveCount(2);
  expect(
    await page.evaluate(
      () => document.documentElement.scrollWidth > innerWidth,
    ),
  ).toBe(false);
});

test("refreshes the open inbox and badge before the polling interval", async ({
  page,
  browser,
}) => {
  test.skip(!process.env.SOCIALMEDIA_TEST_RABBITMQ, "Requires a test broker");
  const second = await browser.newContext();
  try {
    await register(page, "e2e_inbox", "Bình");
    const actor = await second.newPage();
    await register(actor, "e2e_reader", "Lan");
    await actor.goto("/search?q=e2e_inbox");
    await page.goto("/notifications");
    await expect(page.getByText("Chưa có thông báo")).toBeVisible();
    await actor
      .getByRole("main")
      .getByRole("button", { name: "Theo dõi", exact: true })
      .click();
    await expect(page.locator(".notification-body")).toContainText(
      "Lan đã theo dõi bạn.",
      { timeout: 10000 },
    );
    await expect(page.locator(".nav-count")).toHaveText("1");
  } finally {
    await second.close();
  }
});
