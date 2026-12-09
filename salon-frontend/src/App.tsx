import { useEffect } from "react";
import { BrowserRouter, Routes, Route, Navigate } from "react-router-dom";

import Login           from "./auth/Login";
import RequireAuth     from "./auth/RequireAuth";
import DashboardLayout from "./layout/DashboardLayout";

import Dashboard          from "./pages/Dashboard";
import Calendar           from "./pages/Calendar";
import Customers          from "./pages/Customers";
import Bookings           from "./pages/Bookings";
import Services           from "./pages/Services";
import Plans              from "./pages/Plans";
import Staff              from "./pages/Staff";
import Sales              from "./pages/Sales";
import Reconciliation     from "./pages/Reconciliation";
import Users              from "./pages/Users";
import ChangePassword     from "./pages/ChangePassword";
import CommissionSettings from "./pages/CommissionSettings";
import CommissionEarnings from "./pages/CommissionEarnings";
import Inventory from "./pages/Inventory";
import SalonHours from "./pages/SalonHours";
import SettingsHome, { RequirePermission, SettingsLayout } from "./pages/Settings";
import EmailTemplates from "./pages/EmailTemplates";
import SmtpSettingsPage from "./pages/SmtpSettings";
import Branches from "./pages/Branches";
import LookPosts from "./pages/LookPosts";
import Blogs from "./pages/Blogs";
import Tienda from "./pages/Tienda";
import Ofertas from "./pages/Ofertas";
import Cumpleanos from "./pages/Cumpleanos";

function PublicSalon() {
  useEffect(() => {
    window.location.replace("/ive-beauty.html" + window.location.search + window.location.hash);
  }, []);
  return null;
}

export default function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<PublicSalon />} />

        {/* Public */}
        <Route path="/login" element={<Login />} />

        {/* Change password — any logged-in user, NO sidebar */}
        <Route
          path="/change-password"
          element={
            <RequireAuth>
              <ChangePassword />
            </RequireAuth>
          }
        />

        {/* Dashboard — all roles */}
        <Route path="/dashboard" element={
          <RequireAuth permission="dashboard.ver">
            <DashboardLayout><Dashboard /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/calendar" element={
          <RequireAuth permission="agenda.ver">
            <DashboardLayout><Calendar /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/bookings" element={
          <RequireAuth permission="citas.ver">
            <DashboardLayout><Bookings /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/customers" element={
          <RequireAuth permission="clientes.ver">
            <DashboardLayout><Customers /></DashboardLayout>
          </RequireAuth>
        } />
        <Route path="/publicaciones" element={
          <RequireAuth permission="publicaciones.ver">
            <DashboardLayout><LookPosts /></DashboardLayout>
          </RequireAuth>
        } />
        <Route path="/blog" element={
          <RequireAuth permission="blogs.ver">
            <DashboardLayout><Blogs /></DashboardLayout>
          </RequireAuth>
        } />
        <Route path="/tienda" element={
          <RequireAuth permission="tienda.ver">
            <DashboardLayout><Tienda /></DashboardLayout>
          </RequireAuth>
        } />
        <Route path="/ofertas" element={
          <RequireAuth permission="ofertas.ver">
            <DashboardLayout><Ofertas /></DashboardLayout>
          </RequireAuth>
        } />
        <Route path="/cumpleanos" element={
          <RequireAuth permission="clientes.ver">
            <DashboardLayout><Cumpleanos /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/services" element={
          <RequireAuth permission="servicios.ver">
            <DashboardLayout><Services /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/plans" element={
          <RequireAuth permission="planes.ver">
            <DashboardLayout><Plans /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/staff" element={
          <RequireAuth permission="profesionales.ver">
            <DashboardLayout><Staff /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/sales" element={
          <RequireAuth permission="ventas.ver">
            <DashboardLayout><Sales /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/conciliacion" element={
          <RequireAuth permission="ventas.ver">
            <DashboardLayout><Reconciliation /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="/inventory" element={
          <RequireAuth permission="productos.ver">
            <DashboardLayout><Inventory /></DashboardLayout>
          </RequireAuth>
        } />

        <Route
          path="/configuracion"
          element={
            <RequireAuth permissionAny={["horario.ver", "cuentas.ver", "pagos.ver", "correos.ver", "sucursales.ver"]}>
              <DashboardLayout><SettingsLayout /></DashboardLayout>
            </RequireAuth>
          }
        >
          <Route index element={<SettingsHome />} />
          <Route path="horario" element={<RequirePermission permission="horario.ver"><SalonHours /></RequirePermission>} />
          <Route path="roles" element={<RequirePermission permission="cuentas.ver"><Users /></RequirePermission>} />
          <Route path="comisiones" element={<RequirePermission permission="pagos.ver"><CommissionSettings /></RequirePermission>} />
          <Route path="sucursales" element={<RequirePermission permission="sucursales.ver"><Branches /></RequirePermission>} />
          <Route path="correos" element={<RequirePermission permission="correos.ver"><EmailTemplates /></RequirePermission>} />
          <Route path="smtp" element={<RequirePermission permission="correos.ver"><SmtpSettingsPage /></RequirePermission>} />
        </Route>

        <Route path="/horario" element={<Navigate to="/configuracion/horario" replace />} />
        <Route path="/users" element={<Navigate to="/configuracion/roles" replace />} />
        <Route path="/commissions/settings" element={<Navigate to="/configuracion/comisiones" replace />} />

        {/* Commission Earnings — Owner only */}
        <Route path="/commissions/earnings" element={
          <RequireAuth permission="pagos.ver">
            <DashboardLayout><CommissionEarnings /></DashboardLayout>
          </RequireAuth>
        } />

        <Route path="*" element={<Navigate to="/dashboard" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
