import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface Offer {
  id: number;
  name: string;
  description: string;
  pointCost: number;
  isActive: boolean;
  sortOrder: number;
  hasImage: boolean;
}

interface Redemption {
  id: number;
  customerName: string;
  offerName: string;
  pointCost: number;
  status: string;
  createdAt: string;
}

const empty = {
  name: "",
  description: "",
  pointCost: 3,
  sortOrder: 0,
  isActive: true,
  removeImage: false,
};

function messageOf(err: unknown, fallback: string) {
  const e = err as { response?: { data?: { error?: string } } };
  return e.response?.data?.error ?? fallback;
}

export default function Tienda() {
  const canCreate = can("tienda.crear");
  const canEdit = can("tienda.editar");
  const canDelete = can("tienda.eliminar");
  const canFulfill = can("tienda.estado");
  const [offers, setOffers] = useState<Offer[]>([]);
  const [redemptions, setRedemptions] = useState<Redemption[]>([]);
  const [selected, setSelected] = useState<number | "new" | null>(null);
  const [form, setForm] = useState(empty);
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState<string | null>(null);
  const [hasImage, setHasImage] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = async () => {
    const [offerRes, redemptionRes] = await Promise.all([
      api.get<Offer[]>("/rewards/offers"),
      api.get<Redemption[]>("/rewards/redemptions"),
    ]);
    setOffers(offerRes.data);
    setRedemptions(redemptionRes.data);
  };

  useEffect(() => {
    load().catch(err => setError(messageOf(err, "No se pudo abrir la tienda.")));
  }, []);

  useEffect(() => () => {
    if (preview?.startsWith("blob:")) URL.revokeObjectURL(preview);
  }, [preview]);

  const openNew = () => {
    setSelected("new");
    setForm(empty);
    setFile(null);
    setHasImage(false);
    if (preview?.startsWith("blob:")) URL.revokeObjectURL(preview);
    setPreview(null);
    setNote(null);
  };

  const openOffer = async (id: number) => {
    const offer = offers.find(item => item.id === id);
    if (!offer) return;
    setSelected(id);
    setForm({
      name: offer.name,
      description: offer.description,
      pointCost: offer.pointCost,
      sortOrder: offer.sortOrder,
      isActive: offer.isActive,
      removeImage: false,
    });
    setFile(null);
    setHasImage(offer.hasImage);
    setNote(null);
    if (preview?.startsWith("blob:")) URL.revokeObjectURL(preview);
    setPreview(null);
    if (!offer.hasImage) return;
    try {
      const photo = await api.get(`/rewards/offers/${id}/image`, { responseType: "blob" });
      setPreview(URL.createObjectURL(photo.data));
    } catch {
      setPreview(null);
    }
  };

  const save = async () => {
    setBusy(true);
    setError(null);
    setNote(null);
    const body = new FormData();
    body.append("name", form.name);
    body.append("description", form.description);
    body.append("pointCost", String(form.pointCost));
    body.append("sortOrder", String(form.sortOrder));
    body.append("isActive", form.isActive ? "true" : "false");
    body.append("removeImage", form.removeImage ? "true" : "false");
    if (file) body.append("image", file);
    try {
      if (selected === "new") {
        const res = await api.post<Offer>("/rewards/offers", body);
        await load();
        setSelected(res.data.id);
        setFile(null);
        setHasImage(res.data.hasImage);
      } else if (typeof selected === "number") {
        const res = await api.put<Offer>(`/rewards/offers/${selected}`, body);
        await load();
        setFile(null);
        setHasImage(res.data.hasImage);
        setForm(current => ({ ...current, removeImage: false }));
      }
    } catch (err) {
      setError(messageOf(err, "No se pudo guardar el premio."));
    } finally {
      setBusy(false);
    }
  };

  const remove = async (id: number) => {
    if (!window.confirm("¿Quitar este premio de la tienda?")) return;
    setBusy(true);
    setError(null);
    try {
      const res = await api.delete<{ removed: boolean; deactivated: boolean }>(`/rewards/offers/${id}`);
      if (res.data.deactivated) {
        setNote("Ya tiene canjes, así que quedó oculto en lugar de borrarse.");
        setSelected(id);
      } else {
        setSelected(null);
        setNote(null);
      }
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudo quitar el premio."));
    } finally {
      setBusy(false);
    }
  };

  const fulfill = async (id: number, action: "deliver" | "cancel") => {
    setBusy(true);
    setError(null);
    try {
      await api.post(`/rewards/redemptions/${id}/${action}`);
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudo actualizar el canje."));
    } finally {
      setBusy(false);
    }
  };

  const writable = selected === "new" ? canCreate : canEdit;

  return (
    <div className="p-6 max-w-5xl">
      <div className="flex items-center justify-between gap-3 flex-wrap mb-4">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Tienda de puntos</h1>
          <p className="text-sm text-gray-500 mt-1">
            Lo que las clientas pueden canjear. El pedido queda pendiente hasta que lo entregas en recepción.
          </p>
        </div>
        {canCreate && (
          <button type="button" onClick={openNew} className="px-4 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold">
            Nuevo premio
          </button>
        )}
      </div>

      {error && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {error}
        </div>
      )}
      {note && (
        <div className="mb-4 bg-amber-50 border border-amber-200 text-amber-800 text-sm px-3 py-2 rounded">
          {note}
        </div>
      )}

      <div className="bg-white border border-gray-200 rounded-xl overflow-hidden mb-6">
        {offers.length === 0 ? (
          <p className="text-sm text-gray-500 p-4">Todavía no hay premios.</p>
        ) : offers.map(offer => (
          <button
            key={offer.id}
            type="button"
            onClick={() => openOffer(offer.id)}
            className="w-full text-left px-4 py-3 border-b border-gray-100 last:border-0 hover:bg-gray-50"
          >
            <span className="font-semibold text-gray-900">{offer.name}</span>
            <span className="block text-xs text-gray-500 mt-1">
              {offer.pointCost} puntos · {offer.isActive ? "Visible" : "Oculto"}
            </span>
          </button>
        ))}
      </div>

      {selected !== null && (
        <section className="bg-white border border-gray-200 rounded-xl p-4 mb-6">
          <h2 className="font-semibold text-gray-900 mb-3">{selected === "new" ? "Nuevo premio" : "Editar premio"}</h2>
          <div className="grid gap-3">
            <label className="grid gap-1 text-sm text-gray-700">
              Nombre
              <input
                value={form.name}
                disabled={!writable}
                onChange={e => setForm({ ...form, name: e.target.value })}
                className="border border-gray-200 rounded-lg px-3 py-2"
              />
            </label>
            <label className="grid gap-1 text-sm text-gray-700">
              Descripción
              <textarea
                value={form.description}
                disabled={!writable}
                onChange={e => setForm({ ...form, description: e.target.value })}
                className="border border-gray-200 rounded-lg px-3 py-2 min-h-24"
              />
            </label>
            <div className="grid grid-cols-2 gap-3">
              <label className="grid gap-1 text-sm text-gray-700">
                Costo en puntos
                <input
                  type="number"
                  min={1}
                  max={100}
                  value={form.pointCost}
                  disabled={!writable}
                  onChange={e => setForm({ ...form, pointCost: Number(e.target.value) })}
                  className="border border-gray-200 rounded-lg px-3 py-2"
                />
              </label>
              <label className="grid gap-1 text-sm text-gray-700">
                Orden
                <input
                  type="number"
                  min={0}
                  max={999}
                  value={form.sortOrder}
                  disabled={!writable}
                  onChange={e => setForm({ ...form, sortOrder: Number(e.target.value) })}
                  className="border border-gray-200 rounded-lg px-3 py-2"
                />
              </label>
            </div>
            <label className="flex items-center gap-2 text-sm text-gray-700">
              <input
                type="checkbox"
                checked={form.isActive}
                disabled={!writable}
                onChange={e => setForm({ ...form, isActive: e.target.checked })}
              />
              Visible en la página
            </label>
            <label className="grid gap-1 text-sm text-gray-700">
              Foto
              <input
                type="file"
                accept="image/jpeg,image/png,image/webp"
                disabled={!writable}
                onChange={e => {
                  const next = e.target.files?.[0] ?? null;
                  setFile(next);
                  if (preview?.startsWith("blob:")) URL.revokeObjectURL(preview);
                  setPreview(next ? URL.createObjectURL(next) : preview);
                }}
              />
            </label>
            {preview && <img src={preview} alt="" className="w-40 h-28 object-cover rounded-lg" />}
            {hasImage && selected !== "new" && (
              <label className="flex items-center gap-2 text-sm text-gray-700">
                <input
                  type="checkbox"
                  checked={form.removeImage}
                  disabled={!writable}
                  onChange={e => setForm({ ...form, removeImage: e.target.checked })}
                />
                Quitar la foto
              </label>
            )}
            <div className="flex gap-2">
              {writable && (
                <button type="button" onClick={save} disabled={busy} className="px-4 py-2 rounded-lg bg-gray-900 text-white text-sm font-semibold disabled:opacity-50">
                  Guardar
                </button>
              )}
              {typeof selected === "number" && canDelete && (
                <button type="button" onClick={() => remove(selected)} disabled={busy} className="px-4 py-2 rounded-lg border border-gray-200 text-sm">
                  Quitar
                </button>
              )}
            </div>
          </div>
        </section>
      )}

      <section className="bg-white border border-gray-200 rounded-xl overflow-hidden">
        <h2 className="font-semibold text-gray-900 px-4 py-3 border-b border-gray-100">Canjes</h2>
        {redemptions.length === 0 ? (
          <p className="text-sm text-gray-500 p-4">Nadie ha canjeado todavía.</p>
        ) : redemptions.map(row => (
          <div key={row.id} className="px-4 py-3 border-b border-gray-100 last:border-0 flex items-center justify-between gap-3 flex-wrap">
            <div>
              <p className="font-medium text-gray-900">{row.customerName} · {row.offerName}</p>
              <p className="text-xs text-gray-500 mt-1">{row.pointCost} puntos · {row.status} · {row.createdAt}</p>
            </div>
            {canFulfill && row.status === "Pendiente" && (
              <div className="flex gap-2">
                <button type="button" disabled={busy} onClick={() => fulfill(row.id, "deliver")} className="px-3 py-1.5 rounded-lg bg-gray-900 text-white text-sm">
                  Entregar
                </button>
                <button type="button" disabled={busy} onClick={() => fulfill(row.id, "cancel")} className="px-3 py-1.5 rounded-lg border border-gray-200 text-sm">
                  Cancelar
                </button>
              </div>
            )}
          </div>
        ))}
      </section>
    </div>
  );
}
