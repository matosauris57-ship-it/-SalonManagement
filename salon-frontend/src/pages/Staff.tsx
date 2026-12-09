import { useEffect, useState } from "react";
import api from "../api/axios";
import { jobEs, statusEs } from "../i18n/es";
import { can } from "../auth/permissions";

// ── Types ─────────────────────────────────────────────────────────────────────

interface StaffMember {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  phone: string;
  email: string | null;
  role: string;
  status: string;
  seesAll: boolean;
  generatedPassword?: string | null;
}

interface WorkingHoursRow {
  id: number;
  staffId: number;
  dayOfWeek: number;
  dayName: string;
  startTime: string;
  endTime: string;
}

interface WeeklyWorkingHours {
  staffId: number;
  staffName: string;
  workingDays: WorkingHoursRow[];
}

type SalonRole = "Stylist" | "Colourist" | "Therapist" | "Manager" | "Receptionist";

// ── Constants ─────────────────────────────────────────────────────────────────

const SALON_ROLES: SalonRole[] = [
  "Stylist", "Colourist", "Therapist", "Manager", "Receptionist",
];

const DAYS_OF_WEEK = [
  { label: "Lunes",     value: 1 },
  { label: "Martes",    value: 2 },
  { label: "Miércoles", value: 3 },
  { label: "Jueves",    value: 4 },
  { label: "Viernes",   value: 5 },
  { label: "Sábado",    value: 6 },
  { label: "Domingo",   value: 0 },
];

// ── Main component ────────────────────────────────────────────────────────────

