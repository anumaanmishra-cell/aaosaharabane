import { useEffect, useState } from "react";
import { api } from "../api/client";
import { Card, Err, PageHeader, btnPrimary, btnSecondary } from "../components/ui";

type Ticket = { id: number; kind: string; detail: string; status: string; openedAt: string; acknowledgedAt?: string | null; closedAt?: string | null };

export function AdminTickets() {
  const [rows, setRows] = useState<Ticket[]>([]);
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<Ticket[]>("/admin/tickets");
    setRows(r.data);
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  return (
    <div className="space-y-4">
      <PageHeader title="Requests" subtitle="Export, correction, deletion, and grievance tickets." />
      <Err error={error} />
      {rows.map((row) => (
        <Card key={row.id} className="space-y-2">
          <p className="text-sm font-medium text-slate-800">{row.kind} · {row.status}</p>
          <p className="text-sm text-slate-600">{row.detail}</p>
          <p className="text-xs text-slate-500">Opened {new Date(row.openedAt).toLocaleString()}{row.acknowledgedAt ? ` · acknowledged ${new Date(row.acknowledgedAt).toLocaleString()}` : ""}{row.closedAt ? ` · closed ${new Date(row.closedAt).toLocaleString()}` : ""}</p>
          <div className="flex gap-2">
            <button className={btnSecondary} onClick={() => api.post(`/admin/tickets/${row.id}`, {}, { params: { close: false } }).then(load).catch((e) => setError(e.message))}>Acknowledge</button>
            <button className={btnPrimary} onClick={() => api.post(`/admin/tickets/${row.id}`, {}, { params: { close: true } }).then(load).catch((e) => setError(e.message))}>Close</button>
          </div>
        </Card>
      ))}
    </div>
  );
}
