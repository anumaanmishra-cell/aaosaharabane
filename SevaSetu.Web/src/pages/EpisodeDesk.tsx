import { FormEvent, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, SearchableSelect, btnDanger, btnPrimary, btnSecondary, fieldClass, visitTone } from "../components/ui";
import { useT } from "../i18n";
import type {
  AdlDto,
  CareLogDto,
  CareRequestDto,
  DirectoryAgencyDto,
  DirectoryCaregiverDto,
  ElderDto,
  ElderMeDto,
  EpisodeDto,
  IncidentDto,
  InvoiceDto,
  MarDto,
  MyKycDto,
  ShiftDto,
  SosEventDto,
  VitalDto
} from "../api/types";
import { caregiverKind, kycStatus, requestStatus, visitStatus } from "../api/types";
import { OfflineAadhaarForm } from "../components/OfflineAadhaarForm";
import { AccountDeleteBar } from "../pages/CompliancePages";

import { PhotoThumb, formatWhen, visitLabel } from "../components/pageBits";
import { PayQr } from "./ChargesPage";

async function openBill(id: number) {
  const r = await api.get<string>(`/invoices/${id}/html`, { responseType: "text" });
  const page = window.open("", "_blank");
  if (!page) return;
  page.document.open();
  page.document.write(r.data);
  page.document.close();
}

