import { useEffect, useState } from "react";
import { Link, useLocation } from "react-router-dom";
import { clearAuth, getUserEmail, getUserRole, seesAllData } from "../auth/authUtils";
import { roleEs } from "../i18n/es";
import { can, canAny, usePermissionsRevision } from "../auth/permissions";
import api, { getBranchId, setBranchId } from "../api/axios";

function Icon({ d, size = 18 }: { d: string; size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth={1.8}
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden
      style={{ flexShrink: 0 }}
    >
      <path d={d} />
    </svg>
  );
}

const I = {
  scissors: "M6 3a3 3 0 1 0 0 6 3 3 0 0 0 0-6zm12 12a3 3 0 1 0 0 6 3 3 0 0 0 0-6zM20 4L8.12 15.88M14.47 14.48L20 20M8.12 8.12L12 12",
  home: "M3 9l9-7 9 7v11a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2z M9 22V12h6v10",
  calendar: "M8 2v4M16 2v4M3 10h18M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z",
  users2: "M17 21v-2a4 4 0 0 0-4-4H5a4 4 0 0 0-4 4v2M9 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8zM23 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75",
  user: "M20 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2M12 11a4 4 0 1 0 0-8 4 4 0 0 0 0 8z",
  wrench: "M14.7 6.3a1 1 0 0 0 0 1.4l1.6 1.6a1 1 0 0 0 1.4 0l3.77-3.77a6 6 0 0 1-7.94 7.94l-6.91 6.91a2.12 2.12 0 0 1-3-3l6.91-6.91a6 6 0 0 1 7.94-7.94l-3.76 3.76z",
  dollar: "M12 2v20M17 5H9.5a3.5 3.5 0 0 0 0 7h5a3.5 3.5 0 0 1 0 7H6",
  chart: "M18 20V10M12 20V4M6 20v-6",
  shield: "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
  clipboard: "M9 11l3 3L22 4M21 12v7a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11",
  logout: "M9 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h4M16 17l5-5-5-5M21 12H9",
  site: "M3 9l9-7 9 7v11a2 2 0 0 1-2 2h-6M9 22V12h6v10",
  percent: "M19 5L5 19M9 6.5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0zm11 11a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0z",
  wallet: "M21 12V7H5a2 2 0 0 1 0-4h14v4M3 5v14a2 2 0 0 0 2 2h16v-5M3 5a2 2 0 0 0-2 2v3h20M23 12h-4a2 2 0 0 0 0 4h4v-4z",
  box: "M21 16V8a2 2 0 0 0-1-1.73l-7-4a2 2 0 0 0-2 0l-7 4A2 2 0 0 0 3 8v8a2 2 0 0 0 1 1.73l7 4a2 2 0 0 0 2 0l7-4A2 2 0 0 0 21 16z M3.27 6.96L12 12.01l8.73-5.05M12 22.08V12",
  layers: "M12 2l9 5-9 5-9-5 9-5z M3 12l9 5 9-5 M3 17l9 5 9-5",
  image: "M4 5h16a1 1 0 0 1 1 1v12a1 1 0 0 1-1 1H4a1 1 0 0 1-1-1V6a1 1 0 0 1 1-1z M8 11a2 2 0 1 0 0-4 2 2 0 0 0 0 4z M21 16l-5-5-4 4-2-2-6 6",
  blog: "M4 19.5A2.5 2.5 0 0 1 6.5 17H20 M6.5 2H20v20H6.5A2.5 2.5 0 0 1 4 19.5v-15A2.5 2.5 0 0 1 6.5 2z M8 7h8 M8 11h8",
  bag: "M6 7h12l-1 13H7L6 7z M9 7V5a3 3 0 0 1 6 0v2",
  cake: "M4 14h16v6H4z M4 14c0-2 2.5-3 4-3s4 1 4 3 2.5 3 4 3 4-1 4-3 M12 11V7 M12 7c1.5 0 2-1 2-2",
  settings: "M12 15a3 3 0 1 0 0-6 3 3 0 0 0 0 6z M19.4 15a1.65 1.65 0 0 0 .33 1.82l.06.06a2 2 0 1 1-2.83 2.83l-.06-.06a1.65 1.65 0 0 0-1.82-.33 1.65 1.65 0 0 0-1 1.51V21a2 2 0 1 1-4 0v-.09A1.65 1.65 0 0 0 9 19.4a1.65 1.65 0 0 0-1.82.33l-.06.06a2 2 0 1 1-2.83-2.83l.06-.06A1.65 1.65 0 0 0 4.68 15a1.65 1.65 0 0 0-1.51-1H3a2 2 0 1 1 0-4h.09A1.65 1.65 0 0 0 4.6 9a1.65 1.65 0 0 0-.33-1.82l-.06-.06a2 2 0 1 1 2.83-2.83l.06.06A1.65 1.65 0 0 0 9 4.68a1.65 1.65 0 0 0 1-1.51V3a2 2 0 1 1 4 0v.09a1.65 1.65 0 0 0 1 1.51 1.65 1.65 0 0 0 1.82-.33l.06-.06a2 2 0 1 1 2.83 2.83l-.06.06A1.65 1.65 0 0 0 19.4 9a1.65 1.65 0 0 0 1.51 1H21a2 2 0 1 1 0 4h-.09a1.65 1.65 0 0 0-1.51 1z",
};

