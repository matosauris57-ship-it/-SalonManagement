import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import toast from "react-hot-toast";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

interface Booking {
  id: number;
  customerId: number;
  staffId: number;
  serviceId: number;
  bookingDate: string;
  startTime: string;
  endTime: string;
  totalPrice: number;
  status: string;
  notes: string | null;
  warning?: string | null;
}

interface StaffMember {
  id: number;
  fullName: string;
  status?: string;
}

interface ServiceItem {
  id: number;
  name: string;
  durationMinutes: number;
  status?: string;
}

interface Customer {
  id: number;
  fullName: string;
  phone: string;
}

interface SalonDay {
  day: string;
  closed: boolean;
  open: string;
  close: string;
}

const WEEKDAYS = ["Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday"];
const WEEKDAY_ES: Record<string, string> = {
  Sunday: "domingo",
  Monday: "lunes",
  Tuesday: "martes",
  Wednesday: "miércoles",
  Thursday: "jueves",
  Friday: "viernes",
  Saturday: "sábado",
};

function todayIsoDate(): string {
  const d = new Date();
  const yyyy = d.getFullYear();
  const mm = String(d.getMonth() + 1).padStart(2, "0");
  const dd = String(d.getDate()).padStart(2, "0");
  return `${yyyy}-${mm}-${dd}`;
}

/** Normalize API TimeSpan / time string to HH:mm */
function toHhMm(value: string | undefined | null): string {
  if (!value) return "09:00";
  const m = String(value).match(/(\d{1,2}):(\d{2})/);
  if (!m) return "09:00";
  return `${m[1].padStart(2, "0")}:${m[2]}`;
}

/** Send TimeSpan-compatible HH:mm:ss */
function toHhMmSs(hhmm: string): string {
  const base = toHhMm(hhmm);
  return `${base}:00`;
}

function toMinutes(value: string): number {
  const [h, m] = toHhMm(value).split(":").map(Number);
  return h * 60 + m;
}

function extractError(err: unknown): string {
  const ax = err as {
    response?: { data?: { error?: string; title?: string; errors?: Record<string, string[]> } };
  };
  const data = ax.response?.data;
  if (data?.error) return data.error;
  if (data?.errors) {
    return Object.values(data.errors).flat().join(" ") || "Revisa los datos de la cita.";
  }
  if (data?.title) return data.title;
  return "No se pudo guardar la cita. Inténtalo de nuevo.";
}

