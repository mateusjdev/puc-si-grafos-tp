import { useCallback, useRef, useState } from "react";
import type { Route } from "./+types/home";
import { Map, type MapBounds, type MapFitBoundsOptions } from "~/components/Map";
import { PoiPanel } from "~/components/PoiPanel";
import {
  buscarVerticeMaisProximoMock,
  calcularRotaMock,
} from "~/services/mapApiMock";
import type { Coordenadas, PoiItem, Vertice } from "~/types/map";

const MAX_POIS = 2;

const ROUTE_FIT_BOUNDS_OPTIONS: MapFitBoundsOptions = {
  // Reserve space for the top-left PoiPanel (w-80 + left-4 = 336px) plus breathing room.
  paddingTopLeft: [368, 48],
  paddingBottomRight: [48, 48],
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

export function meta({}: Route.MetaArgs) {
  return [
    { title: "Calculon" },
    { name: "description", content: "Visualizador de mapa urbano e rotas" },
  ];
}

export default function Home() {
  const [pois, setPois] = useState<PoiItem[]>([]);
  const [routePath, setRoutePath] = useState<Coordenadas[]>([]);
  const [routeDistanceMeters, setRouteDistanceMeters] = useState<number | null>(
    null,
  );
  const [mapBounds, setMapBounds] = useState<MapBounds | undefined>(undefined);
  const [isCalculatingRoute, setIsCalculatingRoute] = useState(false);

  const poiCountRef = useRef(0);
  const nextLocalIdRef = useRef(1);
  const routeRequestIdRef = useRef(0);

  const resetRoute = useCallback(() => {
    routeRequestIdRef.current += 1;
    setIsCalculatingRoute(false);
    setRoutePath([]);
    setRouteDistanceMeters(null);
  }, []);

  const handleMapClick = useCallback(
    (coordinates: Coordenadas) => {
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

      void buscarVerticeMaisProximoMock(coordinates)
        .then((vertice) => {
          setPois((prev) =>
            prev.map((item) =>
              item.localId === localId
                ? { ...item, status: "resolved", vertice }
                : item,
            ),
          );
        })
        .catch(() => {
          // If vertex lookup fails, remove the unresolved POI so the user can retry.
          setPois((prev) => {
            const next = prev.filter((item) => item.localId !== localId);
            poiCountRef.current = next.length;
            return next;
          });
        });
    },
    [resetRoute],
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

  const handleCalculateRoute = useCallback(async () => {
    const vertices = pois
      .map((poi) => poi.vertice)
      .filter((vertice): vertice is Vertice => Boolean(vertice));

    if (vertices.length < 2) {
      return;
    }

    const requestId = ++routeRequestIdRef.current;
    setIsCalculatingRoute(true);

    try {
      const resultado = await calcularRotaMock(vertices);
      if (requestId !== routeRequestIdRef.current) {
        return;
      }
      setRoutePath(resultado.caminho);
      setRouteDistanceMeters(resultado.distanciaTotalMetros);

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
    } finally {
      if (requestId === routeRequestIdRef.current) {
        setIsCalculatingRoute(false);
      }
    }
  }, [pois]);

  return (
    <main className="relative h-dvh w-screen overflow-hidden">
      <Map
        pois={pois}
        routePath={routePath}
        bounds={mapBounds}
        boundsOptions={ROUTE_FIT_BOUNDS_OPTIONS}
        onClick={handleMapClick}
      />
      <PoiPanel
        pois={pois}
        maxPois={MAX_POIS}
        isCalculatingRoute={isCalculatingRoute}
        routeDistanceMeters={routeDistanceMeters}
        onRemovePoi={handleRemovePoi}
        onClearAll={handleClearAll}
        onCalculateRoute={() => {
          void handleCalculateRoute();
        }}
      />
    </main>
  );
}
