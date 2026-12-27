import { useEffect, useState } from "react";
import { api } from "../api/client";
import type { ShiftDto } from "../api/types";
import { visitStatus } from "../api/types";

export const kycKinds = [
  { kind: "Aadhaar", label: "Aadhaar photo" },
  { kind: "Selfie", label: "Face photo" },
  { kind: "Pan", label: "PAN photo (optional)" },
  { kind: "Certificate", label: "Council certificate (required for nurse/physio)" },
  { kind: "Police", label: "Police verification letter (required before Pass)" },
  { kind: "Passport", label: "Passport (if used instead of Aadhaar)" }
];

export function kycTone(status: number): "amber" | "emerald" | "red" {
  if (status === 1) return "emerald";
  if (status === 2) return "red";
  return "amber";
}

export function PhotoThumb({ id, kind, path = "photos" }: { id: number; kind: string; path?: "photos" | "kyc-docs" }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    let cancelled = false;
    api.get(`/${path}/${id}`, { responseType: "blob" }).then((r) => {
      url = URL.createObjectURL(r.data);
      if (cancelled) URL.revokeObjectURL(url);
      else setSrc(url);
    });
    return () => {
      cancelled = true;
      if (url) URL.revokeObjectURL(url);
    };
  }, [id, path]);
  if (!src) return <span className="text-xs text-slate-500">{kind}</span>;
  return <img src={src} alt={kind} className="mt-1 h-24 w-24 rounded-xl object-cover" />;
}

export function visitLabel(s: ShiftDto) {
  if (s.visitStatus == null) return "Scheduled";
  return visitStatus[s.visitStatus] ?? "Scheduled";
}

export function formatWhen(iso?: string | null) {
  if (!iso) return "";
  return new Date(iso).toLocaleString();
}