export default function Staff() {
  const canCreate = can("profesionales.crear");
  const canEdit = can("profesionales.editar");
  const canDelete = can("profesionales.eliminar");
  const [staff,     setStaff]     = useState<StaffMember[]>([]);
  const [loading,   setLoading]   = useState(true);
  const [modalOpen, setModalOpen] = useState(false);
  const [editingId, setEditingId] = useState<number | null>(null);
  const [error,     setError]     = useState<string | null>(null);

  // Working hours panel state
  const [hoursStaff,   setHoursStaff]   = useState<StaffMember | null>(null);
  const [weeklyHours,  setWeeklyHours]  = useState<WeeklyWorkingHours | null>(null);
  const [hoursLoading, setHoursLoading] = useState(false);
  const [hoursError,   setHoursError]   = useState<string | null>(null);

  // Inline edit state for a single day row
  const [editingDay,    setEditingDay]    = useState<number | null>(null);
  const [dayStartTime,  setDayStartTime]  = useState("09:00");
  const [dayEndTime,    setDayEndTime]    = useState("17:00");
  const [savingDay,     setSavingDay]     = useState(false);

  const [form, setForm] = useState({
    firstName: "",
    lastName:  "",
    phone:     "",
    email:     "",
    role:      "Stylist" as SalonRole,
    status:    "Active",
    seesAll:   false,
  });
  const [passwordShown, setPasswordShown] = useState<string | null>(null);

  useEffect(() => { fetchStaff(); }, []);

  // ── Staff CRUD ──────────────────────────────────────────────────

  const fetchStaff = async () => {
    setLoading(true);
    try {
      const res = await api.get<StaffMember[]>("/staff");
      setStaff(res.data);
    } finally {
      setLoading(false);
    }
  };

  const openAdd = () => {
    setEditingId(null);
    setError(null);
    setForm({ firstName: "", lastName: "", phone: "", email: "", role: "Stylist", status: "Active", seesAll: false });
    setModalOpen(true);
  };

  const openEdit = (member: StaffMember) => {
    setEditingId(member.id);
    setError(null);
    setForm({
      firstName: member.firstName,
      lastName:  member.lastName,
      phone:     member.phone,
      email:     member.email ?? "",
      role:      member.role as SalonRole,
      status:    member.status,
      seesAll:   member.seesAll,
    });
    setModalOpen(true);
  };

  const handleDelete = async (id: number) => {
    if (!confirm("¿Eliminar a este profesional? Se conserva el historial de citas.")) return;
    try {
      await api.delete(`/staff/${id}`);
      fetchStaff();
      if (hoursStaff?.id === id) setHoursStaff(null);
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      alert(axiosErr?.response?.data?.error ?? "No se pudo eliminar");
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    const payload = {
      firstName: form.firstName, lastName: form.lastName,
      phone: form.phone, email: form.email || undefined,
      role: form.role, status: form.status, seesAll: form.seesAll, specialisations: [] as number[],
    };
    try {
      const saved = editingId
        ? (await api.put<StaffMember>(`/staff/${editingId}`, payload)).data
        : (await api.post<StaffMember>("/staff", payload)).data;
      setModalOpen(false);
      if (saved.generatedPassword) setPasswordShown(saved.generatedPassword);
      fetchStaff();
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      setError(axiosErr?.response?.data?.error ?? "No se pudo guardar");
    }
  };

  // ── Working hours ───────────────────────────────────────────────

  const openWorkingHours = async (member: StaffMember) => {
    setHoursStaff(member);
    setEditingDay(null);
    setHoursError(null);
    setWeeklyHours(null);
    setHoursLoading(true);
    try {
      const res = await api.get<WeeklyWorkingHours>(`/staff/${member.id}/working-hours`);
      setWeeklyHours(res.data);
    } catch {
      setHoursError("No se pudo cargar el horario.");
    } finally {
      setHoursLoading(false);
    }
  };

  const closeWorkingHours = () => {
    setHoursStaff(null);
    setWeeklyHours(null);
    setEditingDay(null);
    setHoursError(null);
  };

  const getRowForDay = (dayValue: number): WorkingHoursRow | undefined =>
    weeklyHours?.workingDays.find(d => d.dayOfWeek === dayValue);

  const startEditDay = (dayValue: number) => {
    const existing = getRowForDay(dayValue);
    setDayStartTime(existing?.startTime ?? "09:00");
    setDayEndTime(existing?.endTime   ?? "17:00");
    setEditingDay(dayValue);
    setHoursError(null);
  };

  const cancelEditDay = () => setEditingDay(null);

  const saveDay = async (dayValue: number) => {
    if (!hoursStaff) return;
    setSavingDay(true);
    setHoursError(null);
    try {
      await api.put(`/staff/${hoursStaff.id}/working-hours`, {
        dayOfWeek: dayValue,
        startTime: `${dayStartTime}:00`,
        endTime:   `${dayEndTime}:00`,
      });
      const res = await api.get<WeeklyWorkingHours>(`/staff/${hoursStaff.id}/working-hours`);
      setWeeklyHours(res.data);
      setEditingDay(null);
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      setHoursError(axiosErr?.response?.data?.error ?? "No se pudo guardar el horario.");
    } finally {
      setSavingDay(false);
    }
  };

  const deleteDay = async (dayValue: number) => {
    if (!hoursStaff) return;
    if (!confirm("¿Quitar este día de trabajo?")) return;
    setHoursError(null);
    try {
      await api.delete(`/staff/${hoursStaff.id}/working-hours/${dayValue}`);
      const res = await api.get<WeeklyWorkingHours>(`/staff/${hoursStaff.id}/working-hours`);
      setWeeklyHours(res.data);
      setEditingDay(null);
    } catch (err: unknown) {
      const axiosErr = err as { response?: { data?: { error?: string } } };
      setHoursError(axiosErr?.response?.data?.error ?? "No se pudo quitar el día.");
    }
  };

  if (loading) return <div className="p-6 text-gray-500">Cargando profesionales…</div>;

  // ── Render ──────────────────────────────────────────────────────

  return (
    <div className="p-6 flex gap-6">

      {/* ── Left: staff table ───────────────────────────────────── */}
      <div className={hoursStaff ? "flex-1 min-w-0" : "w-full"}>
        <div className="flex justify-between items-center mb-6">
          <h1 className="text-2xl font-bold">Profesionales</h1>
          {canCreate && (
          <button
            onClick={openAdd}
            className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700"
          >
            Añadir profesional
          </button>
          )}
        </div>

        <table className="w-full bg-white rounded shadow">
          <thead>
            <tr className="bg-gray-100 border-b text-left">
              <th className="py-3 px-4">Nombre</th>
              <th className="py-3 px-4">Teléfono</th>
              <th className="py-3 px-4">Puesto</th>
              <th className="py-3 px-4">Ve</th>
              <th className="py-3 px-4">Estado</th>
              {(canEdit || canDelete) && <th className="py-3 px-4">Acciones</th>}
            </tr>
          </thead>
          <tbody>
            {staff.map(member => (
              <tr
                key={member.id}
                className={`border-b hover:bg-gray-50 ${
                  hoursStaff?.id === member.id ? "bg-teal-50" : ""
                }`}
              >
                <td className="py-3 px-4 font-medium">{member.fullName}</td>
                <td className="py-3 px-4 text-sm text-gray-600">{member.phone}</td>
                <td className="py-3 px-4 text-sm">{jobEs(member.role)}</td>
                <td className="py-3 px-4 text-sm text-gray-600">{member.seesAll ? "Todo el equipo" : "Solo lo suyo"}</td>
                <td className="py-3 px-4">
                  <span className={`text-xs px-2 py-1 rounded-full font-medium ${
                    member.status === "Active"
                      ? "bg-green-100 text-green-700"
                      : "bg-gray-100 text-gray-500"
                  }`}>
                    {statusEs(member.status)}
                  </span>
                </td>
                {(canEdit || canDelete) && (
                <td className="py-3 px-4 space-x-2">
                  {canEdit && (
                  <button
                    onClick={() => openEdit(member)}
                    className="bg-blue-500 text-white px-3 py-1 rounded text-sm hover:bg-blue-600"
                  >
                    Editar
                  </button>
                  )}
                  {canEdit && (
                  <button
                    onClick={() =>
                      hoursStaff?.id === member.id
                        ? closeWorkingHours()
                        : openWorkingHours(member)
                    }
                    className={`px-3 py-1 rounded text-sm ${
                      hoursStaff?.id === member.id
                        ? "bg-teal-600 text-white hover:bg-teal-700"
                        : "bg-teal-500 text-white hover:bg-teal-600"
                    }`}
                  >
                    {hoursStaff?.id === member.id ? "Cerrar horario" : "Horario"}
                  </button>
                  )}
                  {canDelete && (
                  <button
                    onClick={() => handleDelete(member.id)}
                    className="bg-red-500 text-white px-3 py-1 rounded text-sm hover:bg-red-600"
                  >
                    Eliminar
                  </button>
                  )}
                </td>
                )}
              </tr>
            ))}
            {staff.length === 0 && (
              <tr>
                <td colSpan={6} className="py-8 text-center text-gray-400 text-sm">
                  Aún no hay profesionales. Pulsa «Añadir profesional» para empezar.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {/* ── Right: working hours panel ──────────────────────────── */}
      {hoursStaff && (
        <div className="w-[400px] flex-shrink-0">
          <div className="bg-white rounded shadow">

            {/* Panel header */}
            <div className="flex items-center justify-between px-5 py-4 border-b">
              <div>
                <h2 className="font-bold text-gray-800">Horario</h2>
                <p className="text-sm text-teal-600 font-medium">{hoursStaff.fullName}</p>
              </div>
              <button
                onClick={closeWorkingHours}
                className="text-gray-400 hover:text-gray-600 text-xl leading-none"
              >
                ×
              </button>
            </div>

            {/* Error banner */}
            {hoursError && (
              <div className="mx-5 mt-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {hoursError}
              </div>
            )}

            {/* Loading */}
            {hoursLoading && (
              <div className="px-5 py-8 text-center text-gray-400 text-sm">
                Cargando…
              </div>
            )}

            {/* Days grid */}
            {!hoursLoading && weeklyHours && (
              <div className="divide-y">
                {DAYS_OF_WEEK.map(day => {
                  const existing  = getRowForDay(day.value);
                  const isEditing = editingDay === day.value;
                  const hasHours  = !!existing;

                  return (
                    <div key={day.value} className="px-5 py-3">

                      {/* Day label + status */}
                      <div className="flex items-center justify-between mb-1">
                        <span className="text-sm font-semibold text-gray-700 w-24">
                          {day.label}
                        </span>

                        {!isEditing && (
                          <div className="flex items-center gap-2">
                            {hasHours ? (
                              <>
                                <span className="text-sm text-gray-600">
                                  {existing.startTime} – {existing.endTime}
                                </span>
                                <button
                                  onClick={() => startEditDay(day.value)}
                                  className="text-xs text-blue-500 hover:text-blue-700 underline"
                                >
                                  Editar
                                </button>
                                <button
                                  onClick={() => deleteDay(day.value)}
                                  className="text-xs text-red-400 hover:text-red-600 underline"
                                >
                                  Quitar
                                </button>
                              </>
                            ) : (
                              <>
                                <span className="text-xs text-gray-400 italic">No trabaja</span>
                                <button
                                  onClick={() => startEditDay(day.value)}
                                  className="text-xs text-teal-500 hover:text-teal-700 underline"
                                >
                                  + Añadir
                                </button>
                              </>
                            )}
                          </div>
                        )}
                      </div>

                      {/* Inline time editor */}
                      {isEditing && (
                        <div className="mt-2 bg-gray-50 rounded p-3 space-y-2">
                          <div className="flex gap-3 items-center">
                            <div className="flex-1">
                              <label className="block text-xs text-gray-500 mb-1">Inicio</label>
                              <input
                                type="time"
                                className="w-full border rounded px-2 py-1 text-sm"
                                value={dayStartTime}
                                onChange={e => setDayStartTime(e.target.value)}
                              />
                            </div>
                            <div className="flex-1">
                              <label className="block text-xs text-gray-500 mb-1">Fin</label>
                              <input
                                type="time"
                                className="w-full border rounded px-2 py-1 text-sm"
                                value={dayEndTime}
                                onChange={e => setDayEndTime(e.target.value)}
                              />
                            </div>
                          </div>
                          <div className="flex gap-2 justify-end pt-1">
                            <button
                              onClick={cancelEditDay}
                              className="text-xs px-3 py-1 rounded bg-gray-200 hover:bg-gray-300"
                            >
                              Cancelar
                            </button>
                            <button
                              onClick={() => saveDay(day.value)}
                              disabled={savingDay}
                              className="text-xs px-3 py-1 rounded bg-teal-600 text-white hover:bg-teal-700 disabled:opacity-50"
                            >
                              {savingDay ? "Guardando…" : "Guardar"}
                            </button>
                          </div>
                        </div>
                      )}
                    </div>
                  );
                })}
              </div>
            )}

            {/* Helper text at bottom */}
            {!hoursLoading && weeklyHours && (
              <div className="px-5 py-3 border-t bg-gray-50 rounded-b">
                <p className="text-xs text-gray-400">
                  Los días sin horario se tratan como no disponibles.
                  Las citas fuera de estas horas se rechazan.
                </p>
              </div>
            )}
          </div>
        </div>
      )}

      {/* ── Add / Edit staff modal ──────────────────────────────── */}
      {modalOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[420px] shadow-xl">
            <h2 className="text-xl font-bold mb-4">
              {editingId ? "Editar profesional" : "Añadir profesional"}
            </h2>

            {error && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {error}
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-3">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-sm font-medium mb-1">Nombre *</label>
                  <input
                    className="w-full border p-2 rounded"
                    value={form.firstName}
                    onChange={e => setForm({ ...form, firstName: e.target.value })}
                    required
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium mb-1">Apellidos *</label>
                  <input
                    className="w-full border p-2 rounded"
                    value={form.lastName}
                    onChange={e => setForm({ ...form, lastName: e.target.value })}
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Teléfono *</label>
                <input
                  className="w-full border p-2 rounded"
                  value={form.phone}
                  onChange={e => setForm({ ...form, phone: e.target.value })}
                  required
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Correo de acceso *</label>
                <input
                  type="email"
                  className="w-full border p-2 rounded"
                  value={form.email}
                  onChange={e => setForm({ ...form, email: e.target.value })}
                  required
                />
                <p className="text-xs text-gray-400 mt-1">
                  Con este correo se crea la cuenta. Entra con el rol Estilista.
                </p>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">Puesto *</label>
                <select
                  className="w-full border p-2 rounded"
                  value={form.role}
                  onChange={e => setForm({ ...form, role: e.target.value as SalonRole })}
                >
                  {SALON_ROLES.map(r => <option key={r} value={r}>{jobEs(r)}</option>)}
                </select>
                <p className="text-xs text-gray-400 mt-1">
                  El puesto es el trabajo en el salón. La cuenta siempre es Estilista.
                </p>
              </div>

              <fieldset>
                <legend className="block text-sm font-medium mb-1">Qué puede ver</legend>
                <label className="flex items-center gap-2 text-sm text-gray-700 mb-1">
                  <input
                    type="radio"
                    name="seesAll"
                    checked={!form.seesAll}
                    onChange={() => setForm({ ...form, seesAll: false })}
                  />
                  Solo sus citas y su agenda
                </label>
                <label className="flex items-center gap-2 text-sm text-gray-700">
                  <input
                    type="radio"
                    name="seesAll"
                    checked={form.seesAll}
                    onChange={() => setForm({ ...form, seesAll: true })}
                  />
                  Las citas de todo el equipo
                </label>
              </fieldset>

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
                  {editingId ? "Actualizar" : "Añadir profesional"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {passwordShown && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[420px] shadow-xl">
            <h2 className="text-xl font-bold mb-2">Cuenta de estilista</h2>
            <p className="text-sm text-gray-600 mb-3">
              Esta contraseña se muestra una sola vez. Al entrar tendrá que cambiarla.
            </p>
            <p className="font-mono text-sm bg-gray-100 rounded px-3 py-2">{passwordShown}</p>
            <div className="flex justify-end pt-4">
              <button
                type="button"
                onClick={() => setPasswordShown(null)}
                className="px-4 py-2 rounded bg-gray-900 text-white text-sm"
              >
                Entendido
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
