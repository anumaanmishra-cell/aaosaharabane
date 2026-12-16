import { FormEvent, useState } from "react";
import { api } from "../api/client";
import { btnPrimary, fieldClass } from "./ui";

export function aadhaarSourceLabel(source?: number) {
  if (source === 1) return "UIDAI offline eKYC";
  if (source === 2) return "DigiLocker";
  if (source === 3) return "Paid eKYC";
  return "Not verified";
}

export function OfflineAadhaarForm({
  verifiedAt,
  verifiedName,
  masked,
  onDone,
  postTo = "/me/aadhaar-offline"
}: {
  verifiedAt?: string | null;
  verifiedName?: string | null;
  masked?: string | null;
  onDone?: () => void;
  postTo?: string;
}) {
  const [share, setShare] = useState("");
  const [file, setFile] = useState<File | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);

  async function submit(e: FormEvent) {
    e.preventDefault();
    if (!file) return;
    setBusy(true);
    setError("");
    const body = new FormData();
    body.append("file", file);
    body.append("shareCode", share);
    try {
      await api.post(postTo, body);
      setShare("");
      setFile(null);
      onDone?.();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }

  return (
    <form className="space-y-2 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm" onSubmit={submit}>
      <p className="font-medium text-slate-800">UIDAI offline eKYC</p>
      <p className="text-sm text-slate-600">
        Download the signed file from myAadhaar. We check UIDAI’s signature and store only the last 4 digits.{" "}
        <a className="text-brand-700" href="/manual/ekyc.html" target="_blank" rel="noreferrer">
          Don’t have the file? See how to download it.
        </a>
      </p>
      {verifiedAt ? (
        <p className="text-sm text-emerald-700">
          Verified{verifiedName ? ` as ${verifiedName}` : ""} · {masked ?? ""} · {verifiedAt.slice(0, 10)}
        </p>
      ) : (
        <p className="text-sm text-amber-700">Not verified yet.</p>
      )}
      {error && <p className="text-sm text-red-600">{error}</p>}
      <input
        className="block text-sm"
        type="file"
        accept=".zip,.xml,application/zip,text/xml,application/xml"
        required
        onChange={(e) => setFile(e.target.files?.[0] ?? null)}
      />
      <input
        className={fieldClass}
        placeholder="4-character share code (for the zip)"
        value={share}
        maxLength={4}
        onChange={(e) => setShare(e.target.value)}
      />
      <button className={btnPrimary} disabled={busy}>
        {busy ? "Checking…" : "Verify offline eKYC"}
      </button>
    </form>
  );
}
