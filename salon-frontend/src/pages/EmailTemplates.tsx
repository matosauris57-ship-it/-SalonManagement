import { useEffect, useRef, useState } from "react";
import { Link } from "react-router-dom";
import api from "../api/axios";
import { can } from "../auth/permissions";

type Purpose = "Saved" | "Confirmed" | "Updated" | "Cancelled" | "Requested" | "Birthday" | "Offer";

interface Template {
  id: string;
  name: string;
  purpose: Purpose;
  subject: string;
  body: string;
  isActive: boolean;
  updatedAtUtc: string;
}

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

interface Catalog {
  smtp: SmtpSettings;
  templates: Template[];
}

interface Draft {
  name: string;
  purpose: Purpose;
  subject: string;
  body: string;
  isActive: boolean;
}

const PURPOSE_LABEL: Record<Purpose, string> = {
  Saved: "Cita guardada",
  Confirmed: "Cita confirmada",
  Updated: "Cita cambiada",
  Cancelled: "Cita cancelada",
  Requested: "Solicitud del sitio",
  Birthday: "Cumpleaños",
  Offer: "Oferta",
};

const VARIABLES: { token: string; label: string }[] = [
  { token: "{{cliente}}", label: "Cliente" },
  { token: "{{servicio}}", label: "Servicio" },
  { token: "{{profesional}}", label: "Profesional" },
  { token: "{{fecha}}", label: "Fecha" },
  { token: "{{hora}}", label: "Hora de inicio" },
  { token: "{{horaFin}}", label: "Hora de fin" },
  { token: "{{precio}}", label: "Precio" },
  { token: "{{notas}}", label: "Notas" },
  { token: "{{oferta}}", label: "Oferta" },
  { token: "{{detalle}}", label: "Detalle de la oferta" },
  { token: "{{vigencia}}", label: "Vigencia" },
];

const SAMPLE: Record<string, string> = {
  "{{cliente}}": "Ana Pérez",
  "{{servicio}}": "Corte",
  "{{profesional}}": "Laura Gómez",
  "{{fecha}}": "lunes 30 de noviembre 2026",
  "{{hora}}": "10:00",
  "{{horaFin}}": "11:00",
  "{{precio}}": "R 45.00",
  "{{notas}}": "Sin productos extra",
  "{{oferta}}": "Corte de media mañana",
  "{{detalle}}": "20 % de lunes a jueves",
  "{{vigencia}}": "Hasta el 31/12/2026",
};

const SUGGESTED: Record<Purpose, { subject: string; body: string }> = {
  Saved: {
    subject: "Tu cita quedó guardada",
    body: "Hola {{cliente}},\n\nHemos guardado tu cita. Todavía no está confirmada.\n\nServicio: {{servicio}}\nProfesional: {{profesional}}\nFecha: {{fecha}}\nHora: {{hora}} a {{horaFin}}\nPrecio: {{precio}}\n\nTe escribiremos de nuevo cuando la confirmemos.",
  },
  Confirmed: {
    subject: "Tu cita está confirmada",
    body: "Hola {{cliente}},\n\nTu cita ya está confirmada.\n\nServicio: {{servicio}}\nProfesional: {{profesional}}\nFecha: {{fecha}}\nHora: {{hora}} a {{horaFin}}\nPrecio: {{precio}}\n\nSi necesitas cambiarla, responde a este correo.",
  },
  Updated: {
    subject: "Tu cita cambió",
    body: "Hola {{cliente}},\n\nCambiamos los datos de tu cita.\n\nServicio: {{servicio}}\nProfesional: {{profesional}}\nFecha: {{fecha}}\nHora: {{hora}} a {{horaFin}}\nPrecio: {{precio}}\n\nSi esta hora no te sirve, responde a este correo.",
  },
  Cancelled: {
    subject: "Tu cita quedó cancelada",
    body: "Hola {{cliente}},\n\nCancelamos esta cita:\n\nServicio: {{servicio}}\nProfesional: {{profesional}}\nFecha: {{fecha}}\nHora: {{hora}} a {{horaFin}}\n\nSi quieres otra hora, responde a este correo.",
  },
  Requested: {
    subject: "Recibimos tu solicitud de cita",
    body: "Hola {{cliente}},\n\nRecibimos tu solicitud. Todavía no es una cita confirmada. Te escribiremos para acordar la hora.\n\nServicio: {{servicio}}\nFecha preferida: {{fecha}}\nHora preferida: {{hora}}",
  },
  Birthday: {
    subject: "Feliz cumpleaños, {{cliente}}",
    body: "Hola {{cliente}},\n\nEl equipo del salón te desea un feliz cumpleaños.\n\nSi quieres celebrarlo con un rato para ti, responde a este correo y te buscamos hora.",
  },
  Offer: {
    subject: "Nueva oferta: {{oferta}}",
    body: "Hola {{cliente}},\n\nTenemos una oferta para ti: {{oferta}}.\n\n{{detalle}}\n\nVigencia: {{vigencia}}\n\nSi te interesa, responde a este correo o pasa por el salón.",
  },
};

