import { useEffect, useState } from "react";
import api from "../api/axios";
import { commissionService } from "../api/commissionService";
import type { CommissionRuleDto } from "../api/commissionService";
import { jobEs } from "../i18n/es";


// ── Types ──────────────────────────────────────────────────────────

interface StaffMember {
  id:       number;
  fullName: string;
  role:     string;
  status:   string;
}

type CommissionType = "Percentage" | "Fixed" | "Tiered";

interface TierRow {
  minServices: number;
  maxServices: number | null;
  percentage:  number;
}

// ── Helpers ────────────────────────────────────────────────────────

const TYPE_LABELS: Record<CommissionType, string> = {
  Percentage: "Porcentaje %",
  Fixed:      "Importe fijo",
  Tiered:     "Por tramos %",
};

const TYPE_COLORS: Record<string, string> = {
  Percentage: "bg-blue-100 text-blue-700",
  Fixed:      "bg-green-100 text-green-700",
  Tiered:     "bg-purple-100 text-purple-700",
  None:       "bg-gray-100 text-gray-500",
};

const TYPE_NUM: Record<CommissionType, number> = {
  Percentage: 1,
  Fixed:      2,
  Tiered:     3,
};

// ── Main component ─────────────────────────────────────────────────

export default function CommissionSettings() {
  const [staff,   setStaff]   = useState<StaffMember[]>([]);
  const [rules,   setRules]   = useState<CommissionRuleDto[]>([]);
  const [loading, setLoading] = useState(true);

  // Modal state
  const [modalOpen,   setModalOpen]   = useState(false);
  const [editingStaff, setEditingStaff] = useState<StaffMember | null>(null);
  const [error,       setError]       = useState<string | null>(null);
  const [saving,      setSaving]      = useState(false);

  // Form state
  const [selectedType, setSelectedType] = useState<CommissionType>("Percentage");
  const [rateOrAmount, setRateOrAmount] = useState<number>(0);
  const [tiers,        setTiers]        = useState<TierRow[]>([
    { minServices: 0,  maxServices: 10,   percentage: 30 },
    { minServices: 11, maxServices: 30,   percentage: 40 },
    { minServices: 31, maxServices: null, percentage: 50 },
  ]);

  // ── Data fetching ────────────────────────────────────────────────

  useEffect(() => {
    fetchAll();
  }, []);

  const fetchAll = async () => {
    setLoading(true);
    try {
      const [resStaff, resRules] = await Promise.all([
        api.get<StaffMember[]>("/staff"),
        commissionService.getRules(),
      ]);
      setStaff(resStaff.data.filter(s => s.status === "Active"));
      setRules(resRules.data);
    } finally {
      setLoading(false);
    }
  };

  // ── Rule lookup ──────────────────────────────────────────────────

  const getRuleForStaff = (staffId: number): CommissionRuleDto | undefined =>
    rules.find(r => r.staffId === staffId);

  const ruleDescription = (rule: CommissionRuleDto | undefined): string => {
    if (!rule) return "Sin regla";
    if (rule.type === "Percentage") return `${rule.rateOrAmount}% por pago`;
    if (rule.type === "Fixed")      return `R${rule.rateOrAmount.toFixed(2)} por servicio`;
    if (rule.type === "Tiered") {
      const tiers = rule.tiers
        .sort((a, b) => a.minServices - b.minServices)
        .map(t => `${t.percentage}%`)
        .join(" / ");
      return `Tramos: ${tiers}`;
    }
    return "Desconocido";
  };

  // ── Modal open ───────────────────────────────────────────────────

  const openModal = (member: StaffMember) => {
    setEditingStaff(member);
    setError(null);

    const existing = getRuleForStaff(member.id);
    if (existing) {
      setSelectedType(existing.type as CommissionType);
      setRateOrAmount(existing.rateOrAmount);
      if (existing.type === "Tiered" && existing.tiers.length > 0) {
        setTiers(existing.tiers.map(t => ({
          minServices: t.minServices,
          maxServices: t.maxServices,
          percentage:  t.percentage,
        })));
      }
    } else {
      setSelectedType("Percentage");
      setRateOrAmount(40);
      setTiers([
        { minServices: 0,  maxServices: 10,   percentage: 30 },
        { minServices: 11, maxServices: 30,   percentage: 40 },
        { minServices: 31, maxServices: null, percentage: 50 },
      ]);
    }

    setModalOpen(true);
  };

  // ── Tier helpers ─────────────────────────────────────────────────

  const addTier = () => {
    const last = tiers[tiers.length - 1];
    const newMin = last ? (last.maxServices ?? 30) + 1 : 0;
    setTiers([...tiers, { minServices: newMin, maxServices: null, percentage: 40 }]);
  };

  const removeTier = (index: number) => {
    if (tiers.length <= 1) return;
    setTiers(tiers.filter((_, i) => i !== index));
  };

  const updateTier = (index: number, field: keyof TierRow, value: number | null) => {
    setTiers(tiers.map((t, i) => i === index ? { ...t, [field]: value } : t));
  };

  // ── Save rule ────────────────────────────────────────────────────

  const handleSave = async () => {
    if (!editingStaff) return;
    setError(null);
    setSaving(true);

    try {
      if (selectedType !== "Tiered" && (rateOrAmount <= 0)) {
        setError("El porcentaje o el importe debe ser mayor que cero.");
        return;
      }
      if (selectedType === "Percentage" && rateOrAmount > 100) {
        setError("El porcentaje no puede pasar de 100.");
        return;
      }
      if (selectedType === "Tiered" && tiers.some(t => t.percentage <= 0)) {
        setError("Todos los porcentajes de los tramos deben ser mayores que cero.");
        return;
      }

      await commissionService.upsertRule(editingStaff.id, {
        type:         TYPE_NUM[selectedType],
        rateOrAmount: selectedType === "Tiered" ? 0 : rateOrAmount,
        tiers:        selectedType === "Tiered" ? tiers : [],
      });

      setModalOpen(false);
      fetchAll();
    } catch (err: unknown) {
      const e = err as { response?: { data?: { error?: string } } };
      setError(e?.response?.data?.error ?? "No se pudo guardar la regla.");
    } finally {
      setSaving(false);
    }
  };

  // ── Render ───────────────────────────────────────────────────────

  if (loading) return <div className="p-6 text-gray-500">Cargando comisiones…</div>;

  return (
    <div className="p-6 space-y-6">

      {/* ── Header ─────────────────────────────────────────────── */}
      <div>
        <h1 className="text-2xl font-bold">Comisiones</h1>
        <p className="text-sm text-gray-500 mt-1">
          Cómo cobra cada profesional por los pagos.
          Los cambios valen solo para pagos nuevos. Lo ya calculado no se toca.
        </p>
      </div>

      {/* ── Strategy legend ─────────────────────────────────────── */}
      <div className="grid grid-cols-3 gap-4">
        <div className="bg-blue-50 border border-blue-100 rounded-lg p-4">
          <p className="text-sm font-semibold text-blue-700">Porcentaje</p>
          <p className="text-xs text-blue-600 mt-1">
            Un % fijo de cada pago. Ejemplo: 40% de R280 = R112.
          </p>
        </div>
        <div className="bg-green-50 border border-green-100 rounded-lg p-4">
          <p className="text-sm font-semibold text-green-700">Importe fijo</p>
          <p className="text-xs text-green-600 mt-1">
            Una cantidad fija por servicio, sin importar el precio. Ejemplo: R80 por pago.
          </p>
        </div>
        <div className="bg-purple-50 border border-purple-100 rounded-lg p-4">
          <p className="text-sm font-semibold text-purple-700">Por tramos</p>
          <p className="text-xs text-purple-600 mt-1">
            El porcentaje sube con el rendimiento del mes. Se reinicia el día 1.
          </p>
        </div>
      </div>

      {/* ── Staff rules table ───────────────────────────────────── */}
      <div className="bg-white rounded shadow overflow-hidden">
        <table className="w-full text-sm">
          <thead>
            <tr className="bg-gray-100 border-b text-left">
              <th className="py-3 px-4">Profesional</th>
              <th className="py-3 px-4">Puesto</th>
              <th className="py-3 px-4">Tipo</th>
              <th className="py-3 px-4">Tasa / tramos</th>
              <th className="py-3 px-4">Acción</th>
            </tr>
          </thead>
          <tbody>
            {staff.map(member => {
              const rule = getRuleForStaff(member.id);
              return (
                <tr key={member.id} className="border-b hover:bg-gray-50">
                  <td className="py-3 px-4 font-medium text-gray-800">
                    {member.fullName}
                  </td>
                  <td className="py-3 px-4 text-gray-500">{jobEs(member.role)}</td>
                  <td className="py-3 px-4">
                    <span className={`text-xs px-2 py-1 rounded-full font-medium ${
                      TYPE_COLORS[rule?.type ?? "None"]
                    }`}>
                      {rule ? TYPE_LABELS[rule.type as CommissionType] ?? rule.type : "Sin definir"}
                    </span>
                  </td>
                  <td className="py-3 px-4 text-gray-600 text-xs">
                    {ruleDescription(rule)}
                  </td>
                  <td className="py-3 px-4">
                    <button
                      onClick={() => openModal(member)}
                      className={`px-3 py-1 rounded text-sm ${
                        rule
                          ? "bg-blue-500 text-white hover:bg-blue-600"
                          : "bg-teal-500 text-white hover:bg-teal-600"
                      }`}
                    >
                      {rule ? "Editar" : "Definir"}
                    </button>
                  </td>
                </tr>
              );
            })}
            {staff.length === 0 && (
              <tr>
                <td colSpan={5} className="py-8 text-center text-gray-400">
                  No hay profesionales activos.
                </td>
              </tr>
            )}
          </tbody>
        </table>
      </div>

      {/* ── Modal ───────────────────────────────────────────────── */}
      {modalOpen && editingStaff && (
        <div className="fixed inset-0 bg-black/40 flex items-center justify-center z-50">
          <div className="bg-white rounded-lg p-6 w-[500px] shadow-xl max-h-[90vh] overflow-y-auto">

            <h2 className="text-xl font-bold mb-1">Regla de comisión</h2>
            <p className="text-sm text-gray-500 mb-5">
              {editingStaff.fullName} — {jobEs(editingStaff.role)}
            </p>

            {error && (
              <div className="mb-4 bg-red-50 border border-red-200 text-red-700 text-sm px-3 py-2 rounded">
                {error}
              </div>
            )}

            {/* Strategy selector */}
            <div className="mb-5">
              <label className="block text-sm font-medium mb-2">Tipo de comisión</label>
              <div className="grid grid-cols-3 gap-2">
                {(["Percentage", "Fixed", "Tiered"] as CommissionType[]).map(type => (
                  <button
                    key={type}
                    type="button"
                    onClick={() => setSelectedType(type)}
                    className={`py-2 rounded border text-sm font-medium transition-colors ${
                      selectedType === type
                        ? "bg-teal-600 text-white border-teal-600"
                        : "border-gray-300 hover:bg-gray-50"
                    }`}
                  >
                    {TYPE_LABELS[type]}
                  </button>
                ))}
              </div>
            </div>

            {/* Percentage input */}
            {selectedType === "Percentage" && (
              <div className="mb-5">
                <label className="block text-sm font-medium mb-1">
                  Porcentaje
                </label>
                <div className="flex items-center gap-2">
                  <input
                    type="number"
                    min={1}
                    max={100}
                    step={0.5}
                    className="w-32 border p-2 rounded text-sm"
                    value={rateOrAmount}
                    onChange={e => setRateOrAmount(Number(e.target.value))}
                  />
                  <span className="text-gray-500 text-sm">%</span>
                </div>
                <p className="text-xs text-gray-400 mt-1">
                  Ejemplo: 40% de un pago de R280 = R112
                </p>
              </div>
            )}

            {/* Fixed input */}
            {selectedType === "Fixed" && (
              <div className="mb-5">
                <label className="block text-sm font-medium mb-1">
                  Importe fijo por pago
                </label>
                <div className="flex items-center gap-2">
                  <span className="text-gray-500 text-sm">R</span>
                  <input
                    type="number"
                    min={1}
                    step={0.5}
                    className="w-32 border p-2 rounded text-sm"
                    value={rateOrAmount}
                    onChange={e => setRateOrAmount(Number(e.target.value))}
                  />
                </div>
                <p className="text-xs text-gray-400 mt-1">
                  Esta cantidad se cobra en cada pago, sea cual sea el importe.
                </p>
              </div>
            )}

            {/* Tiered tiers */}
            {selectedType === "Tiered" && (
              <div className="mb-5">
                <div className="flex items-center justify-between mb-2">
                  <label className="text-sm font-medium">
                    Tramos (servicios completados al mes)
                  </label>
                  <button
                    type="button"
                    onClick={addTier}
                    className="text-xs text-teal-600 hover:text-teal-700 underline"
                  >
                    + Añadir tramo
                  </button>
                </div>
                <div className="space-y-2">
                  {tiers.map((tier, index) => (
                    <div key={index} className="flex items-center gap-2 bg-gray-50 rounded p-2">
                      <div className="flex items-center gap-1">
                        <span className="text-xs text-gray-400">Desde</span>
                        <input
                          type="number"
                          min={0}
                          className="w-16 border p-1 rounded text-xs"
                          value={tier.minServices}
                          onChange={e => updateTier(index, "minServices", Number(e.target.value))}
                        />
                      </div>
                      <div className="flex items-center gap-1">
                        <span className="text-xs text-gray-400">hasta</span>
                        <input
                          type="number"
                          min={0}
                          className="w-16 border p-1 rounded text-xs"
                          value={tier.maxServices ?? ""}
                          placeholder="∞"
                          onChange={e => updateTier(index, "maxServices",
                            e.target.value === "" ? null : Number(e.target.value))}
                        />
                      </div>
                      <div className="flex items-center gap-1">
                        <span className="text-xs text-gray-400">→</span>
                        <input
                          type="number"
                          min={1}
                          max={100}
                          className="w-16 border p-1 rounded text-xs"
                          value={tier.percentage}
                          onChange={e => updateTier(index, "percentage", Number(e.target.value))}
                        />
                        <span className="text-xs text-gray-400">%</span>
                      </div>
                      {tiers.length > 1 && (
                        <button
                          type="button"
                          onClick={() => removeTier(index)}
                          className="text-red-400 hover:text-red-600 text-xs ml-1"
                        >
                          ✕
                        </button>
                      )}
                    </div>
                  ))}
                </div>
                <p className="text-xs text-gray-400 mt-2">
                  Deja vacío el máximo del último tramo (∞) si no tiene tope. Los tramos se reinician el día 1.
                </p>
              </div>
            )}

            {/* Actions */}
            <div className="flex justify-end gap-2 pt-2 border-t">
              <button
                type="button"
                onClick={() => setModalOpen(false)}
                className="px-4 py-2 rounded bg-gray-200 hover:bg-gray-300 text-sm"
              >
                Cancelar
              </button>
              <button
                type="button"
                onClick={handleSave}
                disabled={saving}
                className="px-4 py-2 rounded bg-teal-600 text-white hover:bg-teal-700 text-sm disabled:opacity-50"
              >
                {saving ? "Guardando…" : "Guardar"}
              </button>
            </div>
          </div>
        </div>
      )}
    </div>
  );
}
