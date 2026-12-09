import { useEffect, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";

interface Birthday {
  id: number;
  name: string;
  email: string | null;
  date: string;
  today: boolean;
  mailed: boolean;
}

interface Dispatch {
  due: number;
  sent: number;
  ready: boolean;
}

function messageOf(err: unknown, fallback: string) {
  const data = (err as { response?: { data?: { error?: string } } }).response?.data;
  return data?.error ?? fallback;
}

export default function Cumpleanos() {
  const canSend = can("clientes.editar");
  const [rows, setRows] = useState<Birthday[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [note, setNote] = useState<string | null>(null);
  const [busy, setBusy] = useState(false);

  const load = async () => {
    const res = await api.get<Birthday[]>("/birthdays");
    setRows(res.data);
  };

  useEffect(() => {
    load().catch(err => setError(messageOf(err, "No se pudieron cargar los cumpleaños.")));
  }, []);

  const send = async () => {
    setBusy(true);
    setError(null);
    try {
      const res = await api.post<Dispatch>("/birthdays/send");
      if (!res.data.ready) {
        setNote("No se envió nada. Activa la plantilla «Cumpleaños» y el servidor de correo.");
      } else if (res.data.due === 0) {
        setNote("Hoy no hay cumpleaños pendientes con correo.");
      } else {
        setNote(`Se envió a ${res.data.sent} de ${res.data.due}.`);
      }
      await load();
    } catch (err) {
      setError(messageOf(err, "No se pudieron enviar las felicitaciones."));
    } finally {
      setBusy(false);
    }
  };

  return (
    <div className="p-6">
      <div className="flex items-center justify-between mb-4">
        <div>
          <h1 className="text-2xl font-bold">Cumpleaños</h1>
          <p className="text-sm text-gray-500 mt-1">
            Los próximos 14 días. El correo del día sale solo, una vez al año, si el cliente tiene correo.
          </p>
        </div>
        {canSend && (
          <button onClick={send} disabled={busy} className="bg-green-600 text-white px-4 py-2 rounded hover:bg-green-700">
            {busy ? "Enviando…" : "Enviar los de hoy"}
          </button>
        )}
      </div>

      {note && <div className="mb-4 bg-green-50 border border-green-200 text-green-800 text-sm px-3 py-2 rounded">{note}</div>}
      {error && <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">{error}</div>}

      <table className="w-full bg-white rounded shadow">
        <thead>
          <tr className="bg-gray-100 border-b text-left">
            <th className="py-3 px-4">Cliente</th>
            <th className="py-3 px-4">Correo</th>
            <th className="py-3 px-4">Día</th>
            <th className="py-3 px-4">Aviso</th>
          </tr>
        </thead>
        <tbody>
          {rows.map(row => (
            <tr key={row.id} className="border-b">
              <td className="py-3 px-4 font-medium">{row.name}</td>
              <td className="py-3 px-4 text-sm">{row.email || "Sin correo"}</td>
              <td className="py-3 px-4 text-sm">{row.today ? "Hoy" : row.date}</td>
              <td className="py-3 px-4 text-sm">
                {!row.email ? "No se puede avisar" : row.mailed ? "Enviado este año" : row.today ? "Pendiente" : "Se enviará ese día"}
              </td>
            </tr>
          ))}
          {rows.length === 0 && (
            <tr>
              <td colSpan={4} className="py-8 text-center text-gray-400 text-sm">
                Nadie cumple en los próximos 14 días, o falta la fecha en la ficha.
              </td>
            </tr>
          )}
        </tbody>
      </table>
    </div>
  );
}
