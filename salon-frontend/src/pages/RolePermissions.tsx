import { useEffect, useState } from "react";
import api from "../api/axios";
import { getUserRole, setPermissions } from "../auth/authUtils";
import { roleEs } from "../i18n/es";

interface ActionDef {
  key: string;
  label: string;
  code: string;
}

interface ModuleDef {
  key: string;
  label: string;
  hint: string;
  actions: ActionDef[];
}

interface RoleRow {
  key: string;
  label: string;
  locked: boolean;
  permissions: string[];
}

interface Matrix {
  modules: ModuleDef[];
  roles: RoleRow[];
}

function withImplied(code: string, selected: Set<string>, modules: ModuleDef[], turnOn: boolean) {
  const next = new Set(selected);
  const [moduleKey, action] = code.split(".");

  if (!turnOn) {
    next.delete(code);
    if (action === "ver") {
      const moduleDef = modules.find(m => m.key === moduleKey);
      moduleDef?.actions.forEach(a => next.delete(a.code));
    }
    return next;
  }

  next.add(code);
  if (action !== "ver") next.add(`${moduleKey}.ver`);
  if (code === "citas.crear") {
    next.add("clientes.ver");
    next.add("profesionales.ver");
    next.add("servicios.ver");
  }
  if (code === "planes.crear" || code === "planes.editar") {
    next.add("servicios.ver");
  }
  return next;
}

export default function RolePermissions() {
  const [matrix, setMatrix] = useState<Matrix | null>(null);
  const [roleKey, setRoleKey] = useState("Reception");
  const [draft, setDraft] = useState<Set<string>>(new Set());
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);
  const [saving, setSaving] = useState(false);

  const load = async () => {
    const res = await api.get<Matrix>("/permissions");
    setMatrix(res.data);
    return res.data;
  };

  useEffect(() => {
    load()
      .then(data => {
        const role = data.roles.find(r => r.key === "Reception") ?? data.roles[0];
        if (role) {
          setRoleKey(role.key);
          setDraft(new Set(role.permissions));
        }
      })
      .catch(() => setError("No se pudo cargar la matriz de permisos."));
  }, []);

  const selectRole = (key: string) => {
    if (!matrix) return;
    const role = matrix.roles.find(r => r.key === key);
    setRoleKey(key);
    setDraft(new Set(role?.permissions ?? []));
    setSaved(false);
    setError(null);
  };

  const role = matrix?.roles.find(r => r.key === roleKey);
  const locked = role?.locked ?? false;

  const toggle = (code: string) => {
    if (!matrix || locked) return;
    const turnOn = !draft.has(code);
    setDraft(withImplied(code, draft, matrix.modules, turnOn));
    setSaved(false);
  };

  const save = async () => {
    if (!matrix || locked) return;
    setSaving(true);
    setError(null);
    try {
      const res = await api.put<{ permissions: string[] }>(`/permissions/${roleKey}`, {
        permissions: [...draft],
      });
      setDraft(new Set(res.data.permissions));
      setMatrix({
        ...matrix,
        roles: matrix.roles.map(r =>
          r.key === roleKey ? { ...r, permissions: res.data.permissions } : r
        ),
      });
      if (getUserRole() === roleKey) setPermissions(res.data.permissions);
      setSaved(true);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setError(e?.response?.data?.error ?? "No se pudieron guardar los permisos.");
    } finally {
      setSaving(false);
    }
  };

  const reset = async () => {
    if (locked) return;
    if (!confirm(`¿Restaurar los permisos de ${roleEs(roleKey)} a los de fábrica?`)) return;
    setSaving(true);
    setError(null);
    try {
      const res = await api.post<{ permissions: string[] }>(`/permissions/${roleKey}/reset`);
      setDraft(new Set(res.data.permissions));
      if (matrix) {
        setMatrix({
          ...matrix,
          roles: matrix.roles.map(r =>
            r.key === roleKey ? { ...r, permissions: res.data.permissions } : r
          ),
        });
      }
      if (getUserRole() === roleKey) setPermissions(res.data.permissions);
      setSaved(true);
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setError(e?.response?.data?.error ?? "No se pudo restaurar.");
    } finally {
      setSaving(false);
    }
  };

  if (!matrix) {
    return <div className="text-sm text-gray-500">{error ?? "Cargando permisos…"}</div>;
  }

  return (
    <section className="bg-white rounded shadow p-4 space-y-4">
      <div>
        <h2 className="text-lg font-bold">Qué puede hacer cada rol</h2>
        <p className="text-sm text-gray-500 mt-1">
          Los permisos van con el rol. Cada cuenta ve el menú y los botones de su rol.
          El dueño siempre tiene acceso total, para no quedarse fuera del sistema.
        </p>
      </div>

      <div className="flex flex-wrap gap-2">
        {matrix.roles.map(item => (
          <button
            key={item.key}
            type="button"
            onClick={() => selectRole(item.key)}
            className={`px-3 py-1.5 rounded text-sm font-medium border ${
              roleKey === item.key
                ? "bg-black text-white border-black"
                : "border-gray-300 hover:bg-gray-50"
            }`}
          >
            {item.label}
          </button>
        ))}
      </div>

      {error && (
        <div className="bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
          {error}
        </div>
      )}

      <div className="grid gap-3 md:grid-cols-2">
        {matrix.modules.map(module => (
          <div key={module.key} className="border rounded-lg p-3">
            <div className="font-semibold text-sm">{module.label}</div>
            <p className="text-xs text-gray-400 mt-0.5 mb-2">{module.hint}</p>
            <div className="flex flex-wrap gap-x-3 gap-y-1">
              {module.actions.map(action => (
                <label key={action.code} className="inline-flex items-center gap-1.5 text-sm">
                  <input
                    type="checkbox"
                    checked={locked || draft.has(action.code)}
                    disabled={locked}
                    onChange={() => toggle(action.code)}
                  />
                  {action.label}
                </label>
              ))}
            </div>
          </div>
        ))}
      </div>

      <div className="flex items-center gap-2 flex-wrap">
        {!locked && (
          <>
            <button
              type="button"
              onClick={() => void save()}
              disabled={saving}
              className="bg-green-600 text-white px-4 py-2 rounded text-sm hover:bg-green-700 disabled:opacity-60"
            >
              {saving ? "Guardando…" : "Guardar permisos"}
            </button>
            <button
              type="button"
              onClick={() => void reset()}
              disabled={saving}
              className="px-4 py-2 rounded text-sm bg-gray-200 hover:bg-gray-300"
            >
              Restaurar
            </button>
          </>
        )}
        {locked && (
          <p className="text-sm text-gray-500">Este rol no se edita: tiene todos los permisos.</p>
        )}
        {saved && <span className="text-sm text-green-700">Guardado. Las cuentas de este rol lo verán al recargar.</span>}
      </div>
    </section>
  );
}
