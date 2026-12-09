export const DEFAULT_BACKEND_PROJECT_DIR: string;

export interface SyncWwwrootOptions {
  buildDirectory?: string;
  backendProjectDir?: string;
  force?: boolean;
}

export function syncWwwroot(options?: SyncWwwrootOptions): {
  synced: boolean;
  targetDir: string;
};
