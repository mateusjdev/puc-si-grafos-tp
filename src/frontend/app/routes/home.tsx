import { useCallback, useEffect, useRef, useState } from "react";
import type { Route } from "./+types/home";
import { BenchmarkModal } from "~/components/BenchmarkModal";
import { Map, type MapBounds, type MapFitBoundsOptions } from "~/components/Map";
import { MetricsPanel } from "~/components/MetricsPanel";
import { MobileBottomSheet } from "~/components/MobileBottomSheet";
import { PoiPanel } from "~/components/PoiPanel";
import { Toast, type ToastNotification } from "~/components/Toast";
import {
  buscarVerticeMaisProximo,
  calcularRota,
  obterInfoMapa,
  obterMalhaCarregada,
} from "~/services/mapApi";
import type {
  AlgoritmoRota,
  BenchmarkRun,
  Coordenadas,
  InfoMapaDTO,
  MalhaCarregadaDTO,
  PoiItem,
  ResultadoRota,
  TipoPeso,
  Vertice,
} from "~/types/map";
import { ALGORITMOS_DISPONIVEIS } from "~/utils/benchmark";

const MAX_POIS = 2;

const DESKTOP_FIT_BOUNDS_OPTIONS: MapFitBoundsOptions = {
  // Reserve space for the top-left floating column (w-80 + left-4 = 336px) plus breathing room.
  paddingTopLeft: [368, 48],
  paddingBottomRight: [48, 48],
  maxZoom: 16,
  animate: true,
  duration: 0.6,
};

const MOBILE_FIT_BOUNDS_OPTIONS: MapFitBoundsOptions = {
  // Reserve space for the top-right mesh toggle button and bottom peek bar on phones.
  paddingTopLeft: [24, 72],
  paddingBottomRight: [24, 96],
  maxZoom: 16,
  animate: true,
  duration: 0.6,
};

function computeBounds(points: Coordenadas[]): MapBounds | undefined {
  if (points.length === 0) {
    return undefined;
  }

  let minLat = points[0].latitude;
  let maxLat = points[0].latitude;
  let minLong = points[0].longitude;
  let maxLong = points[0].longitude;

  for (let i = 1; i < points.length; i++) {
    const { latitude, longitude } = points[i];
    if (latitude < minLat) minLat = latitude;
    if (latitude > maxLat) maxLat = latitude;
    if (longitude < minLong) minLong = longitude;
    if (longitude > maxLong) maxLong = longitude;
  }

  return { minLat, maxLat, minLong, maxLong };
}

function getResolvedVertices(pois: PoiItem[]): Vertice[] {
  return pois
    .map((poi) => poi.vertice)
    .filter((vertice): vertice is Vertice => Boolean(vertice));
}

export function meta({}: Route.MetaArgs) {
  return [
    { title: "Calculon" },
    { name: "description", content: "Visualizador de mapa urbano e rotas" },
  ];
}

