import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface SalonDay {
  day: string;
  closed: boolean;
  open: string;
  close: string;
}

const DAY_LABEL: Record<string, string> = {
  Monday: "Lunes",
  Tuesday: "Martes",
  Wednesday: "Miércoles",
  Thursday: "Jueves",
  Friday: "Viernes",
  Saturday: "Sábado",
  Sunday: "Domingo",
};

function toHhMm(value: string): string {
  const match = String(value).match(/(\d{1,2}):(\d{2})/);
  if (!match) return "09:00";
  return `${match[1].padStart(2, "0")}:${match[2]}`;
}

function errorText(err: unknown, fallback: string): string {
  const data = (err as { response?: { data?: { error?: string } } }).response?.data;
  return data?.error ?? fallback;
}

export default function SalonHours() {
  const canEdit = can("horario.editar");
  const [days, setDays] = useState<SalonDay[]>([]);
  const [loading, setLoading] = useState(true);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  useEffect(() => {
    let active = true;
    api.get<SalonDay[]>("/salon-hours")
      .then(res => {
        if (!active) return;
        setDays(res.data.map(day => ({
          ...day,
          open: toHhMm(day.open),
          close: toHhMm(day.close),
        })));
      })
      .catch(err => {
        if (active) setError(errorText(err, "No se pudo cargar el horario del salón."));
      })
      .finally(() => {
        if (active) setLoading(false);
      });
    return () => { active = false; };
  }, []);

  const update = (day: string, patch: Partial<SalonDay>) => {
    setSaved(false);
    setDays(current => current.map(row => row.day === day ? { ...row, ...patch } : row));
  };

  const save = async () => {
    setSaving(true);
    setError(null);
    setSaved(false);
    try {
      const res = await api.put<SalonDay[]>("/salon-hours", days.map(day => ({
        day: day.day,
        closed: day.closed,
        open: toHhMm(day.open),
        close: toHhMm(day.close),
      })));
      setDays(res.data.map(day => ({
        ...day,
        open: toHhMm(day.open),
        close: toHhMm(day.close),
      })));
      setSaved(true);
    } catch (err) {
      setError(errorText(err, "No se pudo guardar el horario."));
    } finally {
      setSaving(false);
    }
  };

  if (loading) return <div className="p-6 text-gray-500">Cargando horario…</div>;

  return (
    <div className="p-6 max-w-3xl">
      <h1 className="text-2xl font-bold mb-2">Horario del salón</h1>
      <p className="text-sm text-gray-600 mb-6">
        Este horario se usa cuando un profesional no tiene jornada propia ese día.
        Si el día está cerrado, no se pueden crear citas.
      </p>

      {error && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {error}
        </div>
      )}
      {saved && (
        <div className="mb-4 bg-green-50 border border-green-200 text-green-800 text-sm px-3 py-2 rounded">
          Horario guardado. Las citas nuevas ya usan estos días y estas horas.
        </div>
      )}

      <div className="bg-white rounded shadow divide-y">
        {days.map(day => (
          <div key={day.day} className="flex flex-wrap items-center gap-4 px-4 py-3">
            <div className="w-28 font-medium">{DAY_LABEL[day.day] ?? day.day}</div>
            <label className="flex items-center gap-2 text-sm text-gray-700">
              <input
                type="checkbox"
                checked={day.closed}
                disabled={!canEdit}
                onChange={e => update(day.day, { closed: e.target.checked })}
              />
              Cerrado
            </label>
            <label className="text-sm text-gray-600 flex items-center gap-2">
              Abre
              <input
                type="time"
                className="border rounded px-2 py-1"
                value={day.open}
                disabled={!canEdit || day.closed}
                onChange={e => update(day.day, { open: e.target.value })}
              />
            </label>
            <label className="text-sm text-gray-600 flex items-center gap-2">
              Cierra
              <input
                type="time"
                className="border rounded px-2 py-1"
                value={day.close}
                disabled={!canEdit || day.closed}
                onChange={e => update(day.day, { close: e.target.value })}
              />
            </label>
          </div>
        ))}
      </div>

      {canEdit ? (
        <button
          type="button"
          onClick={() => void save()}
          disabled={saving || days.length === 0}
          className="mt-4 bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 disabled:opacity-60"
        >
          {saving ? "Guardando…" : "Guardar horario"}
        </button>
      ) : (
        <p className="mt-4 text-sm text-gray-500">Solo el dueño puede cambiar este horario.</p>
      )}
    </div>
  );
}