export default function Bookings() {
  const canCreate = can("citas.crear");
  const canEdit = can("citas.editar");
  const canStatus = can("citas.estado");
  const canDelete = can("citas.eliminar");
  const canManage = canCreate || canEdit || canStatus || canDelete;

  const [bookings, setBookings] = useState<Booking[]>([]);
  const [staffList, setStaffList] = useState<StaffMember[]>([]);
  const [servicesList, setServicesList] = useState<ServiceItem[]>([]);
  const [customers, setCustomers] = useState<Customer[]>([]);
  const [salonHours, setSalonHours] = useState<SalonDay[]>([]);
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState<string | null>(null);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [saving, setSaving] = useState(false);

  const [form, setForm] = useState({
    customerId: 0,
    staffId: 0,
    serviceId: 0,
    bookingDate: todayIsoDate(),
    startTime: "09:00",
    notes: "",
  });

  const activeStaff = useMemo(
    () => staffList.filter(s => !s.status || s.status === "Active"),
    [staffList]
  );
  const activeServices = useMemo(
    () => servicesList.filter(s => !s.status || s.status === "Active"),
    [servicesList]
  );

  const slotWarning = useMemo(() => {
    if (!form.staffId || !form.serviceId || !form.bookingDate || !form.startTime) return null;
    const service = servicesList.find(s => s.id === form.serviceId);
    if (!service) return null;
    const start = toMinutes(form.startTime);
    const end = start + service.durationMinutes;
    const date = form.bookingDate;
    const taken = bookings.some(b => {
      if (editingId != null && b.id === editingId) return false;
      if (b.staffId !== form.staffId || b.status === "Cancelled") return false;
      if (String(b.bookingDate).substring(0, 10) !== date) return false;
      return start < toMinutes(b.endTime) && end > toMinutes(b.startTime);
    });
    if (!taken) return null;
    return "Este profesional ya tiene otra cita en ese horario. Puedes agendarla igual.";
  }, [bookings, editingId, form.bookingDate, form.serviceId, form.staffId, form.startTime, servicesList]);

  const prerequisitesMissing =
    customers.length === 0 || activeStaff.length === 0 || activeServices.length === 0;

  const fetchAll = async () => {
    setLoading(true);
    setLoadError(null);
    try {
      const [resB, resS, resSv, resC] = await Promise.all([
        api.get<Booking[]>("/bookings"),
        api.get<StaffMember[]>("/staff"),
        api.get<ServiceItem[]>("/services"),
        api.get<Customer[]>("/customers"),
      ]);
      setBookings(Array.isArray(resB.data) ? resB.data : []);
      setStaffList(Array.isArray(resS.data) ? resS.data : []);
      setServicesList(Array.isArray(resSv.data) ? resSv.data : []);
      setCustomers(Array.isArray(resC.data) ? resC.data : []);
      api.get<SalonDay[]>("/salon-hours")
        .then(res => setSalonHours(Array.isArray(res.data) ? res.data : []))
        .catch(() => setSalonHours([]));
    } catch (err) {
      setLoadError(extractError(err));
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void fetchAll();
  }, []);

  const openAdd = () => {
    setEditingId(null);
    setError(null);
    setForm({
      customerId: 0,
      staffId: 0,
      serviceId: 0,
      bookingDate: todayIsoDate(),
      startTime: "09:00",
      notes: "",
    });
    setModalOpen(true);
  };

  const openEdit = (b: Booking) => {
    setEditingId(b.id);
    setError(null);
    setForm({
      customerId: b.customerId,
      staffId: b.staffId,
      serviceId: b.serviceId,
      bookingDate: String(b.bookingDate).substring(0, 10),
      startTime: toHhMm(b.startTime),
      notes: b.notes ?? "",
    });
    setModalOpen(true);
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);

    if (!form.customerId || !form.staffId || !form.serviceId || !form.bookingDate || !form.startTime) {
      setError("Completa cliente, profesional, servicio, fecha y hora.");
      return;
    }

    const payload = {
      customerId: form.customerId,
      staffId: form.staffId,
      serviceId: form.serviceId,
      bookingDate: form.bookingDate,
      startTime: toHhMmSs(form.startTime),
      notes: form.notes.trim() ? form.notes.trim() : null,
    };

    setSaving(true);
    try {
      const saved = editingId
        ? (await api.put<Booking>(`/bookings/${editingId}`, payload)).data
        : (await api.post<Booking>("/bookings", payload)).data;
      if (saved.warning) toast(saved.warning, { icon: "!" });
      else toast.success(editingId ? "Cita actualizada" : "Cita creada");
      setModalOpen(false);
      await fetchAll();
    } catch (err) {
      setError(extractError(err));
    } finally {
      setSaving(false);
    }
  };

  const runAction = async (label: string, action: () => Promise<unknown>) => {
    try {
      await action();
      toast.success(label);
      await fetchAll();
    } catch (err) {
      toast.error(extractError(err));
    }
  };

  const handleConfirm = (id: number) =>
    runAction("Cita confirmada", () => api.post(`/bookings/${id}/confirm`));

  const handleComplete = (id: number) => {
    if (!confirm("¿Marcar esta cita como completada?")) return;
    void runAction("Cita completada", () => api.post(`/bookings/${id}/complete`));
  };

  const handleCancel = (id: number) => {
    if (!confirm("¿Cancelar esta cita?")) return;
    void runAction("Cita cancelada", () => api.post(`/bookings/${id}/cancel`));
  };

  const handleDelete = (id: number) => {
    if (!confirm("¿Eliminar esta cita? No se puede deshacer.")) return;
    void runAction("Cita eliminada", () => api.delete(`/bookings/${id}`));
  };

  const statusBadge = (status: string) => {
    const map: Record<string, string> = {
      Pending: "bg-yellow-100 text-yellow-700",
      Confirmed: "bg-blue-100 text-blue-700",
      Completed: "bg-green-100 text-green-700",
      Cancelled: "bg-red-100 text-red-700",
    };
    return map[status] ?? "bg-gray-100 text-gray-600";
  };

  const customerName = (id: number) =>
    customers.find(c => c.id === id)?.fullName ?? `Cliente #${id}`;
  const staffName = (id: number) =>
    staffList.find(s => s.id === id)?.fullName ?? `Profesional #${id}`;
  const serviceName = (id: number) =>
    servicesList.find(s => s.id === id)?.name ?? `Servicio #${id}`;

  if (loading) {
    return <div className="p-6 text-gray-500">Cargando citas…</div>;
  }

  return (
    <div className="p-6">
      <div className="flex justify-between items-center mb-6 gap-3 flex-wrap">
        <h1 className="text-2xl font-bold" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
          {canManage ? "Citas" : "Mis citas"}
        </h1>
        {canCreate && (
          <button
            type="button"
            onClick={openAdd}
            disabled={prerequisitesMissing}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 disabled:opacity-50 disabled:cursor-not-allowed"
            title={prerequisitesMissing ? "Primero añade un cliente, un profesional y un servicio" : undefined}
          >
            Nueva cita
          </button>
        )}
      </div>

      {loadError && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {loadError}{" "}
          <button type="button" className="underline" onClick={() => void fetchAll()}>
            Reintentar
          </button>
        </div>
      )}

      {canCreate && prerequisitesMissing && (
        <div
          className="mb-4 rounded-xl border px-4 py-3 text-sm"
          style={{ borderColor: "var(--line)", background: "var(--surface-2)", color: "var(--text)" }}
        >
          <p className="font-semibold mb-2" style={{ color: "var(--ink)" }}>
            Antes de crear una cita, añade:
          </p>
          <ul className="list-disc pl-5 space-y-1">
            {customers.length === 0 && (
              <li>
                Al menos un <Link className="underline" style={{ color: "var(--accent)" }} to="/customers">cliente</Link>
              </li>
            )}
            {activeStaff.length === 0 && (
              <li>
                Al menos un <Link className="underline" style={{ color: "var(--accent)" }} to="/staff">profesional</Link> activo
                {" "}(el horario se pone solo de lun. a sáb., 09:00–18:00)
              </li>
            )}
            {activeServices.length === 0 && (
              <li>
                Al menos un{" "}
                <Link className="underline" style={{ color: "var(--accent)" }} to="/services">servicio</Link> activo
                {!can("servicios.crear") ? " (hace falta permiso para crear servicios)" : ""}
              </li>
            )}
          </ul>
        </div>
      )}

      <div className="overflow-x-auto bg-white rounded shadow">
        <table className="w-full">
          <thead>
            <tr className="bg-gray-100 border-b text-left text-sm">
              <th className="py-3 px-4">Cliente</th>
              <th className="py-3 px-4">Profesional</th>
              <th className="py-3 px-4">Servicio</th>
              <th className="py-3 px-4">Fecha</th>
              <th className="py-3 px-4">Hora</th>
              <th className="py-3 px-4">Precio</th>
              <th className="py-3 px-4">Estado</th>
              {canManage && <th className="py-3 px-4">Acciones</th>}
            </tr>
          </thead>
          <tbody>
            {bookings.map(b => (
              <tr key={b.id} className="border-b hover:bg-gray-50 text-sm">
                <td className="py-3 px-4">{customerName(b.customerId)}</td>
                <td className="py-3 px-4">{staffName(b.staffId)}</td>
                <td className="py-3 px-4">{serviceName(b.serviceId)}</td>
                <td className="py-3 px-4">
                  {new Date(b.bookingDate).toLocaleDateString("es-ES")}
                </td>
                <td className="py-3 px-4">
                  {toHhMm(b.startTime)} – {toHhMm(b.endTime)}
                </td>
                <td className="py-3 px-4">R {Number(b.totalPrice).toFixed(2)}</td>
                <td className="py-3 px-4">
                  <span className={`text-xs px-2 py-1 rounded-full font-medium ${statusBadge(b.status)}`}>
                    {statusEs(b.status)}
                  </span>
                </td>
                {canManage && (
                  <td className="py-3 px-4">
                    <div className="flex gap-1 flex-wrap">
                      {canStatus && b.status === "Pending" && (
                        <button
                          type="button"
                          onClick={() => void handleConfirm(b.id)}
                          className="bg-blue-500 text-white px-2 py-1 rounded text-xs hover:bg-blue-600"
                        >
                          Confirmar
                        </button>
                      )}
                      {canStatus && b.status === "Confirmed" && (
                        <button
                          type="button"
                          onClick={() => handleComplete(b.id)}
                          className="bg-green-600 text-white px-2 py-1 rounded text-xs hover:bg-green-700"
                        >
                          Completar
                        </button>
                      )}
                      {(b.status === "Pending" || b.status === "Confirmed") && (
                        <>
                          {canEdit && (
                          <button
                            type="button"
                            onClick={() => openEdit(b)}
                            className="bg-gray-500 text-white px-2 py-1 rounded text-xs hover:bg-gray-600"
                          >
                            Editar
                          </button>
                          )}
                          {canStatus && (
                          <button
                            type="button"
                            onClick={() => handleCancel(b.id)}
                            className="bg-orange-500 text-white px-2 py-1 rounded text-xs hover:bg-orange-600"
                          >
                            Cancelar
                          </button>
                          )}
                        </>
                      )}
                      {canDelete && (
                        <button
                          type="button"
                          onClick={() => handleDelete(b.id)}
                          className="bg-red-500 text-white px-2 py-1 rounded text-xs hover:bg-red-600"
                        >
                          Eliminar
                        </button>
                      )}
                    </div>
                  </td>
                )}
              </tr>
            ))}
            {bookings.length === 0 && (
              <tr>
                <td colSpan={8} className="py-8 text-center text-gray-400 text-sm">
                  Aún no hay citas.
                  {canCreate && !prerequisitesMissing && " Pulsa «Nueva cita» para crear una."}
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {modalOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50 p-4">
          <div className="bg-white rounded-lg p-6 w-full max-w-[460px] shadow-xl">
            <h2 className="text-xl font-bold mb-4">
              {editingId ? "Editar cita" : "Nueva cita"}
            </h2>

            {error && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {error}
              </div>
            )}

            <form onSubmit={e => void handleSubmit(e)} className="space-y-3">
              <div>
                <label className="block text-sm font-medium mb-1">Cliente *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.customerId || ""}
                  onChange={e => setForm({ ...form, customerId: Number(e.target.value) })}
                  required
                >
                  <option value="">Elegir cliente…</option>
                  {customers.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.fullName} — {c.phone}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Profesional *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.staffId || ""}
                  onChange={e => setForm({ ...form, staffId: Number(e.target.value) })}
                  required
                >
                  <option value="">Elegir profesional…</option>
                  {activeStaff.map(s => (
                    <option key={s.id} value={s.id}>{s.fullName}</option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Servicio *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.serviceId || ""}
                  onChange={e => setForm({ ...form, serviceId: Number(e.target.value) })}
                  required
                >
                  <option value="">Elegir servicio…</option>
                  {activeServices.map(s => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({s.durationMinutes} min)
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-sm font-medium mb-1">Fecha *</label>
                  <input
                    type="date"
                    className="w-full border p-2 rounded text-sm"
                    value={form.bookingDate}
                    min={todayIsoDate()}
                    onChange={e => setForm({ ...form, bookingDate: e.target.value })}
                    required
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium mb-1">Hora de inicio *</label>
                  <input
                    type="time"
                    className="w-full border p-2 rounded text-sm"
                    value={form.startTime}
                    onChange={e => setForm({ ...form, startTime: e.target.value })}
                    required
                  />
                </div>
              </div>

              {slotWarning && (
                <div className="rounded border border-amber-300 bg-amber-50 text-amber-900 text-sm px-3 py-2">
                  {slotWarning}
                </div>
              )}

              <p className="text-xs text-gray-500">
                {(() => {
                  const weekday = WEEKDAYS[new Date(`${form.bookingDate}T12:00:00`).getDay()];
                  const salonDay = salonHours.find(day => day.day === weekday);
                  if (!salonDay) {
                    return "Si el profesional no tiene jornada ese día, se usa el horario del salón.";
                  }
                  if (salonDay.closed) {
                    return `El salón está cerrado el ${WEEKDAY_ES[weekday]}. Si este profesional tiene jornada propia, se usará la suya.`;
                  }
                  return `Horario del salón el ${WEEKDAY_ES[weekday]}: ${toHhMm(salonDay.open)}–${toHhMm(salonDay.close)}. Si el profesional tiene su propia jornada, esa manda.`;
                })()}
              </p>

              <div>
                <label className="block text-sm font-medium mb-1">Notas</label>
                <textarea
                  className="w-full border p-2 rounded text-sm"
                  rows={2}
                  value={form.notes}
                  maxLength={500}
                  placeholder="Notas sobre esta cita…"
                  onChange={e => setForm({ ...form, notes: e.target.value })}
                />
              </div>

              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setModalOpen(false)}
                  disabled={saving}
                  className="px-4 py-2 rounded bg-gray-200 hover:bg-gray-300 text-sm"
                >
                  Cancelar
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="px-4 py-2 rounded bg-green-600 text-white hover:bg-green-700 text-sm disabled:opacity-60"
                >
                  {saving ? "Guardando…" : editingId ? "Actualizar" : "Crear cita"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
