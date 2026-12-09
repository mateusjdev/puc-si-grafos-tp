import { cpSync, existsSync, mkdirSync, rmSync } from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const FRONTEND_ROOT = path.resolve(
  path.dirname(fileURLToPath(import.meta.url)),
  "..",
);

export const DEFAULT_BACKEND_PROJECT_DIR = path.resolve(
  FRONTEND_ROOT,
  "../backend/Calculon/Calculon",
);

/**
 * Copies the static React Router SPA client build into the C# backend's
 * `wwwroot` directory so ASP.NET Core can serve the app from a single instance.
 */
export function syncWwwroot({
  buildDirectory = path.join(FRONTEND_ROOT, "build"),
  backendProjectDir = DEFAULT_BACKEND_PROJECT_DIR,
  force = false,
} = {}) {
  const sourceDir = path.join(buildDirectory, "client");
  const targetDir = path.join(backendProjectDir, "wwwroot");

  if (!existsSync(sourceDir)) {
    throw new Error(
      `Client build directory not found at "${sourceDir}". Run "pnpm build" first.`,
    );
  }

  if (!force && !existsSync(backendProjectDir)) {
    console.info(
      `[sync-wwwroot] Skipped: backend project directory not found at "${backendProjectDir}".`,
    );
    return { synced: false, targetDir };
  }

  rmSync(targetDir, { recursive: true, force: true });
  mkdirSync(targetDir, { recursive: true });

  cpSync(sourceDir, targetDir, {
    recursive: true,
    filter: (src) => path.basename(src) !== ".vite",
  });

  console.info(`[sync-wwwroot] Copied SPA bundle to "${targetDir}".`);
  return { synced: true, targetDir };
}

const isDirectExecution =
  process.argv[1] &&
  path.resolve(process.argv[1]) === fileURLToPath(import.meta.url);

if (isDirectExecution) {
  const force = process.argv.includes("--force");
  syncWwwroot({ force });
}
