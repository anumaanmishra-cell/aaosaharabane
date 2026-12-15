import { useEffect } from "react";
import { Navigate, Outlet } from "react-router-dom";
import { homeFor, isValidRole, useAuth } from "./AuthContext";
import type { Role } from "../api/types";

export function RequireRole({ role }: { role: Role | Role[] }) {
  const { ready, role: current } = useAuth();
  if (!ready) return null;
  if (!isValidRole(current)) return <Navigate to="/login" replace />;
  const allowed = Array.isArray(role) ? role : [role];
  if (!allowed.includes(current)) return <Navigate to="/login" replace />;
  return <Outlet />;
}

export function GuestOnly() {
  const { ready, role } = useAuth();
  const next = ready && isValidRole(role) ? sessionStorage.getItem("ss_next") : null;
  useEffect(() => {
    if (next) sessionStorage.removeItem("ss_next");
  }, [next]);
  if (!ready) return null;
  if (isValidRole(role)) return <Navigate to={next || homeFor(role)} replace />;
  return <Outlet />;
}
