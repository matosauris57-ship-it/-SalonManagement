import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface Offer {
  id: number;
  title: string;
  detail: string;
  startsOn: string | null;
  endsOn: string | null;
  isActive: boolean;
  mailedCount: number;
  mailedAt: string | null;
}

interface SaveResult {
  offer: Offer;
  mailed: number;
  smtpReady: boolean;
  note: string;
}

const empty = {
  title: "",
  detail: "",
  startsOn: "",
  endsOn: "",
  isActive: true,
};

function messageOf(err: unknown, fallback: string) {
  const data = (err as { response?: { data?: { error?: string } } }).response?.data;
  return data?.error ?? fallback;
}

export default function Ofertas() {
  const canCreate = can("ofertas.crear");
  const canEdit = can("ofertas.editar");
  const canDelete = can("ofertas.eliminar");
  const [rows, setRows] = useState<Offer[]>([]);
  const [form, setForm] = useState(empty);
  const [editing, setEditing] = useState<number | null>(null);
  const [open, setOpen] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = async () => {
    const res = await api.get<Offer[]>("/promotions");
    setRows(res.data);
  };

  useEffect(() => {
    load().catch(err => setError(messageOf(err, "No se pudieron cargar las ofertas.")));
  }, []);

  const openNew = () => {
    setEditing(null);
    setForm(empty);
    setError(null);
    setOpen(true);
  };

  const openEdit = (row: Offer) => {
    setEditing(row.id);
    setForm({
      title: row.title,
      detail: row.detail,
      startsOn: row.startsOn ?? "",
      endsOn: row.endsOn ?? "",
      isActive: row.isActive,
    });
    setError(null);
    setOpen(true);
  };

  const save = async () => {
    setBusy(true);
    setError(null);
    const payload = {
      title: form.title,
      detail: form.detail,
      startsOn: form.startsOn || null,
      endsOn: form.endsOn || null,
      isActive: form.isActive,
    };
    try {
      if (editing === null) {
        const res = await api.post<SaveResult>("/promotions", payload);
        setNote(res.data.note);
      } else {
        await api.put(`/promotions/${editing}`, payload);
        setNote("Oferta actualizada. El correo no se vuelve a enviar al editar.");
      }
      setOpen(false);
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudo guardar la oferta."));
    } finally {
      setBusy(false);
    }
  };

  const sendAgain = async (id: number) => {
    setBusy(true);
    setError(null);
    try {
      const res = await api.post<SaveResult>(`/promotions/${id}/send`);
      setNote(res.data.note);
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudo enviar la oferta."));
    } finally {
      setBusy(false);
    }
  };

  const remove = async (id: number) => {
    if (!confirm("¿Eliminar esta oferta?")) return;
    setError(null);
    try {
      await api.delete(`/promotions/${id}`);
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudo eliminar la oferta."));
    }
  };

  return (
    <div className="p-6">
      <div className="flex items-center justify-between mb-4">
        <div>
          <h1 className="text-2xl font-bold">Ofertas</h1>
          <p className="text-sm text-gray-500 mt-1">
            Al crear una oferta activa se escribe a los clientes que tienen correo.
          </p>
        </div>
        {canCreate && (
          <button onClick={openNew} className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700">
            Nueva oferta
          </button>
        )}
      </div>

      {note && <div className="mb-4 bg-green-50 border border-green-200 text-green-800 text-sm px-3 py-2 rounded">{note}</div>}
      {error && <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">{error}</div>}

      <table className="w-full bg-white rounded shadow">
        <thead>
          <tr className="bg-gray-100 border-b text-left">
            <th className="py-3 px-4">Oferta</th>
            <th className="py-3 px-4">Vigencia</th>
            <th className="py-3 px-4">Estado</th>
            <th className="py-3 px-4">Correo</th>
            {(canEdit || canDelete) && <th className="py-3 px-4">Acciones</th>}
          </tr>
        </thead>
        <tbody>
          {rows.map(row => (
            <tr key={row.id} className="border-b">
              <td className="py-3 px-4">
                <div className="font-medium">{row.title}</div>
                {row.detail && <div className="text-sm text-gray-500">{row.detail}</div>}
              </td>
              <td className="py-3 px-4 text-sm">
                {row.startsOn || row.endsOn
                  ? `${row.startsOn ?? "…"} → ${row.endsOn ?? "…"}`
                  : "Sin fecha"}
              </td>
              <td className="py-3 px-4 text-sm">{row.isActive ? "Activa" : "Inactiva"}</td>
              <td className="py-3 px-4 text-sm">
                {row.mailedCount > 0 ? `${row.mailedCount} enviados` : "Sin enviar"}
                {row.mailedAt ? <div className="text-gray-400">{row.mailedAt}</div> : null}
              </td>
              {(canEdit || canDelete) && (
                <td className="py-3 px-4 space-x-2">
                  {canEdit && (
                    <button onClick={() => openEdit(row)} className="bg-blue-500 text-white px-3 py-1 rounded text-sm">
                      Editar
                    </button>
                  )}
                  {canEdit && (
                    <button onClick={() => sendAgain(row.id)} disabled={busy} className="bg-amber-600 text-white px-3 py-1 rounded text-sm">
                      Enviar
                    </button>
                  )}
                  {canDelete && (
                    <button onClick={() => remove(row.id)} className="bg-red-500 text-white px-3 py-1 rounded text-sm">
                      Eliminar
                    </button>
                  )}
                </td>
              )}
            </tr>
          ))}
          {rows.length === 0 && (
            <tr>
              <td colSpan={5} className="py-8 text-center text-gray-400 text-sm">Todavía no hay ofertas.</td>
            </tr>
          )}
        </tbody>
      </table>

      {open && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[480px] shadow-xl">
            <h2 className="text-xl font-bold mb-4">{editing === null ? "Nueva oferta" : "Editar oferta"}</h2>
            {error && <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">{error}</div>}
            <label className="block text-sm mb-3">
              Título
              <input className="mt-1 w-full border rounded px-3 py-2" value={form.title} onChange={e => setForm({ ...form, title: e.target.value })} />
            </label>
            <label className="block text-sm mb-3">
              Detalle
              <textarea className="mt-1 w-full border rounded px-3 py-2" rows={4} value={form.detail} onChange={e => setForm({ ...form, detail: e.target.value })} />
            </label>
            <div className="grid grid-cols-2 gap-3 mb-3">
              <label className="block text-sm">
                Desde
                <input type="date" className="mt-1 w-full border rounded px-3 py-2" value={form.startsOn} onChange={e => setForm({ ...form, startsOn: e.target.value })} />
              </label>
              <label className="block text-sm">
                Hasta
                <input type="date" className="mt-1 w-full border rounded px-3 py-2" value={form.endsOn} onChange={e => setForm({ ...form, endsOn: e.target.value })} />
              </label>
            </div>
            <label className="flex items-center gap-2 text-sm mb-4">
              <input type="checkbox" checked={form.isActive} onChange={e => setForm({ ...form, isActive: e.target.checked })} />
              Activa. Si lo está, al crearla se envía el correo.
            </label>
            <div className="flex justify-end gap-2">
              <button onClick={() => setOpen(false)} className="px-4 py-2 rounded border">Cancelar</button>
              <button onClick={save} disabled={busy} className="bg-green-600 text-white px-4 py-2 rounded">
                {busy ? "Guardando…" : "Guardar"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
