import {
  useCallback,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";
import {
  apiFetch,
  readError,
  setUnauthorizedHandler,
} from "./HelperFunctions/Api";
import { AuthContext, type AuthUser } from "./AuthContext";

const json = (body: unknown): RequestInit => ({
  method: "POST",
  headers: { "Content-Type": "application/json" },
  body: JSON.stringify(body),
});

export default function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null | undefined>(undefined);

  useEffect(() => {
    setUnauthorizedHandler(() => setUser(null));
    apiFetch("/api/auth/manage/info")
      .then(async (r) =>
        setUser(r.ok ? { email: (await r.json()).email } : null),
      )
      .catch(() => setUser(null));
    return () => setUnauthorizedHandler(undefined);
  }, []);

  const login = useCallback(async (email: string, password: string) => {
    const r = await apiFetch(
      "/api/auth/login?useCookies=true",
      json({ email, password }),
    );
    if (!r.ok) return readError(r);
    setUser({ email });
    return null;
  }, []);

  const register = useCallback(async (email: string, password: string) => {
    const r = await apiFetch("/api/auth/register", json({ email, password }));
    return r.ok ? null : readError(r);
  }, []);

  const logout = useCallback(async () => {
    await apiFetch("/api/auth/logout", { method: "POST" });
    setUser(null);
  }, []);

  const value = useMemo(
    () => ({ user, login, register, logout }),
    [user, login, register, logout],
  );
  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}
