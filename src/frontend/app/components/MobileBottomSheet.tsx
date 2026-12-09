import { useRef, useState, type ReactNode, type TouchEvent } from "react";
import type { PoiItem, ResultadoRota } from "~/types/map";

export interface MobileBottomSheetProps {
  isOpen: boolean;
  onOpenChange: (open: boolean) => void;
  pois: PoiItem[];
  maxPois: number;
  routeResult: ResultadoRota | null;
  isCalculatingRoute: boolean;
  onCalculateRoute: () => void;
  children: ReactNode;
}

const SWIPE_THRESHOLD_PX = 40;
const MAX_DRAG_FEEDBACK_PX = 96;

function formatDistance(meters: number): string {
  if (meters < 1000) {
    return `${Math.round(meters).toLocaleString("pt-BR")} m`;
  }
  return `${(meters / 1000).toLocaleString("pt-BR", {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  })} km`;
}

function formatDuration(totalSeconds: number): string {
  const rounded = Math.round(totalSeconds);
  if (rounded < 60) {
    return `${rounded} s`;
  }
  const minutes = Math.floor(rounded / 60);
  const seconds = rounded % 60;
  return seconds === 0 ? `${minutes} min` : `${minutes} min ${seconds} s`;
}

function getPeekSummary(
  pois: PoiItem[],
  maxPois: number,
  routeResult: ResultadoRota | null,
  isCalculatingRoute: boolean,
): { label: string; badgeText: string; badgeClass: string } {
  if (isCalculatingRoute) {
    return {
      label: "Calculando rota...",
      badgeText: `${pois.length}/${maxPois}`,
      badgeClass: "border-blue-200 bg-blue-50 text-blue-700",
    };
  }

  if (routeResult && !routeResult.sucesso) {
    return {
      label: "Rota desconectada",
      badgeText: "Erro",
      badgeClass: "border-rose-200 bg-rose-50 text-rose-700",
    };
  }

  if (routeResult?.sucesso) {
    return {
      label: `${formatDistance(routeResult.distanciaTotalMetros)} • ${formatDuration(routeResult.tempoTotalSegundos)}`,
      badgeText: "Rota",
      badgeClass: "border-emerald-200 bg-emerald-50 text-emerald-700",
    };
  }

  if (pois.length === 0) {
    return {
      label: "Toque no mapa para marcar POIs",
      badgeText: `0/${maxPois}`,
      badgeClass: "border-slate-200 bg-slate-100 text-slate-600",
    };
  }

  const resolvingCount = pois.filter(
    (poi) => poi.status === "resolving" || !poi.vertice,
  ).length;
  if (resolvingCount > 0) {
    return {
      label: "Localizando vértice...",
      badgeText: `${pois.length}/${maxPois}`,
      badgeClass: "border-blue-200 bg-blue-50 text-blue-700",
    };
  }

  return {
    label:
      pois.length >= maxPois
        ? "Pontos prontos para rota"
        : "Marque mais 1 ponto no mapa",
    badgeText: `${pois.length}/${maxPois}`,
    badgeClass: "border-slate-200 bg-slate-100 text-slate-700",
  };
}

/**
 * Responsive mobile bottom sheet (rendered below `md` / 768px) that wraps
 * `PoiPanel` and `MetricsPanel` with a compact peek bar, quick route action,
 * tap-to-toggle, touch-swipe gestures, and tap-outside-to-close backdrop.
 */
