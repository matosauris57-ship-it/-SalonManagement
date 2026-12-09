import { useState } from "react";
import { Navigate, useNavigate } from "react-router-dom";
import api from "../api/axios";
import { isLoggedIn, saveAuth } from "./authUtils";
import { useTheme } from "../theme/ThemeProvider";

interface LoginResponse {
  token: string;
  refreshToken: string;
  role: string;
  email: string;
  expiresAt: string;
  refreshTokenExpiresAt: string;
  mustChangePassword: boolean;
  permissions?: string[];
  seesAll?: boolean;
}

export default function Login() {
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(false);
  const navigate = useNavigate();
  const { theme, toggleTheme } = useTheme();

  if (isLoggedIn()) {
    return <Navigate to="/dashboard" replace />;
  }

  const handleSubmit = async (e: React.FormEvent) => {
    e.preventDefault();
    setError(null);
    setLoading(true);
    try {
      const res = await api.post<LoginResponse>("/auth/login", {
        email: email.trim(),
        password,
      });
      const {
        token,
        refreshToken,
        role,
        email: userEmail,
        expiresAt,
        refreshTokenExpiresAt,
        mustChangePassword,
        permissions,
        seesAll,
      } = res.data;

      saveAuth({
        token,
        refreshToken,
        role,
        email: userEmail,
        expiresAt,
        refreshTokenExpiresAt,
        permissions,
        seesAll,
      });

      // Clear password from memory as soon as possible
      setPassword("");

      navigate(mustChangePassword ? "/change-password" : "/dashboard", { replace: true });
    } catch (err: unknown) {
      const ax = err as { response?: { data?: { error?: string }; status?: number } };
      if (!ax.response) {
        setError("No se pudo conectar con la API. Detén y vuelve a iniciar el proyecto (F5).");
      } else {
        const apiMessage = ax.response.data?.error ?? "";
        if (ax.response.status === 401)
          setError(apiMessage || "Usuario o contraseña incorrectos.");
        else
          setError(apiMessage || "No se pudo iniciar sesión. Revisa que la API esté en marcha.");
      }
    } finally {
      setLoading(false);
    }
  };

  return (
    <div className="auth-shell">
      <section className="auth-art" aria-hidden={false}>
        <div className="flex items-center gap-2.5" style={{ color: "inherit" }}>
          <span
            className="w-8 h-8 rounded-[16px] grid place-items-center font-bold"
            style={{ background: "var(--on-accent)", color: "var(--accent)" }}
          >
            S
          </span>
          <span style={{ fontFamily: "var(--f-head)", fontSize: 18, fontWeight: 700 }}>
            SalonSystem
          </span>
        </div>
        <div>
          <h2
            className="m-0"
            style={{
              fontFamily: "var(--f-head)",
              fontSize: 34,
              lineHeight: 1.15,
              maxWidth: "18ch",
              color: "inherit",
            }}
          >
            Agenda completa y clientes contentos.
          </h2>
          <p style={{ opacity: 0.85, maxWidth: "36ch" }}>
            Citas, clientes, profesionales y productos, con acceso seguro.
          </p>
        </div>
        <small style={{ opacity: 0.8 }}>SalonSystem</small>
      </section>

      <section className="auth-form-wrap">
        <form className="auth-box" onSubmit={handleSubmit} noValidate>
          <div className="flex items-start justify-between gap-3">
            <div>
              <h1 className="m-0 text-[26px]" style={{ fontFamily: "var(--f-head)", color: "var(--ink)" }}>
                Bienvenido
              </h1>
              <p className="m-0 mt-1" style={{ color: "var(--muted)" }}>
                Entra con tu cuenta del salón.
              </p>
            </div>
            <button
              type="button"
              className="salon-btn"
              onClick={toggleTheme}
              aria-label="Cambiar tema"
            >
              {theme === "dark" ? "☀" : "☾"}
            </button>
          </div>

          {error && (
            <div
              role="alert"
              className="text-sm px-3 py-2.5 rounded-[15px]"
              style={{
                background: "var(--bad-bg)",
                color: "var(--bad)",
                border: "1px solid color-mix(in srgb, var(--bad) 30%, transparent)",
              }}
            >
              {error}
            </div>
          )}

          <div className="salon-field">
            <label htmlFor="login-email">Email</label>
            <input
              id="login-email"
              type="email"
              name="email"
              autoComplete="username"
              inputMode="email"
              value={email}
              onChange={e => setEmail(e.target.value)}
              required
              placeholder="you@example.com"
              disabled={loading}
            />
          </div>

          <div className="salon-field">
            <label htmlFor="login-password">Contraseña</label>
            <input
              id="login-password"
              type="password"
              name="password"
              autoComplete="current-password"
              value={password}
              onChange={e => setPassword(e.target.value)}
              required
              placeholder="Tu contraseña"
              disabled={loading}
              minLength={6}
            />
          </div>

          <button type="submit" className="salon-btn salon-btn-pri w-full" disabled={loading}>
            {loading ? "Entrando…" : "Entrar"}
          </button>

          <p className="text-[12.5px] m-0" style={{ color: "var(--muted)" }}>
El acceso lo da la cuenta del salón. Las pantallas de demostración no sirven para entrar.
          </p>
          <a href="/ive-beauty.html" className="text-[13.5px] font-semibold" style={{ color: "var(--accent-ink)" }}>
            Sitio del salón
          </a>
        </form>
      </section>
    </div>
  );
}
