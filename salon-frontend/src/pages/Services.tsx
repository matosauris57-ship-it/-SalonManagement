// UPDATED — field names match backend ServiceDto exactly.
// Owner only: Create + Edit + Delete.
// All roles: View list.
import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

interface Service {
  id: number;
  name: string;
  description: string;
  durationMinutes: number;
  basePrice: number;
  starPercent: number;
  status: string;   // Active | Inactive
}

export default function Services() {
  const canCreate = can("servicios.crear");
  const canEdit = can("servicios.editar");
  const canDelete = can("servicios.eliminar");
  const canAct = canEdit || canDelete;

  const [services,  setServices]  = useState<Service[]>([]);
  const [loading,   setLoading]   = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error,     setError]     = useState<string | null>(null);

  const [form, setForm] = useState({
    name:            "",
    description:     "",
    durationMinutes: 30,
    basePrice:       0,
    starPercent:     "",
    status:          "Active",
  });

  useEffect(() => { fetchServices(); }, []);

  const fetchServices = async () => {
    setLoading(true);
    try {
      const res = await api.get<Service[]>("/services");
      setServices(res.data);
    } finally {
      setLoading(false);
    }
  };

  const openAdd = () => {
    setEditingId(null);
    setError(null);
    setForm({ name: "", description: "", durationMinutes: 30, basePrice: 0, starPercent: "", status: "Active" });
    setModalOpen(true);
  };

  const openEdit = (service: Service) => {
    setEditingId(service.id);
    setError(null);
    setForm({
      name:            service.name,
      description:     service.description,
      durationMinutes: service.durationMinutes,
      basePrice:       service.basePrice,
      starPercent:     String(service.starPercent ?? 0),
      status:          service.status,
    });
    setModalOpen(true);
  };

  const handleDelete = async (id: number) => {
    if (!confirm("¿Eliminar este servicio? Se ocultará, pero se conservan las citas anteriores.")) return;
    try {
      await api.delete(`/services/${id}`);
      fetchServices();
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      alert(axiosErr?.response?.data?.error ?? "No se pudo eliminar");
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    const starPercent = Number(form.starPercent);
    if (!Number.isInteger(starPercent) || starPercent < 0 || starPercent > 100) {
      setError("El porcentaje de la estrellita debe ser un número entero entre 0 y 100.");
      return;
    }

    const payload = {
      name:            form.name,
      description:     form.description,
      durationMinutes: form.durationMinutes,
      basePrice:       form.basePrice,
      starPercent,
      status:          form.status,
    };

    try {
      if (editingId) {
        await api.put(`/services/${editingId}`, payload);
      } else {
        await api.post("/services", payload);
      }
      setModalOpen(false);
      fetchServices();
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      setError(axiosErr?.response?.data?.error ?? "No se pudo guardar");
    }
  };

  if (loading) return <div className="p-6 text-gray-500">Cargando servicios…</div>;

  return (
    <div className="p-6">
      <div className="flex justify-between items-center mb-6">
        <h1 className="text-2xl font-bold">Servicios</h1>
        {canCreate && (
          <button
            onClick={openAdd}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700"
          >
            Añadir servicio
          </button>
        )}
      </div>

      <table className="w-full bg-white rounded shadow">
        <thead>
          <tr className="bg-gray-100 border-b text-left">
            <th className="py-3 px-4">Nombre</th>
            <th className="py-3 px-4">Duración</th>
            <th className="py-3 px-4">Precio</th>
            <th className="py-3 px-4">Estrellita</th>
            <th className="py-3 px-4">Estado</th>
            {canAct && <th className="py-3 px-4">Acciones</th>}
          </tr>
        </thead>
        <tbody>
          {services.map(s => (
            <tr key={s.id} className="border-b hover:bg-gray-50">
              <td className="py-3 px-4 font-medium">{s.name}</td>
              <td className="py-3 px-4 text-sm">{s.durationMinutes} min</td>
              <td className="py-3 px-4 text-sm">R {s.basePrice.toFixed(2)}</td>
              <td className="py-3 px-4 text-sm">{s.starPercent ?? 0} %</td>
              <td className="py-3 px-4">
                <span className={`text-xs px-2 py-1 rounded-full font-medium ${
                  s.status === "Active"
                    ? "bg-green-100 text-green-700"
                    : "bg-gray-100 text-gray-500"
                }`}>
                  {statusEs(s.status)}
                </span>
              </td>
              {canAct && (
                <td className="py-3 px-4 space-x-2">
                  {canEdit && (
                  <button
                    onClick={() => openEdit(s)}
                    className="bg-blue-500 text-white px-3 py-1 rounded text-sm hover:bg-blue-600"
                  >
                    Editar
                  </button>
                  )}
                  {canDelete && (
                  <button
                    onClick={() => handleDelete(s.id)}
                    className="bg-red-500 text-white px-3 py-1 rounded text-sm hover:bg-red-600"
                  >
                    Eliminar
                  </button>
                  )}
                </td>
              )}
            </tr>
          ))}
          {services.length === 0 && (
            <tr>
              <td colSpan={canAct ? 6 : 5} className="py-8 text-center text-gray-400 text-sm">
                Aún no hay servicios. Pulsa «Añadir servicio» para crear uno.
              </td>
            </tr>
          )}
        </tbody>
      </table>

      {/* Modal */}
      {modalOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[420px] shadow-xl">
            <h2 className="text-xl font-bold mb-4">
              {editingId ? "Editar servicio" : "Añadir servicio"}
            </h2>

            {error && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {error}
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-3">
              <div>
                <label className="block text-sm font-medium mb-1">Nombre *</label>
                <input
                  className="w-full border p-2 rounded"
                  value={form.name}
                  onChange={e => setForm({ ...form, name: e.target.value })}
                  required
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Descripción</label>
                <textarea
                  className="w-full border p-2 rounded text-sm"
                  rows={2}
                  value={form.description}
                  onChange={e => setForm({ ...form, description: e.target.value })}
                />
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-sm font-medium mb-1">Duración (min) *</label>
                  <input
                    type="number"
                    min={5}
                    className="w-full border p-2 rounded"
                    value={form.durationMinutes}
                    onChange={e => setForm({ ...form, durationMinutes: Number(e.target.value) })}
                    required
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium mb-1">Precio (R) *</label>
                  <input
                    type="number"
                    min={0}
                    step={0.01}
                    className="w-full border p-2 rounded"
                    value={form.basePrice}
                    onChange={e => setForm({ ...form, basePrice: Number(e.target.value) })}
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1" htmlFor="star-percent">
                  Estrellita al terminar (%) *
                </label>
                <input
                  id="star-percent"
                  type="number"
                  min={0}
                  max={100}
                  step={1}
                  className="w-full border p-2 rounded"
                  value={form.starPercent}
                  onChange={e => setForm({ ...form, starPercent: e.target.value })}
                  required
                />
                <p className="mt-1 text-xs text-gray-500">
                  Porcentaje de una estrellita que suma el cliente cuando se completa este servicio. 100 % llena una estrellita.
                </p>
              </div>

              {editingId && (
                <div>
                  <label className="block text-sm font-medium mb-1">Estado</label>
                  <select
                    className="w-full border p-2 rounded"
                    value={form.status}
                    onChange={e => setForm({ ...form, status: e.target.value })}
                  >
                    <option value="Active">Activo</option>
                    <option value="Inactive">Inactivo</option>
                  </select>
                </div>
              )}

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  className="px-4 py-2 rounded bg-gray-200 hover:bg-gray-300 text-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  className="px-4 py-2 rounded bg-green-600 text-white hover:bg-green-700 text-sm"
                >
                  {editingId ? "Actualizar" : "Añadir servicio"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