export function EpisodeDesk({ prefix }: { prefix: string }) {
  const { id } = useParams();
  const episodeId = Number(id);
  const [ep, setEp] = useState<EpisodeDto | null>(null);
  const [logs, setLogs] = useState<CareLogDto[]>([]);
  const [vitals, setVitals] = useState<VitalDto[]>([]);
  const [adl, setAdl] = useState<AdlDto[]>([]);
  const [mar, setMar] = useState<MarDto[]>([]);
  const [incidents, setIncidents] = useState<IncidentDto[]>([]);
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [invoices, setInvoices] = useState<InvoiceDto[]>([]);
  const [billService, setBillService] = useState("0");
  const [billQty, setBillQty] = useState("8");
  const [photos, setPhotos] = useState<{ id: number; kind: string; url: string }[]>([]);
  const [ratings, setRatings] = useState<{ stars: number; comment?: string | null }[]>([]);
  const [score, setScore] = useState("6");
  const [stars, setStars] = useState("5");
  const [error, setError] = useState("");
  const [myCaregiverId, setMyCaregiverId] = useState<number | null>(null);
  const { role } = useAuth();
  const { t } = useT();

  async function load() {
    const [e, l, v, a, m, i, s, inv, p, r] = await Promise.all([
      api.get<EpisodeDto>(`/episodes/${episodeId}`),
      api.get<CareLogDto[]>(`/episodes/${episodeId}/logs`),
      api.get<VitalDto[]>(`/episodes/${episodeId}/vitals`),
      api.get<AdlDto[]>(`/episodes/${episodeId}/adl`),
      api.get<MarDto[]>(`/episodes/${episodeId}/mar`),
      api.get<IncidentDto[]>(`/episodes/${episodeId}/incidents`),
      api.get<ShiftDto[]>("/shifts", { params: { episodeId } }),
      api.get<InvoiceDto[]>("/invoices", { params: { episodeId } }),
      api.get<{ id: number; kind: string; url: string }[]>(`/episodes/${episodeId}/photos`),
      api.get<{ stars: number; comment?: string | null }[]>(`/episodes/${episodeId}/ratings`)
    ]);
    setEp(e.data);
    setLogs(l.data);
    setVitals(v.data);
    setAdl(a.data);
    setMar(m.data);
    setIncidents(i.data);
    setShifts(s.data);
    setInvoices(inv.data);
    setPhotos(p.data);
    setRatings(r.data);
    if (role === "Caregiver") {
      try {
        const kyc = await api.get<MyKycDto>("/me/kyc");
        setMyCaregiverId(kyc.data.caregiverId);
      } catch {
        /* check-in buttons stay hidden until we know the caregiver id */
      }
    }
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, [episodeId, role]);

  async function act(fn: () => Promise<unknown>) {
    setError("");
    try {
      await fn();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <Link to={prefix} className="text-sm text-brand-700">
        ← Back
      </Link>
      <PageHeader title={ep ? `${ep.elderName}` : "Episode"} subtitle={ep ? ep.planTemplate : undefined} />
      <Err error={error} />
      <Card>
        <p className="mb-2 font-medium text-slate-800">Today’s comfort (1–10)</p>
        <form
          className="flex gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            act(() => api.post(`/episodes/${episodeId}/log`, { comfortScore: Number(score) }));
          }}
        >
          <input className="w-20 rounded-lg border border-slate-200 px-2 py-1 text-sm" value={score} onChange={(e) => setScore(e.target.value)} />
          <button className={btnPrimary}>Save log</button>
        </form>
        <div className="mt-3 flex flex-wrap gap-2">
          <button className={btnSecondary} onClick={() => act(() => api.post(`/episodes/${episodeId}/adl`, { activity: "Bathing" }))}>
            ADL bathing
          </button>
          {role === "Caregiver" && (
          <button
            className={btnSecondary}
            onClick={() =>
              act(() =>
                api.post(`/episodes/${episodeId}/mar`, { drug: "Amlodipine", dose: "5mg", scheduledAt: new Date().toISOString(), status: 0, witnessName: "Nurse" })
              )
            }
          >
            MAR given (nurses only)
          </button>
          )}
          <button className={btnSecondary} onClick={() => act(() => api.post(`/episodes/${episodeId}/incidents`, { kind: 0, note: "Near fall in corridor" }))}>
            Incident
          </button>
        </div>
      </Card>
      <Card>
        <p className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Last 14 days</p>
        {logs.length === 0 ? (
          <p className="text-sm text-slate-500">No logs yet.</p>
        ) : (
          <ul className="space-y-1 text-sm text-slate-700">
            {logs.map((l) => (
              <li key={l.id}>
                {l.logDate.slice(0, 10)} · comfort {l.comfortScore} {l.note ?? ""}
              </li>
            ))}
          </ul>
        )}
      </Card>
      <Card>
        <p className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Vitals</p>
        {vitals.length === 0 ? (
          <p className="text-sm text-slate-500">No vitals yet.</p>
        ) : (
          <ul className="space-y-1 text-sm text-slate-700">
            {vitals.map((v) => (
              <li key={v.id}>
                {v.logDate.slice(0, 10)} · {v.systolic}/{v.diastolic}
              </li>
            ))}
          </ul>
        )}
      </Card>
      <Card>
        <p className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Shifts</p>
        {shifts.length === 0 ? (
          <p className="text-sm text-slate-500">No shifts on this episode.</p>
        ) : (
          <ul className="space-y-2">
            {shifts.map((s) => {
              const mine = role === "Caregiver" && myCaregiverId === s.caregiverId;
              const familyOrAgency = role === "Family" || role === "AgencyAdmin";
              const inAt = s.checkInAt ? ` · in ${formatWhen(s.checkInAt)}` : "";
              const outAt = s.checkOutAt ? ` · out ${formatWhen(s.checkOutAt)}` : "";
              return (
                <li key={s.id} className="flex flex-wrap items-center justify-between gap-2 rounded-xl border border-slate-100 px-3 py-2">
                  <div>
                    <p className="text-sm font-medium text-slate-800">
                      {s.caregiverName} · {formatWhen(s.slotStart)}
                    </p>
                    <p className="text-xs text-slate-500">
                      {inAt}
                      {outAt}
                    </p>
                  </div>
                  <div className="flex flex-wrap items-center gap-2">
                    <Badge tone={visitTone(s.visitStatus)}>{visitLabel(s)}</Badge>
                    {mine && s.visitStatus !== 1 && s.visitStatus !== 2 && (
                      <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-in`, {}))}>
                        Check in
                      </button>
                    )}
                    {mine && s.visitStatus === 1 && (
                      <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-out`, {}))}>
                        Check out
                      </button>
                    )}
                    {familyOrAgency && (
                      <button className={btnSecondary} onClick={() => act(() => api.post(`/shifts/${s.id}/no-show`))}>
                        No-show
                      </button>
                    )}
                  </div>
                </li>
              );
            })}
          </ul>
        )}
      </Card>
      <Card>
        <p className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">MAR / ADL / incidents</p>
        <ul className="space-y-1 text-sm text-slate-700">
          {mar.map((m) => (
            <li key={m.id}>
              {m.drug} {m.dose}
            </li>
          ))}
          {adl.map((a) => (
            <li key={`a-${a.id}`}>{a.activity}</li>
          ))}
          {incidents.map((i) => (
            <li key={`i-${i.id}`}>{i.note}</li>
          ))}
          {mar.length + adl.length + incidents.length === 0 && <li className="text-slate-500">Nothing recorded yet.</li>}
        </ul>
      </Card>
      <Card>
        <p className="mb-3 text-sm font-medium text-slate-800">{t("woundPhoto")}</p>
        <form
          className="mb-3 flex flex-wrap gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            const input = (e.target as HTMLFormElement).elements.namedItem("photo") as HTMLInputElement;
            if (!input.files?.[0]) return;
            const body = new FormData();
            body.append("file", input.files[0]);
            body.append("kind", "Wound");
            act(() => api.post(`/episodes/${episodeId}/photos`, body));
          }}
        >
          <input name="photo" type="file" accept="image/jpeg,image/png,image/webp" />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="flex flex-wrap gap-3 text-sm">
          {photos.map((ph) => (
            <li key={ph.id}>
              <p>{ph.kind}</p>
              <PhotoThumb id={ph.id} kind={ph.kind} />
            </li>
          ))}
        </ul>
      </Card>
      {role === "Family" && ep && new Date(ep.startDate).getTime() <= Date.now() - 7 * 86400000 && ratings.length === 0 && (
        <Card>
          <form
            onSubmit={(e) => {
              e.preventDefault();
              act(() => api.post(`/episodes/${episodeId}/rate`, { stars: Number(stars) }));
            }}
          >
            <p className="mb-2 font-medium">{t("rateCare")}</p>
            <input className="w-16 rounded-lg border border-slate-200 px-2 py-1 text-sm" value={stars} onChange={(e) => setStars(e.target.value)} />
            <button className={`${btnPrimary} ml-2`}>{t("save")}</button>
          </form>
        </Card>
      )}
      {ratings.length > 0 && (
        <p className="text-sm text-slate-600">
          Rated {ratings[0].stars}★
        </p>
      )}
      <Card>
        <p className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Bills</p>
        <div className="mb-3 grid gap-2 sm:grid-cols-3">
          <select className={fieldClass} value={billService} onChange={(e) => setBillService(e.target.value)}>
            <option value="0">Hourly care</option>
            <option value="1">12-hour shift</option>
            <option value="2">Live-in day</option>
          </select>
          <input className={fieldClass} type="number" min="1" step="1" value={billQty} onChange={(e) => setBillQty(e.target.value)} />
          <button
            className={btnSecondary}
            onClick={() =>
              act(() =>
                api.post(`/episodes/${episodeId}/invoices`, {
                  periodStart: new Date().toISOString(),
                  periodEnd: new Date().toISOString(),
                  hoursOrDays: Number(billQty),
                  liveIn: billService === "2",
                  service: Number(billService)
                })
              )
            }
          >
            Issue invoice
          </button>
        </div>
        <ul className="space-y-3 text-sm">
          {invoices.map((inv) => (
            <li key={inv.id} className="rounded-xl border border-slate-100 p-3">
              <div className="flex flex-wrap items-center justify-between gap-2">
                <span>
                  {inv.number} · ₹{inv.total} · {inv.paymentStatus === 1 ? "Paid" : "Unpaid"} · {inv.isCommission ? "platform fee" : inv.gstEnabledSnapshot ? "GST" : "simple bill"}
                </span>
                <span className="flex gap-2">
                  <button type="button" className="text-brand-700" onClick={() => openBill(inv.id)}>Open bill</button>
                  {!inv.isCommission && (
                    <button className={btnSecondary} onClick={() => act(() => api.put(`/invoices/${inv.id}/pay`, { mode: 1 }))}>
                      Mark UPI
                    </button>
                  )}
                </span>
              </div>
              {!inv.isCommission && (inv.payeeName || inv.payeeUpi) && (
                <p className="mt-1 text-slate-600">Pay {inv.payeeName || "the biller"}{inv.payeeUpi ? ` · ${inv.payeeUpi}` : ""}{inv.paymentNote ? ` · ${inv.paymentNote}` : ""}</p>
              )}
              {!inv.isCommission && inv.hasPaymentQr && <PayQr path={`/invoices/${inv.id}/payment-qr`} label="Payment QR" />}
              {role !== "Family" && !inv.isCommission && (inv.platformFeeAmount ?? 0) > 0 && (
                <p className="mt-1 text-xs text-slate-500">
                  Staff share ₹{inv.staffShare} · organisation cut ₹{inv.orgCutAmount} ({inv.orgCutPercent}%) · platform fee ₹{inv.platformFeeAmount}
                </p>
              )}
            </li>
          ))}
        </ul>
      </Card>
    </div>
  );
}
