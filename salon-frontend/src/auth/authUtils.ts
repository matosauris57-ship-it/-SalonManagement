const STORAGE_KEY = "salon_auth";

export interface StoredAuth {
  token: string;
  refreshToken?: string;
  role: string;
  email: string;
  expiresAt: string;
  refreshTokenExpiresAt?: string;
  /** Absent on sessions saved before permissions existed. */
  permissions?: string[];
  /** Stylist login: false shows only their own appointments. */
  seesAll?: boolean;
}

function isNonEmptyString(v: unknown): v is string {
  return typeof v === "string" && v.trim().length > 0;
}

function parseAuth(raw: string): StoredAuth | null {
  try {
    const auth = JSON.parse(raw) as Partial<StoredAuth>;
    if (
      !isNonEmptyString(auth.token) ||
      !isNonEmptyString(auth.role) ||
      !isNonEmptyString(auth.email) ||
      !isNonEmptyString(auth.expiresAt)
    ) {
      return null;
    }
    return {
      token: auth.token,
      refreshToken: isNonEmptyString(auth.refreshToken) ? auth.refreshToken : undefined,
      role: auth.role,
      email: auth.email,
      expiresAt: auth.expiresAt,
      refreshTokenExpiresAt: isNonEmptyString(auth.refreshTokenExpiresAt)
        ? auth.refreshTokenExpiresAt
        : undefined,
      permissions: Array.isArray(auth.permissions)
        ? auth.permissions.filter(isNonEmptyString)
        : undefined,
      seesAll: auth.seesAll === true,
    };
  } catch {
    return null;
  }
}

function getStoredAuth(): StoredAuth | null {
  try {
    const raw = localStorage.getItem(STORAGE_KEY);
    if (!raw) return null;

    const auth = parseAuth(raw);
    if (!auth) {
      localStorage.removeItem(STORAGE_KEY);
      return null;
    }

    const now = Date.now();
    const accessOk = new Date(auth.expiresAt).getTime() > now;
    if (accessOk) return auth;

    // Access expired — keep session only if refresh token is still valid
    if (
      auth.refreshToken &&
      auth.refreshTokenExpiresAt &&
      new Date(auth.refreshTokenExpiresAt).getTime() > now
    ) {
      return auth;
    }

    localStorage.removeItem(STORAGE_KEY);
    return null;
  } catch {
    return null;
  }
}

export function saveAuth(auth: StoredAuth) {
  const sanitized: StoredAuth = {
    token: auth.token,
    refreshToken: auth.refreshToken,
    role: auth.role,
    email: auth.email,
    expiresAt: auth.expiresAt,
    refreshTokenExpiresAt: auth.refreshTokenExpiresAt,
    permissions: auth.permissions,
    seesAll: auth.seesAll === true,
  };
  localStorage.setItem(STORAGE_KEY, JSON.stringify(sanitized));
}

export function clearAuth() {
  localStorage.removeItem(STORAGE_KEY);
}

export function getAccessToken(): string | null {
  const auth = getStoredAuth();
  if (!auth) return null;
  if (new Date(auth.expiresAt).getTime() > Date.now()) return auth.token;
  // Expired access token may still be returned so refresh interceptor can run
  return auth.refreshToken ? auth.token : null;
}

export function getRefreshToken(): string | null {
  return getStoredAuth()?.refreshToken ?? null;
}

export function getUserRole(): string | null {
  return getStoredAuth()?.role ?? null;
}

/** Owner and reception always see the whole salon. A stylist does only when the profile says so. */
export function seesAllData(): boolean {
  const auth = getStoredAuth();
  if (!auth || auth.role !== "Staff") return true;
  return auth.seesAll === true;
}

export function getPermissions(): string[] | null {
  const auth = getStoredAuth();
  if (!auth || !Array.isArray(auth.permissions)) return null;
  return auth.permissions;
}

const permissionListeners = new Set<() => void>();

export function setPermissions(permissions: string[]) {
  const auth = getStoredAuth();
  if (!auth) return;
  saveAuth({ ...auth, permissions });
  permissionListeners.forEach(fn => fn());
}

export function subscribePermissions(listener: () => void) {
  permissionListeners.add(listener);
  return () => {
    permissionListeners.delete(listener);
  };
}

export function getUserEmail(): string | null {
  return getStoredAuth()?.email ?? null;
}

export function getUserId(): string | null {
  return null;
}

export function isLoggedIn(): boolean {
  const auth = getStoredAuth();
  if (!auth) return false;
  if (new Date(auth.expiresAt).getTime() > Date.now()) return true;
  return !!(
    auth.refreshToken &&
    auth.refreshTokenExpiresAt &&
    new Date(auth.refreshTokenExpiresAt).getTime() > Date.now()
  );
}

export function hasRole(allowed: string[]): boolean {
  const role = getUserRole();
  return !!role && allowed.includes(role);
}
