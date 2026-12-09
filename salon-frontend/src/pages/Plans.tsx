import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

interface ServiceOption {
  id: number;
  name: string;
  status: string;
}

interface PlanServiceItem {
  id: number;
  name: string;
}

interface Plan {
  id: number;
  name: string;
  description: string;
  price: number;
  status: string;
  serviceIds: number[];
  services: PlanServiceItem[];
}

const emptyForm = {
  name: "",
  description: "",
  price: 0,
  status: "Active",
  serviceIds: [] as number[],
};

export default function Plans() {
  const canCreate = can("planes.crear");
  const canEdit = can("planes.editar");
  const canDelete = can("planes.eliminar");
  const canAct = canEdit || canDelete;

  const [plans, setPlans] = useState<Plan[]>([]);
  const [services, setServices] = useState<ServiceOption[]>([]);
  const [loading, setLoading] = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [form, setForm] = useState(emptyForm);

  useEffect(() => {
    fetchAll();
  }, []);

  const fetchAll = async () => {
    setLoading(true);
    try {
      const [plansRes, servicesRes] = await Promise.all([
        api.get<Plan[]>("/plans"),
        canCreate || canEdit ? api.get<ServiceOption[]>("/services") : Promise.resolve({ data: [] as ServiceOption[] }),
      ]);
      setPlans(plansRes.data);
      setServices(servicesRes.data);
    } finally {
      setLoading(false);
    }
  };

  const openAdd = () => {
    setEditingId(null);
    setError(null);
    setForm(emptyForm);
    setModalOpen(true);
  };

  const openEdit = (plan: Plan) => {
    setEditingId(plan.id);
    setError(null);
    setForm({
      name: plan.name,
      description: plan.description,
      price: plan.price,
      status: plan.status,
      serviceIds: plan.serviceIds,
    });
    setModalOpen(true);
  };

  const toggleService = (id: number) => {
    setForm(current => ({
      ...current,
      serviceIds: current.serviceIds.includes(id)
        ? current.serviceIds.filter(item => item !== id)
        : [...current.serviceIds, id],
    }));
  };

  const handleDelete = async (id: number) => {
    if (!confirm("¿Eliminar este plan? Se ocultará de la lista.")) return;
    try {
      await api.delete(`/plans/${id}`);
      fetchAll();
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      alert(axiosErr?.response?.data?.error ?? "No se pudo eliminar");
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    if (form.serviceIds.length === 0) {
      setError("El plan tiene que incluir al menos un servicio.");
      return;
    }

    const payload = {
      name: form.name,
      description: form.description,
      price: form.price,
      status: form.status,
      serviceIds: form.serviceIds,
    };

    try {
      if (editingId) await api.put(`/plans/${editingId}`, payload);
      else await api.post("/plans", payload);
      setModalOpen(false);
      fetchAll();
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      setError(axiosErr?.response?.data?.error ?? "No se pudo guardar");
    }
  };

  if (loading) return <div className="p-6 text-gray-500">Cargando planes…</div>;

  return (
    <div className="p-6">
      <div className="flex justify-between items-center mb-6">
        <h1 className="text-2xl font-bold">Planes</h1>
        {canCreate && (
          <button
            onClick={openAdd}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700"
          >
            Añadir plan
          </button>
        )}
      </div>

      <table className="w-full bg-white rounded shadow">
        <thead>
          <tr className="bg-gray-100 border-b text-left">
            <th className="py-3 px-4">Nombre</th>
            <th className="py-3 px-4">Servicios</th>
            <th className="py-3 px-4">Precio</th>
            <th className="py-3 px-4">Estado</th>
            {canAct && <th className="py-3 px-4">Acciones</th>}
          </tr>
        </thead>
        <tbody>
          {plans.map(plan => (
            <tr key={plan.id} className="border-b hover:bg-gray-50">
              <td className="py-3 px-4 font-medium">{plan.name}</td>
              <td className="py-3 px-4 text-sm">
                {plan.services.length > 0
                  ? plan.services.map(service => service.name).join(", ")
                  : "Sin servicios vigentes"}
              </td>
              <td className="py-3 px-4 text-sm">R {plan.price.toFixed(2)}</td>
              <td className="py-3 px-4">
                <span className={`text-xs px-2 py-1 rounded-full font-medium ${
                  plan.status === "Active"
                    ? "bg-green-100 text-green-700"
                    : "bg-gray-100 text-gray-500"
                }`}>
                  {statusEs(plan.status)}
                </span>
              </td>
              {canAct && (
                <td className="py-3 px-4 space-x-2">
                  {canEdit && (
                    <button
                      onClick={() => openEdit(plan)}
                      className="bg-blue-500 text-white px-3 py-1 rounded text-sm hover:bg-blue-600"
                    >
                      Editar
                    </button>
                  )}
                  {canDelete && (
                    <button
                      onClick={() => handleDelete(plan.id)}
                      className="bg-red-500 text-white px-3 py-1 rounded text-sm hover:bg-red-600"
                    >
                      Eliminar
                    </button>
                  )}
                </td>
              )}
            </tr>
          ))}
          {plans.length === 0 && (
            <tr>
              <td colSpan={canAct ? 5 : 4} className="py-8 text-center text-gray-400 text-sm">
                Aún no hay planes. Pulsa «Añadir plan» para crear uno.
              </td>
            </tr>
          )}
        </tbody>
      </table>

      {modalOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[480px] shadow-xl max-h-[90vh] overflow-y-auto">
            <h2 className="text-xl font-bold mb-4">
              {editingId ? "Editar plan" : "Añadir plan"}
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

              <div>
                <label className="block text-sm font-medium mb-1">Precio del plan (R) *</label>
                <input
                  type="number"
                  min={0}
                  step={0.01}
                  className="w-full border p-2 rounded"
                  value={form.price}
                  onChange={e => setForm({ ...form, price: Number(e.target.value) })}
                  required
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Servicios incluidos *</label>
                {services.length === 0 ? (
                  <p className="text-sm text-gray-500">
                    No hay servicios en esta sucursal. Crea alguno antes de armar un plan.
                  </p>
                ) : (
                  <div className="border rounded max-h-48 overflow-y-auto p-2 space-y-1">
                    {services.map(service => (
                      <label key={service.id} className="flex items-center gap-2 text-sm py-1">
                        <input
                          type="checkbox"
                          checked={form.serviceIds.includes(service.id)}
                          onChange={() => toggleService(service.id)}
                        />
                        <span>
                          {service.name}
                          {service.status !== "Active" ? " (inactivo)" : ""}
                        </span>
                      </label>
                    ))}
                  </div>
                )}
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
                  {editingId ? "Actualizar" : "Añadir plan"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
