import type * as Leaflet from "leaflet";
import { useEffect, useRef, useState } from "react";
import type { Coordenadas, PoiItem } from "~/types/map";

export interface MapCoordinates {
  latitude: number;
  longitude: number;
}

export interface MapBounds {
  minLat: number;
  maxLat: number;
  minLong: number;
  maxLong: number;
}

export type MapCenter = MapCoordinates | [number, number];

export interface MapFitBoundsOptions {
  paddingTopLeft?: [number, number];
  paddingBottomRight?: [number, number];
  maxZoom?: number;
  animate?: boolean;
  duration?: number;
}

export interface MapProps {
  /** Initial or controlled center coordinates. Defaults to Belo Horizonte. */
  center?: MapCenter;
  /** Initial or controlled zoom level. Defaults to 13. */
  zoom?: number;
  /** Geographic bounds to fit the map viewport automatically. */
  bounds?: MapBounds;
  /** Options applied when fitting the map to `bounds`. */
  boundsOptions?: MapFitBoundsOptions;
  /** Marked POIs to render as 1 km range circles (resolving) or exact numbered markers (resolved). */
  pois?: PoiItem[];
  /** Route polyline coordinates to render on the map. */
  routePath?: Coordenadas[];
  /** Additional CSS classes for the map container element. */
  className?: string;
  /** Callback invoked when the user clicks on the map. */
  onClick?: (coordinates: MapCoordinates) => void;
  /** Callback invoked once the Leaflet map instance is initialized. */
  onMapReady?: (map: Leaflet.Map) => void;
}

const DEFAULT_CENTER: [number, number] = [-19.9191, -43.9386];
const DEFAULT_ZOOM = 13;
const POI_RANGE_RADIUS_METERS = 1000;

const OSM_TILE_URL = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
const OSM_ATTRIBUTION =
  '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

function toLatLngTuple(center: MapCenter): [number, number] {
  if (Array.isArray(center)) {
    return center;
  }
  return [center.latitude, center.longitude];
}

function applyFitBounds(
  map: Leaflet.Map,
  bounds: MapBounds,
  options?: MapFitBoundsOptions,
) {
  const size = map.getSize();
  const topLeft = options?.paddingTopLeft ?? [32, 32];
  const bottomRight = options?.paddingBottomRight ?? [32, 32];

  const horizontalFits = topLeft[0] + bottomRight[0] < size.x - 80;
  const verticalFits = topLeft[1] + bottomRight[1] < size.y - 80;

  const safeTopLeft: [number, number] = [
    horizontalFits ? topLeft[0] : 32,
    verticalFits ? topLeft[1] : 32,
  ];
  const safeBottomRight: [number, number] = [
    horizontalFits ? bottomRight[0] : 32,
    verticalFits ? bottomRight[1] : 32,
  ];

  map.fitBounds(
    [
      [bounds.minLat, bounds.minLong],
      [bounds.maxLat, bounds.maxLong],
    ],
    {
      paddingTopLeft: safeTopLeft,
      paddingBottomRight: safeBottomRight,
      maxZoom: options?.maxZoom,
      animate: options?.animate,
      duration: options?.duration,
    },
  );
}

function getMarkerColor(index: number): string {
  if (index === 0) return "#16a34a"; // Origem / 1º POI (emerald-600)
  if (index === 1) return "#e11d48"; // Destino / 2º POI (rose-600)
  return "#2563eb"; // POIs adicionais futuros (blue-600)
}

function createNumberedMarkerIcon(
  L: typeof Leaflet,
  numberLabel: number,
  color: string,
): Leaflet.DivIcon {
  return L.divIcon({
    className: "calculon-poi-marker",
    html: `<div style="
      width: 28px;
      height: 28px;
      border-radius: 9999px;
      background-color: ${color};
      color: #ffffff;
      border: 2px solid #ffffff;
      box-shadow: 0 2px 6px rgba(0, 0, 0, 0.35);
      display: flex;
      align-items: center;
      justify-content: center;
      font-size: 12px;
      font-weight: 700;
      line-height: 1;
    ">${numberLabel}</div>`,
    iconSize: [28, 28],
    iconAnchor: [14, 14],
  });
}

/**
 * Reusable Leaflet map component configured for client-only initialization
 * inside React Router SPA mode.
 */
