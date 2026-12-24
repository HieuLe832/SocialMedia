import { defineConfig, loadEnv } from "vite";
import react from "@vitejs/plugin-react";

export default defineConfig(({ mode }) => {
  const env = loadEnv(mode, process.cwd(), "");
  const target = env.SOCIALMEDIA_API_TARGET || "http://localhost:5080";
  const proxy = {
    "/api": { target, changeOrigin: true, ws: true },
    "/uploads": { target, changeOrigin: true },
  };
  return {
    plugins: [react()],
    server: { proxy, port: 5173 },
    preview: { proxy, port: 4173 },
  };
});
