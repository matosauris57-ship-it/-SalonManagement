import { useEffect, useMemo, useState } from "react";
import { Link } from "react-router-dom";
import toast from "react-hot-toast";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

// ── Types ──────────────────────────────────────────────────────────
interface Booking {
  id: number;
  staffId: number;
  serviceId: number;
  customerId: number;
  bookingDate: string;  // "2025-03-15T00:00:00Z"
  startTime: string;    // "09:30:00"
  endTime: string;      // "10:15:00"
  totalPrice: number;
  status: string;
  notes: string | null;
  warning?: string | null;
}
interface StaffMember { id: number; fullName: string; status?: string; }
interface Service     { id: number; name: string; durationMinutes?: number; status?: string; }
interface Customer    { id: number; fullName: string; phone: string; }

// ── Constants ──────────────────────────────────────────────────────
const STATUS_COLORS: Record<string, { bg: string; text: string; dot: string }> = {
  Pending:   { bg: "bg-amber-100",  text: "text-amber-800",  dot: "bg-amber-400"  },
  Confirmed: { bg: "bg-blue-100",   text: "text-blue-800",   dot: "bg-blue-500"   },
  Completed: { bg: "bg-green-100",  text: "text-green-800",  dot: "bg-green-500"  },
  Cancelled: { bg: "bg-red-100",    text: "text-red-700",    dot: "bg-red-400"    },
};

const STATUS_BLOCK: Record<string, string> = {
  Pending:   "bg-amber-400  text-white",
  Confirmed: "bg-blue-500   text-white",
  Completed: "bg-green-500  text-white",
  Cancelled: "bg-red-400    text-white",
};

const SLOT_HEIGHT  = 48;  // px per 30-min slot
const SLOT_MINUTES = 30;
const DAY_START    = 8;   // 08:00
const DAY_END      = 19;  // 19:00

// ── Helpers ────────────────────────────────────────────────────────
function toMinutes(time: string) {
  const [h, m] = time.split(":").map(Number);
  return h * 60 + m;
}

function formatTime(time: string) {
  return time.substring(0, 5);
}

function placeOverlapping(bookings: Booking[]) {
  const sorted = [...bookings].sort(
    (a, b) => toMinutes(a.startTime) - toMinutes(b.startTime) || a.id - b.id
  );
  const placed: { booking: Booking; col: number; cols: number }[] = [];
  let cluster: { booking: Booking; col: number }[] = [];
  let clusterEnd = -1;
  const columnEnds: number[] = [];

  const flush = () => {
    const cols = cluster.reduce((max, item) => Math.max(max, item.col + 1), 1);
    for (const item of cluster) placed.push({ booking: item.booking, col: item.col, cols });
    cluster = [];
    clusterEnd = -1;
    columnEnds.length = 0;
  };

  for (const booking of sorted) {
    const start = toMinutes(booking.startTime);
    const end = toMinutes(booking.endTime);
    if (cluster.length > 0 && start >= clusterEnd) flush();

    let col = columnEnds.findIndex(columnEnd => columnEnd <= start);
    if (col < 0) {
      col = columnEnds.length;
      columnEnds.push(end);
    } else {
      columnEnds[col] = end;
    }
    cluster.push({ booking, col });
    clusterEnd = Math.max(clusterEnd, end);
  }
  if (cluster.length > 0) flush();
  return placed;
}

function dateKey(d: Date) {
  const y = d.getFullYear();
  const m = String(d.getMonth() + 1).padStart(2, "0");
  const day = String(d.getDate()).padStart(2, "0");
  return `${y}-${m}-${day}`;
}

function parseLocalDate(key: string) {
  const [y, m, d] = key.split("-").map(Number);
  return new Date(y, (m || 1) - 1, d || 1);
}

function todayIsoDate() {
  return dateKey(new Date());
}

function toHhMm(value: string | undefined | null): string {
  if (!value) return "09:00";
  const match = String(value).match(/(\d{1,2}):(\d{2})/);
  if (!match) return "09:00";
  return `${match[1].padStart(2, "0")}:${match[2]}`;
}

function toMinutesClock(value: string) {
  const [h, m] = toHhMm(value).split(":").map(Number);
  return h * 60 + m;
}

function extractError(err: unknown): string {
  const data = (err as { response?: { data?: { error?: string; title?: string; errors?: Record<string, string[]> } } }).response?.data;
  if (data?.error) return data.error;
  if (data?.errors) {
    return Object.values(data.errors).flat().join(" ") || "Revisa los datos de la cita.";
  }
  if (data?.title) return data.title;
  return "No se pudo guardar la cita. Inténtalo de nuevo.";
}