function NavItem({
  to,
  icon,
  label,
  active,
  onNavigate,
}: {
  to: string;
  icon: string;
  label: string;
  active: boolean;
  onNavigate?: () => void;
}) {
  return (
    <Link
      to={to}
      aria-current={active ? "page" : undefined}
      onClick={onNavigate}
      className="flex items-center gap-2.5 px-2.5 py-2 rounded-[15px] text-[14px] transition-colors"
      style={{
        opacity: active ? 1 : 0.88,
        fontWeight: active ? 600 : 400,
        color: active ? "var(--accent-ink)" : "var(--text)",
        background: active ? "var(--accent-soft)" : "transparent",
      }}
      onMouseEnter={e => {
        if (!active) e.currentTarget.style.background = "var(--surface-2)";
      }}
      onMouseLeave={e => {
        if (!active) e.currentTarget.style.background = "transparent";
      }}
    >
      <Icon d={icon} size={17} />
      <span>{label}</span>
    </Link>
  );
}

function SectionLabel({ label }: { label: string }) {
  return (
    <div
      className="text-[11px] tracking-[0.06em] uppercase px-2.5 pt-2.5 pb-1"
      style={{ opacity: 0.6, color: "var(--muted)" }}
    >
      {label}
    </div>
  );
}

export default function Sidebar({
  mobileOpen = false,
  onNavigate,
}: {
  mobileOpen?: boolean;
  onNavigate?: () => void;
}) {
  const role = getUserRole();
  const email = getUserEmail();
  const location = useLocation();
  usePermissionsRevision();

  const active = (path: string) =>
    location.pathname === path || location.pathname.startsWith(path + "/");

  const initials = email ? email.substring(0, 2).toUpperCase() : "??";
  const displayName = email
    ? email.split("@")[0].replace(/[._]/g, " ").replace(/\b\w/g, (l: string) => l.toUpperCase())
    : "Usuario";

  const logout = () => {
    clearAuth();
    window.location.replace("/login");
  };

  const nav = (to: string, icon: string, label: string, path: string) => (
    <NavItem to={to} icon={icon} label={label} active={active(path)} onNavigate={onNavigate} />
  );

  return (
    <aside
      className={`salon-sidebar${mobileOpen ? " is-open" : ""}`}
      style={{
        width: "var(--sbw)",
        minHeight: "100vh",
        position: "sticky",
        top: 0,
        height: "100vh",
        overflowY: "auto",
        background: "var(--surface)",
        color: "var(--text)",
        padding: "18px 14px",
        display: "flex",
        flexDirection: "column",
        gap: 18,
        borderRight: "1px solid var(--line)",
        flexShrink: 0,
        zIndex: 40,
      }}
    >
      <div className="flex items-center gap-2.5 px-2 py-1">
        <div
          className="w-8 h-8 rounded-[16px] grid place-items-center text-[15px] font-bold shrink-0"
          style={{ background: "var(--accent)", color: "var(--on-accent)" }}
        >
          S
        </div>
        <div>
          <div
            className="text-[18px] font-bold leading-tight"
            style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}
          >
            SalonSystem
          </div>
          <small className="text-[12px]" style={{ color: "var(--muted)" }}>
            Gestión del salón
          </small>
        </div>
      </div>

      <BranchSwitcher />

      <nav className="flex flex-col gap-0.5 flex-1 overflow-y-auto" aria-label="Principal">
        <a
          href="/ive-beauty.html"
          onClick={onNavigate}
          className="flex items-center gap-2.5 px-2.5 py-2 rounded-[15px] text-[14px] transition-colors"
          style={{ color: "var(--text)" }}
          onMouseEnter={e => {
            e.currentTarget.style.background = "var(--surface-2)";
          }}
          onMouseLeave={e => {
            e.currentTarget.style.background = "transparent";
          }}
        >
          <Icon d={I.site} size={17} />
          <span>Sitio del salón</span>
        </a>
        <SectionLabel label="Principal" />
        {can("dashboard.ver") && nav("/dashboard", I.home, "Dashboard", "/dashboard")}
        {can("agenda.ver") && nav("/calendar", I.calendar, "Agenda", "/calendar")}
        {can("citas.ver") && nav("/bookings", I.calendar, role === "Staff" && !seesAllData() ? "Mis citas" : "Citas", "/bookings")}
        {can("clientes.ver") && nav("/customers", I.users2, "Clientes", "/customers")}
        {can("publicaciones.ver") && nav("/publicaciones", I.image, "Publicaciones", "/publicaciones")}
        {can("blogs.ver") && nav("/blog", I.blog, "Blog", "/blog")}
        {can("tienda.ver") && nav("/tienda", I.bag, "Tienda", "/tienda")}
        {can("ofertas.ver") && nav("/ofertas", I.percent, "Ofertas", "/ofertas")}
        {can("clientes.ver") && nav("/cumpleanos", I.cake, "Cumpleaños", "/cumpleanos")}
        {can("profesionales.ver") && nav("/staff", I.user, "Profesionales", "/staff")}
        {can("servicios.ver") && nav("/services", I.wrench, "Servicios", "/services")}
        {can("planes.ver") && nav("/plans", I.layers, "Planes", "/plans")}
        {can("productos.ver") && nav("/inventory", I.box, "Productos", "/inventory")}
        {canAny("horario.ver", "cuentas.ver", "pagos.ver", "correos.ver", "sucursales.ver") &&
          nav("/configuracion", I.settings, "Configuración", "/configuracion")}

        {(can("ventas.ver") || can("pagos.ver")) && (
          <SectionLabel label="Gestión" />
        )}
        {can("ventas.ver") && nav("/sales", I.dollar, "Ventas", "/sales")}
        {can("ventas.ver") && nav("/conciliacion", I.clipboard, "Conciliación", "/conciliacion")}
        {can("pagos.ver") && nav("/commissions/earnings", I.wallet, "Pagos al personal", "/commissions/earnings")}
      </nav>

      <div className="pt-2" style={{ borderTop: "1px solid var(--line)" }}>
        <div className="flex items-center gap-2.5 px-2.5 py-2 mb-1">
          <div
            className="w-9 h-9 rounded-full grid place-items-center text-[13px] font-bold shrink-0"
            style={{ background: "var(--accent-soft)", color: "var(--accent-ink)" }}
          >
            {initials}
          </div>
          <div className="min-w-0">
            <div className="text-[13px] font-semibold truncate" style={{ color: "var(--ink)" }}>
              {displayName}
            </div>
            <div className="text-[12px]" style={{ color: "var(--muted)" }}>
              {roleEs(role)}
            </div>
          </div>
        </div>
        <button
          type="button"
          onClick={logout}
          className="flex items-center gap-2 w-full px-2.5 py-2 rounded-[15px] text-[13.5px] cursor-pointer border-0 bg-transparent"
          style={{ color: "var(--muted)" }}
          onMouseEnter={e => {
            e.currentTarget.style.background = "var(--bad-bg)";
            e.currentTarget.style.color = "var(--bad)";
          }}
          onMouseLeave={e => {
            e.currentTarget.style.background = "transparent";
            e.currentTarget.style.color = "var(--muted)";
          }}
        >
          <Icon d={I.logout} size={15} />
          Cerrar sesión
        </button>
      </div>
    </aside>
  );
}

