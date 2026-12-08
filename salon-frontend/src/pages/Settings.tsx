import type { ReactNode } from "react";
import { Link, Navigate, Outlet, useLocation } from "react-router-dom";
import { can } from "../auth/permissions";

function Icon({ d }: { d: string }) {
  return (
    <svg width="22" height="22" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden>
      <path d={d} />
    </svg>
  );
}

const I = {
  calendar: "M8 2v4M16 2v4M3 10h18M5 4h14a2 2 0 0 1 2 2v14a2 2 0 0 1-2 2H5a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z",
  shield: "M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10z",
  percent: "M19 5L5 19M9 6.5a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0zm11 11a2.5 2.5 0 1 1-5 0 2.5 2.5 0 0 1 5 0z",
  mail: "M4 4h16a2 2 0 0 1 2 2v12a2 2 0 0 1-2 2H4a2 2 0 0 1-2-2V6a2 2 0 0 1 2-2z M22 6l-10 7L2 6",
  pin: "M21 10c0 7-9 13-9 13s-9-6-9-13a9 9 0 0 1 18 0z M12 10a1 1 0 1 0 0 .01",
  send: "M22 2L11 13M22 2l-7 20-4-9-9-4 20-7",
};

interface SettingCard {
  to: string;
  title: string;
  text: string;
  icon: string;
  permission: string;
}

const CARDS: SettingCard[] = [
  {
    to: "/configuracion/horario",
    title: "Horario",
    text: "Días que abre el salón y la hora de apertura y cierre. Si un profesional no tiene jornada propia, se usa este horario.",
    icon: I.calendar,
    permission: "horario.ver",
  },
  {
    to: "/configuracion/roles",
    title: "Permisos y roles",
    text: "Qué puede ver, crear, editar o cambiar de estado cada rol, y las cuentas del equipo.",
    icon: I.shield,
    permission: "cuentas.ver",
  },
  {
    to: "/configuracion/comisiones",
    title: "Comisiones",
    text: "Cómo se calcula lo que cobra cada profesional. El cambio vale para los pagos nuevos.",
    icon: I.percent,
    permission: "pagos.ver",
  },
  {
    to: "/configuracion/sucursales",
    title: "Sucursales",
    text: "Locales del salón. El equipo, las citas, las ventas y la caja son de cada sucursal. Los clientes se comparten.",
    icon: I.pin,
    permission: "sucursales.ver",
  },
  {
    to: "/configuracion/correos",
    title: "Correos",
    text: "Plantillas que se envían al guardar una cita y al confirmarla. Puedes crearlas y cambiar el texto.",
    icon: I.mail,
    permission: "correos.ver",
  },
  {
    to: "/configuracion/smtp",
    title: "Envío SMTP",
    text: "Servidor, remitente y contraseña con los que salen los correos de las citas. Puedes mandar un mensaje de prueba.",
    icon: I.send,
    permission: "correos.ver",
  },
];

export function RequirePermission({ permission, children }: { permission: string; children: ReactNode }) {
  if (!can(permission)) return <Navigate to="/configuracion" replace />;
  return <>{children}</>;
}

export function SettingsLayout() {
  const { pathname } = useLocation();
  const home = pathname === "/configuracion";

  return (
    <div className="max-w-6xl">
      {!home && (
        <Link
          to="/configuracion"
          className="inline-flex items-center text-sm mb-4 no-underline"
          style={{ color: "var(--accent-ink)" }}
        >
          ← Todas las configuraciones
        </Link>
      )}
      <Outlet />
    </div>
  );
}

export default function SettingsHome() {
  const visible = CARDS.filter(card => can(card.permission));

  return (
    <div>
      <div className="mb-6">
        <h2 className="text-2xl font-bold m-0" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
          Configuración
        </h2>
        <p className="text-sm mt-1 mb-0" style={{ color: "var(--muted)" }}>
          Horario, permisos, correos y el resto de ajustes del salón. Elige una tarjeta para gestionarlo.
        </p>
      </div>

      <div className="grid gap-4 sm:grid-cols-2">
        {visible.map(card => (
          <Link
            key={card.to}
            to={card.to}
            className="rounded-[18px] p-5 no-underline flex flex-col gap-3 transition-colors"
            style={{
              background: "var(--surface)",
              border: "1px solid var(--line)",
              color: "var(--text)",
            }}
          >
            <span
              className="w-10 h-10 rounded-[14px] grid place-items-center"
              style={{ background: "var(--accent-soft)", color: "var(--accent-ink)" }}
            >
              <Icon d={card.icon} />
            </span>
            <span className="text-lg font-bold" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
              {card.title}
            </span>
            <span className="text-sm" style={{ color: "var(--muted)" }}>
              {card.text}
            </span>
          </Link>
        ))}
      </div>
    </div>
  );
}
