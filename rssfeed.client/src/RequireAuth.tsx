import { Navigate, Outlet, useLocation } from "react-router";
import { useAuth } from "./AuthContext";

export default function RequireAuth() {
  const { user } = useAuth();
  const location = useLocation();
  if (user === undefined) return <p>Loading…</p>;
  if (user === null)
    return <Navigate to="/login" replace state={{ from: location.pathname }} />;
  return <Outlet />;
}