export default function Home() {
  const [pois, setPois] = useState<PoiItem[]>([]);
  const [criterio, setCriterio] = useState<TipoPeso>("Distancia");
  const [algoritmo, setAlgoritmo] = useState<AlgoritmoRota>("Dijkstra");
  const [mapInfo, setMapInfo] = useState<InfoMapaDTO | null>(null);
  const [routePath, setRoutePath] = useState<Coordenadas[]>([]);
  const [routeResult, setRouteResult] = useState<ResultadoRota | null>(null);
  const [mapBounds, setMapBounds] = useState<MapBounds | undefined>(undefined);
  const [isCalculatingRoute, setIsCalculatingRoute] = useState(false);
  const [benchmarkRun, setBenchmarkRun] = useState<BenchmarkRun | null>(null);
  const [isBenchmarkModalOpen, setIsBenchmarkModalOpen] = useState(false);
  const [isMetricsExpanded, setIsMetricsExpanded] = useState(false);
  const [isMobileSheetOpen, setIsMobileSheetOpen] = useState(false);
  const [isMobileViewport, setIsMobileViewport] = useState(false);
  const [showLoadedMesh, setShowLoadedMesh] = useState(false);
  const [loadedMesh, setLoadedMesh] = useState<MalhaCarregadaDTO | null>(null);
  const [isLoadingMesh, setIsLoadingMesh] = useState(false);
  const [toastNotification, setToastNotification] =
    useState<ToastNotification | null>(null);

  const poiCountRef = useRef(0);
  const nextLocalIdRef = useRef(1);
  const nextToastIdRef = useRef(1);
  const routeRequestIdRef = useRef(0);
  const benchmarkRequestIdRef = useRef(0);
  const meshRequestIdRef = useRef(0);
  const showLoadedMeshRef = useRef(false);
  showLoadedMeshRef.current = showLoadedMesh;

  const refreshLoadedMesh = useCallback(async () => {
    const requestId = ++meshRequestIdRef.current;
    setIsLoadingMesh(true);

    try {
      const malha = await obterMalhaCarregada();
      if (requestId === meshRequestIdRef.current) {
        setLoadedMesh(malha);
      }
    } catch (error) {
      if (requestId === meshRequestIdRef.current) {
        console.error("Erro ao carregar malha do grafo:", error);
      }
    } finally {
      if (requestId === meshRequestIdRef.current) {
        setIsLoadingMesh(false);
      }
    }
  }, []);

  const handleToggleLoadedMesh = useCallback(() => {
    setShowLoadedMesh((prev) => {
      const next = !prev;
      showLoadedMeshRef.current = next;
      if (next) {
        void refreshLoadedMesh();
      }
      return next;
    });
  }, [refreshLoadedMesh]);

  useEffect(() => {
    const mediaQuery = window.matchMedia("(max-width: 767px)");
    const updateViewport = () => setIsMobileViewport(mediaQuery.matches);
    updateViewport();
    mediaQuery.addEventListener("change", updateViewport);
    return () => {
      mediaQuery.removeEventListener("change", updateViewport);
    };
  }, []);

  useEffect(() => {
    let isCancelled = false;

    void obterInfoMapa()
      .then((info) => {
        if (isCancelled) {
          return;
        }
        setMapInfo(info);
        if (poiCountRef.current === 0 && routeRequestIdRef.current === 0) {
          setMapBounds(info.boundingBox);
        }
      })
      .catch((error) => {
        if (!isCancelled) {
          console.error("Erro ao obter informações do mapa:", error);
        }
      });

    return () => {
      isCancelled = true;
    };
  }, []);

  const resetRoute = useCallback(() => {
    routeRequestIdRef.current += 1;
    benchmarkRequestIdRef.current += 1;
    setIsCalculatingRoute(false);
    setRoutePath([]);
    setRouteResult(null);
    setBenchmarkRun(null);
    setIsBenchmarkModalOpen(false);
  }, []);

  const executeRouteCalculation = useCallback(
    async (
      targetPois: PoiItem[],
      selectedCriterio: TipoPeso,
      selectedAlgoritmo: AlgoritmoRota,
      options: { fitBounds?: boolean } = {},
    ) => {
      const vertices = getResolvedVertices(targetPois);
      if (vertices.length < 2) {
        return;
      }

      const requestId = ++routeRequestIdRef.current;
      setIsCalculatingRoute(true);

      try {
        const resultado = await calcularRota(vertices, {
          criterio: selectedCriterio,
          algoritmo: selectedAlgoritmo,
        });
        if (requestId !== routeRequestIdRef.current) {
          return;
        }

        setRouteResult(resultado);
        setIsMetricsExpanded(true);
        setIsMobileSheetOpen(false);

        if (!resultado.sucesso) {
          setRoutePath([]);
          return;
        }

        setRoutePath(resultado.caminho);

        if (options.fitBounds !== false) {
          const boundsPoints: Coordenadas[] = [
            ...vertices.map((vertice) => ({
              latitude: vertice.latitude,
              longitude: vertice.longitude,
            })),
            ...resultado.caminho,
          ];
          const nextBounds = computeBounds(boundsPoints);
          if (nextBounds) {
            setMapBounds(nextBounds);
          }
        }
      } finally {
        if (requestId === routeRequestIdRef.current) {
          setIsCalculatingRoute(false);
        }
        if (showLoadedMeshRef.current) {
          void refreshLoadedMesh();
        }
      }
    },
    [refreshLoadedMesh],
  );

  const showToast = useCallback((title: string, message: string) => {
    setToastNotification({
      id: nextToastIdRef.current++,
      title,
      message,
    });
  }, []);

  const handleCloseToast = useCallback(() => {
    setToastNotification(null);
  }, []);

  const handleMapClick = useCallback(
    (coordinates: Coordenadas) => {
      if (isMobileSheetOpen) {
        setIsMobileSheetOpen(false);
        return;
      }
      if (poiCountRef.current >= MAX_POIS) {
        return;
      }

      const localId = `poi-${nextLocalIdRef.current++}`;
      poiCountRef.current += 1;
      resetRoute();

      const newPoi: PoiItem = {
        localId,
        clickedCoordinates: coordinates,
        status: "resolving",
      };

      setPois((prev) => [...prev, newPoi]);

      void buscarVerticeMaisProximo(coordinates)
        .then((vertice) => {
          setPois((prev) =>
            prev.map((item) =>
              item.localId === localId
                ? { ...item, status: "resolved", vertice }
                : item,
            ),
          );
          if (showLoadedMeshRef.current) {
            void refreshLoadedMesh();
          }
        })
        .catch((error: unknown) => {
          // If vertex lookup fails, remove the unresolved POI so the user can retry.
          setPois((prev) => {
            const next = prev.filter((item) => item.localId !== localId);
            poiCountRef.current = next.length;
            return next;
          });

          const message =
            error instanceof Error && error.message.trim().length > 0
              ? error.message
              : "O ponto selecionado está fora da área coberta pelo mapa.";
          showToast("Ponto fora da área do mapa", message);
        });
    },
    [isMobileSheetOpen, refreshLoadedMesh, resetRoute, showToast],
  );

  const handleRemovePoi = useCallback(
    (localId: string) => {
      setPois((prev) => {
        const next = prev.filter((item) => item.localId !== localId);
        poiCountRef.current = next.length;
        return next;
      });
      resetRoute();
    },
    [resetRoute],
  );

  const handleClearAll = useCallback(() => {
    poiCountRef.current = 0;
    setPois([]);
    resetRoute();
  }, [resetRoute]);

  const maybeRecalculateForOption = useCallback(
    (nextCriterio: TipoPeso, nextAlgoritmo: AlgoritmoRota) => {
      const hasActiveOrFinishedRoute =
        routeResult !== null || isCalculatingRoute;
      if (
        hasActiveOrFinishedRoute &&
        pois.length >= 2 &&
        pois.every((poi) => poi.status === "resolved" && poi.vertice)
      ) {
        void executeRouteCalculation(pois, nextCriterio, nextAlgoritmo, {
          fitBounds: false,
        });
      }
    },
    [executeRouteCalculation, isCalculatingRoute, pois, routeResult],
  );

  const handleChangeCriterio = useCallback(
    (nextCriterio: TipoPeso) => {
      if (nextCriterio === criterio) {
        return;
      }
      setCriterio(nextCriterio);
      maybeRecalculateForOption(nextCriterio, algoritmo);
    },
    [algoritmo, criterio, maybeRecalculateForOption],
  );

  const handleChangeAlgoritmo = useCallback(
    (nextAlgoritmo: AlgoritmoRota) => {
      if (nextAlgoritmo === algoritmo) {
        return;
      }
      setAlgoritmo(nextAlgoritmo);
      maybeRecalculateForOption(criterio, nextAlgoritmo);
    },
    [algoritmo, criterio, maybeRecalculateForOption],
  );

  const handleCalculateRoute = useCallback(() => {
    void executeRouteCalculation(pois, criterio, algoritmo, { fitBounds: true });
  }, [algoritmo, criterio, executeRouteCalculation, pois]);

  const handleRunBenchmark = useCallback(async () => {
    const vertices = getResolvedVertices(pois);
    if (vertices.length < 2) {
      return;
    }

    const requestId = ++benchmarkRequestIdRef.current;
    routeRequestIdRef.current += 1;
    setIsCalculatingRoute(false);
    setIsMobileSheetOpen(false);

    const initialRun: BenchmarkRun = {
      criterio,
      origem: vertices[0],
      destino: vertices[1],
      entries: ALGORITMOS_DISPONIVEIS.map((alg) => ({
        algoritmo: alg,
        status: "pending",
      })),
      isRunning: true,
      startedAt: Date.now(),
    };

    setBenchmarkRun(initialRun);
    setIsBenchmarkModalOpen(true);

    let drewRouteOnMap = false;

    try {
      for (const alg of ALGORITMOS_DISPONIVEIS) {
        if (requestId !== benchmarkRequestIdRef.current) {
          return;
        }

        setBenchmarkRun((prev) =>
          prev
            ? {
                ...prev,
                entries: prev.entries.map((entry) =>
                  entry.algoritmo === alg
                    ? { ...entry, status: "running" }
                    : entry,
                ),
              }
            : prev,
        );

        const resultado = await calcularRota(vertices, {
          criterio,
          algoritmo: alg,
        });

        if (requestId !== benchmarkRequestIdRef.current) {
          return;
        }

        setBenchmarkRun((prev) =>
          prev
            ? {
                ...prev,
                entries: prev.entries.map((entry) =>
                  entry.algoritmo === alg
                    ? { ...entry, status: "done", resultado }
                    : entry,
                ),
              }
            : prev,
        );

        if (alg === algoritmo) {
          setRouteResult(resultado);
          setIsMetricsExpanded(true);
        }

        if (!drewRouteOnMap && resultado.sucesso) {
          drewRouteOnMap = true;
          setRoutePath(resultado.caminho);
          const boundsPoints: Coordenadas[] = [
            ...vertices.map((vertice) => ({
              latitude: vertice.latitude,
              longitude: vertice.longitude,
            })),
            ...resultado.caminho,
          ];
          const nextBounds = computeBounds(boundsPoints);
          if (nextBounds) {
            setMapBounds(nextBounds);
          }
        }
      }
    } finally {
      if (requestId === benchmarkRequestIdRef.current) {
        setBenchmarkRun((prev) =>
          prev
            ? {
                ...prev,
                isRunning: false,
                finishedAt: Date.now(),
              }
            : prev,
        );
      }
      if (showLoadedMeshRef.current) {
        void refreshLoadedMesh();
      }
    }
  }, [algoritmo, criterio, pois, refreshLoadedMesh]);

  const handleCloseBenchmarkModal = useCallback(() => {
    setIsBenchmarkModalOpen(false);
  }, []);

  const handleBenchmarkButtonClick = useCallback(() => {
    const vertices = getResolvedVertices(pois);
    if (vertices.length < 2) {
      return;
    }

    const isSameBenchmarkContext =
      benchmarkRun !== null &&
      !benchmarkRun.isRunning &&
      benchmarkRun.origem.id === vertices[0].id &&
      benchmarkRun.destino.id === vertices[1].id &&
      benchmarkRun.criterio === criterio;

    if (isSameBenchmarkContext) {
      setIsMobileSheetOpen(false);
      setIsBenchmarkModalOpen(true);
      return;
    }

    void handleRunBenchmark();
  }, [benchmarkRun, criterio, handleRunBenchmark, pois]);

  const panelContent = (
    <>
      <PoiPanel
        pois={pois}
        maxPois={MAX_POIS}
        criterio={criterio}
        algoritmo={algoritmo}
        isCalculatingRoute={isCalculatingRoute}
        isRunningBenchmark={Boolean(benchmarkRun?.isRunning)}
        hasRouteResult={routeResult !== null}
        onChangeCriterio={handleChangeCriterio}
        onChangeAlgoritmo={handleChangeAlgoritmo}
        onRemovePoi={handleRemovePoi}
        onClearAll={handleClearAll}
        onCalculateRoute={handleCalculateRoute}
        onRunBenchmark={handleBenchmarkButtonClick}
      />

      <MetricsPanel
        mapInfo={mapInfo}
        routeResult={routeResult}
        isCalculatingRoute={isCalculatingRoute}
        isExpanded={isMetricsExpanded}
        onToggleExpanded={() => setIsMetricsExpanded((prev) => !prev)}
      />
    </>
  );

  return (
    <main className="relative h-dvh w-screen overflow-hidden">
      <Map
        pois={pois}
        routePath={routePath}
        loadedMesh={loadedMesh}
        showLoadedMesh={showLoadedMesh}
        bounds={mapBounds}
        boundsOptions={
          isMobileViewport
            ? MOBILE_FIT_BOUNDS_OPTIONS
            : DESKTOP_FIT_BOUNDS_OPTIONS
        }
        onClick={handleMapClick}
      />

      <Toast notification={toastNotification} onClose={handleCloseToast} />

      <div className="pointer-events-none absolute top-4 right-4 z-[1000] flex flex-col items-end gap-2">
        <button
          type="button"
          onClick={handleToggleLoadedMesh}
          aria-pressed={showLoadedMesh}
          className={`pointer-events-auto flex items-center gap-2 rounded-xl border px-3.5 py-2 text-xs font-semibold shadow-lg backdrop-blur-md transition-colors ${
            showLoadedMesh
              ? "border-slate-700 bg-slate-900/90 text-white hover:bg-slate-800/95"
              : "border-slate-200/90 bg-white/95 text-slate-700 hover:bg-slate-50"
          }`}
        >
          <span
            aria-hidden="true"
            className={`inline-block h-2 w-2 rounded-full ${
              showLoadedMesh ? "bg-emerald-400" : "bg-slate-400"
            }`}
          />
          <span>{showLoadedMesh ? "Ocultar malha" : "Exibir malha"}</span>
          {isLoadingMesh && (
            <span className="text-[11px] font-normal opacity-75">
              Carregando...
            </span>
          )}
        </button>

        {showLoadedMesh && loadedMesh && (
          <div className="pointer-events-auto rounded-lg border border-slate-200/90 bg-white/95 px-3 py-1.5 text-[11px] font-medium text-slate-600 shadow-md backdrop-blur-md">
            {loadedMesh.totalVertices === 0
              ? "Nenhum chunk carregado ainda"
              : `${loadedMesh.totalVertices.toLocaleString("pt-BR")} vértices · ${loadedMesh.totalArestas.toLocaleString("pt-BR")} arestas`}
          </div>
        )}
      </div>

      <aside
        aria-label="Painel lateral de controle e métricas"
        className="pointer-events-none absolute top-4 left-4 z-[1000] hidden w-80 max-w-[calc(100vw-2rem)] md:block"
      >
        <div className="pointer-events-auto -m-2 flex max-h-[calc(100dvh-2rem)] flex-col gap-3 overflow-y-auto p-2">
          {panelContent}
        </div>
      </aside>

      <MobileBottomSheet
        isOpen={isMobileSheetOpen}
        onOpenChange={setIsMobileSheetOpen}
        pois={pois}
        maxPois={MAX_POIS}
        routeResult={routeResult}
        isCalculatingRoute={isCalculatingRoute}
        onCalculateRoute={handleCalculateRoute}
      >
        {panelContent}
      </MobileBottomSheet>

      {isBenchmarkModalOpen && benchmarkRun && (
        <BenchmarkModal
          benchmarkRun={benchmarkRun}
          onClose={handleCloseBenchmarkModal}
          onRerun={() => {
            void handleRunBenchmark();
          }}
        />
      )}
    </main>
  );
}
