import { useCallback, useEffect, useRef, useState } from "react";
import api from "../api/axios";
import { can } from "../auth/permissions";
import { statusEs } from "../i18n/es";

interface LookPost {
  id: number;
  authorName: string;
  caption: string;
  status: string;
  createdAt: string;
  reviewedAt: string | null;
}

const FILTERS = [
  { id: "Pending", label: "Pendientes" },
  { id: "Approved", label: "Aprobadas" },
  { id: "Rejected", label: "Rechazadas" },
] as const;

function formatWhen(iso: string) {
  return new Date(iso).toLocaleString("es-ES", {
    day: "numeric",
    month: "short",
    year: "numeric",
    hour: "2-digit",
    minute: "2-digit",
  });
}

export default function LookPosts() {
  const canReview = can("publicaciones.estado");
  const [status, setStatus] = useState<(typeof FILTERS)[number]["id"]>("Pending");
  const [posts, setPosts] = useState<LookPost[]>([]);
  const [urls, setUrls] = useState<Record<number, string>>({});
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);
  const [busyId, setBusyId] = useState<number | null>(null);
  const urlsRef = useRef<string[]>([]);

  const revoke = useCallback(() => {
    urlsRef.current.forEach(url => URL.revokeObjectURL(url));
    urlsRef.current = [];
  }, []);

  const load = useCallback(async (nextStatus: string) => {
    setLoading(true);
    setError(null);
    try {
      const res = await api.get<LookPost[]>("/looks", { params: { status: nextStatus } });
      revoke();
      const next: Record<number, string> = {};
      await Promise.all(res.data.map(async post => {
        const file = await api.get(`/looks/${post.id}/file`, { responseType: "blob" });
        const url = URL.createObjectURL(file.data);
        urlsRef.current.push(url);
        next[post.id] = url;
      }));
      setPosts(res.data);
      setUrls(next);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setError(e.response?.data?.error ?? "No se pudieron cargar las publicaciones.");
      setPosts([]);
      setUrls({});
    } finally {
      setLoading(false);
    }
  }, [revoke]);

  useEffect(() => {
    load(status);
  }, [load, status]);

  useEffect(() => () => revoke(), [revoke]);

  const review = async (id: number, action: "approve" | "reject") => {
    setBusyId(id);
    setError(null);
    try {
      await api.post(`/looks/${id}/${action}`);
      await load(status);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setError(e.response?.data?.error ?? "No se pudo actualizar la publicación.");
    } finally {
      setBusyId(null);
    }
  };

  return (
    <div className="p-6">
      <div className="flex items-center justify-between gap-3 flex-wrap mb-4">
        <div>
          <h1 className="text-2xl font-bold text-gray-900">Publicaciones</h1>
          <p className="text-sm text-gray-500 mt-1">
            Las fotos que envían las clientas se quedan aquí hasta que las apruebes.
          </p>
        </div>
        <div className="flex bg-gray-100 rounded-lg p-1 gap-1">
          {FILTERS.map(item => (
            <button
              key={item.id}
              type="button"
              onClick={() => setStatus(item.id)}
              className={`px-3 py-1 rounded-md text-sm font-semibold ${
                status === item.id ? "bg-white text-gray-900 shadow-sm" : "text-gray-500"
              }`}
            >
              {item.label}
            </button>
          ))}
        </div>
      </div>

      {error && (
        <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {error}
        </div>
      )}

      {loading ? (
        <p className="text-sm text-gray-500">Cargando publicaciones…</p>
      ) : posts.length === 0 ? (
        <p className="text-sm text-gray-500">
          {status === "Pending" ? "No hay publicaciones pendientes." : "No hay publicaciones en esta lista."}
        </p>
      ) : (
        <div className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {posts.map(post => (
            <article key={post.id} className="bg-white border border-gray-200 rounded-xl overflow-hidden">
              {urls[post.id] ? (
                <img src={urls[post.id]} alt={`Look de ${post.authorName}`} className="w-full aspect-square object-cover bg-gray-100" />
              ) : (
                <div className="w-full aspect-square bg-gray-100" />
              )}
              <div className="p-4">
                <div className="flex items-start justify-between gap-2">
                  <div>
                    <p className="font-semibold text-gray-900">{post.authorName}</p>
                    <p className="text-xs text-gray-500">{formatWhen(post.createdAt)}</p>
                  </div>
                  <span className="text-xs font-semibold text-gray-600">{statusEs(post.status)}</span>
                </div>
                <p className="text-sm text-gray-700 mt-2">{post.caption}</p>
                {canReview && post.status === "Pending" && (
                  <div className="flex gap-2 mt-3">
                    <button
                      type="button"
                      disabled={busyId === post.id}
                      onClick={() => review(post.id, "approve")}
                      className="flex-1 py-2 rounded-lg bg-green-600 text-white text-sm font-semibold disabled:opacity-60"
                    >
                      Aprobar
                    </button>
                    <button
                      type="button"
                      disabled={busyId === post.id}
                      onClick={() => review(post.id, "reject")}
                      className="flex-1 py-2 rounded-lg bg-orange-500 text-white text-sm font-semibold disabled:opacity-60"
                    >
                      Rechazar
                    </button>
                  </div>
                )}
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}
