import axios from "axios";
import { clearAuth, getAccessToken, getRefreshToken, saveAuth, getUserEmail, getUserRole, getPermissions } from "../auth/authUtils";

const apiBase =
  import.meta.env.VITE_API_URL
  ?? (import.meta.env.DEV ? "/api" : "https://localhost:7001/api");

const api = axios.create({
  baseURL: apiBase,
});

api.interceptors.request.use(config => {
  const token = getAccessToken();
  if (token) {
    config.headers.Authorization = `Bearer ${token}`;
  }
  return config;
});

let refreshPromise: Promise<string | null> | null = null;

async function refreshAccessToken(): Promise<string | null> {
  const refreshToken = getRefreshToken();
  if (!refreshToken) return null;

  const { data } = await axios.post(
    `${apiBase}/auth/refresh`,
    { refreshToken }
  );

  saveAuth({
    token: data.token,
    refreshToken: data.refreshToken,
    role: data.role || getUserRole() || "",
    email: data.email || getUserEmail() || "",
    expiresAt: data.expiresAt,
    refreshTokenExpiresAt: data.refreshTokenExpiresAt,
    permissions: Array.isArray(data.permissions) ? data.permissions : getPermissions() ?? undefined,
  });

  return data.token as string;
}

api.interceptors.response.use(
  response => response,
  async error => {
    const original = error.config;
    if (error.response?.status === 401 && original && !original._retry) {
      original._retry = true;
      try {
        refreshPromise ??= refreshAccessToken().finally(() => { refreshPromise = null; });
        const token = await refreshPromise;
        if (token) {
          original.headers.Authorization = `Bearer ${token}`;
          return api(original);
        }
      } catch {
        // fall through to logout
      }
      clearAuth();
      window.location.replace("/login");
    }
    return Promise.reject(error);
  }
);

export default api;