function fromMinutes(total: number) {
  const h = Math.floor(total / 60);
  const m = total % 60;
  return `${String(h).padStart(2, "0")}:${String(m).padStart(2, "0")}`;
}

function blocksTime(booking: Booking, start: number, end: number) {
  if (booking.status === "Cancelled") return false;
  const bookingStart = toMinutes(booking.startTime);
  const bookingEnd = toMinutes(booking.endTime);
  return bookingStart < end && bookingEnd > start;
}

function freeRanges(dayBooks: Booking[]) {
  const busy = dayBooks
    .filter(b => b.status !== "Cancelled")
    .map(b => [toMinutes(b.startTime), toMinutes(b.endTime)] as const)
    .sort((a, b) => a[0] - b[0]);
  const ranges: { start: string; end: string }[] = [];
  let cursor = DAY_START * 60;
  const close = DAY_END * 60;
  for (const [start, end] of busy) {
    const from = Math.max(start, cursor);
    const to = Math.min(end, close);
    if (from > cursor) ranges.push({ start: fromMinutes(cursor), end: fromMinutes(from) });
    cursor = Math.max(cursor, to);
  }
  if (cursor < close) ranges.push({ start: fromMinutes(cursor), end: fromMinutes(close) });
  return ranges;
}

function generateTimeSlots() {
  const slots: string[] = [];
  for (let h = DAY_START; h < DAY_END; h++) {
    slots.push(`${String(h).padStart(2, "0")}:00`);
    slots.push(`${String(h).padStart(2, "0")}:30`);
  }
  return slots;
}

const TIME_SLOTS = generateTimeSlots();

// Returns the Monday of the week containing `date`
function weekStart(date: Date) {
  const d = new Date(date);
  const day = d.getDay();
  const diff = day === 0 ? -6 : 1 - day;
  d.setDate(d.getDate() + diff);
  d.setHours(0, 0, 0, 0);
  return d;
}

// Returns array of 7 dates for a week starting Monday
function weekDays(monday: Date) {
  return Array.from({ length: 7 }, (_, i) => {
    const d = new Date(monday);
    d.setDate(d.getDate() + i);
    return d;
  });
}

// Returns all dates in a calendar month grid (always 6 rows × 7 cols)
function monthGrid(year: number, month: number) {
  const firstDay  = new Date(year, month, 1);
  const startDate = new Date(firstDay);
  const dow = firstDay.getDay();
  startDate.setDate(1 - (dow === 0 ? 6 : dow - 1));

  const days: Date[] = [];
  const cur = new Date(startDate);
  while (days.length < 42) {
    days.push(new Date(cur));
    cur.setDate(cur.getDate() + 1);
  }
  return days;
}

const MONTH_NAMES = ["Enero","Febrero","Marzo","Abril","Mayo","Junio",
                     "Julio","Agosto","Septiembre","Octubre","Noviembre","Diciembre"];
const DAY_NAMES_SHORT = ["Lun","Mar","Mié","Jue","Vie","Sáb","Dom"];

