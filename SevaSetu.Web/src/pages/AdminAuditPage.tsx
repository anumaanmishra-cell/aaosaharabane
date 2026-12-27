import { useEffect, useMemo, useState } from "react";
import { api } from "../api/client";
import type { AuditDto } from "../api/types";

const actions = [
  { code: "", label: "All" },
  { code: "elder.create", label: "Elder added" },
  { code: "episode.open", label: "Episode opened" },
  { code: "incident", label: "Incident" },
  { code: "kyc.pass", label: "KYC passed" },
  { code: "kyc.fail", label: "KYC failed" },
  { code: "family.export", label: "Family export" },
  { code: "packet.view", label: "Packet view" },
  { code: "packet.download", label: "Packet download" }
];

const labels: Record<string, string> = {
  "elder.create": "Elder added",
  "episode.open": "Care episode opened",
  incident: "Incident recorded",
  "kyc.pass": "KYC passed",
  "kyc.fail": "KYC failed",
  "family.export": "Family export",
  "packet.view": "Hospital packet viewed",
  "packet.download": "Hospital packet downloaded"
};

function actionLabel(code: string) {
  return labels[code] ?? code;
}

function tone(code: string) {
  if (code === "kyc.pass") return "bg-emerald-50 text-emerald-800 ring-emerald-200";
  if (code === "kyc.fail" || code === "incident") return "bg-red-50 text-red-800 ring-red-200";
  if (code === "episode.open") return "bg-sky-50 text-sky-800 ring-sky-200";
  return "bg-slate-100 text-slate-700 ring-slate-200";
}

function relative(iso: string) {
  const ms = Date.now() - new Date(iso).getTime();
  const min = Math.round(ms / 60000);
  if (min < 1) return "Just now";
  if (min < 60) return `${min} min ago`;
  const hr = Math.round(min / 60);
  if (hr < 24) return `${hr} hr ago`;
  const day = Math.round(hr / 24);
  if (day < 7) return `${day} day${day === 1 ? "" : "s"} ago`;
  return new Date(iso).toLocaleDateString();
}

function inRange(iso: string, from: string, to: string) {
  const at = new Date(iso).getTime();
  if (from) {
    const start = new Date(from);
    start.setHours(0, 0, 0, 0);
    if (at < start.getTime()) return false;
  }
  if (to) {
    const end = new Date(to);
    end.setHours(23, 59, 59, 999);
    if (at > end.getTime()) return false;
  }
  return true;
}

export function AdminAudit() {
  const [rows, setRows] = useState<AuditDto[]>([]);
  const [error, setError] = useState("");
  const [action, setAction] = useState("");
  const [from, setFrom] = useState("");
  const [to, setTo] = useState("");

  useEffect(() => {
    api.get<AuditDto[]>("/admin/audit")
      .then((r) => setRows(r.data))
      .catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);

  const visible = useMemo(
    () => rows.filter((r) => (!action || r.action === action) && inRange(r.at, from, to)),
    [rows, action, from, to]
  );

  return (
    <div>
      <div className="mb-6">
        <h2 className="text-2xl font-semibold text-slate-900">Activity log</h2>
        <p className="mt-1 text-sm text-slate-500">Who added an elder, opened care, logged an incident, or decided KYC.</p>
      </div>

      <div className="mb-5 rounded-2xl border border-slate-200 bg-white p-4 shadow-sm">
        <div className="mb-3 flex flex-wrap gap-2">
          {actions.map((a) => (
            <button
              key={a.code || "all"}
              type="button"
              onClick={() => setAction(a.code)}
              className={`rounded-full px-3 py-1 text-sm ${action === a.code ? "bg-brand-600 text-white" : "bg-slate-100 text-slate-700 hover:bg-slate-200"}`}
            >
              {a.label}
            </button>
          ))}
        </div>
        <div className="flex flex-wrap items-end gap-3">
          <label className="text-xs text-slate-500">
            From
            <input type="date" className="mt-1 block rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800" value={from} onChange={(e) => setFrom(e.target.value)} />
          </label>
          <label className="text-xs text-slate-500">
            To
            <input type="date" className="mt-1 block rounded-lg border border-slate-200 px-3 py-2 text-sm text-slate-800" value={to} onChange={(e) => setTo(e.target.value)} />
          </label>
          {(action || from || to) && (
            <button type="button" className="text-sm text-brand-700" onClick={() => { setAction(""); setFrom(""); setTo(""); }}>
              Clear filters
            </button>
          )}
        </div>
      </div>

      {error && <p className="mb-3 text-sm text-red-600">{error}</p>}

      {visible.length === 0 && !error && (
        <div className="rounded-2xl border border-dashed border-slate-200 bg-white px-6 py-12 text-center">
          <p className="text-sm text-slate-500">No activity matches these filters.</p>
        </div>
      )}

      <ul className="space-y-3">
        {visible.map((r) => (
          <li key={r.id} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
            <div className="flex flex-wrap items-start justify-between gap-2">
              <span className={`rounded-full px-3 py-1 text-xs font-semibold ring-1 ${tone(r.action)}`}>{actionLabel(r.action)}</span>
              <p className="text-xs text-slate-500" title={new Date(r.at).toLocaleString()}>
                {relative(r.at)} · {new Date(r.at).toLocaleString()}
              </p>
            </div>
            <p className="mt-3 text-sm text-slate-800">
              <span className="font-medium">{r.userName}</span>
              {r.elderName ? <> · Elder {r.elderName}</> : null}
              {r.ip ? <> · {r.ip}</> : null}
            </p>
          </li>
        ))}
      </ul>
    </div>
  );
}