function BranchSwitcher() {
  const [branches, setBranches] = useState<{ id: number; name: string; isActive: boolean }[]>([]);
  const [selected, setSelected] = useState<number | "">("");

  useEffect(() => {
    api.get<{ id: number; name: string; isActive: boolean }[]>("/branches")
      .then(res => {
        const active = res.data.filter(b => b.isActive);
        setBranches(active);
        const stored = getBranchId();
        const chosen = active.some(b => b.id === stored) ? stored! : active[0]?.id;
        if (chosen) {
          setSelected(chosen);
          if (stored !== chosen) setBranchId(chosen);
        }
      })
      .catch(() => setBranches([]));
  }, []);

  if (branches.length === 0) return null;

  return (
    <label className="block px-2 text-[12px]" style={{ color: "var(--muted)" }}>
      Sucursal
      <select
        className="mt-1 w-full rounded-[12px] px-2 py-1.5 text-[13px]"
        style={{ background: "var(--surface-2)", color: "var(--text)", border: "1px solid var(--line)" }}
        value={selected}
        onChange={e => {
          const id = Number(e.target.value);
          setBranchId(id);
          setSelected(id);
          window.location.reload();
        }}
      >
        {branches.map(branch => (
          <option key={branch.id} value={branch.id}>{branch.name}</option>
        ))}
      </select>
    </label>
  );
}
