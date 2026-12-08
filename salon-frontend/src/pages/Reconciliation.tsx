import { useCallback, useEffect, useState } from "react";
import api from "../api/axios";
import { payEs } from "../i18n/es";
import { can } from "../auth/permissions";

interface MethodAmount {
  method: string;
  amount: number;
}

interface ClosedDay {
  id: number;
  date: string;
  grossRevenue: number;
  totalRefunded: number;
  totalVoided: number;
  netRevenue: number;
  openingFloat: number;
  expectedCash: number;
  countedCash: number;
  variance: number;
  closedByEmail: string;
  closedAtUtc: string;
  notes: string | null;
  byMethod: MethodAmount[];
}

interface DayView {
  date: string;
  isClosed: boolean;
  grossRevenue: number;
  totalRefunded: number;
  totalVoided: number;
  netRevenue: number;
  suggestedOpeningFloat: number;
  drawerIsOpen: boolean;
  byMethod: MethodAmount[];
  closed: ClosedDay | null;
}

const money = (value: number) =>
  `R ${value.toLocaleString("es-ES", { minimumFractionDigits: 2, maximumFractionDigits: 2 })}`;

function todayIso() {
  const now = new Date();
  const month = String(now.getMonth() + 1).padStart(2, "0");
  const day = String(now.getDate()).padStart(2, "0");
  return `${now.getFullYear()}-${month}-${day}`;
}

