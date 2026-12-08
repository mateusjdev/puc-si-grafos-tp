import { reactRouter } from "@react-router/dev/vite";
import tailwindcss from "@tailwindcss/vite";
import { defineConfig } from "vite";

const backendTarget = process.env.BACKEND_URL || "http://localhost:5078";

export default defineConfig({
  plugins: [tailwindcss(), reactRouter()],
  resolve: {
    tsconfigPaths: true,
  },
  server: {
    proxy: {
      "/obter-info-mapa": { target: backendTarget, changeOrigin: true },
      "/no-mais-proximo": { target: backendTarget, changeOrigin: true },
      "/calcular-rota": { target: backendTarget, changeOrigin: true },
      "/api": { target: backendTarget, changeOrigin: true },
    },
  },
});
