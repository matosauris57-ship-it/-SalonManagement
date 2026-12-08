import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface Branch {
  id: number;
  name: string;
  address: string | null;
  phone: string | null;
  isActive: boolean;
}

const empty = { name: "", address: "", phone: "" };

export default function Branches() {
  const canEdit = can("sucursales.editar");
  const [rows, setRows] = useState<Branch[]>([]);
  const [form, setForm] = useState(empty);
  const [error, setError] = useState<string | null>(null);

  const load = async () => {
    const { data } = await api.get<Branch[]>("/branches");
    setRows(data);
  };

  useEffect(() => { void load().catch(() => setError("No se pudieron cargar las sucursales.")); }, []);

  const create = async (event: React.FormEvent) => {
    event.preventDefault();
    setError(null);
    try {
      await api.post("/branches", {
        name: form.name,
        address: form.address || undefined,
        phone: form.phone || undefined,
      });
      setForm(empty);
      await load();
    } catch (err: unknown) {
      const message = (err as { response?: { data?: { error?: string } } }).response?.data?.error;
      setError(message ?? "No se pudo crear la sucursal.");
    }
  };

  const toggle = async (branch: Branch) => {
    setError(null);
    try {
      await api.patch(`/branches/${branch.id}/active`, { active: !branch.isActive });
      await load();
    } catch (err: unknown) {
      const message = (err as { response?: { data?: { error?: string } } }).response?.data?.error;
      setError(message ?? "No se pudo cambiar el estado.");
    }
  };

  return (
    <div className="space-y-6">
      <div>
        <h2 className="text-2xl font-bold m-0">Sucursales</h2>
        <p className="text-sm mt-1 text-gray-500">
          Cada local tiene su agenda, su equipo, sus ventas y su caja. Los clientes valen para todas.
        </p>
      </div>

      {error && <div className="bg-red-50 text-red-700 rounded px-4 py-3 text-sm">{error}</div>}

      <div className="bg-white border rounded-xl divide-y">
        {rows.map(branch => (
          <div key={branch.id} className="flex items-center justify-between gap-3 px-4 py-3">
            <div>
              <p className="font-semibold m-0">{branch.name}</p>
              <p className="text-sm text-gray-500 m-0">
                {[branch.address, branch.phone].filter(Boolean).join(" · ") || "Sin dirección"}
              </p>
            </div>
            <div className="flex items-center gap-3">
              <span className="text-xs text-gray-500">{branch.isActive ? "Activa" : "Inactiva"}</span>
              {canEdit && (
                <button type="button" className="text-sm underline" onClick={() => void toggle(branch)}>
                  {branch.isActive ? "Desactivar" : "Activar"}
                </button>
              )}
            </div>
          </div>
        ))}
      </div>

      {canEdit && (
        <form onSubmit={e => void create(e)} className="bg-white border rounded-xl p-4 space-y-3 max-w-lg">
          <h3 className="text-sm font-semibold m-0">Nueva sucursal</h3>
          <input
            required
            placeholder="Nombre"
            className="w-full border rounded px-3 py-2 text-sm"
            value={form.name}
            onChange={e => setForm({ ...form, name: e.target.value })}
          />
          <input
            placeholder="Dirección"
            className="w-full border rounded px-3 py-2 text-sm"
            value={form.address}
            onChange={e => setForm({ ...form, address: e.target.value })}
          />
          <input
            placeholder="Teléfono"
            className="w-full border rounded px-3 py-2 text-sm"
            value={form.phone}
            onChange={e => setForm({ ...form, phone: e.target.value })}
          />
          <button type="submit" className="bg-gray-900 text-white px-4 py-2 rounded text-sm">
            Crear sucursal
          </button>
        </form>
      )}
    </div>
  );
}
