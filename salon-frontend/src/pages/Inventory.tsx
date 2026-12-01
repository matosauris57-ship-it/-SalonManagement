import { useEffect, useState } from "react";
import api from "../api/axios";
import { statusEs } from "../i18n/es";
import { can } from "../auth/permissions";

interface Product {
  id: number;
  name: string;
  sku: string;
  brand?: string;
  unitPrice: number;
  quantityOnHand: number;
  reorderLevel: number;
  stockStatus: string;
  isActive: boolean;
}

const statusColor: Record<string, string> = {
  InStock: "#10b981",
  Low: "#f59e0b",
  OutOfStock: "#ef4444",
};

export default function Inventory() {
  const canCreate = can("productos.crear");
  const [products, setProducts] = useState<Product[]>([]);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);
  const [form, setForm] = useState({
    name: "",
    sku: "",
    brand: "",
    unitPrice: 0,
    quantityOnHand: 0,
    reorderLevel: 5,
  });

  const load = async () => {
    setLoading(true);
    setError(null);
    try {
      const { data } = await api.get<Product[]>("/products");
      setProducts(data);
    } catch (e: any) {
      setError(e?.response?.data?.error ?? "No se pudieron cargar los productos");
    } finally {
      setLoading(false);
    }
  };

  useEffect(() => {
    void load();
  }, []);

  const createProduct = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    try {
      await api.post("/products", form);
      setForm({ name: "", sku: "", brand: "", unitPrice: 0, quantityOnHand: 0, reorderLevel: 5 });
      await load();
    } catch (err: any) {
      setError(err?.response?.data?.error ?? "No se pudo crear el producto");
    }
  };

  return (
    <div style={{ padding: 24, fontFamily: "Raleway, Segoe UI, sans-serif" }}>
      <h1 style={{ marginTop: 0, fontFamily: "Italiana, Georgia, serif", fontSize: 32 }}>
        Inventario
      </h1>
      <p style={{ color: "#64748b", maxWidth: 640 }}>
        Stock de productos del salón: existencias y punto de reposición.
      </p>

      {error && (
        <div style={{ background: "#fef2f2", color: "#b91c1c", padding: 12, borderRadius: 8, marginBottom: 16 }}>
          {error}
        </div>
      )}

      {canCreate && (
      <form onSubmit={createProduct} style={{
        display: "grid", gridTemplateColumns: "repeat(auto-fit,minmax(140px,1fr))",
        gap: 10, marginBottom: 24, background: "#fff", padding: 16, borderRadius: 10,
        border: "1px solid #e2e8f0",
      }}>
        <input placeholder="Nombre" required value={form.name}
          onChange={e => setForm({ ...form, name: e.target.value })} />
        <input placeholder="SKU" required value={form.sku}
          onChange={e => setForm({ ...form, sku: e.target.value })} />
        <input placeholder="Marca" value={form.brand}
          onChange={e => setForm({ ...form, brand: e.target.value })} />
        <input type="number" step="0.01" placeholder="Precio" value={form.unitPrice}
          onChange={e => setForm({ ...form, unitPrice: Number(e.target.value) })} />
        <input type="number" placeholder="Cantidad" value={form.quantityOnHand}
          onChange={e => setForm({ ...form, quantityOnHand: Number(e.target.value) })} />
        <input type="number" placeholder="Reponer" value={form.reorderLevel}
          onChange={e => setForm({ ...form, reorderLevel: Number(e.target.value) })} />
        <button type="submit" style={{
          background: "#be185d", color: "#fff", border: "none", borderRadius: 8, padding: "10px 14px",
          fontWeight: 600, cursor: "pointer",
        }}>Añadir producto</button>
      </form>
      )}

      {loading ? <p>Cargando…</p> : (
        <div style={{ overflowX: "auto", background: "#fff", borderRadius: 10, border: "1px solid #e2e8f0" }}>
          <table style={{ width: "100%", borderCollapse: "collapse" }}>
            <thead>
              <tr style={{ textAlign: "left", background: "#f8fafc" }}>
                <th style={{ padding: 12 }}>SKU</th>
                <th style={{ padding: 12 }}>Nombre</th>
                <th style={{ padding: 12 }}>Marca</th>
                <th style={{ padding: 12 }}>Precio</th>
                <th style={{ padding: 12 }}>Cantidad</th>
                <th style={{ padding: 12 }}>Estado</th>
              </tr>
            </thead>
            <tbody>
              {products.map(p => (
                <tr key={p.id} style={{ borderTop: "1px solid #e2e8f0" }}>
                  <td style={{ padding: 12, fontFamily: "DM Mono, monospace" }}>{p.sku}</td>
                  <td style={{ padding: 12 }}>{p.name}</td>
                  <td style={{ padding: 12 }}>{p.brand ?? "—"}</td>
                  <td style={{ padding: 12 }}>{p.unitPrice.toFixed(2)}</td>
                  <td style={{ padding: 12 }}>{p.quantityOnHand}</td>
                  <td style={{ padding: 12 }}>
                    <span style={{
                      color: statusColor[p.stockStatus] ?? "#64748b",
                      fontWeight: 600, fontSize: 13,
                    }}>{statusEs(p.stockStatus)}</span>
                  </td>
                </tr>
              ))}
              {products.length === 0 && (
                <tr><td colSpan={6} style={{ padding: 24, color: "#94a3b8" }}>Aún no hay productos.</td></tr>
              )}
            </tbody>
          </table>
        </div>
      )}
    </div>
  );
}