// ── Booking Popup ──────────────────────────────────────────────────
function BookingPopup({
  booking, customers, staffList, services,
  onClose, onConfirm, onComplete, onCancel,
}: {
  booking:   Booking;
  customers: Customer[];
  staffList: StaffMember[];
  services:  Service[];
  onClose:   () => void;
  onConfirm: (id: number) => void;
  onComplete:(id: number) => void;
  onCancel:  (id: number) => void;
}) {
  const canAct      = can("agenda.estado");
  const customer    = customers.find(c => c.id === booking.customerId);
  const staff       = staffList.find(s => s.id === booking.staffId);
  const service     = services.find(s => s.id === booking.serviceId);
  const colors      = STATUS_COLORS[booking.status] ?? STATUS_COLORS.Pending;

  return (
    <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50" onClick={onClose}>
      <div
        className="bg-white rounded-xl shadow-2xl w-[360px] overflow-hidden"
        onClick={e => e.stopPropagation()}
      >
        {/* Header strip */}
        <div className={`${colors.bg} px-5 py-4 flex items-center justify-between`}>
          <div className="flex items-center gap-2">
            <div className={`w-2.5 h-2.5 rounded-full ${colors.dot}`} />
            <span className={`text-sm font-bold ${colors.text}`}>{statusEs(booking.status)}</span>
          </div>
          <button onClick={onClose} className="text-gray-400 hover:text-gray-600 text-xl leading-none">×</button>
        </div>

        {/* Body */}
        <div className="px-5 py-4 space-y-3">
          <div>
            <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Cliente</p>
            <p className="text-sm font-semibold text-gray-900">{customer?.fullName ?? `#${booking.customerId}`}</p>
            {customer?.phone && <p className="text-xs text-gray-500">{customer.phone}</p>}
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Servicio</p>
              <p className="text-sm text-gray-800">{service?.name ?? `#${booking.serviceId}`}</p>
            </div>
            <div>
              <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Profesional</p>
              <p className="text-sm text-gray-800">{staff?.fullName ?? `#${booking.staffId}`}</p>
            </div>
          </div>

          <div className="grid grid-cols-2 gap-3">
            <div>
              <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Hora</p>
              <p className="text-sm text-gray-800">
                {formatTime(booking.startTime)} – {formatTime(booking.endTime)}
              </p>
            </div>
            <div>
              <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Precio</p>
              <p className="text-sm font-semibold text-gray-900">R {booking.totalPrice.toFixed(2)}</p>
            </div>
          </div>

          {booking.notes && (
            <div>
              <p className="text-xs font-semibold text-gray-400 uppercase tracking-wide mb-0.5">Notas</p>
              <p className="text-sm text-gray-600 bg-gray-50 rounded px-2 py-1">{booking.notes}</p>
            </div>
          )}
        </div>

        {/* Action buttons */}
        {canAct && (
          <div className="px-5 pb-4 flex gap-2">
            {booking.status === "Pending" && (
              <button
                onClick={() => { onConfirm(booking.id); onClose(); }}
                className="flex-1 py-2 bg-blue-500 hover:bg-blue-600 text-white text-sm font-semibold rounded-lg transition-colors"
              >
                Confirmar
              </button>
            )}
            {booking.status === "Confirmed" && (
              <button
                onClick={() => { onComplete(booking.id); onClose(); }}
                className="flex-1 py-2 bg-green-600 hover:bg-green-700 text-white text-sm font-semibold rounded-lg transition-colors"
              >
                Completar
              </button>
            )}
            {(booking.status === "Pending" || booking.status === "Confirmed") && (
              <button
                onClick={() => { onCancel(booking.id); onClose(); }}
                className="flex-1 py-2 bg-orange-500 hover:bg-orange-600 text-white text-sm font-semibold rounded-lg transition-colors"
              >
                Cancelar
              </button>
            )}
          </div>
        )}
      </div>
    </div>
  );
}

