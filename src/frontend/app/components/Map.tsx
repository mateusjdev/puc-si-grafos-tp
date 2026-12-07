import type * as Leaflet from "leaflet";
import { useEffect, useRef } from "react";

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

export interface MapProps {
  /** Initial or controlled center coordinates. Defaults to Belo Horizonte. */
  center?: MapCenter;
  /** Initial or controlled zoom level. Defaults to 13. */
  zoom?: number;
  /** Geographic bounds to fit the map viewport automatically. */
  bounds?: MapBounds;
  /** Additional CSS classes for the map container element. */
  className?: string;
  /** Callback invoked when the user clicks on the map. */
  onClick?: (coordinates: MapCoordinates) => void;
  /** Callback invoked once the Leaflet map instance is initialized. */
  onMapReady?: (map: Leaflet.Map) => void;
}

const DEFAULT_CENTER: [number, number] = [-19.9191, -43.9386];
const DEFAULT_ZOOM = 13;

const OSM_TILE_URL = "https://tile.openstreetmap.org/{z}/{x}/{y}.png";
const OSM_ATTRIBUTION =
  '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors';

function toLatLngTuple(center: MapCenter): [number, number] {
  if (Array.isArray(center)) {
    return center;
  }
  return [center.latitude, center.longitude];
}

/**
 * Reusable Leaflet map component configured for client-only initialization
 * inside React Router SPA mode.
 */
export function Map({
  center,
  zoom = DEFAULT_ZOOM,
  bounds,
  className = "",
  onClick,
  onMapReady,
}: MapProps) {
  const containerRef = useRef<HTMLDivElement | null>(null);
  const mapRef = useRef<Leaflet.Map | null>(null);

  const onClickRef = useRef(onClick);
  const onMapReadyRef = useRef(onMapReady);
  onClickRef.current = onClick;
  onMapReadyRef.current = onMapReady;

  const initialCenterRef = useRef(center ? toLatLngTuple(center) : DEFAULT_CENTER);
  const initialZoomRef = useRef(zoom);
  const initialBoundsRef = useRef(bounds);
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

      if (initialBoundsRef.current) {
        const b = initialBoundsRef.current;
        mapInstance.fitBounds([
          [b.minLat, b.minLong],
          [b.maxLat, b.maxLong],
        ]);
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

      mapRef.current = mapInstance;
      onMapReadyRef.current?.(mapInstance);
    }

    void initMap();

    return () => {
      isCancelled = true;
      resizeObserver?.disconnect();
      if (mapInstance) {
        mapInstance.remove();
      }
      mapRef.current = null;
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

    map.fitBounds([
      [bounds.minLat, bounds.minLong],
      [bounds.maxLat, bounds.maxLong],
    ]);
  }, [bounds]);

  return (
    <div
      ref={containerRef}
      className={`h-full w-full ${className}`.trim()}
      aria-label="Mapa interativo"
    />
  );
}
