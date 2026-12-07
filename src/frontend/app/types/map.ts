export interface Coordenadas {
  latitude: number;
  longitude: number;
}

export interface Vertice {
  id: number;
  latitude: number;
  longitude: number;
  nomeRua?: string;
}

export type PoiStatus = "resolving" | "resolved";

export interface PoiItem {
  localId: string;
  clickedCoordinates: Coordenadas;
  status: PoiStatus;
  vertice?: Vertice;
}

export interface RotaCalculada {
  caminho: Coordenadas[];
  distanciaTotalMetros: number;
}
