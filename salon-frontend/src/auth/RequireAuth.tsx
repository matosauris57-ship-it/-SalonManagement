import type { ReactNode } from "react";
import { Navigate, useLocation } from "react-router-dom";
import { hasRole, isLoggedIn } from "./authUtils";
import { can, canAny, firstAllowedPath, usePermissionsRevision } from "./permissions";

interface Props {
  children: ReactNode;
  allowedRoles?: string[];
  permission?: string;
  permissionAny?: string[];
}

export default function RequireAuth({ children, allowedRoles, permission, permissionAny }: Props) {
  const location = useLocation();
  usePermissionsRevision();

  if (!isLoggedIn()) {
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  }

  if (allowedRoles && !hasRole(allowedRoles)) {
    return <Navigate to="/dashboard" replace />;
  }

  const blocked =
    (permission && !can(permission)) ||
    (permissionAny && !canAny(...permissionAny));

  if (blocked) {
    const next = firstAllowedPath();
    if (next && next !== location.pathname) return <Navigate to={next} replace />;
    return (
      <div className="p-6 text-sm" style={{ color: "var(--muted)" }}>
        Tu rol no tiene módulos asignados. Pide al dueño que revise Permisos y roles.
      </div>
    );
  }

  return <>{children}</>;
}