export function Map({
  center,
  zoom = DEFAULT_ZOOM,
  bounds,
  boundsOptions,
  pois = [],
  routePath = [],
  className = "",
  onClick,
  onMapReady,
}: MapProps) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const mapRef = useRef<Leaflet.Map | null>(null);
  const leafletRef = useRef<typeof Leaflet | null>(null);
  const poiLayerGroupRef = useRef<Leaflet.LayerGroup | null>(null);
  const routeLayerGroupRef = useRef<Leaflet.LayerGroup | null>(null);
  const [isMapReady, setIsMapReady] = useState(false);

  const onClickRef = useRef(onClick);
  const onMapReadyRef = useRef(onMapReady);
  onClickRef.current = onClick;
  onMapReadyRef.current = onMapReady;

  const initialCenterRef = useRef(center ? toLatLngTuple(center) : DEFAULT_CENTER);
  const initialZoomRef = useRef(zoom);
  const initialBoundsRef = useRef(bounds);
  const boundsOptionsRef = useRef(boundsOptions);
  boundsOptionsRef.current = boundsOptions;
  const isFirstViewEffectRef = useRef(true);

  useEffect(() => {
    const container = containerRef.current;
    if (!container) {
      return;
    }

    let isCancelled = false;
    let resizeObserver: ResizeObserver | null = null;
    let mapInstance: Leaflet.Map | null = null;

    async function initMap() {
      const L = (await import("leaflet")).default;
      if (isCancelled || !containerRef.current) {
        return;
      }

      mapInstance = L.map(containerRef.current, {
        center: initialCenterRef.current,
        zoom: initialZoomRef.current,
        zoomControl: false,
      });

      L.tileLayer(OSM_TILE_URL, {
        attribution: OSM_ATTRIBUTION,
        maxZoom: 19,
      }).addTo(mapInstance);

      L.control.zoom({ position: "bottomright" }).addTo(mapInstance);
      L.control.scale({ position: "bottomleft", imperial: false }).addTo(mapInstance);

      const routeGroup = L.layerGroup().addTo(mapInstance);
      const poiGroup = L.layerGroup().addTo(mapInstance);

      if (initialBoundsRef.current) {
        applyFitBounds(mapInstance, initialBoundsRef.current, boundsOptionsRef.current);
      }

      mapInstance.on("click", (event: Leaflet.LeafletMouseEvent) => {
        onClickRef.current?.({
          latitude: event.latlng.lat,
          longitude: event.latlng.lng,
        });
      });

      // Keep Leaflet tiles aligned when sibling/overlay panels resize the layout.
      resizeObserver = new ResizeObserver(() => {
        mapInstance?.invalidateSize();
      });
      resizeObserver.observe(containerRef.current);

      leafletRef.current = L;
      mapRef.current = mapInstance;
      routeLayerGroupRef.current = routeGroup;
      poiLayerGroupRef.current = poiGroup;
      setIsMapReady(true);
      onMapReadyRef.current?.(mapInstance);
    }

    void initMap();

    return () => {
      isCancelled = true;
      resizeObserver?.disconnect();
      if (mapInstance) {
        mapInstance.remove();
      }
      leafletRef.current = null;
      mapRef.current = null;
      routeLayerGroupRef.current = null;
      poiLayerGroupRef.current = null;
      setIsMapReady(false);
    };
  }, []);

  const centerLat = center ? toLatLngTuple(center)[0] : undefined;
  const centerLng = center ? toLatLngTuple(center)[1] : undefined;

  useEffect(() => {
    if (isFirstViewEffectRef.current) {
      isFirstViewEffectRef.current = false;
      return;
    }

    const map = mapRef.current;
    if (!map) {
      return;
    }

    const nextCenter: [number, number] =
      centerLat !== undefined && centerLng !== undefined
        ? [centerLat, centerLng]
        : [map.getCenter().lat, map.getCenter().lng];

    map.setView(nextCenter, zoom);
  }, [centerLat, centerLng, zoom]);

  useEffect(() => {
    const map = mapRef.current;
    if (!map || !bounds) {
      return;
    }

    applyFitBounds(map, bounds, boundsOptionsRef.current);
  }, [bounds]);

  useEffect(() => {
    const L = leafletRef.current;
    const poiGroup = poiLayerGroupRef.current;
    if (!isMapReady || !L || !poiGroup) {
      return;
    }

    poiGroup.clearLayers();

    pois.forEach((poi, index) => {
      if (poi.status === "resolving" || !poi.vertice) {
        const clickedLatLng: [number, number] = [
          poi.clickedCoordinates.latitude,
          poi.clickedCoordinates.longitude,
        ];

        L.circle(clickedLatLng, {
          radius: POI_RANGE_RADIUS_METERS,
          color: "#2563eb",
          weight: 2,
          dashArray: "6 6",
          fillColor: "#3b82f6",
          fillOpacity: 0.14,
          interactive: false,
        }).addTo(poiGroup);

        L.circleMarker(clickedLatLng, {
          radius: 4,
          color: "#1d4ed8",
          weight: 2,
          fillColor: "#ffffff",
          fillOpacity: 1,
          interactive: false,
        }).addTo(poiGroup);
        return;
      }

      const vertexLatLng: [number, number] = [
        poi.vertice.latitude,
        poi.vertice.longitude,
      ];
      const color = getMarkerColor(index);
      const icon = createNumberedMarkerIcon(L, index + 1, color);

      L.marker(vertexLatLng, { icon, interactive: false }).addTo(poiGroup);
    });
  }, [isMapReady, pois]);

  useEffect(() => {
    const L = leafletRef.current;
    const routeGroup = routeLayerGroupRef.current;
    if (!isMapReady || !L || !routeGroup) {
      return;
    }

    routeGroup.clearLayers();

    if (routePath.length < 2) {
      return;
    }

    const latLngs: [number, number][] = routePath.map((coord) => [
      coord.latitude,
      coord.longitude,
    ]);

    L.polyline(latLngs, {
      color: "#2563eb",
      weight: 4,
      opacity: 0.9,
      interactive: false,
    }).addTo(routeGroup);
  }, [isMapReady, routePath]);

  return (
    <div
      ref={containerRef}
      className={`h-full w-full ${className}`.trim()}
      aria-label="Mapa interativo"
    />
  );
}
