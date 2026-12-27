import { createContext, useContext, useEffect, useMemo, useState, type ReactNode } from "react";
import { api } from "../api/client";
import { roleFromToken, setAccessToken } from "../api/session";
import { ROLES, type AuthResponse, type Role } from "../api/types";

interface AuthState {
  ready: boolean;
  role: Role | null;
  fullName: string;
  email: string;
  login: (emailOrPhone: string, password: string) => Promise<AuthResponse>;
  completeOtp: (challengeId: string, code: string) => Promise<AuthResponse>;
  register: (path: string, payload: Record<string, unknown>) => Promise<AuthResponse>;
  logout: () => Promise<void>;
}

const AuthContext = createContext<AuthState | null>(null);

export function isValidRole(value: string | null | undefined): value is Role {
  return !!value && (ROLES as string[]).includes(value);
}

function clearLegacyStorage() {
  for (const key of ["accessToken", "refreshToken", "role", "fullName", "email"]) localStorage.removeItem(key);
}

function accept(data: AuthResponse) {
  const role = roleFromToken(data.accessToken);
  if (!role) {
    setAccessToken(null);
    throw new Error("Unsupported account role for AaoSaharaBane.");
  }
  setAccessToken(data.accessToken);
  return role;
}

export function AuthProvider({ children }: { children: ReactNode }) {
  const [ready, setReady] = useState(false);
  const [role, setRole] = useState<Role | null>(null);
  const [fullName, setFullName] = useState("");
  const [email, setEmail] = useState("");

  useEffect(() => {
    clearLegacyStorage();
    api.post<AuthResponse>("/auth/refresh", {})
      .then(({ data }) => {
        setRole(accept(data));
        setFullName(data.fullName);
        setEmail(data.email);
      })
      .catch(() => {
        setAccessToken(null);
        setRole(null);
      })
      .finally(() => setReady(true));
  }, []);

  const value = useMemo<AuthState>(
    () => ({
      ready,
      role,
      fullName,
      email,
      login: async (emailOrPhone, password) => {
        const { data } = await api.post<AuthResponse>("/auth/login", { email: emailOrPhone, password });
        if (data.requiresOtp) return data;
        setRole(accept(data));
        setFullName(data.fullName);
        setEmail(data.email);
        if ("Notification" in window && navigator.serviceWorker) {
          navigator.serviceWorker.register("/sw.js").catch(() => undefined);
        }
        return data;
      },
      completeOtp: async (challengeId, code) => {
        const { data } = await api.post<AuthResponse>("/auth/admin-otp", { challengeId, code });
        setRole(accept(data));
        setFullName(data.fullName);
        setEmail(data.email);
        return data;
      },
      register: async (path, payload) => {
        const { data } = await api.post<AuthResponse>(path, payload);
        setRole(accept(data));
        setFullName(data.fullName);
        setEmail(data.email);
        return data;
      },
      logout: async () => {
        try {
          await api.post("/auth/logout", {});
        } catch {
          /* ignore */
        }
        setAccessToken(null);
        setRole(null);
        setFullName("");
        setEmail("");
      }
    }),
    [ready, role, fullName, email]
  );

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>;
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("AuthProvider missing");
  return ctx;
}

export function homeFor(role: Role | string | null | undefined) {
  if (role === "Family") return "/family";
  if (role === "Caregiver") return "/caregiver";
  if (role === "AgencyAdmin") return "/agency";
  if (role === "HospitalCoordinator") return "/hospital";
  if (role === "PlatformAdmin" || role === "PlatformVerifier" || role === "PlatformSupport") return "/admin";
  if (role === "Elder") return "/elder";
  return "/login";
}
