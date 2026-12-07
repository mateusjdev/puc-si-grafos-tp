import type { Route } from "./+types/home";
import { Map } from "~/components/Map";

export function meta({}: Route.MetaArgs) {
  return [
    { title: "Calculon" },
    { name: "description", content: "Visualizador de mapa urbano e rotas" },
  ];
}

export default function Home() {
  return (
    <main className="relative h-dvh w-screen overflow-hidden">
      <Map />
    </main>
  );
}
