import { defineConfig, devices } from "@playwright/test";

export default defineConfig({
  testDir: "./e2e",
  timeout: 60_000,
  workers: 1,
  use: {
    ...devices["Desktop Chrome"],
    baseURL: "http://127.0.0.1:5177",
    trace: "retain-on-failure",
    connectOptions: process.env.SOCIALMEDIA_PLAYWRIGHT_WS
      ? { wsEndpoint: process.env.SOCIALMEDIA_PLAYWRIGHT_WS }
      : undefined,
    launchOptions: process.env.SOCIALMEDIA_CHROME
      ? { executablePath: process.env.SOCIALMEDIA_CHROME }
      : {},
  },
  webServer: {
    command: "npm run dev -- --host 127.0.0.1 --port 5177 --strictPort",
    url: "http://127.0.0.1:5177",
    env: { SOCIALMEDIA_API_TARGET: "http://127.0.0.1:5087" },
    reuseExistingServer: false,
  },
});