// ── Month View ─────────────────────────────────────────────────────
function MonthView({
  year, month, bookings, today,
  onSelectBooking, onDayClick,
}: {
  year: number; month: number;
  bookings: Booking[];
  today: string;
  onSelectBooking: (b: Booking) => void;
  onDayClick: (dateStr: string) => void;
}) {
  const days = monthGrid(year, month);

  const bookingsByDay: Record<string, Booking[]> = {};
  bookings.forEach(b => {
    const key = b.bookingDate.substring(0, 10);
    if (!bookingsByDay[key]) bookingsByDay[key] = [];
    bookingsByDay[key].push(b);
  });

  return (
    <div className="bg-white rounded-xl border border-gray-200 overflow-hidden">
      {/* Day headers */}
      <div className="grid grid-cols-7 border-b border-gray-200">
        {DAY_NAMES_SHORT.map(d => (
          <div key={d} className="py-2.5 text-center text-xs font-semibold text-gray-500 uppercase tracking-wide">
            {d}
          </div>
        ))}
      </div>

      {/* Calendar grid */}
      <div className="grid grid-cols-7">
        {days.map((day, i) => {
          const key       = dateKey(day);
          const isToday   = key === today;
          const isMonth   = day.getMonth() === month;
          const dayBooks  = bookingsByDay[key] ?? [];

          return (
            <div
              key={i}
              className={`min-h-[110px] border-b border-r border-gray-100 p-1.5 cursor-pointer hover:bg-gray-50 transition-colors
                ${!isMonth ? "bg-gray-50/60" : ""}`}
              onClick={() => onDayClick(key)}
            >
              {/* Day number */}
              <div className={`w-7 h-7 flex items-center justify-center rounded-full text-sm font-semibold mb-1
                ${isToday
                  ? "bg-teal-500 text-white"
                  : isMonth ? "text-gray-800" : "text-gray-300"
                }`}>
                {day.getDate()}
              </div>

              {/* Booking pills — show up to 3, then "+N more" */}
              <div className="space-y-0.5">
                {dayBooks.slice(0, 3).map(b => {
                  const c = STATUS_BLOCK[b.status] ?? "bg-gray-400 text-white";
                  return (
                    <div
                      key={b.id}
                      className={`${c} text-[10px] font-medium px-1.5 py-0.5 rounded truncate cursor-pointer hover:opacity-80`}
                      onClick={e => { e.stopPropagation(); onSelectBooking(b); }}
                      title={`${formatTime(b.startTime)} — ${b.status}`}
                    >
                      {formatTime(b.startTime)}
                    </div>
                  );
                })}
                {dayBooks.length > 3 && (
                  <div className="text-[10px] text-gray-400 font-medium pl-1">
                    +{dayBooks.length - 3} more
                  </div>
                )}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}

// ── Week View ──────────────────────────────────────────────────────
function WeekView({
  monday, bookings, services, customers, today,
  onSelectBooking, onDayClick, onSlotClick,
}: {
  monday: Date;
  bookings: Booking[];
  staffList: StaffMember[];
  services: Service[];
  customers: Customer[];
  today: string;
  onSelectBooking: (b: Booking) => void;
  onDayClick: (dateStr: string) => void;
  onSlotClick?: (dateStr: string, time: string) => void;
}) {
  const days = weekDays(monday);

  const bookingsByDay: Record<string, Booking[]> = {};
  bookings.forEach(b => {
    const key = b.bookingDate.substring(0, 10);
    if (!bookingsByDay[key]) bookingsByDay[key] = [];
    bookingsByDay[key].push(b);
  });

  const dayStart = DAY_START * 60;

  return (
    <div className="bg-white rounded-xl border border-gray-200 overflow-hidden">
      <div className="flex overflow-x-auto">

        {/* Time column */}
        <div className="flex-shrink-0 w-16 border-r border-gray-100">
          <div className="h-14 border-b border-gray-100" />
          {TIME_SLOTS.map(slot => (
            <div
              key={slot}
              className="border-b border-gray-50 flex items-start justify-end pr-2 pt-1"
              style={{ height: `${SLOT_HEIGHT}px` }}
            >
              {slot.endsWith(":00") && (
                <span className="text-[10px] text-gray-400 font-mono">{slot}</span>
              )}
            </div>
          ))}
        </div>

        {/* Day columns */}
        {days.map(day => {
          const key        = dateKey(day);
          const isToday    = key === today;
          const dayBooks   = bookingsByDay[key] ?? [];

          return (
            <div key={key} className="flex-1 min-w-[120px] border-r border-gray-100 last:border-r-0">
              {/* Day header */}
              <button
                type="button"
                onClick={() => onDayClick(key)}
                className={`h-14 w-full border-b border-gray-100 flex flex-col items-center justify-center hover:bg-gray-50
                ${isToday ? "bg-teal-50" : ""}`}
              >
                <span className="text-xs font-semibold text-gray-500 uppercase tracking-wide">
                  {DAY_NAMES_SHORT[days.indexOf(day)]}
                </span>
                <span className={`text-lg font-bold mt-0.5
                  ${isToday ? "text-teal-600" : "text-gray-800"}`}>
                  {day.getDate()}
                </span>
              </button>

              {/* Time grid */}
              <div className="relative">
                {TIME_SLOTS.map(slot => (
                  <div
                    key={slot}
                    className={`border-b ${slot.endsWith(":00") ? "border-gray-100" : "border-gray-50"} ${onSlotClick ? "cursor-pointer hover:bg-teal-50/70" : ""}`}
                    style={{ height: `${SLOT_HEIGHT}px` }}
                    onClick={onSlotClick ? () => onSlotClick(key, slot) : undefined}
                    title={onSlotClick ? `Agendar ${key} a las ${slot}` : undefined}
                  />
                ))}

                {/* Booking blocks */}
                {placeOverlapping(dayBooks).map(({ booking: b, col, cols }) => {
                  const startMins = toMinutes(b.startTime);
                  const endMins   = toMinutes(b.endTime);
                  const topPx     = ((startMins - dayStart) / SLOT_MINUTES) * SLOT_HEIGHT;
                  const heightPx  = Math.max(((endMins - startMins) / SLOT_MINUTES) * SLOT_HEIGHT - 2, 20);
                  const color     = STATUS_BLOCK[b.status] ?? "bg-gray-400 text-white";
                  const customer  = customers.find(c => c.id === b.customerId);
                  const service   = services.find(s => s.id === b.serviceId);
                  const width     = 100 / cols;

                  return (
                    <div
                      key={b.id}
                      className={`absolute ${color} rounded-md px-1.5 py-1 overflow-hidden cursor-pointer hover:opacity-85 transition-opacity shadow-sm`}
                      style={{
                        top: `${topPx}px`,
                        height: `${heightPx}px`,
                        left: `calc(${col * width}% + 2px)`,
                        width: `calc(${width}% - 4px)`,
                      }}
                      onClick={() => onSelectBooking(b)}
                    >
                      <p className="text-[11px] font-bold truncate leading-tight">
                        {service?.name ?? "Servicio"}
                      </p>
                      {heightPx > 30 && (
                        <p className="text-[10px] opacity-85 truncate">
                          {customer?.fullName ?? "Cliente"}
                        </p>
                      )}
                      {heightPx > 46 && (
                        <p className="text-[10px] opacity-70">
                          {formatTime(b.startTime)}–{formatTime(b.endTime)}
                        </p>
                      )}
                    </div>
                  );
                })}
              </div>
            </div>
          );
        })}
      </div>
    </div>
  );
}

function DayView({
  day, bookings, services, customers, staffList, today, onSelectBooking, onSlotClick,
}: {
  day: Date;
  bookings: Booking[];
  services: Service[];
  customers: Customer[];
  staffList: StaffMember[];
  today: string;
  onSelectBooking: (b: Booking) => void;
  onSlotClick?: (dateStr: string, time: string) => void;
}) {
  const key = dateKey(day);
  const isToday = key === today;
  const dayBooks = bookings.filter(b => b.bookingDate.substring(0, 10) === key);
  const dayStart = DAY_START * 60;
  const open = freeRanges(dayBooks);
  const weekday = DAY_NAMES_SHORT[(day.getDay() + 6) % 7];

  return (
    <div className="bg-white rounded-xl border border-gray-200 overflow-hidden">
      <div className={`px-4 py-3 border-b border-gray-100 ${isToday ? "bg-teal-50" : ""}`}>
        <p className="text-sm font-semibold text-gray-800">
          {weekday} {day.getDate()} {MONTH_NAMES[day.getMonth()]}
        </p>
        <p className="text-xs text-gray-500 mt-1">
          {open.length === 0
            ? "No quedan huecos libres entre las 08:00 y las 19:00."
            : `Libre: ${open.map(r => `${r.start}–${r.end}`).join(", ")}`}
        </p>
      </div>
      <div className="flex">
        <div className="flex-shrink-0 w-16 border-r border-gray-100">
          {TIME_SLOTS.map(slot => (
            <div
              key={slot}
              className="border-b border-gray-50 flex items-start justify-end pr-2 pt-1"
              style={{ height: `${SLOT_HEIGHT}px` }}
            >
              {slot.endsWith(":00") && (
                <span className="text-[10px] text-gray-400 font-mono">{slot}</span>
              )}
            </div>
          ))}
        </div>
        <div className="relative flex-1">
          {TIME_SLOTS.map(slot => {
            const start = toMinutes(slot);
            const free = !dayBooks.some(b => blocksTime(b, start, start + SLOT_MINUTES));
            return (
              <div
                key={slot}
                className={`border-b ${slot.endsWith(":00") ? "border-gray-100" : "border-gray-50"} ${free ? "bg-emerald-50/40" : ""} ${free && onSlotClick ? "cursor-pointer" : ""}`}
                style={{ height: `${SLOT_HEIGHT}px` }}
                onClick={free && onSlotClick ? () => onSlotClick(key, slot) : undefined}
                title={free && onSlotClick ? `Agendar a las ${slot}` : undefined}
              >
                {free && (
                  <span className="text-[10px] text-emerald-700/70 pl-2 pt-1 inline-block">Libre</span>
                )}
              </div>
            );
          })}
          {placeOverlapping(dayBooks).map(({ booking: b, col, cols }) => {
            const startMins = toMinutes(b.startTime);
            const endMins = toMinutes(b.endTime);
            const topPx = ((startMins - dayStart) / SLOT_MINUTES) * SLOT_HEIGHT;
            const heightPx = Math.max(((endMins - startMins) / SLOT_MINUTES) * SLOT_HEIGHT - 2, 20);
            const color = STATUS_BLOCK[b.status] ?? "bg-gray-400 text-white";
            const customer = customers.find(c => c.id === b.customerId);
            const service = services.find(s => s.id === b.serviceId);
            const staff = staffList.find(s => s.id === b.staffId);
            return (
              <button
                key={b.id}
                type="button"
                className={`absolute ${color} rounded-md px-2 py-1 overflow-hidden text-left hover:opacity-90 shadow-sm`}
                style={{
                  top: `${topPx}px`,
                  height: `${heightPx}px`,
                  left: `calc(${(col / cols) * 100}% + 4px)`,
                  width: `calc(${100 / cols}% - 8px)`,
                  zIndex: 1,
                }}
                onClick={() => onSelectBooking(b)}
              >
                <p className="text-xs font-bold truncate">
                  {formatTime(b.startTime)}–{formatTime(b.endTime)} · {service?.name ?? "Servicio"}
                </p>
                {heightPx > 32 && (
                  <p className="text-[11px] opacity-90 truncate">
                    {customer?.fullName ?? "Cliente"} · {staff?.fullName ?? "Profesional"}
                  </p>
                )}
              </button>
            );
          })}
        </div>
      </div>
    </div>
  );
}

// ── Main Calendar ──────────────────────────────────────────────────
export default function Calendar() {
  const canFilterStaff = can("profesionales.ver");
  const canCreate = can("citas.crear");
  const now   = new Date();
  const today = dateKey(now);

  const [view,          setView]          = useState<"month" | "week" | "day">("month");
  const [currentDate,   setCurrentDate]   = useState(new Date());
  const [bookings,      setBookings]      = useState<Booking[]>([]);
  const [staffList,     setStaffList]     = useState<StaffMember[]>([]);
  const [services,      setServices]      = useState<Service[]>([]);
  const [customers,     setCustomers]     = useState<Customer[]>([]);
  const [loading,       setLoading]       = useState(true);
  const [selectedStaff, setSelectedStaff] = useState<number | null>(null);
  const [popup,         setPopup]         = useState<Booking | null>(null);
  const [actionError,   setActionError]   = useState<string | null>(null);
  const [scheduleOpen,  setScheduleOpen]  = useState(false);
  const [saving,        setSaving]        = useState(false);
  const [formError,     setFormError]     = useState<string | null>(null);
  const [form, setForm] = useState({
    customerId: 0,
    staffId: 0,
    serviceId: 0,
    bookingDate: "",
    startTime: "09:00",
    notes: "",
  });

  useEffect(() => { fetchData(); }, []);

  const fetchData = async () => {
    setLoading(true);
    try {
      const [resB, resS, resSv, resC] = await Promise.all([
        api.get<Booking[]>("/bookings"),
        api.get<StaffMember[]>("/staff"),
        api.get<Service[]>("/services"),
        api.get<Customer[]>("/customers"),
      ]);
      setBookings(resB.data);
      setStaffList(resS.data);
      setServices(resSv.data);
      setCustomers(resC.data);
    } finally {
      setLoading(false);
    }
  };

  // ── Status actions ───────────────────────────────────────────────
  const runStatus = async (action: () => Promise<unknown>) => {
    setActionError(null);
    try {
      await action();
      fetchData();
    } catch (err) {
      const data = (err as { response?: { data?: { error?: string } } }).response?.data;
      setActionError(data?.error ?? "No se pudo actualizar la cita. Inténtalo de nuevo.");
    }
  };

  const handleConfirm = (id: number) => runStatus(() => api.post(`/bookings/${id}/confirm`));
  const handleComplete = (id: number) => runStatus(() => api.post(`/bookings/${id}/complete`));
  const handleCancel = (id: number) => {
    if (!confirm("¿Cancelar esta cita?")) return;
    void runStatus(() => api.post(`/bookings/${id}/cancel`));
  };

  // ── Navigation ───────────────────────────────────────────────────
  const navigate = (dir: -1 | 1) => {
    setCurrentDate(prev => {
      const d = new Date(prev);
      if (view === "month") d.setMonth(d.getMonth() + dir);
      else if (view === "week") d.setDate(d.getDate() + 7 * dir);
      else d.setDate(d.getDate() + dir);
      return d;
    });
  };

  const goToday = () => setCurrentDate(new Date());

  const activeStaff = useMemo(
    () => staffList.filter(s => !s.status || s.status === "Active"),
    [staffList]
  );
  const activeServices = useMemo(
    () => services.filter(s => !s.status || s.status === "Active"),
    [services]
  );
  const prerequisitesMissing =
    customers.length === 0 || activeStaff.length === 0 || activeServices.length === 0;

  const slotWarning = useMemo(() => {
    if (!form.staffId || !form.serviceId || !form.bookingDate || !form.startTime) return null;
    const service = services.find(s => s.id === form.serviceId);
    const duration = service?.durationMinutes ?? 30;
    const start = toMinutesClock(form.startTime);
    const end = start + duration;
    return bookings.some(b => {
      if (b.staffId !== form.staffId || b.status === "Cancelled") return false;
      if (String(b.bookingDate).substring(0, 10) !== form.bookingDate) return false;
      return start < toMinutes(b.endTime) && end > toMinutes(b.startTime);
    })
      ? "Este profesional ya tiene otra cita en ese horario. Puedes agendarla igual."
      : null;
  }, [bookings, form.bookingDate, form.serviceId, form.staffId, form.startTime, services]);

  const openSchedule = (dateStr: string, startTime: string) => {
    setPopup(null);
    setFormError(null);
    setForm({
      customerId: 0,
      staffId: selectedStaff ?? 0,
      serviceId: 0,
      bookingDate: dateStr,
      startTime,
      notes: "",
    });
    setScheduleOpen(true);
  };

  const handleDayClick = (dateStr: string) => {
    setCurrentDate(parseLocalDate(dateStr));
    setView("day");
  };

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setFormError(null);
    if (!form.customerId || !form.staffId || !form.serviceId || !form.bookingDate || !form.startTime) {
      setFormError("Completa cliente, profesional, servicio, fecha y hora.");
      return;
    }
    setSaving(true);
    try {
      const saved = (await api.post<Booking>("/bookings", {
        customerId: form.customerId,
        staffId: form.staffId,
        serviceId: form.serviceId,
        bookingDate: form.bookingDate,
        startTime: `${toHhMm(form.startTime)}:00`,
        notes: form.notes.trim() ? form.notes.trim() : null,
      })).data;
      if (saved.warning) toast(saved.warning, { icon: "!" });
      else toast.success("Cita creada");
      setScheduleOpen(false);
      await fetchData();
    } catch (err) {
      setFormError(extractError(err));
    } finally {
      setSaving(false);
    }
  };

  // ── Filter bookings ──────────────────────────────────────────────
  const filteredBookings = selectedStaff
    ? bookings.filter(b => b.staffId === selectedStaff)
    : bookings;

  // ── Header label ────────────────────────────────────────────────
  const headerLabel = view === "month"
    ? `${MONTH_NAMES[currentDate.getMonth()]} ${currentDate.getFullYear()}`
    : view === "day"
      ? currentDate.toLocaleDateString("es-ES", { weekday: "long", day: "numeric", month: "long", year: "numeric" })
      : (() => {
        const mon = weekStart(currentDate);
        const sun = new Date(mon); sun.setDate(sun.getDate() + 6);
        return `${mon.getDate()} ${MONTH_NAMES[mon.getMonth()]} – ${sun.getDate()} ${MONTH_NAMES[sun.getMonth()]} ${sun.getFullYear()}`;
      })();

  // ── Count for the current period ────────────────────────────────
  const periodCount = (() => {
    if (view === "day") {
      const key = dateKey(currentDate);
      return filteredBookings.filter(b => b.bookingDate.substring(0, 10) === key).length;
    }
    if (view === "month") {
      return filteredBookings.filter(b =>
        new Date(b.bookingDate).getMonth()    === currentDate.getMonth() &&
        new Date(b.bookingDate).getFullYear() === currentDate.getFullYear()
      ).length;
    }
    const mon = weekStart(currentDate);
    const sun = new Date(mon); sun.setDate(sun.getDate() + 7);
    return filteredBookings.filter(b => {
      const d = new Date(b.bookingDate);
      return d >= mon && d < sun;
    }).length;
  })();

  if (loading) return (
    <div className="p-6 flex items-center gap-3 text-gray-500">
      <div className="w-5 h-5 border-2 border-gray-300 border-t-gray-700 rounded-full animate-spin" />
      Cargando agenda…
    </div>
  );

  return (
    <div className="p-6">
      {actionError && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {actionError}
        </div>
      )}

      {/* ── Toolbar ─────────────────────────────────────────────── */}
      <div className="flex items-center justify-between mb-5 flex-wrap gap-3">

        {/* Left — nav + title */}
        <div className="flex items-center gap-3">
          <button
            onClick={goToday}
            className="px-3 py-1.5 text-sm font-semibold border border-gray-300 rounded-lg hover:bg-gray-50 transition-colors"
          >
            Hoy
          </button>
          <div className="flex items-center gap-1">
            <button
              onClick={() => navigate(-1)}
              className="w-8 h-8 flex items-center justify-center rounded-lg hover:bg-gray-100 transition-colors text-gray-600"
            >
              ‹
            </button>
            <button
              onClick={() => navigate(1)}
              className="w-8 h-8 flex items-center justify-center rounded-lg hover:bg-gray-100 transition-colors text-gray-600"
            >
              ›
            </button>
          </div>
          <h2 className="text-lg font-bold text-gray-900">{headerLabel}</h2>
          <span className="text-sm text-gray-400">{periodCount} {periodCount === 1 ? "cita" : "citas"}</span>
        </div>

        {/* Right — staff filter + view toggle */}
        <div className="flex items-center gap-3">
          {canFilterStaff && (
            <select
              className="border border-gray-300 rounded-lg px-3 py-1.5 text-sm text-gray-700 bg-white focus:outline-none focus:border-teal-400"
              value={selectedStaff ?? ""}
              onChange={e => setSelectedStaff(e.target.value ? Number(e.target.value) : null)}
            >
              <option value="">Todo el personal</option>
              {staffList.map(s => (
                <option key={s.id} value={s.id}>{s.fullName}</option>
              ))}
            </select>
          )}

          {/* View toggle */}
          <div className="flex bg-gray-100 rounded-lg p-1 gap-1">
            {(["day", "week", "month"] as const).map(v => (
              <button
                key={v}
                onClick={() => setView(v)}
                className={`px-3 py-1 rounded-md text-sm font-semibold transition-colors
                  ${view === v
                    ? "bg-white text-gray-900 shadow-sm"
                    : "text-gray-500 hover:text-gray-700"
                  }`}
              >
                {v === "day" ? "Día" : v === "week" ? "Semana" : "Mes"}
              </button>
            ))}
          </div>
        </div>
      </div>

      {/* ── Calendar ────────────────────────────────────────────── */}
      {view === "month" ? (
        <MonthView
          year={currentDate.getFullYear()}
          month={currentDate.getMonth()}
          bookings={filteredBookings}
          today={today}
          onSelectBooking={setPopup}
          onDayClick={handleDayClick}
        />
      ) : view === "week" ? (
        <WeekView
          monday={weekStart(currentDate)}
          bookings={filteredBookings}
          staffList={staffList}
          services={services}
          customers={customers}
          today={today}
          onSelectBooking={setPopup}
          onDayClick={handleDayClick}
          onSlotClick={canCreate ? openSchedule : undefined}
        />
      ) : (
        <DayView
          day={currentDate}
          bookings={filteredBookings}
          services={services}
          customers={customers}
          staffList={staffList}
          today={today}
          onSelectBooking={setPopup}
          onSlotClick={canCreate ? openSchedule : undefined}
        />
      )}

      {/* ── Legend ──────────────────────────────────────────────── */}
      <div className="flex gap-4 mt-4 flex-wrap">
        {Object.entries(STATUS_COLORS).map(([status, colors]) => (
          <div key={status} className="flex items-center gap-1.5 text-xs text-gray-500">
            <div className={`w-2.5 h-2.5 rounded-full ${colors.dot}`} />
            {statusEs(status)}
          </div>
        ))}
        <span className="text-xs text-gray-400 ml-auto">
          {view === "month"
            ? "Pulsa un día para verlo"
            : canCreate
              ? "Pulsa un horario libre para agendar"
              : "Vista del día"}
        </span>
      </div>

      {scheduleOpen && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50 p-4" onClick={() => !saving && setScheduleOpen(false)}>
          <div className="bg-white rounded-lg p-6 w-full max-w-[460px] shadow-xl" onClick={e => e.stopPropagation()}>
            <h2 className="text-xl font-bold mb-1">Agendar cita</h2>
            <p className="text-sm text-gray-500 mb-4">
              {parseLocalDate(form.bookingDate).toLocaleDateString("es-ES", { weekday: "long", day: "numeric", month: "long" })}
              {" · "}{form.startTime}
            </p>

            {formError && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {formError}
              </div>
            )}

            {prerequisitesMissing && (
              <div className="mb-4 rounded border border-amber-200 bg-amber-50 text-amber-900 text-sm px-3 py-2">
                Para agendar hace falta al menos un cliente, un profesional activo y un servicio activo.
                {" "}
                <Link className="underline" to="/customers">Clientes</Link>
                {", "}
                <Link className="underline" to="/staff">Profesionales</Link>
                {" y "}
                <Link className="underline" to="/services">Servicios</Link>.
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
                    <option key={c.id} value={c.id}>{c.fullName} — {c.phone}</option>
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
                      {s.name}{s.durationMinutes ? ` (${s.durationMinutes} min)` : ""}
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
                  <label className="block text-sm font-medium mb-1">Hora *</label>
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
              <div>
                <label className="block text-sm font-medium mb-1">Notas</label>
                <textarea
                  className="w-full border p-2 rounded text-sm"
                  rows={2}
                  value={form.notes}
                  maxLength={500}
                  onChange={e => setForm({ ...form, notes: e.target.value })}
                />
              </div>
              <div className="flex justify-end gap-2 pt-2">
                <button
                  type="button"
                  onClick={() => setScheduleOpen(false)}
                  disabled={saving}
                  className="px-4 py-2 rounded bg-gray-200 hover:bg-gray-300 text-sm"
                >
                  Cerrar
                </button>
                <button
                  type="submit"
                  disabled={saving || prerequisitesMissing}
                  className="px-4 py-2 rounded bg-teal-600 text-white hover:bg-teal-700 text-sm disabled:opacity-60"
                >
                  {saving ? "Guardando…" : "Agendar"}
                </button>
              </div>
            </form>
          </div>
        </div>
      )}

      {/* ── Popup ───────────────────────────────────────────────── */}
      {popup && (
        <BookingPopup
          booking={popup}
          customers={customers}
          staffList={staffList}
          services={services}
          onClose={() => setPopup(null)}
          onConfirm={handleConfirm}
          onComplete={handleComplete}
          onCancel={handleCancel}
        />
      )}
    </div>
  );
}
