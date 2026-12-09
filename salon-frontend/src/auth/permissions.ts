import { useEffect, useState } from "react";
import { getPermissions, getUserRole, subscribePermissions } from "./authUtils";

/** Keep in sync with PermissionCatalog reception/staff defaults. */
const RECEPTION = [
  "dashboard.ver",
  "agenda.ver", "agenda.estado",
  "citas.ver", "citas.crear", "citas.editar", "citas.estado",
  "clientes.ver", "clientes.crear", "clientes.editar",
  "publicaciones.ver", "publicaciones.estado",
  "fidelidad.canjear",
  "blogs.ver", "blogs.crear", "blogs.editar", "blogs.eliminar",
  "tienda.ver", "tienda.crear", "tienda.editar", "tienda.eliminar", "tienda.estado",
  "ofertas.ver", "ofertas.crear", "ofertas.editar", "ofertas.eliminar",
  "profesionales.ver",
  "servicios.ver", "servicios.crear",
  "planes.ver", "planes.crear",
  "productos.ver", "productos.editar",
  "horario.ver",
];

const STAFF = ["dashboard.ver", "agenda.ver", "citas.ver"];

function defaultsFor(role: string | null): string[] {
  if (role === "Reception") return RECEPTION;
  if (role === "Staff") return STAFF;
  return [];
}

export function can(code: string): boolean {
  if (getUserRole() === "Owner") return true;
  const assigned = getPermissions();
  const list = assigned ?? defaultsFor(getUserRole());
  return list.includes(code);
}

export function canAny(...codes: string[]): boolean {
  return codes.some(can);
}

export function usePermissionsRevision(): number {
  const [revision, setRevision] = useState(0);
  useEffect(() => subscribePermissions(() => setRevision(n => n + 1)), []);
  return revision;
}

const LANDING: { path: string; allow: () => boolean }[] = [
  { path: "/dashboard", allow: () => can("dashboard.ver") },
  { path: "/calendar", allow: () => can("agenda.ver") },
  { path: "/bookings", allow: () => can("citas.ver") },
  { path: "/customers", allow: () => can("clientes.ver") },
  { path: "/publicaciones", allow: () => can("publicaciones.ver") },
  { path: "/staff", allow: () => can("profesionales.ver") },
  { path: "/services", allow: () => can("servicios.ver") },
  { path: "/plans", allow: () => can("planes.ver") },
  { path: "/inventory", allow: () => can("productos.ver") },
  { path: "/sales", allow: () => can("ventas.ver") },
  { path: "/conciliacion", allow: () => can("ventas.ver") },
  { path: "/commissions/earnings", allow: () => can("pagos.ver") },
  { path: "/configuracion", allow: () => canAny("horario.ver", "cuentas.ver", "pagos.ver", "correos.ver", "sucursales.ver") },
];

export function firstAllowedPath(): string | null {
  return LANDING.find(item => item.allow())?.path ?? null;
}
