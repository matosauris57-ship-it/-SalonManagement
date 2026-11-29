import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import toast from "react-hot-toast";
import api from "../api/axios";
import { getUserRole } from "../auth/authUtils";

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

function extractError(err: unknown): string {
  const ax = err as {
    response?: { data?: { error?: string; title?: string; errors?: Record<string, string[]> } };
  };
  const data = ax.response?.data;
  if (data?.error) return data.error;
  if (data?.errors) {
    return Object.values(data.errors).flat().join("; ") || "Validation failed";
  }
  if (data?.title) return data.title;
  return "Operation failed";
}

export default function Bookings() {
  const role = getUserRole();
  const canManage = role === "Owner" || role === "Reception";

  const [bookings, setBookings] = useState<Booking[]>([]);
  const [staffList, setStaffList] = useState<StaffMember[]>([]);
  const [servicesList, setServicesList] = useState<ServiceItem[]>([]);
  const [customers, setCustomers] = useState<Customer[]>([]);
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
      setError("Please fill in all required fields.");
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
      if (editingId) {
        await api.put(`/bookings/${editingId}`, payload);
        toast.success("Booking updated");
      } else {
        await api.post("/bookings", payload);
        toast.success("Booking created");
      }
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
    runAction("Booking confirmed", () => api.post(`/bookings/${id}/confirm`));

  const handleComplete = (id: number) => {
    if (!confirm("Mark this booking as completed?")) return;
    void runAction("Booking completed", () => api.post(`/bookings/${id}/complete`));
  };

  const handleCancel = (id: number) => {
    if (!confirm("Cancel this booking?")) return;
    void runAction("Booking cancelled", () => api.post(`/bookings/${id}/cancel`));
  };

  const handleDelete = (id: number) => {
    if (!confirm("Delete this booking? This cannot be undone.")) return;
    void runAction("Booking deleted", () => api.delete(`/bookings/${id}`));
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
    customers.find(c => c.id === id)?.fullName ?? `Customer #${id}`;
  const staffName = (id: number) =>
    staffList.find(s => s.id === id)?.fullName ?? `Staff #${id}`;
  const serviceName = (id: number) =>
    servicesList.find(s => s.id === id)?.name ?? `Service #${id}`;

  if (loading) {
    return <div className="p-6 text-gray-500">Loading bookings…</div>;
  }

  return (
    <div className="p-6">
      <div className="flex justify-between items-center mb-6 gap-3 flex-wrap">
        <h1 className="text-2xl font-bold" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
          {role === "Staff" ? "My Bookings" : "Bookings"}
        </h1>
        {canManage && (
          <button
            type="button"
            onClick={openAdd}
            disabled={prerequisitesMissing}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 disabled:opacity-50 disabled:cursor-not-allowed"
            title={prerequisitesMissing ? "Add a client, stylist and service first" : undefined}
          >
            New Booking
          </button>
        )}
      </div>

      {loadError && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {loadError}{" "}
          <button type="button" className="underline" onClick={() => void fetchAll()}>
            Retry
          </button>
        </div>
      )}

      {canManage && prerequisitesMissing && (
        <div
          className="mb-4 rounded-xl border px-4 py-3 text-sm"
          style={{ borderColor: "var(--line)", background: "var(--surface-2)", color: "var(--text)" }}
        >
          <p className="font-semibold mb-2" style={{ color: "var(--ink)" }}>
            Before creating a booking, add:
          </p>
          <ul className="list-disc pl-5 space-y-1">
            {customers.length === 0 && (
              <li>
                At least one <Link className="underline" style={{ color: "var(--accent)" }} to="/customers">client</Link>
              </li>
            )}
            {activeStaff.length === 0 && (
              <li>
                At least one active <Link className="underline" style={{ color: "var(--accent)" }} to="/staff">stylist</Link>
                {" "}(working hours are set automatically Mon–Sat 09:00–18:00)
              </li>
            )}
            {activeServices.length === 0 && (
              <li>
                At least one active{" "}
                <Link className="underline" style={{ color: "var(--accent)" }} to="/services">service</Link>
                {role === "Reception" ? " (Owner must create services)" : ""}
              </li>
            )}
          </ul>
        </div>
      )}

      <div className="overflow-x-auto bg-white rounded shadow">
        <table className="w-full">
          <thead>
            <tr className="bg-gray-100 border-b text-left text-sm">
              <th className="py-3 px-4">Customer</th>
              <th className="py-3 px-4">Staff</th>
              <th className="py-3 px-4">Service</th>
              <th className="py-3 px-4">Date</th>
              <th className="py-3 px-4">Time</th>
              <th className="py-3 px-4">Price</th>
              <th className="py-3 px-4">Status</th>
              {canManage && <th className="py-3 px-4">Actions</th>}
            </tr>
          </thead>
          <tbody>
            {bookings.map(b => (
              <tr key={b.id} className="border-b hover:bg-gray-50 text-sm">
                <td className="py-3 px-4">{customerName(b.customerId)}</td>
                <td className="py-3 px-4">{staffName(b.staffId)}</td>
                <td className="py-3 px-4">{serviceName(b.serviceId)}</td>
                <td className="py-3 px-4">
                  {new Date(b.bookingDate).toLocaleDateString("en-ZA")}
                </td>
                <td className="py-3 px-4">
                  {toHhMm(b.startTime)} – {toHhMm(b.endTime)}
                </td>
                <td className="py-3 px-4">R {Number(b.totalPrice).toFixed(2)}</td>
                <td className="py-3 px-4">
                  <span className={`text-xs px-2 py-1 rounded-full font-medium ${statusBadge(b.status)}`}>
                    {b.status}
                  </span>
                </td>
                {canManage && (
                  <td className="py-3 px-4">
                    <div className="flex gap-1 flex-wrap">
                      {b.status === "Pending" && (
                        <button
                          type="button"
                          onClick={() => void handleConfirm(b.id)}
                          className="bg-blue-500 text-white px-2 py-1 rounded text-xs hover:bg-blue-600"
                        >
                          Confirm
                        </button>
                      )}
                      {b.status === "Confirmed" && (
                        <button
                          type="button"
                          onClick={() => handleComplete(b.id)}
                          className="bg-green-600 text-white px-2 py-1 rounded text-xs hover:bg-green-700"
                        >
                          Complete
                        </button>
                      )}
                      {(b.status === "Pending" || b.status === "Confirmed") && (
                        <>
                          <button
                            type="button"
                            onClick={() => openEdit(b)}
                            className="bg-gray-500 text-white px-2 py-1 rounded text-xs hover:bg-gray-600"
                          >
                            Edit
                          </button>
                          <button
                            type="button"
                            onClick={() => handleCancel(b.id)}
                            className="bg-orange-500 text-white px-2 py-1 rounded text-xs hover:bg-orange-600"
                          >
                            Cancel
                          </button>
                        </>
                      )}
                      {role === "Owner" && (
                        <button
                          type="button"
                          onClick={() => handleDelete(b.id)}
                          className="bg-red-500 text-white px-2 py-1 rounded text-xs hover:bg-red-600"
                        >
                          Delete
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
                  No bookings yet.
                  {canManage && !prerequisitesMissing && ' Click "New Booking" to create one.'}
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
              {editingId ? "Edit Booking" : "New Booking"}
            </h2>

            {error && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {error}
              </div>
            )}

            <form onSubmit={e => void handleSubmit(e)} className="space-y-3">
              <div>
                <label className="block text-sm font-medium mb-1">Customer *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.customerId || ""}
                  onChange={e => setForm({ ...form, customerId: Number(e.target.value) })}
                  required
                >
                  <option value="">Select customer…</option>
                  {customers.map(c => (
                    <option key={c.id} value={c.id}>
                      {c.fullName} — {c.phone}
                    </option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Staff *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.staffId || ""}
                  onChange={e => setForm({ ...form, staffId: Number(e.target.value) })}
                  required
                >
                  <option value="">Select staff member…</option>
                  {activeStaff.map(s => (
                    <option key={s.id} value={s.id}>{s.fullName}</option>
                  ))}
                </select>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Service *</label>
                <select
                  className="w-full border p-2 rounded text-sm"
                  value={form.serviceId || ""}
                  onChange={e => setForm({ ...form, serviceId: Number(e.target.value) })}
                  required
                >
                  <option value="">Select service…</option>
                  {activeServices.map(s => (
                    <option key={s.id} value={s.id}>
                      {s.name} ({s.durationMinutes} min)
                    </option>
                  ))}
                </select>
              </div>

              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-sm font-medium mb-1">Date *</label>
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
                  <label className="block text-sm font-medium mb-1">Start Time *</label>
                  <input
                    type="time"
                    className="w-full border p-2 rounded text-sm"
                    value={form.startTime}
                    onChange={e => setForm({ ...form, startTime: e.target.value })}
                    required
                  />
                </div>
              </div>

              <p className="text-xs text-gray-500">
                Time must fall within the stylist&apos;s working hours (default Mon–Sat 09:00–18:00).
              </p>

              <div>
                <label className="block text-sm font-medium mb-1">Notes</label>
                <textarea
                  className="w-full border p-2 rounded text-sm"
                  rows={2}
                  value={form.notes}
                  maxLength={500}
                  placeholder="Any notes about this appointment…"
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
                  Cancel
                </button>
                <button
                  type="submit"
                  disabled={saving}
                  className="px-4 py-2 rounded bg-green-600 text-white hover:bg-green-700 text-sm disabled:opacity-60"
                >
                  {saving ? "Saving…" : editingId ? "Update" : "Create Booking"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}
