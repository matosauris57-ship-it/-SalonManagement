// Full CRUD + search + profile view
// - List all customers with search by name or phone
// - Add / Edit / Delete (soft delete)
// - Click a customer → slide-in profile panel showing
//   total visits, total spent, days since last visit, recent bookings
import { useEffect, useState, useCallback, useRef } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

// ── Types ──────────────────────────────────────────────────────────

interface Customer {
  id: number;
  firstName: string;
  lastName: string;
  fullName: string;
  phone: string;
  email: string | null;
  dateOfBirth: string | null;
  notes: string | null;
  lastVisitAt: string | null;
  isDeleted: boolean;
}

interface BookingHistory {
  bookingId: number;
  bookingDate: string;
  startTime: string;
  serviceId: number;
  staffId: number;
  totalPrice: number;
  status: string;
  serviceName?: string;
  staffName?: string;
  notes?: string | null;
}

interface CustomerPhoto {
  id: number;
  customerId: number;
  caption: string;
  takenOn: string;
  createdAt: string;
}

interface CustomerProfile {
  customer: Customer;
  totalVisits: number;
  totalSpent: number;
  lastVisitAt: string | null;
  daysSinceLastVisit: number | null;
  recentBookings: BookingHistory[];
  workHistory?: BookingHistory[];
  loyaltyStars: number;
  giftReady: boolean;
}

// ── Helpers ────────────────────────────────────────────────────────

function formatDate(iso: string | null): string {
  if (!iso) return "—";
  return new Date(iso).toLocaleDateString("es-ES", {
    day: "numeric", month: "short", year: "numeric",
  });
}

function formatDay(iso: string | null): string {
  if (!iso) return "—";
  const [year, month, day] = iso.slice(0, 10).split("-").map(Number);
  if (!year || !month || !day) return formatDate(iso);
  return new Date(year, month - 1, day).toLocaleDateString("es-ES", {
    day: "numeric", month: "short", year: "numeric",
  });
}

function formatCurrency(amount: number): string {
  return `R ${amount.toFixed(2)}`;
}

const STATUS_CLASS: Record<string, string> = {
  Pending:   "bg-yellow-100 text-yellow-700",
  Confirmed: "bg-blue-100 text-blue-700",
  Completed: "bg-green-100 text-green-700",
  Cancelled: "bg-red-100 text-red-700",
};

// ── Main component ─────────────────────────────────────────────────

