import { ROLES, type Role } from "./types";

let accessToken: string | null = null;

export function getAccessToken() {
  return accessToken;
}

export function setAccessToken(token: string | null) {
  accessToken = token;
}

export function roleFromToken(token: string | null): Role | null {
  if (!token) return null;
  try {
    const part = token.split(".")[1];
    if (!part) return null;
    const json = JSON.parse(atob(part.replace(/-/g, "+").replace(/_/g, "/")));
    const role = json.role ?? json["http://schemas.microsoft.com/ws/2008/06/identity/claims/role"];
    return typeof role === "string" && (ROLES as readonly string[]).includes(role) ? (role as Role) : null;
  } catch {
    return null;
  }
}
