import { useEffect, useState } from "react";
import { Link } from "react-router-dom";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface SmtpSettings {
  host: string;
  port: number;
  userName: string;
  fromAddress: string;
  fromName: string;
  enableSsl: boolean;
  passwordSet: boolean;
  ready: boolean;
}

const PRESETS: { id: string; label: string; host: string; port: number }[] = [
  { id: "gmail", label: "Gmail", host: "smtp.gmail.com", port: 587 },
  { id: "outlook", label: "Outlook / Microsoft 365", host: "smtp.office365.com", port: 587 },
  { id: "custom", label: "Otro servidor", host: "", port: 587 },
];

function errorText(err: unknown, fallback: string): string {
  const data = (err as { response?: { data?: { error?: string } } }).response?.data;
  return data?.error ?? fallback;
}

export default function SmtpSettingsPage() {
  const canEdit = can("correos.editar");
  const [smtp, setSmtp] = useState<SmtpSettings | null>(null);
  const [password, setPassword] = useState("");
  const [preset, setPreset] = useState("custom");
  const [testTo, setTestTo] = useState("");
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [testing, setTesting] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);

  useEffect(() => {
    let active = true;
    api.get<SmtpSettings>("/smtp")
      .then(res => {
        if (!active) return;
        setSmtp(res.data);
        const known = PRESETS.find(item => item.host && item.host === res.data.host);
        setPreset(known?.id ?? "custom");
      })
      .catch(err => {
        if (active) setError(errorText(err, "No se pudo cargar la configuración SMTP."));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, []);

  const applyPreset = (id: string) => {
    setPreset(id);
    const chosen = PRESETS.find(item => item.id === id);
    if (!smtp || !chosen || id === "custom") return;
    setSmtp({ ...smtp, host: chosen.host, port: chosen.port, enableSsl: true });
  };

  const save = async () => {
    if (!smtp) return;
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      const res = await api.put<SmtpSettings>("/smtp", {
        host: smtp.host,
        port: Number(smtp.port) || 587,
        userName: smtp.userName,
        password,
        fromAddress: smtp.fromAddress,
        fromName: smtp.fromName,
        enableSsl: smtp.enableSsl,
      });
      setSmtp(res.data);
      setPassword("");
      setNotice("Configuración SMTP guardada.");
    } catch (err) {
      setError(errorText(err, "No se pudo guardar el envío SMTP."));
    } finally {
      setSaving(false);
    }
  };

  const sendTest = async () => {
    setTesting(true);
    setError(null);
    setNotice(null);
    try {
      await api.post("/smtp/test", { to: testTo.trim() });
      setNotice(`Enviamos un correo de prueba a ${testTo.trim()}.`);
    } catch (err) {
      setError(errorText(err, "No se pudo enviar la prueba."));
    } finally {
      setTesting(false);
    }
  };

  if (loading) return <div className="p-6" style={{ color: "var(--muted)" }}>Cargando envío SMTP…</div>;
  if (!smtp) return <p className="text-sm" style={{ color: "var(--bad)" }}>{error ?? "No hay datos de envío."}</p>;

  return (
    <div className="max-w-3xl">
      <div className="mb-6">
        <h2 className="text-2xl font-bold m-0" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
          Envío SMTP
        </h2>
        <p className="text-sm mt-1 mb-0" style={{ color: "var(--muted)" }}>
          Estos datos se usan para mandar las plantillas de cita guardada y de cita confirmada.
          Las plantillas se editan en <Link to="/configuracion/correos" style={{ color: "var(--accent-ink)" }}>Correos</Link>.
        </p>
      </div>

      {error && (
        <p className="salon-card mb-4" style={{ color: "var(--bad)", background: "var(--bad-bg)" }}>{error}</p>
      )}
      {notice && (
        <p className="salon-card mb-4" style={{ color: "var(--good)", background: "var(--good-bg)" }}>{notice}</p>
      )}

      <section className="salon-card">
        <p className="text-sm mt-0 mb-4" style={{ color: "var(--muted)" }}>
          {smtp.ready
            ? "El envío está listo. Las citas nuevas pueden salir por este servidor."
            : "Falta el servidor o el remitente. Hasta guardarlos, las citas se registran pero no se envía correo."}
        </p>

        <label className="salon-field mb-3">
          <span>Servidor habitual</span>
          <select value={preset} disabled={!canEdit} onChange={e => applyPreset(e.target.value)}>
            {PRESETS.map(item => (
              <option key={item.id} value={item.id}>{item.label}</option>
            ))}
          </select>
        </label>

        <div className="grid gap-3 sm:grid-cols-2">
          <label className="salon-field">
            <span>Servidor SMTP</span>
            <input
              value={smtp.host}
              disabled={!canEdit}
              onChange={e => setSmtp({ ...smtp, host: e.target.value })}
              placeholder="smtp.tu-dominio.com"
            />
          </label>
          <label className="salon-field">
            <span>Puerto</span>
            <input
              type="number"
              min={1}
              max={65535}
              value={smtp.port}
              disabled={!canEdit}
              onChange={e => setSmtp({ ...smtp, port: Number(e.target.value) })}
            />
          </label>
          <label className="salon-field">
            <span>Usuario</span>
            <input
              value={smtp.userName}
              disabled={!canEdit}
              autoComplete="off"
              onChange={e => setSmtp({ ...smtp, userName: e.target.value })}
              placeholder="citas@salon.com"
            />
          </label>
          <label className="salon-field">
            <span>Contraseña {smtp.passwordSet ? "(ya hay una guardada)" : ""}</span>
            <input
              type="password"
              value={password}
              disabled={!canEdit}
              autoComplete="new-password"
              placeholder={smtp.passwordSet ? "Déjala en blanco para no cambiarla" : "Contraseña o clave de aplicación"}
              onChange={e => setPassword(e.target.value)}
            />
          </label>
          <label className="salon-field">
            <span>Correo remitente</span>
            <input
              type="email"
              value={smtp.fromAddress}
              disabled={!canEdit}
              onChange={e => setSmtp({ ...smtp, fromAddress: e.target.value })}
              placeholder="citas@salon.com"
            />
          </label>
          <label className="salon-field">
            <span>Nombre que ve el cliente</span>
            <input
              value={smtp.fromName}
              disabled={!canEdit}
              onChange={e => setSmtp({ ...smtp, fromName: e.target.value })}
              placeholder="Salón"
            />
          </label>
        </div>

        <label className="flex items-center gap-2 mt-3 text-sm" style={{ color: "var(--ink)" }}>
          <input
            type="checkbox"
            checked={smtp.enableSsl}
            disabled={!canEdit}
            onChange={e => setSmtp({ ...smtp, enableSsl: e.target.checked })}
          />
          Usar conexión segura (SSL)
        </label>

        <p className="text-sm mt-4 mb-0" style={{ color: "var(--muted)" }}>
          En Gmail y Outlook suele hacer falta una clave de aplicación, no la contraseña de entrar al buzón.
        </p>

        {canEdit && (
          <button type="button" className="salon-btn salon-btn-pri mt-4" disabled={saving} onClick={() => void save()}>
            {saving ? "Guardando…" : "Guardar SMTP"}
          </button>
        )}
      </section>

      <section className="salon-card mt-4">
        <h3 className="text-lg m-0 mb-1">Probar el envío</h3>
        <p className="text-sm mt-0 mb-3" style={{ color: "var(--muted)" }}>
          Manda un mensaje corto con la configuración ya guardada. Si acabas de cambiar los datos, guárdalos antes.
        </p>
        <div className="flex flex-wrap gap-2 items-end">
          <label className="salon-field flex-1 min-w-[220px]">
            <span>Correo de destino</span>
            <input
              type="email"
              value={testTo}
              disabled={!canEdit}
              onChange={e => setTestTo(e.target.value)}
              placeholder="tu-correo@ejemplo.com"
            />
          </label>
          {canEdit && (
            <button
              type="button"
              className="salon-btn"
              disabled={testing || !smtp.ready || testTo.trim().length === 0}
              onClick={() => void sendTest()}
            >
              {testing ? "Enviando…" : "Enviar prueba"}
            </button>
          )}
        </div>
      </section>
    </div>
  );
}
