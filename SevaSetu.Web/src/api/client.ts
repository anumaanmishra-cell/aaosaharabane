import axios, { type AxiosError } from "axios";
import type { AuthResponse } from "./types";
import { getAccessToken, roleFromToken, setAccessToken } from "./session";

export const apiBase = import.meta.env.DEV ? "/api/v1" : `${import.meta.env.VITE_API_URL ?? ""}/api/v1`;

export const api = axios.create({ baseURL: apiBase, withCredentials: true });

const cache = new Map<string, { at: number; data: unknown }>();

export async function cachedGet<T>(path: string, ttlMs = 20000): Promise<T> {
  const hit = cache.get(path);
  if (hit && Date.now() - hit.at < ttlMs) return hit.data as T;
  const { data } = await api.get<T>(path);
  cache.set(path, { at: Date.now(), data });
  return data;
}

export function invalidateGet(path: string) {
  cache.delete(path);
}

api.interceptors.request.use((config) => {
  const token = getAccessToken();
  if (token) config.headers.Authorization = `Bearer ${token}`;
  if (typeof FormData !== "undefined" && config.data instanceof FormData) {
    delete config.headers["Content-Type"];
  }
  return config;
});

let refreshing: Promise<string | null> | null = null;

api.interceptors.response.use(
  (r) => r,
  async (error: AxiosError) => {
    const original = error.config;
    const url = original?.url ?? "";
    if (
      error.response?.status !== 401 ||
      !original ||
      (original as { _retry?: boolean })._retry ||
      url.includes("/auth/login") ||
      url.includes("/auth/logout") ||
      url.includes("/auth/refresh")
    ) {
      const message = (error.response?.data as { error?: string })?.error ?? error.message;
      return Promise.reject(new Error(message));
    }
    (original as { _retry?: boolean })._retry = true;
    refreshing ??= refreshAccess().finally(() => {
      refreshing = null;
    });
    const token = await refreshing;
    if (!token) {
      setAccessToken(null);
      window.location.href = "/login";
      return Promise.reject(error);
    }
    original.headers.Authorization = `Bearer ${token}`;
    return api(original);
  }
);

async function refreshAccess(): Promise<string | null> {
  try {
    const { data } = await axios.post<AuthResponse>(`${apiBase}/auth/refresh`, {}, { withCredentials: true });
    if (!roleFromToken(data.accessToken)) return null;
    setAccessToken(data.accessToken);
    return data.accessToken;
  } catch {
    setAccessToken(null);
    return null;
  }
}
