import { useEffect, useState, type ReactNode } from "react";
import { useLocation } from "react-router-dom";
import Sidebar from "./Sidebar";
import { getUserEmail, setPermissions } from "../auth/authUtils";
import { useTheme } from "../theme/ThemeProvider";
import api from "../api/axios";

const PAGE_TITLES: Record<string, string> = {
  "/dashboard": "Dashboard",
  "/calendar": "Agenda",
  "/bookings": "Citas",
  "/customers": "Clientes",
  "/staff": "Profesionales",
  "/services": "Servicios",
  "/sales": "Ventas y pagos",
  "/inventory": "Productos",
  "/horario": "Horario",
  "/users": "Equipo y roles",
  "/auditlog": "Actividad",
  "/reports": "Informes",
  "/commissions/settings": "Comisiones",
  "/commissions/earnings": "Pagos al personal",
};

export default function DashboardLayout({ children }: { children: ReactNode }) {
  const location = useLocation();
  const title = location.pathname.startsWith("/configuracion")
    ? "Configuración"
    : PAGE_TITLES[location.pathname] ?? "SalonSystem";
  const today = new Date().toLocaleDateString("es-ES", {
    weekday: "long",
    day: "numeric",
    month: "long",
    year: "numeric",
  });
  const initials = getUserEmail()?.substring(0, 2).toUpperCase() ?? "??";
  const { theme, toggleTheme } = useTheme();
  const [mobileOpen, setMobileOpen] = useState(false);

  useEffect(() => {
    api.get<{ permissions: string[] }>("/permissions/me")
      .then(res => {
        if (Array.isArray(res.data.permissions)) setPermissions(res.data.permissions);
      })
      .catch(() => {});
  }, []);

  return (
    <div className="salon-app" style={{ background: "var(--bg)" }}>
      <Sidebar mobileOpen={mobileOpen} onNavigate={() => setMobileOpen(false)} />

      {mobileOpen && (
        <button
          type="button"
          aria-label="Cerrar menú"
          className="fixed inset-0 z-30 border-0 cursor-pointer md:hidden"
          style={{ background: "transparent" }}
          onClick={() => setMobileOpen(false)}
        />
      )}

      <div className="flex flex-col min-w-0 min-h-screen">
        <header
          className="sticky top-0 z-20 flex items-center gap-3 px-4 sm:px-6 py-3"
          style={{
            background: "color-mix(in srgb, var(--bg) 88%, transparent)",
            backdropFilter: "blur(8px)",
            borderBottom: "1px solid var(--line)",
          }}
        >
          <button
            type="button"
            className="salon-btn md:hidden"
            aria-label="Abrir menú"
            onClick={() => setMobileOpen(o => !o)}
          >
            ☰
          </button>

          <div className="min-w-0 flex-1">
            <h1
              className="text-[1.05rem] font-bold leading-tight truncate m-0"
              style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}
            >
              {title}
            </h1>
            <p className="text-[0.72rem] m-0" style={{ color: "var(--muted)" }}>
              {today}
            </p>
          </div>

          <button
            type="button"
            className="salon-btn"
            onClick={toggleTheme}
            aria-label={theme === "dark" ? "Cambiar a tema claro" : "Cambiar a tema oscuro"}
            title="Cambiar tema"
          >
            {theme === "dark" ? "☀" : "☾"}
          </button>

          <div
            className="w-9 h-9 rounded-full grid place-items-center text-[13px] font-bold shrink-0"
            style={{ background: "var(--accent-soft)", color: "var(--accent-ink)" }}
            aria-hidden
          >
            {initials}
          </div>
        </header>

        <main className="flex-1 overflow-y-auto p-4 sm:p-6" style={{ maxWidth: 1440, width: "100%" }}>
          {children}
        </main>
      </div>
    </div>
  );
}