export default function Customers() {
  const canCreate = can("clientes.crear");
  const canEdit = can("clientes.editar");
  const canDelete = can("clientes.eliminar");
  const canRedeem = can("fidelidad.canjear");
  const canAct = canCreate || canEdit || canDelete;

  // List state
  const [customers,       setCustomers]       = useState<Customer[]>([]);
  const [loading,         setLoading]         = useState(true);
  const [searchQuery,     setSearchQuery]     = useState("");
  const [searchResults,   setSearchResults]   = useState<Customer[] | null>(null);
  const [searching,       setSearching]       = useState(false);

  // Profile panel
  const [selectedId,      setSelectedId]      = useState<number | null>(null);
  const [profile,         setProfile]         = useState<CustomerProfile | null>(null);
  const [profileLoading,  setProfileLoading]  = useState(false);
  const [redeeming,       setRedeeming]       = useState(false);
  const [redeemError,     setRedeemError]     = useState<string | null>(null);

  // Add/Edit modal
  const [modalOpen,       setModalOpen]       = useState(false);
  const [editingId,       setEditingId]       = useState<number | null>(null);
  const [modalError,      setModalError]      = useState<string | null>(null);

  // Notes editing (inside profile panel)
  const [editingNotes,    setEditingNotes]    = useState(false);
  const [notesValue,      setNotesValue]      = useState("");
  const [notesSaving,     setNotesSaving]     = useState(false);

  const [photos, setPhotos] = useState<CustomerPhoto[]>([]);
  const [photoUrls, setPhotoUrls] = useState<Record<number, string>>({});
  const [photosLoading, setPhotosLoading] = useState(false);
  const [photoCaption, setPhotoCaption] = useState("");
  const [photoDate, setPhotoDate] = useState(() => new Date().toISOString().slice(0, 10));
  const [photoFile, setPhotoFile] = useState<File | null>(null);
  const [photoError, setPhotoError] = useState<string | null>(null);
  const [photoSaving, setPhotoSaving] = useState(false);
  const [viewer, setViewer] = useState<CustomerPhoto | null>(null);
  const photoUrlsRef = useRef<string[]>([]);

  const [form, setForm] = useState({
    firstName:   "",
    lastName:    "",
    phone:       "",
    email:       "",
    dateOfBirth: "",
    notes:       "",
  });

  // ── Data fetching ────────────────────────────────────────────────

  const fetchCustomers = useCallback(async () => {
    setLoading(true);
    try {
      const res = await api.get<Customer[]>("/customers");
      setCustomers(res.data);
    } finally {
      setLoading(false);
    }
  }, []);

  useEffect(() => { fetchCustomers(); }, [fetchCustomers]);

  // Search — fires when query >= 2 chars, clears when empty
  useEffect(() => {
    if (searchQuery.length === 0) {
      setSearchResults(null);
      return;
    }
    if (searchQuery.length < 2) return;

    const timer = setTimeout(async () => {
      setSearching(true);
      try {
        const res = await api.get<Customer[]>("/customers/search", {
          params: { q: searchQuery },
        });
        setSearchResults(res.data);
      } finally {
        setSearching(false);
      }
    }, 300); // debounce 300ms

    return () => clearTimeout(timer);
  }, [searchQuery]);

  const revokePhotoUrls = useCallback(() => {
    photoUrlsRef.current.forEach(url => URL.revokeObjectURL(url));
    photoUrlsRef.current = [];
  }, []);

  const loadPhotos = useCallback(async (customerId: number) => {
    setPhotosLoading(true);
    setPhotoError(null);
    try {
      const res = await api.get<CustomerPhoto[]>(`/customers/${customerId}/photos`);
      revokePhotoUrls();
      const next: Record<number, string> = {};
      await Promise.all(res.data.map(async photo => {
        const file = await api.get(`/customers/${customerId}/photos/${photo.id}/file`, { responseType: "blob" });
        const url = URL.createObjectURL(file.data);
        photoUrlsRef.current.push(url);
        next[photo.id] = url;
      }));
      setPhotos(res.data);
      setPhotoUrls(next);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setPhotoError(e?.response?.data?.error ?? "No se pudo cargar la galería.");
      setPhotos([]);
      setPhotoUrls({});
    } finally {
      setPhotosLoading(false);
    }
  }, [revokePhotoUrls]);

  useEffect(() => () => revokePhotoUrls(), [revokePhotoUrls]);

  // Load profile when a customer row is clicked
  useEffect(() => {
    if (!selectedId) {
      setProfile(null);
      setPhotos([]);
      setViewer(null);
      revokePhotoUrls();
      setPhotoUrls({});
      return;
    }

    setProfileLoading(true);
    setEditingNotes(false);
    setRedeemError(null);
    setViewer(null);
    api.get<CustomerProfile>(`/customers/${selectedId}/profile`)
      .then(res => setProfile(res.data))
      .finally(() => setProfileLoading(false));
    loadPhotos(selectedId);
  }, [selectedId, loadPhotos, revokePhotoUrls]);

  const handleRedeem = async () => {
    if (!selectedId) return;
    setRedeeming(true);
    setRedeemError(null);
    try {
      await api.post(`/loyalty/${selectedId}/redeem`);
      const res = await api.get<CustomerProfile>(`/customers/${selectedId}/profile`);
      setProfile(res.data);
    } catch (error: unknown) {
      const data = (error as { response?: { data?: { error?: string } } }).response?.data;
      setRedeemError(data?.error ?? "No se pudo canjear el lavado.");
    } finally {
      setRedeeming(false);
    }
  };

  const handleAddPhoto = async (e: React.FormEvent) => {
    e.preventDefault();
    if (!selectedId || !photoFile) {
      setPhotoError("Adjunta una imagen.");
      return;
    }
    if (!photoCaption.trim()) {
      setPhotoError("Indica de qué es la imagen.");
      return;
    }

    setPhotoSaving(true);
    setPhotoError(null);
    const body = new FormData();
    body.append("caption", photoCaption.trim());
    body.append("takenOn", photoDate);
    body.append("file", photoFile);
    try {
      await api.post(`/customers/${selectedId}/photos`, body);
      setPhotoCaption("");
      setPhotoFile(null);
      setPhotoDate(new Date().toISOString().slice(0, 10));
      const input = document.getElementById("customer-photo-file") as HTMLInputElement | null;
      if (input) input.value = "";
      await loadPhotos(selectedId);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setPhotoError(e?.response?.data?.error ?? "No se pudo guardar la imagen.");
    } finally {
      setPhotoSaving(false);
    }
  };

  const handleDeletePhoto = async (photoId: number) => {
    if (!selectedId) return;
    if (!confirm("¿Quitar esta imagen del historial?")) return;
    try {
      await api.delete(`/customers/${selectedId}/photos/${photoId}`);
      if (viewer?.id === photoId) setViewer(null);
      await loadPhotos(selectedId);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setPhotoError(e?.response?.data?.error ?? "No se pudo quitar la imagen.");
    }
  };

  // ── CRUD handlers ────────────────────────────────────────────────

  const openAdd = () => {
    setEditingId(null);
    setModalError(null);
    setForm({ firstName: "", lastName: "", phone: "", email: "", dateOfBirth: "", notes: "" });
    setModalOpen(true);
  };

  const openEdit = (c: Customer) => {
    setEditingId(c.id);
    setModalError(null);
    setForm({
      firstName:   c.firstName,
      lastName:    c.lastName,
      phone:       c.phone,
      email:       c.email ?? "",
      dateOfBirth: c.dateOfBirth ? c.dateOfBirth.substring(0, 10) : "",
      notes:       c.notes ?? "",
    });
    setModalOpen(true);
  };

  const handleDelete = async (id: number) => {
    if (!confirm("¿Eliminar este cliente? Se conserva el historial de citas.")) return;
    try {
      await api.delete(`/customers/${id}`);
      if (selectedId === id) setSelectedId(null);
      fetchCustomers();
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      alert(e?.response?.data?.error ?? "No se pudo eliminar");
    }
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setModalError(null);

    const payload = {
      firstName:   form.firstName,
      lastName:    form.lastName,
      phone:       form.phone,
      email:       form.email || undefined,
      dateOfBirth: form.dateOfBirth || undefined,
      notes:       form.notes || undefined,
    };

    try {
      if (editingId) {
        await api.put(`/customers/${editingId}`, payload);
        // Refresh profile if this customer is open
        if (selectedId === editingId) setSelectedId(editingId);
      } else {
        await api.post("/customers", payload);
      }
      setModalOpen(false);
      fetchCustomers();
      setSearchQuery("");
      setSearchResults(null);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setModalError(e?.response?.data?.error ?? "No se pudo guardar");
    }
  };

  const handleSaveNotes = async () => {
    if (!selectedId) return;
    setNotesSaving(true);
    try {
      await api.patch(`/customers/${selectedId}/notes`, { notes: notesValue || null });
      // Refresh profile
      const res = await api.get<CustomerProfile>(`/customers/${selectedId}/profile`);
      setProfile(res.data);
      setEditingNotes(false);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      alert(e?.response?.data?.error ?? "No se pudieron guardar las notas");
    } finally {
      setNotesSaving(false);
    }
  };

  // ── Display list (search results or full list) ───────────────────

  const displayList = searchResults ?? customers;

  // ── Render ───────────────────────────────────────────────────────

  if (loading) return <div className="p-6 text-gray-500">Cargando clientes…</div>;

  return (
    <div className="flex flex-col lg:flex-row lg:h-[calc(100vh-7.5rem)] lg:overflow-hidden">

      {/* ── Left panel — list ───────────────────────────────────── */}
      <div className={`flex flex-col min-w-0 lg:min-h-0 lg:overflow-hidden ${selectedId ? "lg:w-[380px] lg:shrink-0" : "w-full"}`}>

        {/* Header */}
        <div className="flex items-center justify-between p-6 pb-4">
          <h1 className="text-2xl font-bold">Clientes</h1>
          {canCreate && (
            <button
              onClick={openAdd}
              className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700 text-sm"
            >
              Añadir cliente
            </button>
          )}
        </div>

        {/* Search bar */}
        <div className="px-6 pb-4">
          <div className="relative">
            <input
              type="text"
              className="w-full border p-2 pl-9 rounded text-sm"
              placeholder="Buscar por nombre o teléfono…"
              value={searchQuery}
              onChange={e => setSearchQuery(e.target.value)}
            />
            <span className="absolute left-3 top-2.5 text-gray-400 text-sm">🔍</span>
            {searching && (
              <span className="absolute right-3 top-2.5 text-gray-400 text-xs">Buscando…</span>
            )}
          </div>
          {searchResults !== null && (
            <p className="text-xs text-gray-400 mt-1">
              {searchResults.length} {searchResults.length === 1 ? "resultado" : "resultados"} para «{searchQuery}»
              <button
                className="ml-2 text-blue-500 hover:underline"
                onClick={() => { setSearchQuery(""); setSearchResults(null); }}
              >
                Limpiar
              </button>
            </p>
          )}
        </div>

        {/* Table */}
        <div className="flex-1 overflow-y-auto px-6 pb-6">
          <table className="w-full bg-white rounded shadow text-sm">
            <thead>
              <tr className="bg-gray-100 border-b text-left">
                <th className="py-3 px-4">Nombre</th>
                <th className="py-3 px-4">Teléfono</th>
                <th className="py-3 px-4">Email</th>
                <th className="py-3 px-4">Última visita</th>
                {canAct && (
                  <th className="py-3 px-4">Acciones</th>
                )}
              </tr>
            </thead>
            <tbody>
              {displayList.map(c => (
                <tr
                  key={c.id}
                  className={`border-b cursor-pointer transition-colors ${
                    selectedId === c.id
                      ? "bg-blue-50"
                      : "hover:bg-gray-50"
                  }`}
                  onClick={() => setSelectedId(c.id === selectedId ? null : c.id)}
                >
                  <td className="py-3 px-4 font-medium">{c.fullName}</td>
                  <td className="py-3 px-4 text-gray-600">{c.phone}</td>
                  <td className="py-3 px-4 text-gray-500">{c.email ?? "—"}</td>
                  <td className="py-3 px-4 text-gray-500">{formatDate(c.lastVisitAt)}</td>
                  {canAct && (
                    <td className="py-3 px-4" onClick={e => e.stopPropagation()}>
                      <div className="flex gap-1">
                        {canEdit && (
                        <button
                          onClick={() => openEdit(c)}
                          className="bg-blue-500 text-white px-2 py-1 rounded text-xs hover:bg-blue-600"
                        >
                          Editar
                        </button>
                        )}
                        {canDelete && (
                          <button
                            onClick={() => handleDelete(c.id)}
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
              {displayList.length === 0 && (
                <tr>
                  <td colSpan={5} className="py-8 text-center text-gray-400">
                    {searchResults !== null
                      ? `Ningún cliente coincide con «${searchQuery}»`
                      : "Aún no hay clientes. Pulsa «Añadir cliente» para empezar."}
                  </td>
                </tr>
              )}
            </tbody>
          </table>
        </div>
      </div>

      {/* ── Right panel — profile ───────────────────────────────── */}
      {selectedId && (
        <div
          className="flex-1 min-w-0 min-h-0 overflow-y-auto flex flex-col lg:border-l"
          style={{ background: "var(--surface)", borderColor: "var(--line)" }}
        >

          {/* Close button */}
          <div className="flex items-center justify-between px-6 py-4 border-b" style={{ borderColor: "var(--line)" }}>
            <div>
              <h2 className="text-lg font-bold m-0">Historial</h2>
              {profile && (
                <p className="text-sm m-0" style={{ color: "var(--muted)" }}>{profile.customer.fullName}</p>
              )}
            </div>
            <button
              onClick={() => setSelectedId(null)}
              className="text-xl leading-none"
              style={{ color: "var(--muted)" }}
              aria-label="Cerrar historial"
            >
              ✕
            </button>
          </div>

          {profileLoading ? (
            <div className="p-6 text-gray-400">Cargando ficha…</div>
          ) : profile ? (
            <div className="p-6 space-y-6">

              {/* Personal details */}
              <div>
                <h3 className="text-xs font-semibold text-gray-400 uppercase tracking-wider mb-3">
                  Datos personales
                </h3>
                <div className="space-y-2 text-sm">
                  <Row label="Nombre"       value={profile.customer.fullName} />
                  <Row label="Teléfono"     value={profile.customer.phone} />
                  <Row label="Email"        value={profile.customer.email ?? "No indicado"} />
                  <Row label="Nacimiento"
                       value={formatDate(profile.customer.dateOfBirth)} />
                </div>
              </div>

              {/* Work history */}
              <div>
                <h3 className="text-xs font-semibold uppercase tracking-wider mb-3" style={{ color: "var(--muted)" }}>
                  Lo realizado
                </h3>
                {(profile.workHistory ?? profile.recentBookings).length === 0 ? (
                  <p className="text-sm italic" style={{ color: "var(--muted)" }}>Aún no se le ha realizado ningún servicio.</p>
                ) : (
                  <div className="space-y-2">
                    {(profile.workHistory ?? profile.recentBookings).map(b => (
                      <div
                        key={b.bookingId}
                        className="rounded-2xl px-3 py-2 text-sm"
                        style={{ background: "var(--surface-2)", border: "1px solid var(--line)" }}
                      >
                        <div className="flex items-start justify-between gap-3">
                          <div>
                            <p className="font-medium m-0" style={{ color: "var(--ink)" }}>{b.serviceName || "Servicio"}</p>
                            <p className="text-xs m-0 mt-0.5" style={{ color: "var(--muted)" }}>
                              {formatDay(b.bookingDate)}
                              <span className="ml-2">{b.startTime.substring(0, 5)}</span>
                              {b.staffName ? <span className="ml-2">· {b.staffName}</span> : null}
                            </p>
                            {b.notes ? (
                              <p className="text-xs m-0 mt-1" style={{ color: "var(--text)" }}>{b.notes}</p>
                            ) : null}
                          </div>
                          <div className="flex items-center gap-2 shrink-0">
                            <span style={{ color: "var(--text)" }}>{formatCurrency(b.totalPrice)}</span>
                            <span className={`text-xs px-2 py-0.5 rounded-full font-medium ${
                              STATUS_CLASS[b.status] ?? "bg-gray-100 text-gray-500"
                            }`}>
                              {statusEs(b.status)}
                            </span>
                          </div>
                        </div>
                      </div>
                    ))}
                  </div>
                )}
              </div>

              {/* Photo gallery */}
              <div>
                <h3 className="text-xs font-semibold uppercase tracking-wider mb-3" style={{ color: "var(--muted)" }}>
                  Galería
                </h3>

                {canEdit && (
                  <form onSubmit={handleAddPhoto} className="space-y-2 mb-4 p-3 rounded-2xl" style={{ border: "1px solid var(--line)", background: "var(--surface-2)" }}>
                    <label className="block text-xs font-medium" style={{ color: "var(--text)" }}>Imagen</label>
                    <input
                      id="customer-photo-file"
                      type="file"
                      accept="image/jpeg,image/png,image/webp,image/gif"
                      className="block w-full text-sm"
                      onChange={e => setPhotoFile(e.target.files?.[0] ?? null)}
                    />
                    <label className="block text-xs font-medium" style={{ color: "var(--text)" }}>De qué es</label>
                    <input
                      className="w-full p-2 rounded text-sm"
                      style={{ border: "1px solid var(--line)", background: "var(--surface)", color: "var(--ink)" }}
                      value={photoCaption}
                      onChange={e => setPhotoCaption(e.target.value)}
                      placeholder="Ej. Color cobrizo, antes del corte, uñas gel…"
                      maxLength={200}
                    />
                    <label className="block text-xs font-medium" style={{ color: "var(--text)" }}>Fecha</label>
                    <input
                      type="date"
                      className="w-full p-2 rounded text-sm"
                      style={{ border: "1px solid var(--line)", background: "var(--surface)", color: "var(--ink)" }}
                      value={photoDate}
                      onChange={e => setPhotoDate(e.target.value)}
                      required
                    />
                    {photoError && (
                      <p className="text-xs m-0" style={{ color: "var(--bad)" }}>{photoError}</p>
                    )}
                    <button
                      type="submit"
                      disabled={photoSaving}
                      className="salon-btn salon-btn-pri"
                    >
                      {photoSaving ? "Guardando…" : "Adjuntar imagen"}
                    </button>
                  </form>
                )}

                {!canEdit && photoError && (
                  <p className="text-xs mb-2" style={{ color: "var(--bad)" }}>{photoError}</p>
                )}

                {photosLoading ? (
                  <p className="text-sm" style={{ color: "var(--muted)" }}>Cargando galería…</p>
                ) : photos.length === 0 ? (
                  <p className="text-sm italic" style={{ color: "var(--muted)" }}>Aún no hay imágenes de este cliente.</p>
                ) : (
                  <div className="grid grid-cols-2 xl:grid-cols-3 gap-4">
                    {photos.map(photo => (
                      <figure key={photo.id} className="m-0">
                        <button
                          type="button"
                          className="block w-full overflow-hidden"
                          style={{ borderRadius: 16, border: "1px solid var(--line)", background: "var(--surface-2)" }}
                          onClick={() => setViewer(photo)}
                        >
                          {photoUrls[photo.id] ? (
                            <img
                              src={photoUrls[photo.id]}
                              alt={photo.caption}
                              className="aspect-square w-full object-cover"
                            />
                          ) : (
                            <div className="aspect-square w-full" />
                          )}
                        </button>
                        <figcaption className="pt-2 text-center">
                          <p className="text-sm font-medium leading-snug m-0" style={{ color: "var(--ink)" }}>{photo.caption}</p>
                          <time className="block text-xs mt-1" style={{ color: "var(--muted)" }} dateTime={photo.takenOn.slice(0, 10)}>
                            {formatDay(photo.takenOn)}
                          </time>
                        </figcaption>
                        {canEdit && (
                          <button
                            type="button"
                            onClick={() => handleDeletePhoto(photo.id)}
                            className="mt-1 text-xs hover:underline"
                            style={{ color: "var(--bad)" }}
                          >
                            Quitar
                          </button>
                        )}
                      </figure>
                    ))}
                  </div>
                )}
              </div>

              {/* Stats */}
              <div>
                <h3 className="text-xs font-semibold uppercase tracking-wider mb-3" style={{ color: "var(--muted)" }}>
                  Resumen de visitas
                </h3>
                <div className="grid grid-cols-3 gap-3">
                  <StatBox
                    label="Visitas"
                    value={profile.totalVisits}
                    color="bg-blue-50 text-blue-700"
                  />
                  <StatBox
                    label="Gastado"
                    value={formatCurrency(profile.totalSpent)}
                    color="bg-green-50 text-green-700"
                  />
                  <StatBox
                    label="Días desde la visita"
                    value={profile.daysSinceLastVisit ?? "Nunca"}
                    color={
                      profile.daysSinceLastVisit === null
                        ? "bg-gray-50 text-gray-500"
                        : profile.daysSinceLastVisit > 90
                        ? "bg-red-50 text-red-600"
                        : "bg-amber-50 text-amber-700"
                    }
                  />
                </div>
                {profile.daysSinceLastVisit !== null &&
                 profile.daysSinceLastVisit > 90 && (
                  <p className="mt-2 text-xs text-red-500 font-medium">
                    Cliente inactivo: la última visita fue hace más de 90 días
                  </p>
                )}
                <div className="mt-4 flex flex-wrap items-center gap-3">
                  <p className="text-sm m-0" style={{ color: "var(--ink)" }}>
                    Estrellitas: <strong>{(profile.loyaltyStars ?? 0).toLocaleString("es-ES")}</strong> / 10
                    {profile.giftReady ? " · lavado listo" : ""}
                  </p>
                  {profile.giftReady && canRedeem && (
                    <button
                      type="button"
                      disabled={redeeming}
                      onClick={() => void handleRedeem()}
                      className="rounded-full px-4 py-2 text-sm font-medium text-white disabled:opacity-60"
                      style={{ background: "var(--accent, #6b4f3a)" }}
                    >
                      {redeeming ? "Canjeando…" : "Canjear lavado"}
                    </button>
                  )}
                </div>
                {redeemError && (
                  <p className="mt-2 text-xs m-0" style={{ color: "var(--bad)" }}>{redeemError}</p>
                )}
              </div>

              {/* Notes */}
              <div>
                <div className="flex items-center justify-between mb-2">
                <h3 className="text-xs font-semibold uppercase tracking-wider" style={{ color: "var(--muted)" }}>
                  Notas, alergias y fórmulas
                </h3>
                  {!editingNotes && canEdit && (
                    <button
                      onClick={() => {
                        setNotesValue(profile.customer.notes ?? "");
                        setEditingNotes(true);
                      }}
                      className="text-xs text-blue-500 hover:underline"
                    >
                      Editar
                    </button>
                  )}
                </div>

                {editingNotes ? (
                  <div className="space-y-2">
                    <textarea
                      className="w-full border p-2 rounded text-sm"
                      rows={4}
                      value={notesValue}
                      onChange={e => setNotesValue(e.target.value)}
                      placeholder="Alergias, fórmulas de color, preferencias…"
                    />
                    <div className="flex gap-2">
                      <button
                        onClick={handleSaveNotes}
                        disabled={notesSaving}
                        className="bg-green-600 text-white px-3 py-1.5 rounded text-xs hover:bg-green-700 disabled:opacity-60"
                      >
                        {notesSaving ? "Guardando…" : "Guardar notas"}
                      </button>
                      <button
                        onClick={() => setEditingNotes(false)}
                        className="bg-gray-200 px-3 py-1.5 rounded text-xs hover:bg-gray-300"
                      >
                        Cancelar
                      </button>
                    </div>
                  </div>
                ) : (
                  <p className={`text-sm p-3 rounded ${
                    profile.customer.notes
                      ? "bg-amber-50 text-gray-700 border border-amber-200"
                      : "text-gray-400 italic"
                  }`}>
                    {profile.customer.notes ?? "Sin notas."}
                  </p>
                )}
              </div>

            </div>
          ) : null}
        </div>
      )}

      {viewer && photoUrls[viewer.id] && (
        <div
          className="fixed inset-0 bg-black/70 flex items-center justify-center z-50 p-6"
          onClick={() => setViewer(null)}
        >
          <figure className="m-0 max-w-3xl w-full" onClick={e => e.stopPropagation()}>
            <img
              src={photoUrls[viewer.id]}
              alt={viewer.caption}
              className="max-h-[70vh] w-full object-contain rounded-xl bg-black"
            />
            <figcaption className="text-center text-white mt-3">
              <p className="text-base font-medium">{viewer.caption}</p>
              <p className="text-sm text-white/80 mt-1">{formatDay(viewer.takenOn)}</p>
            </figcaption>
            <button
              type="button"
              onClick={() => setViewer(null)}
              className="mt-3 mx-auto block text-sm text-white/80 hover:text-white"
            >
              Cerrar
            </button>
          </figure>
        </div>
      )}

      {/* ── Add/Edit Modal ──────────────────────────────────────── */}
      {modalOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[460px] shadow-xl max-h-[90vh] overflow-y-auto">
            <h2 className="text-xl font-bold mb-4">
              {editingId ? "Editar cliente" : "Añadir cliente"}
            </h2>

            {modalError && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {modalError}
              </div>
            )}

            <form onSubmit={handleSubmit} className="space-y-3">
              <div className="grid grid-cols-2 gap-3">
                <div>
                  <label className="block text-sm font-medium mb-1">Nombre *</label>
                  <input
                    className="w-full border p-2 rounded text-sm"
                    value={form.firstName}
                    onChange={e => setForm({ ...form, firstName: e.target.value })}
                    required
                  />
                </div>
                <div>
                  <label className="block text-sm font-medium mb-1">Apellidos *</label>
                  <input
                    className="w-full border p-2 rounded text-sm"
                    value={form.lastName}
                    onChange={e => setForm({ ...form, lastName: e.target.value })}
                    required
                  />
                </div>
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">
                  Teléfono * <span className="font-normal text-gray-400">(búsqueda principal)</span>
                </label>
                <input
                  className="w-full border p-2 rounded text-sm"
                  value={form.phone}
                  onChange={e => setForm({ ...form, phone: e.target.value })}
                  placeholder="e.g. 0821234567"
                  required
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">
                  Email <span className="font-normal text-gray-400">(opcional)</span>
                </label>
                <input
                  type="email"
                  className="w-full border p-2 rounded text-sm"
                  value={form.email}
                  onChange={e => setForm({ ...form, email: e.target.value })}
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">
                  Fecha de nacimiento <span className="font-normal text-gray-400">(opcional)</span>
                </label>
                <input
                  type="date"
                  className="w-full border p-2 rounded text-sm"
                  value={form.dateOfBirth}
                  onChange={e => setForm({ ...form, dateOfBirth: e.target.value })}
                />
              </div>

              <div>
                <label className="block text-sm font-medium mb-1">
                  Notas y alergias <span className="font-normal text-gray-400">(opcional)</span>
                </label>
                <textarea
                  className="w-full border p-2 rounded text-sm"
                  rows={3}
                  value={form.notes}
                  placeholder="Alergias, fórmulas de color, preferencias…"
                  onChange={e => setForm({ ...form, notes: e.target.value })}
                />
              </div>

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
                  {editingId ? "Actualizar" : "Añadir cliente"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}
    </div>
  );
}

// ── Small reusable components ──────────────────────────────────────

function Row({ label, value }: { label: string; value: string }) {
  return (
    <div className="flex justify-between">
      <span className="text-gray-500">{label}</span>
      <span className="text-gray-800 font-medium">{value}</span>
    </div>
  );
}

function StatBox({
  label, value, color,
}: {
  label: string;
  value: string | number;
  color: string;
}) {
  return (
    <div className={`${color} rounded-lg p-3 text-center`}>
      <p className="text-xs opacity-70 mb-1">{label}</p>
      <p className="text-lg font-bold">{value}</p>
    </div>
  );
}
