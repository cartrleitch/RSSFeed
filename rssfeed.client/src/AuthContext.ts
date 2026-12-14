import { createContext, useContext } from "react";
export interface AuthUser {
  email: string;
}
export interface AuthContextValue {
  user: AuthUser | null | undefined;
  login(email: string, password: string): Promise<string | null>;
  register(email: string, password: string): Promise<string | null>;
  logout(): Promise<void>;
}
export const AuthContext = createContext<AuthContextValue | null>(null);
export function useAuth() {
  const context = useContext(AuthContext);
  if (!context) throw new Error("useAuth must be used inside AuthProvider");
  return context;
}