export function MobileBottomSheet({
  isOpen,
  onOpenChange,
  pois,
  maxPois,
  routeResult,
  isCalculatingRoute,
  onCalculateRoute,
  children,
}: MobileBottomSheetProps) {
  const touchStartYRef = useRef<number | null>(null);
  const [dragOffsetY, setDragOffsetY] = useState(0);

  const allPoisResolved =
    pois.length >= 2 &&
    pois.every((poi) => poi.status === "resolved" && poi.vertice);
  const showQuickCalculate =
    !isOpen && allPoisResolved && !isCalculatingRoute && routeResult === null;

  const summary = getPeekSummary(
    pois,
    maxPois,
    routeResult,
    isCalculatingRoute,
  );

  const handleTouchStart = (event: TouchEvent<HTMLDivElement>) => {
    if (event.touches.length !== 1) {
      return;
    }
    touchStartYRef.current = event.touches[0].clientY;
    setDragOffsetY(0);
  };

  const handleTouchMove = (event: TouchEvent<HTMLDivElement>) => {
    if (touchStartYRef.current === null || event.touches.length !== 1) {
      return;
    }
    const deltaY = event.touches[0].clientY - touchStartYRef.current;

    if (isOpen) {
      // Allow downward drag feedback when open
      setDragOffsetY(Math.max(0, Math.min(deltaY, MAX_DRAG_FEEDBACK_PX)));
    } else {
      // Allow slight upward drag feedback when collapsed
      setDragOffsetY(Math.min(0, Math.max(deltaY, -MAX_DRAG_FEEDBACK_PX / 2)));
    }
  };

  const handleTouchEnd = () => {
    if (touchStartYRef.current === null) {
      return;
    }

    if (isOpen && dragOffsetY > SWIPE_THRESHOLD_PX) {
      onOpenChange(false);
    } else if (!isOpen && dragOffsetY < -SWIPE_THRESHOLD_PX / 2) {
      onOpenChange(true);
    }

    touchStartYRef.current = null;
    setDragOffsetY(0);
  };

  return (
    <>
      {isOpen && (
        <div
          aria-hidden="true"
          onClick={() => onOpenChange(false)}
          className="fixed inset-0 z-[999] bg-slate-900/15 transition-opacity md:hidden"
        />
      )}

      <aside
        aria-label="Painel móvel de controle e métricas"
        style={
          dragOffsetY !== 0
            ? { transform: `translateY(${dragOffsetY}px)` }
            : undefined
        }
        className={`fixed inset-x-0 bottom-0 z-[1000] flex flex-col rounded-t-2xl border-t border-slate-200/90 bg-white/95 shadow-2xl backdrop-blur-md transition-transform duration-200 md:hidden ${
          isOpen ? "max-h-[75dvh]" : ""
        }`}
      >
        <div
          onTouchStart={handleTouchStart}
          onTouchMove={handleTouchMove}
          onTouchEnd={handleTouchEnd}
          className="shrink-0 touch-none select-none"
        >
          <div className="flex justify-center pt-2 pb-1">
            <span
              aria-hidden="true"
              className="h-1 w-10 rounded-full bg-slate-300"
            />
          </div>

          <div className="flex items-center gap-2 px-3 pb-3 pt-0.5">
            <button
              type="button"
              onClick={() => onOpenChange(!isOpen)}
              aria-expanded={isOpen}
              aria-controls="mobile-bottom-sheet-content"
              className="flex min-w-0 flex-1 cursor-pointer items-center gap-2 text-left"
            >
              <span
                className={`shrink-0 rounded-full border px-2 py-0.5 text-[11px] font-semibold ${summary.badgeClass}`}
              >
                {summary.badgeText}
              </span>
              <span className="truncate text-xs font-semibold text-slate-800">
                {summary.label}
              </span>
            </button>

            {showQuickCalculate && (
              <button
                type="button"
                onClick={(event) => {
                  event.stopPropagation();
                  onCalculateRoute();
                }}
                className="shrink-0 cursor-pointer rounded-lg bg-blue-600 px-3 py-1.5 text-xs font-semibold text-white shadow-xs transition-colors hover:bg-blue-700"
              >
                Calcular Rota
              </button>
            )}

            <button
              type="button"
              onClick={() => onOpenChange(!isOpen)}
              aria-label={isOpen ? "Recolher painel" : "Expandir painel"}
              aria-expanded={isOpen}
              aria-controls="mobile-bottom-sheet-content"
              className="flex h-8 w-8 shrink-0 cursor-pointer items-center justify-center rounded-lg text-slate-500 transition-colors hover:bg-slate-100 hover:text-slate-800"
            >
              <svg
                aria-hidden="true"
                viewBox="0 0 20 20"
                fill="currentColor"
                className={`h-4 w-4 transition-transform duration-200 ${
                  isOpen ? "rotate-180" : ""
                }`}
              >
                <path
                  fillRule="evenodd"
                  d="M14.77 12.79a.75.75 0 01-1.06-.02L10 8.832 6.29 12.77a.75.75 0 11-1.08-1.04l4.25-4.5a.75.75 0 011.08 0l4.25 4.5a.75.75 0 01-.02 1.06z"
                  clipRule="evenodd"
                />
              </svg>
            </button>
          </div>
        </div>

        {isOpen && (
          <div
            id="mobile-bottom-sheet-content"
            className="min-h-0 flex-1 space-y-3 overflow-y-auto overscroll-contain border-t border-slate-200/80 bg-slate-50/60 px-3 pt-3 pb-4"
          >
            {children}
          </div>
        )}
      </aside>
    </>
  );
}
