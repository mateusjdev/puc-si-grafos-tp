import type { Config } from "@react-router/dev/config";
import { syncWwwroot } from "./scripts/sync-wwwroot.mjs";

export default {
  // Server-side render disabled (SPA mode): outputs static client assets in build/client
  ssr: false,
  basename: "/",
  buildEnd({ reactRouterConfig }) {
    syncWwwroot({
      buildDirectory: reactRouterConfig.buildDirectory,
    });
  },
} satisfies Config;