function preview(text: string): string {
  return text.replace(/\{\{\s*([a-zA-Z]+)\s*\}\}/g, (match, key: string) => {
    const token = `{{${key}}}`;
    const found = Object.keys(SAMPLE).find(item => item.toLowerCase() === token.toLowerCase());
    return found ? SAMPLE[found] : match;
  });
}

function errorText(err: unknown, fallback: string): string {
  const data = (err as { response?: { data?: { error?: string } } }).response?.data;
  return data?.error ?? fallback;
}

const emptyDraft = (): Draft => ({
  name: "",
  purpose: "Saved",
  subject: "",
  body: "",
  isActive: true,
});

export default function EmailTemplates() {
  const canEdit = can("correos.editar");
  const bodyRef = useRef<HTMLTextAreaElement>(null);
  const [catalog, setCatalog] = useState<Catalog | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [notice, setNotice] = useState<string | null>(null);
  const [draft, setDraft] = useState<Draft | null>(null);
  const [editingId, setEditingId] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);
  const [smtpReady, setSmtpReady] = useState(false);

  const load = async () => {
    const res = await api.get<Catalog>("/email-templates");
    setCatalog(res.data);
    setSmtpReady(res.data.smtp.ready);
  };

  useEffect(() => {
    let active = true;
    api.get<Catalog>("/email-templates")
      .then(res => {
        if (!active) return;
        setCatalog(res.data);
        setSmtpReady(res.data.smtp.ready);
      })
      .catch(err => {
        if (active) setError(errorText(err, "No se pudieron cargar las plantillas."));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, []);

  const openCreate = () => {
    setNotice(null);
    setEditingId(null);
    setDraft(emptyDraft());
  };

  const openEdit = (template: Template) => {
    setNotice(null);
    setEditingId(template.id);
    setDraft({
      name: template.name,
      purpose: template.purpose,
      subject: template.subject,
      body: template.body,
      isActive: template.isActive,
    });
  };

  const insertVariable = (token: string) => {
    const area = bodyRef.current;
    setDraft(current => {
      if (!current) return current;
      if (!area) return { ...current, body: current.body + token };
      const start = area.selectionStart ?? current.body.length;
      const end = area.selectionEnd ?? start;
      const body = current.body.slice(0, start) + token + current.body.slice(end);
      requestAnimationFrame(() => {
        area.focus();
        const caret = start + token.length;
        area.setSelectionRange(caret, caret);
      });
      return { ...current, body };
    });
  };

  const saveTemplate = async () => {
    if (!draft) return;
    setSaving(true);
    setError(null);
    setNotice(null);
    try {
      if (editingId) await api.put(`/email-templates/${editingId}`, draft);
      else await api.post("/email-templates", draft);
      await load();
      setDraft(null);
      setEditingId(null);
      setNotice(editingId ? "Plantilla actualizada." : "Plantilla creada.");
    } catch (err) {
      setError(errorText(err, "No se pudo guardar la plantilla."));
    } finally {
      setSaving(false);
    }
  };

  const remove = async (template: Template) => {
    if (!confirm(`¿Eliminar la plantilla «${template.name}»?`)) return;
    setError(null);
    setNotice(null);
    try {
      await api.delete(`/email-templates/${template.id}`);
      if (editingId === template.id) {
        setDraft(null);
        setEditingId(null);
      }
      await load();
      setNotice("Plantilla eliminada.");
    } catch (err) {
      setError(errorText(err, "No se pudo eliminar la plantilla."));
    }
  };

  if (loading) return <div className="p-6" style={{ color: "var(--muted)" }}>Cargando plantillas…</div>;

  return (
    <div className="max-w-5xl">
      <div className="mb-6 flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 className="text-2xl font-bold m-0" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
            Correos
          </h2>
          <p className="text-sm mt-1 mb-0" style={{ color: "var(--muted)" }}>
            Se avisa al guardar, confirmar, cambiar o cancelar una cita, en el cumpleaños y al crear una oferta.
            Hace falta que el cliente tenga correo y que el servidor esté configurado.
          </p>
        </div>
        {canEdit && (
          <button type="button" className="salon-btn salon-btn-pri" onClick={openCreate}>
            Nueva plantilla
          </button>
        )}
      </div>

      {error && (
        <p className="salon-card mb-4" style={{ color: "var(--bad)", background: "var(--bad-bg)" }}>{error}</p>
      )}
      {notice && (
        <p className="salon-card mb-4" style={{ color: "var(--good)", background: "var(--good-bg)" }}>{notice}</p>
      )}

      <p className="salon-card mb-4 text-sm" style={{ color: "var(--muted)" }}>
        {smtpReady
          ? "El envío SMTP ya está configurado. "
          : "Todavía no hay servidor SMTP, así que estos textos no salen hasta configurarlo. "}
        <Link to="/configuracion/smtp" style={{ color: "var(--accent-ink)" }}>Configurar envío SMTP</Link>
      </p>

      <div className="grid gap-3">
        {(catalog?.templates ?? []).map(template => (
          <article key={template.id} className="salon-card flex flex-wrap items-start justify-between gap-3">
            <div className="min-w-0">
              <div className="flex flex-wrap items-center gap-2 mb-1">
                <strong style={{ color: "var(--ink)" }}>{template.name}</strong>
                <span className="salon-pill" style={{ background: "var(--accent-soft)", color: "var(--accent-ink)" }}>
                  {PURPOSE_LABEL[template.purpose] ?? template.purpose}
                </span>
                {template.isActive
                  ? <span className="salon-pill salon-pill-good">Activa</span>
                  : <span className="salon-pill" style={{ background: "var(--surface-2)", color: "var(--muted)" }}>Inactiva</span>}
              </div>
              <p className="text-sm m-0" style={{ color: "var(--muted)" }}>{template.subject}</p>
            </div>
            {canEdit && (
              <div className="flex gap-2">
                <button type="button" className="salon-btn" onClick={() => openEdit(template)}>Editar</button>
                <button type="button" className="salon-btn" onClick={() => void remove(template)}>Eliminar</button>
              </div>
            )}
          </article>
        ))}
        {catalog && catalog.templates.length === 0 && (
          <p className="text-sm" style={{ color: "var(--muted)" }}>Todavía no hay plantillas.</p>
        )}
      </div>

      {draft && (
        <section className="salon-card mt-4">
          <h3 className="text-lg m-0 mb-4">{editingId ? "Editar plantilla" : "Nueva plantilla"}</h3>
          <div className="grid gap-4 lg:grid-cols-2">
            <div className="grid gap-3">
              <label className="salon-field">
                <span>Nombre interno</span>
                <input
                  value={draft.name}
                  maxLength={80}
                  onChange={e => setDraft({ ...draft, name: e.target.value })}
                  placeholder="Confirmación de primavera"
                />
              </label>
              <label className="salon-field">
                <span>Se envía cuando</span>
                <select
                  value={draft.purpose}
                  onChange={e => setDraft({ ...draft, purpose: e.target.value as Purpose })}
                >
                  <option value="Saved">Se guarda la cita</option>
                  <option value="Confirmed">Se confirma la cita</option>
                  <option value="Updated">Se cambia la cita</option>
                  <option value="Cancelled">Se cancela la cita</option>
                  <option value="Requested">Llega una solicitud del sitio</option>
                  <option value="Birthday">Es el cumpleaños</option>
                  <option value="Offer">Se crea una oferta</option>
                </select>
              </label>
              <label className="salon-field">
                <span>Asunto</span>
                <input
                  value={draft.subject}
                  maxLength={200}
                  onChange={e => setDraft({ ...draft, subject: e.target.value })}
                />
              </label>
              <div className="flex flex-wrap gap-2">
                {VARIABLES.map(item => (
                  <button
                    key={item.token}
                    type="button"
                    className="salon-btn"
                    onClick={() => insertVariable(item.token)}
                    title={item.token}
                  >
                    {item.label}
                  </button>
                ))}
                <button
                  type="button"
                  className="salon-btn"
                  onClick={() => setDraft({
                    ...draft,
                    subject: SUGGESTED[draft.purpose].subject,
                    body: SUGGESTED[draft.purpose].body,
                  })}
                >
                  Usar texto sugerido
                </button>
              </div>
              <label className="salon-field">
                <span>Mensaje</span>
                <textarea
                  ref={bodyRef}
                  rows={12}
                  maxLength={8000}
                  value={draft.body}
                  onChange={e => setDraft({ ...draft, body: e.target.value })}
                />
              </label>
              <label className="flex items-center gap-2 text-sm" style={{ color: "var(--ink)" }}>
                <input
                  type="checkbox"
                  checked={draft.isActive}
                  onChange={e => setDraft({ ...draft, isActive: e.target.checked })}
                />
                Usar esta plantilla. Si había otra activa para el mismo aviso, deja de usarse.
              </label>
              <div className="flex gap-2">
                <button type="button" className="salon-btn salon-btn-pri" disabled={saving} onClick={() => void saveTemplate()}>
                  {saving ? "Guardando…" : "Guardar plantilla"}
                </button>
                <button type="button" className="salon-btn" onClick={() => { setDraft(null); setEditingId(null); }}>
                  Cancelar
                </button>
              </div>
            </div>
            <div>
              <p className="text-sm font-semibold m-0 mb-2" style={{ color: "var(--ink)" }}>Vista previa</p>
              <div className="rounded-[16px] p-4 text-sm whitespace-pre-wrap" style={{ background: "var(--surface-2)", color: "var(--text)" }}>
                <strong style={{ color: "var(--ink)" }}>{preview(draft.subject) || "Sin asunto"}</strong>
                <p className="mt-3 mb-0">{preview(draft.body) || "El mensaje aparecerá aquí."}</p>
              </div>
            </div>
          </div>
        </section>
      )}
    </div>
  );
}
