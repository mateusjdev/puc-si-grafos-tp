import { useEffect } from "react";

export interface ToastNotification {
  id: number;
  title: string;
  message: string;
}

interface ToastProps {
  notification: ToastNotification | null;
  durationMs?: number;
  onClose: () => void;
}

export function Toast({
  notification,
  durationMs = 4500,
  onClose,
}: ToastProps) {
  useEffect(() => {
    if (!notification) {
      return;
    }

    const timerId = window.setTimeout(() => {
      onClose();
    }, durationMs);

    return () => {
      window.clearTimeout(timerId);
    };
  }, [durationMs, notification, onClose]);

  if (!notification) {
    return null;
  }

  return (
    <div
      role="alert"
      aria-live="assertive"
      className="pointer-events-none fixed top-4 left-1/2 z-[1100] w-full max-w-md -translate-x-1/2 px-4"
    >
      <div className="pointer-events-auto flex items-start gap-3 rounded-xl border border-amber-300/90 bg-white/95 px-4 py-3 text-slate-800 shadow-lg backdrop-blur-md">
        <span
          aria-hidden="true"
          className="mt-0.5 flex h-5 w-5 shrink-0 items-center justify-center rounded-full bg-amber-100 text-amber-700"
        >
          <svg
            viewBox="0 0 20 20"
            fill="currentColor"
            className="h-3.5 w-3.5"
          >
            <path
              fillRule="evenodd"
              d="M8.485 2.495c.673-1.167 2.357-1.167 3.03 0l6.28 10.875c.673 1.167-.17 2.625-1.516 2.625H3.72c-1.347 0-2.189-1.458-1.515-2.625L8.485 2.495ZM10 6a.75.75 0 0 1 .75.75v3.5a.75.75 0 0 1-1.5 0v-3.5A.75.75 0 0 1 10 6Zm0 9a1 1 0 1 0 0-2 1 1 0 0 0 0 2Z"
              clipRule="evenodd"
            />
          </svg>
        </span>

        <div className="min-w-0 flex-1">
          <p className="text-xs font-semibold text-slate-900">
            {notification.title}
          </p>
          <p className="mt-0.5 text-xs leading-relaxed text-slate-600">
            {notification.message}
          </p>
        </div>

        <button
          type="button"
          onClick={onClose}
          aria-label="Fechar notificação"
          className="shrink-0 rounded-lg p-1 text-slate-400 transition-colors hover:bg-slate-100 hover:text-slate-600"
        >
          <svg
            viewBox="0 0 20 20"
            fill="currentColor"
            className="h-4 w-4"
          >
            <path d="M6.28 5.22a.75.75 0 0 0-1.06 1.06L8.94 10l-3.72 3.72a.75.75 0 1 0 1.06 1.06L10 11.06l3.72 3.72a.75.75 0 1 0 1.06-1.06L11.06 10l3.72-3.72a.75.75 0 0 0-1.06-1.06L10 8.94 6.28 5.22Z" />
          </svg>
        </button>
      </div>
    </div>
  );
}