export default function Reconciliation() {
  const canClose = can("ventas.estado");
  const [date, setDate] = useState(todayIso);
  const [day, setDay] = useState<DayView | null>(null);
  const [history, setHistory] = useState<ClosedDay[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [openingFloat, setOpeningFloat] = useState(0);
  const [countedCash, setCountedCash] = useState(0);
  const [notes, setNotes] = useState("");
  const [saving, setSaving] = useState(false);

  const load = useCallback(async (selected: string) => {
    setLoading(true);
    setError(null);
    try {
      const [dayRes, historyRes] = await Promise.all([
        api.get<DayView>("/reconciliation", { params: { date: selected } }),
        api.get<ClosedDay[]>("/reconciliation/history"),
      ]);
      setDay(dayRes.data);
      setHistory(historyRes.data);
      setOpeningFloat(dayRes.data.suggestedOpeningFloat ?? 0);
      setCountedCash(0);
      setNotes("");
    } catch (err: unknown) {
      const message = (err as { response?: { data?: { error?: string } } }).response?.data?.error;
      setError(message ?? "No se pudo cargar la conciliación.");
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { void load(date); }, [date, load]);

  const cashNet = day?.byMethod.find(row => row.method === "Cash")?.amount ?? 0;
  const expected = (day?.drawerIsOpen ? day.suggestedOpeningFloat : openingFloat) + cashNet;

  const closeDay = async (event: React.FormEvent) => {
    event.preventDefault();
    if (!day || day.isClosed) return;
    setSaving(true);
    setError(null);
    try {
      await api.post("/reconciliation/close", {
        date,
        openingFloat: day.drawerIsOpen ? day.suggestedOpeningFloat : openingFloat,
        countedCash,
        notes: notes.trim() || undefined,
      });
      await load(date);
    } catch (err: unknown) {
      const message = (err as { response?: { data?: { error?: string } } }).response?.data?.error;
      setError(message ?? "No se pudo cerrar el día.");
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="p-6 space-y-6">
      <div className="flex items-center justify-between flex-wrap gap-3">
        <div>
          <h1 className="text-2xl font-bold">Conciliación del día</h1>
          <p className="text-sm text-gray-500">Cobros, reembolsos y el efectivo contado al cierre.</p>
        </div>
        <label className="flex items-center gap-2 bg-white border rounded px-3 py-2 text-sm">
          Día
          <input type="date" value={date} onChange={e => setDate(e.target.value)} />
        </label>
      </div>

      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 rounded px-4 py-3 text-sm">{error}</div>
      )}

      {loading || !day ? (
        <p className="text-gray-500">Cargando el día…</p>
      ) : (
        <>
          <div className="grid grid-cols-2 lg:grid-cols-4 gap-4">
            <Card label="Cobrado" value={money(day.grossRevenue)} />
            <Card label="Reembolsado" value={money(day.totalRefunded)} />
            <Card label="Anulado" value={money(day.totalVoided)} />
            <Card label="Neto" value={money(day.netRevenue)} />
          </div>

          <div className="bg-white border rounded-xl p-5">
            <h2 className="text-sm font-semibold text-gray-700 mb-3">Neto por método</h2>
            <div className="grid grid-cols-2 lg:grid-cols-4 gap-3">
              {day.byMethod.map(row => (
                <div key={row.method} className="rounded-lg bg-gray-50 px-3 py-2">
                  <p className="text-xs text-gray-500">{payEs(row.method)}</p>
                  <p className="text-lg font-semibold">{money(row.amount)}</p>
                </div>
              ))}
            </div>
          </div>

          {day.isClosed && day.closed ? (
            <div className="bg-white border rounded-xl p-5 space-y-2">
              <h2 className="text-sm font-semibold text-gray-700">Cierre guardado</h2>
              <p className="text-sm text-gray-600">
                Fondo {money(day.closed.openingFloat)} + efectivo del día = esperado {money(day.closed.expectedCash)}.
                Contado {money(day.closed.countedCash)}.
              </p>
              <p className={`text-lg font-bold ${varianceClass(day.closed.variance)}`}>
                Diferencia {money(day.closed.variance)}
              </p>
              <p className="text-xs text-gray-500">
                Cerrado por {day.closed.closedByEmail} el {new Date(day.closed.closedAtUtc).toLocaleString("es-ES")}.
                Este cierre no se modifica.
              </p>
              {day.closed.notes && <p className="text-sm text-gray-600">Notas: {day.closed.notes}</p>}
            </div>
          ) : canClose ? (
            <form onSubmit={e => void closeDay(e)} className="bg-white border rounded-xl p-5 space-y-4 max-w-xl">
              <h2 className="text-sm font-semibold text-gray-700">Cerrar el día</h2>
              {day.drawerIsOpen ? (
                <p className="text-sm text-gray-600">
                  Hay una caja abierta con un fondo de {money(day.suggestedOpeningFloat)}. Al cerrar el día también se cierra esa caja.
                </p>
              ) : (
                <label className="block text-sm">
                  Fondo de caja
                  <input
                    type="number"
                    min={0}
                    step="0.01"
                    className="mt-1 w-full border rounded px-3 py-2"
                    value={openingFloat}
                    onChange={e => setOpeningFloat(Number(e.target.value))}
                  />
                </label>
              )}
              <p className="text-sm text-gray-700">
                Efectivo esperado: <strong>{money(expected)}</strong>
              </p>
              <label className="block text-sm">
                Efectivo contado
                <input
                  type="number"
                  min={0}
                  step="0.01"
                  required
                  className="mt-1 w-full border rounded px-3 py-2"
                  value={countedCash}
                  onChange={e => setCountedCash(Number(e.target.value))}
                />
              </label>
              <p className={`text-sm font-semibold ${varianceClass(countedCash - expected)}`}>
                Diferencia {money(countedCash - expected)}
              </p>
              <label className="block text-sm">
                Notas
                <textarea
                  className="mt-1 w-full border rounded px-3 py-2"
                  maxLength={500}
                  value={notes}
                  onChange={e => setNotes(e.target.value)}
                />
              </label>
              <button
                type="submit"
                disabled={saving}
                className="bg-gray-900 text-white px-4 py-2 rounded text-sm disabled:opacity-50"
              >
                {saving ? "Guardando…" : "Guardar cierre"}
              </button>
            </form>
          ) : (
            <p className="text-sm text-gray-500">Este día sigue abierto. Quien tenga permiso de ventas puede cerrarlo.</p>
          )}
        </>
      )}

      <div className="bg-white border rounded-xl p-5">
        <h2 className="text-sm font-semibold text-gray-700 mb-3">Cierres anteriores</h2>
        {history.length === 0 ? (
          <p className="text-sm text-gray-500">Todavía no hay ningún día cerrado.</p>
        ) : (
          <div className="overflow-x-auto">
            <table className="w-full text-sm">
              <thead>
                <tr className="text-left text-gray-500">
                  <th className="py-2 pr-3">Día</th>
                  <th className="py-2 pr-3">Neto</th>
                  <th className="py-2 pr-3">Esperado</th>
                  <th className="py-2 pr-3">Contado</th>
                  <th className="py-2">Diferencia</th>
                </tr>
              </thead>
              <tbody>
                {history.map(row => (
                  <tr key={row.id} className="border-t">
                    <td className="py-2 pr-3">
                      <button type="button" className="underline" onClick={() => setDate(row.date)}>
                        {row.date}
                      </button>
                    </td>
                    <td className="py-2 pr-3">{money(row.netRevenue)}</td>
                    <td className="py-2 pr-3">{money(row.expectedCash)}</td>
                    <td className="py-2 pr-3">{money(row.countedCash)}</td>
                    <td className={`py-2 font-semibold ${varianceClass(row.variance)}`}>{money(row.variance)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
      </div>
    </div>
  );
}

function Card({ label, value }: { label: string; value: string }) {
  return (
    <div className="bg-white border rounded-xl p-4">
      <p className="text-xs uppercase tracking-wide text-gray-500">{label}</p>
      <p className="text-xl font-bold mt-1">{value}</p>
    </div>
  );
}

function varianceClass(value: number) {
  if (value > 0) return "text-green-700";
  if (value < 0) return "text-red-700";
  return "text-gray-800";
}
