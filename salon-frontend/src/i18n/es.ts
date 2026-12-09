/** Etiquetas de pantalla. Los valores que van a la API se quedan en inglés. */

export const STATUS_ES: Record<string, string> = {
  Pending: "Pendiente",
  Approved: "Aprobada",
  Rejected: "Rechazada",
  Confirmed: "Confirmada",
  Completed: "Completada",
  Cancelled: "Cancelada",
  Active: "Activo",
  Inactive: "Inactivo",
  Paid: "Pagada",
  Refunded: "Reembolsada",
  Voided: "Anulada",
  InStock: "En stock",
  Low: "Bajo",
  OutOfStock: "Agotado",
};

export function statusEs(status: string): string {
  return STATUS_ES[status] ?? status;
}

export const ROLE_ES: Record<string, string> = {
  Owner: "Dueño",
  Reception: "Recepción",
  Staff: "Estilista",
};

export function roleEs(role: string | null | undefined): string {
  if (!role) return "";
  return ROLE_ES[role] ?? role;
}

export const JOB_ES: Record<string, string> = {
  Stylist: "Estilista",
  Colourist: "Colorista",
  Therapist: "Terapeuta",
  Manager: "Manager",
  Receptionist: "Recepcionista",
};

export function jobEs(role: string): string {
  return JOB_ES[role] ?? role;
}

export const PAY_ES: Record<string, string> = {
  Cash: "Efectivo",
  Card: "Tarjeta",
  EFT: "EFT",
  Voucher: "Vale",
};

export function payEs(method: string): string {
  return PAY_ES[method] ?? method;
}

const DAY_ES: Record<string, string> = {
  Monday: "Lunes",
  Tuesday: "Martes",
  Wednesday: "Miércoles",
  Thursday: "Jueves",
  Friday: "Viernes",
  Saturday: "Sábado",
  Sunday: "Domingo",
  Mon: "Lun",
  Tue: "Mar",
  Wed: "Mié",
  Thu: "Jue",
  Fri: "Vie",
  Sat: "Sáb",
  Sun: "Dom",
};

export function dayEs(day: string): string {
  return DAY_ES[day] ?? day;
}
