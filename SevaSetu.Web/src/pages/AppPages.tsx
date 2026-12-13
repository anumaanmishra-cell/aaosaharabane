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

function PhotoThumb({ id, kind, path = "photos" }: { id: number; kind: string; path?: "photos" | "kyc-docs" }) {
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

function visitLabel(s: ShiftDto) {
  if (s.visitStatus == null) return "Scheduled";
  return visitStatus[s.visitStatus] ?? "Scheduled";
}

function formatWhen(iso?: string | null) {
  if (!iso) return "";
  return new Date(iso).toLocaleString();
}

export function FamilyHome() {
  const [elders, setElders] = useState<ElderDto[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [name, setName] = useState("");
  const [age, setAge] = useState("78");
  const [gender, setGender] = useState("Male");
  const [address, setAddress] = useState("");
  const [conditions, setConditions] = useState("");
  const [allergies, setAllergies] = useState("");
  const [emergency, setEmergency] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");

  async function load() {
    const [e, ep, s] = await Promise.all([
      api.get<ElderDto[]>("/family/elders"),
      api.get<EpisodeDto[]>("/episodes"),
      api.get<SosEventDto[]>("/family/sos")
    ]);
    setElders(e.data);
    setEpisodes(ep.data);
    setSos(s.data);
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);

  async function add(ev: FormEvent) {
    ev.preventDefault();
    setError("");
    setNotice("");
    try {
      await api.post("/family/elders", {
        fullName: name,
        age: Number(age),
        gender,
        address,
        city: "Delhi NCR",
        conditions: conditions || null,
        allergies: allergies || null,
        emergencyContact: emergency || null,
        consentHealth: true,
        consentPhotos: false
      });
      setName("");
      setConditions("");
      setAllergies("");
      setEmergency("");
      setAddress("");
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function raiseSos(el: ElderDto) {
    setError("");
    setNotice("");
    try {
      await api.post(`/elders/${el.id}/sos`, { elderId: el.id, ok: false });
      setNotice(`SOS recorded for ${el.fullName}.`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="Home" subtitle="Elders in your family, SOS alerts, and open care episodes." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <Card>
        <p className="mb-3 text-sm font-medium text-slate-800">Add elder</p>
        <form onSubmit={add} className="grid gap-2 sm:grid-cols-2">
          <input className={fieldClass} placeholder="Full name" value={name} onChange={(e) => setName(e.target.value)} required />
          <input className={fieldClass} placeholder="Age" value={age} onChange={(e) => setAge(e.target.value)} required inputMode="numeric" />
          <select className={fieldClass} value={gender} onChange={(e) => setGender(e.target.value)}>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
            <option value="Other">Other</option>
          </select>
          <input className={fieldClass} placeholder="Emergency contact" value={emergency} onChange={(e) => setEmergency(e.target.value)} />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Address" value={address} onChange={(e) => setAddress(e.target.value)} required />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Medical conditions" value={conditions} onChange={(e) => setConditions(e.target.value)} />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Allergies" value={allergies} onChange={(e) => setAllergies(e.target.value)} />
          <div className="sm:col-span-2">
            <button className={btnPrimary}>Save</button>
          </div>
        </form>
      </Card>
      {elders.length === 0 ? (
        <EmptyState>No elders yet. Add one above.</EmptyState>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {elders.map((el) => (
            <li key={el.id}>
              <Card>
                <p className="text-lg font-semibold text-slate-900">{el.fullName}</p>
                <p className="mt-1 text-sm text-slate-600">
                  {el.gender ?? "—"} · {el.age} yrs
                </p>
                {el.conditions && <p className="mt-1 text-sm text-slate-600">{el.conditions}</p>}
                {el.allergies && <p className="text-xs text-slate-500">Allergies: {el.allergies}</p>}
                <button type="button" className={`${btnDanger} mt-3`} onClick={() => raiseSos(el)}>
                  SOS
                </button>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">SOS alerts</h3>
        {sos.length === 0 ? (
          <EmptyState>No SOS events yet.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {sos.map((s) => (
              <li key={s.id}>
                <Card className="flex items-center justify-between py-3">
                  <div>
                    <p className="font-medium text-slate-900">{s.elderName}</p>
                    <p className="text-xs text-slate-500">{formatWhen(s.at)}</p>
                  </div>
                  <Badge tone={s.ok ? "emerald" : "red"}>{s.ok ? "I am ok" : "SOS"}</Badge>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Episodes</h3>
        {episodes.length === 0 ? (
          <EmptyState>No care episodes yet. Book from Find care.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {episodes.map((ep) => (
              <li key={ep.id}>
                <Card>
                  <Link className="font-medium text-brand-700" to={`/family/episodes/${ep.id}`}>
                    {ep.elderName} · {ep.planTemplate}
                  </Link>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}

export function FamilySearch() {
  const [elders, setElders] = useState<ElderDto[]>([]);
  const [caregivers, setCaregivers] = useState<DirectoryCaregiverDto[]>([]);
  const [agencies, setAgencies] = useState<DirectoryAgencyDto[]>([]);
  const [elderId, setElderId] = useState("");
  const [caregiverId, setCaregiverId] = useState("");
  const [agencyId, setAgencyId] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  useEffect(() => {
    Promise.all([
      api.get<ElderDto[]>("/family/elders"),
      api.get<DirectoryCaregiverDto[]>("/directory/caregivers"),
      api.get<DirectoryAgencyDto[]>("/directory/agencies")
    ])
      .then(([e, c, a]) => {
        setElders(e.data);
        setCaregivers(c.data);
        setAgencies(a.data);
        if (e.data[0]) setElderId(String(e.data[0].id));
      })
      .catch((err) => setError(err.message));
  }, []);

  async function book(caregiverId: number | null, agencyId: number | null, instant: boolean) {
    setError("");
    setNotice("");
    const start = new Date();
    start.setHours(start.getHours() + 3);
    const end = new Date(start.getTime() + 8 * 3600000);
    try {
      await api.post("/family/requests", {
        elderId: Number(elderId),
        caregiverId,
        agencyId,
        mode: 0,
        startAt: start.toISOString(),
        endAt: end.toISOString(),
        instantBook: instant
      });
      setNotice(instant ? "Shift booked." : "Request sent.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="Find care" subtitle="Request or instantly book a KYC-passed caregiver or agency." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <select className={fieldClass} value={elderId} onChange={(e) => setElderId(e.target.value)}>
        {elders.map((e) => (
          <option key={e.id} value={e.id}>
            {e.fullName}
          </option>
        ))}
      </select>
      <Card className="space-y-3">
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Caregiver</p>
        <SearchableSelect
          placeholder="Type to find a caregiver"
          value={caregiverId}
          onChange={setCaregiverId}
          options={caregivers.map((c) => ({
            id: String(c.id),
            label: c.fullName,
            hint: `${caregiverKind[c.kind] ?? ""} · ₹${c.hourlyRate}/hr · ${c.city}`
          }))}
        />
        <div className="flex flex-wrap gap-2">
          <button className={btnSecondary} disabled={!caregiverId} onClick={() => book(Number(caregiverId), null, false)}>
            Request
          </button>
          <button className={btnPrimary} disabled={!caregiverId} onClick={() => book(Number(caregiverId), null, true)}>
            Instant book
          </button>
        </div>
      </Card>
      <Card className="space-y-3">
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Agency</p>
        <SearchableSelect
          placeholder="Type to find an agency"
          value={agencyId}
          onChange={setAgencyId}
          options={agencies.map((a) => ({
            id: String(a.id),
            label: a.name,
            hint: `₹${a.hourlyRate}/hr · ${a.city}`
          }))}
        />
        <button className={btnPrimary} disabled={!agencyId} onClick={() => book(null, Number(agencyId), false)}>
          Request agency
        </button>
      </Card>
    </div>
  );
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
          <button
            className={btnSecondary}
            onClick={() =>
              act(() =>
                api.post(`/episodes/${episodeId}/mar`, { drug: "Amlodipine", dose: "5mg", scheduledAt: new Date().toISOString(), status: 0, witnessName: "Nurse" })
              )
            }
          >
            MAR given
          </button>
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
        <button
          className={`${btnSecondary} mb-3`}
          onClick={() =>
            act(() =>
              api.post(`/episodes/${episodeId}/invoices`, {
                periodStart: new Date().toISOString(),
                periodEnd: new Date().toISOString(),
                hoursOrDays: 8,
                liveIn: false
              })
            )
          }
        >
          Issue invoice
        </button>
        <ul className="space-y-2 text-sm">
          {invoices.map((inv) => (
            <li key={inv.id} className="flex flex-wrap items-center justify-between gap-2">
              <span>
                {inv.number} · ₹{inv.total} · {inv.paymentStatus === 1 ? "Paid" : "Unpaid"} · {inv.gstEnabledSnapshot ? "GST" : "simple bill"}
              </span>
              <button className={btnSecondary} onClick={() => act(() => api.put(`/invoices/${inv.id}/pay`, { mode: 1 }))}>
                Mark UPI
              </button>
            </li>
          ))}
        </ul>
      </Card>
    </div>
  );
}

export function InboxPage() {
  const [rows, setRows] = useState<CareRequestDto[]>([]);
  const [staff, setStaff] = useState<{ id: number; fullName: string }[]>([]);
  const [staffId, setStaffId] = useState("");
  const [error, setError] = useState("");
  const [kycLock, setKycLock] = useState(false);
  const { role } = useAuth();
  const { t } = useT();
  useEffect(() => {
    let cancelled = false;
    (async () => {
      if (role === "Caregiver") {
        const kyc = await api.get<MyKycDto>("/me/kyc");
        if (cancelled) return;
        if (kyc.data.status !== 1) {
          setKycLock(true);
          return;
        }
      }
      api
        .get<CareRequestDto[]>("/requests")
        .then((r) => setRows(r.data))
        .catch((e) => setError(e.message));
      if (role === "AgencyAdmin") {
        api.get<{ id: number; fullName: string }[]>("/agency/staff").then((s) => {
          setStaff(s.data);
          if (s.data[0]) setStaffId(String(s.data[0].id));
        });
      }
    })().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
    return () => {
      cancelled = true;
    };
  }, [role]);
  if (kycLock) {
    return (
      <div>
        <PageHeader title="Requests" subtitle={t("kycLocked")} />
        <Link className="text-brand-700" to="/caregiver/kyc">
          {t("kyc")}
        </Link>
      </div>
    );
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Requests" subtitle="Accept or decline incoming care requests." />
      <Err error={error} />
      {role === "AgencyAdmin" && (
        <select className={fieldClass} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
      )}
      {rows.length === 0 ? (
        <EmptyState>No open requests.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id}>
              <Card className="flex flex-wrap items-center justify-between gap-3">
                <p className="text-sm text-slate-800">
                  {r.elderName} · {requestStatus[r.status]}
                </p>
                <div className="flex gap-2">
                  <button
                    className={btnPrimary}
                    onClick={() => api.post(`/requests/${r.id}/respond`, null, { params: { accept: true, staffCaregiverId: staffId || undefined } }).then(() => location.reload())}
                  >
                    Accept
                  </button>
                  <button className={btnDanger} onClick={() => api.post(`/requests/${r.id}/respond`, null, { params: { accept: false } }).then(() => location.reload())}>
                    Decline
                  </button>
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function CaregiverHome() {
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [blocks, setBlocks] = useState<{ id: number; startAt: string; endAt: string }[]>([]);
  const [startAt, setStartAt] = useState("");
  const [endAt, setEndAt] = useState("");
  const [error, setError] = useState("");
  const { t } = useT();
  async function load() {
    const [s, e, b] = await Promise.all([api.get<ShiftDto[]>("/shifts"), api.get<EpisodeDto[]>("/episodes"), api.get<{ id: number; startAt: string; endAt: string }[]>("/calendar/blocks")]);
    setShifts(s.data);
    setEpisodes(e.data);
    setBlocks(b.data);
  }
  useEffect(() => {
    load().catch((err) => setError(err instanceof Error ? err.message : "Failed"));
  }, []);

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
      <PageHeader title="My shifts" subtitle="Check in and out of your own visits." />
      <Err error={error} />
      {shifts.length === 0 ? (
        <EmptyState>No shifts on your roster.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {shifts.map((s) => (
            <li key={s.id}>
              <Card className="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <p className="text-sm font-medium text-slate-800">{formatWhen(s.slotStart)}</p>
                  <Link className="text-sm text-brand-700" to={`/caregiver/episodes/${s.episodeId}`}>
                    Open episode
                  </Link>
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  <Badge tone={visitTone(s.visitStatus)}>{visitLabel(s)}</Badge>
                  {s.visitStatus !== 1 && s.visitStatus !== 2 && (
                    <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-in`, {}))}>
                      Check in
                    </button>
                  )}
                  {s.visitStatus === 1 && (
                    <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-out`, {}))}>
                      Check out
                    </button>
                  )}
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <Card>
        <form
          className="space-y-2"
          onSubmit={(e) => {
            e.preventDefault();
            act(() => api.post("/calendar/block", { startAt: new Date(startAt).toISOString(), endAt: new Date(endAt).toISOString() }));
          }}
        >
          <p className="font-medium text-slate-800">{t("blockLeave")}</p>
          <input className={fieldClass} type="datetime-local" value={startAt} onChange={(e) => setStartAt(e.target.value)} required />
          <input className={fieldClass} type="datetime-local" value={endAt} onChange={(e) => setEndAt(e.target.value)} required />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {blocks.map((b) => (
            <li key={b.id}>
              {formatWhen(b.startAt)} → {formatWhen(b.endAt)}
            </li>
          ))}
        </ul>
      </Card>
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Episodes</h3>
        {episodes.length === 0 ? (
          <EmptyState>No episodes assigned.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {episodes.map((e) => (
              <li key={e.id}>
                <Card>
                  <Link className="font-medium text-brand-700" to={`/caregiver/episodes/${e.id}`}>
                    {e.elderName}
                  </Link>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}

const kycKinds = [
  { kind: "Aadhaar", label: "Aadhaar photo" },
  { kind: "Selfie", label: "Face photo" },
  { kind: "Pan", label: "PAN photo (optional)" },
  { kind: "Certificate", label: "Nursing certificate (optional)" }
];

function kycTone(status: number): "amber" | "emerald" | "red" {
  if (status === 1) return "emerald";
  if (status === 2) return "red";
  return "amber";
}

export function CaregiverKyc() {
  const { t } = useT();
  const [pack, setPack] = useState<MyKycDto | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState("");
  async function load() {
    const r = await api.get<MyKycDto>("/me/kyc");
    setPack(r.data);
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  async function upload(kind: string, file: File | undefined) {
    if (!file) return;
    setError("");
    setBusy(kind);
    const body = new FormData();
    body.append("file", file);
    body.append("kind", kind);
    try {
      await api.post("/me/kyc", body);
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy("");
    }
  }
  if (!pack) return <Err error={error} />;
  return (
    <div className="space-y-4">
      <PageHeader
        title={t("kyc")}
        subtitle={pack.agencyHandles ? t("agencyKyc") : "Upload identity and certificates for review."}
      />
      <Badge tone={kycTone(pack.status)}>
        {kycStatus[pack.status] ?? pack.status}
        {pack.status === 2 && pack.reason ? ` · ${pack.reason}` : ""}
      </Badge>
      <Err error={error} />
      {kycKinds.map((slot) => (
        <Card key={slot.kind}>
          <form
            className="space-y-2"
            onSubmit={(e) => {
              e.preventDefault();
              const input = (e.target as HTMLFormElement).elements.namedItem("file") as HTMLInputElement;
              upload(slot.kind, input.files?.[0]);
            }}
          >
            <p className="font-medium text-slate-800">{slot.label}</p>
            <input name="file" type="file" accept="image/jpeg,image/png,image/webp" required />
            <button className={btnPrimary} disabled={busy === slot.kind}>
              {t("save")}
            </button>
          </form>
        </Card>
      ))}
      <div className="flex flex-wrap gap-3">
        {pack.documents.map((d) => (
          <div key={d.id}>
            <p className="text-xs text-slate-500">{d.label}</p>
            <PhotoThumb id={d.id} kind={d.kind} path="kyc-docs" />
          </div>
        ))}
      </div>
    </div>
  );
}

export function AgencyHome() {
  const [occ, setOcc] = useState<{ hoursRostered: number; hoursBilled: number } | null>(null);
  const [staff, setStaff] = useState<{ id: number; fullName: string; kind: number; kycStatus: number }[]>([]);
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [staffId, setStaffId] = useState("");
  const [branches, setBranches] = useState<{ id: number; name: string; city: string }[]>([]);
  const [consumables, setConsumables] = useState<{ id: number; elderId: number; item: string; quantity: number }[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [branchName, setBranchName] = useState("");
  const [branchCity, setBranchCity] = useState("Delhi NCR");
  const [item, setItem] = useState("Gloves");
  const [qty, setQty] = useState("1");
  const [elderId, setElderId] = useState("");
  const [error, setError] = useState("");
  const { t } = useT();

  async function load() {
    const [o, s, sh, b, c, e] = await Promise.all([
      api.get("/agency/occupancy"),
      api.get<{ id: number; fullName: string; kind: number; kycStatus: number }[]>("/agency/staff"),
      api.get<ShiftDto[]>("/shifts"),
      api.get<{ id: number; name: string; city: string }[]>("/agency/branches"),
      api.get<{ id: number; elderId: number; item: string; quantity: number }[]>("/agency/consumables"),
      api.get<EpisodeDto[]>("/episodes")
    ]);
    setOcc(o.data);
    setStaff(s.data);
    setShifts(sh.data);
    setBranches(b.data);
    setConsumables(c.data);
    setEpisodes(e.data);
    if (s.data[0] && !staffId) setStaffId(String(s.data[0].id));
    if (e.data[0] && !elderId) setElderId(String(e.data[0].elderId));
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);

  return (
    <div className="space-y-6">
      <PageHeader title="Agency" subtitle="Staff, occupancy, replacements, branches, and consumables." />
      <Err error={error} />
      {occ && (
        <Card>
          <p className="text-sm text-slate-600">
            Hours rostered <span className="font-medium text-slate-900">{occ.hoursRostered}</span> · billed{" "}
            <span className="font-medium text-slate-900">{occ.hoursBilled}</span>
          </p>
        </Card>
      )}
      <ul className="grid gap-2 sm:grid-cols-2">
        {staff.map((s) => (
          <li key={s.id}>
            <Card className="flex items-center justify-between py-3">
              <span className="text-sm text-slate-800">{s.fullName}</span>
              <Badge tone={kycTone(s.kycStatus)}>{kycStatus[s.kycStatus] ?? s.kycStatus}</Badge>
            </Card>
          </li>
        ))}
      </ul>
      <Card>
        <p className="mb-2 font-medium text-slate-800">{t("replace")}</p>
        <select className={`${fieldClass} mb-3`} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
        <ul className="space-y-2">
          {shifts.map((s) => (
            <li key={s.id} className="flex flex-wrap items-center justify-between gap-2 text-sm">
              <span>
                {s.caregiverName} · {formatWhen(s.slotStart)}
              </span>
              <div className="flex items-center gap-2">
                <Badge tone={visitTone(s.visitStatus)}>{visitLabel(s)}</Badge>
                <button
                  className={btnSecondary}
                  onClick={() => api.post(`/shifts/${s.id}/replace`, { newCaregiverId: Number(staffId) }).then(load).catch((err) => setError(err.message))}
                >
                  {t("replace")}
                </button>
              </div>
            </li>
          ))}
        </ul>
      </Card>
      <Card>
        <form
          className="space-y-2"
          onSubmit={async (e) => {
            e.preventDefault();
            await api.post("/agency/branches", { name: branchName, city: branchCity });
            setBranchName("");
            await load();
          }}
        >
          <p className="font-medium text-slate-800">{t("branches")}</p>
          <input className={fieldClass} placeholder="Name" value={branchName} onChange={(e) => setBranchName(e.target.value)} required />
          <input className={fieldClass} placeholder="City" value={branchCity} onChange={(e) => setBranchCity(e.target.value)} required />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {branches.map((b) => (
            <li key={b.id}>
              {b.name} · {b.city}
            </li>
          ))}
        </ul>
      </Card>
      <Card>
        <form
          className="space-y-2"
          onSubmit={async (e) => {
            e.preventDefault();
            await api.post("/agency/consumables", { elderId: Number(elderId), item, quantity: Number(qty) });
            await load();
          }}
        >
          <p className="font-medium text-slate-800">{t("consumables")}</p>
          <select className={fieldClass} value={elderId} onChange={(e) => setElderId(e.target.value)}>
            {episodes.map((ep) => (
              <option key={ep.id} value={ep.elderId}>
                {ep.elderName}
              </option>
            ))}
          </select>
          <input className={fieldClass} value={item} onChange={(e) => setItem(e.target.value)} required />
          <input className={fieldClass} value={qty} onChange={(e) => setQty(e.target.value)} />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {consumables.map((c) => (
            <li key={c.id}>
              {c.item} × {c.quantity}
            </li>
          ))}
        </ul>
      </Card>
    </div>
  );
}

export function GstForm() {
  const { t } = useT();
  const [gstEnabled, setGstEnabled] = useState(false);
  const [gstin, setGstin] = useState("");
  const [legalName, setLegalName] = useState("");
  const [address, setAddress] = useState("");
  const [pan, setPan] = useState("");
  const [sac, setSac] = useState("9993");
  const [interState, setInterState] = useState(false);
  const [gstRate, setGstRate] = useState("18");
  const [placeId, setPlaceId] = useState("");
  const [prefix, setPrefix] = useState("SS");
  const [states, setStates] = useState<{ id: string; label: string }[]>([]);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  useEffect(() => {
    api
      .get<{
        gstEnabled: boolean;
        gstin?: string | null;
        legalName?: string | null;
        address?: string | null;
        pan?: string | null;
        sac: string;
        interState: boolean;
        gstRatePercent: number;
        placeOfSupplyStateId?: number | null;
        invoicePrefix?: string | null;
      }>("/me/gst")
      .then((r) => {
        setGstEnabled(r.data.gstEnabled);
        setGstin(r.data.gstin ?? "");
        setLegalName(r.data.legalName ?? "");
        setAddress(r.data.address ?? "");
        setPan(r.data.pan ?? "");
        setSac(r.data.sac || "9993");
        setInterState(r.data.interState);
        setGstRate(String(r.data.gstRatePercent || 18));
        setPlaceId(r.data.placeOfSupplyStateId ? String(r.data.placeOfSupplyStateId) : "");
        setPrefix(r.data.invoicePrefix || "SS");
      })
      .catch((err) => setError(err.message));
  }, []);
  useEffect(() => {
    api
      .get<{ id: number; name: string; iso2?: string }[]>("/geo/countries")
      .then(async (r) => {
        const india = r.data.find((c) => c.iso2 === "IN") ?? r.data[0];
        if (!india) return;
        const statesRes = await api.get<{ id: number; name: string }[]>("/geo/states", { params: { countryId: india.id } });
        setStates(statesRes.data.map((s) => ({ id: String(s.id), label: s.name })));
      })
      .catch(() => undefined);
  }, []);
  const rate = Number(gstRate) || 0;
  const half = Math.round((rate / 2) * 100) / 100;
  const taxHint = !gstEnabled
    ? "New bills will be a bill of supply (no GST)."
    : interState
      ? `New tax invoices will charge IGST ${rate}%.`
      : `New tax invoices will charge CGST ${half}% + SGST ${rate - half}%.`;
  return (
    <div>
      <PageHeader title={t("gst")} subtitle="These settings snapshot onto new invoices." />
      <Card>
        <form
          className="space-y-3"
          onSubmit={async (e) => {
            e.preventDefault();
            setError("");
            setSaved("");
            try {
              await api.put("/me/gst", {
                gstEnabled,
                gstin,
                legalName,
                address,
                pan,
                sac,
                interState,
                gstRatePercent: Number(gstRate),
                placeOfSupplyStateId: placeId ? Number(placeId) : null,
                invoicePrefix: prefix
              });
              setSaved("Saved. New invoices will snapshot this GST setting.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }}
        >
          <Err error={error} />
          {saved && <p className="text-sm text-emerald-700">{saved}</p>}
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={gstEnabled} onChange={(e) => setGstEnabled(e.target.checked)} />
            Charge GST on new tax invoices
          </label>
          <label className="block text-xs font-medium text-slate-600">GSTIN {gstEnabled ? "(required)" : ""}</label>
          <input className={fieldClass} placeholder="22AAAAA0000A1Z5" value={gstin} onChange={(e) => setGstin(e.target.value.toUpperCase())} maxLength={15} required={gstEnabled} />
          <label className="block text-xs font-medium text-slate-600">PAN {gstEnabled ? "(required)" : ""}</label>
          <input className={fieldClass} placeholder="ABCDE1234F" value={pan} onChange={(e) => setPan(e.target.value.toUpperCase())} maxLength={10} required={gstEnabled} />
          <label className="block text-xs font-medium text-slate-600">Legal name</label>
          <input className={fieldClass} placeholder="Legal name" value={legalName} onChange={(e) => setLegalName(e.target.value)} />
          <label className="block text-xs font-medium text-slate-600">Address on invoice</label>
          <input className={fieldClass} placeholder="Address" value={address} onChange={(e) => setAddress(e.target.value)} />
          <label className="block text-xs font-medium text-slate-600">SAC (nursing / health services)</label>
          <input className={fieldClass} placeholder="9993" value={sac} onChange={(e) => setSac(e.target.value)} maxLength={6} />
          <label className="block text-xs font-medium text-slate-600">Invoice prefix</label>
          <input className={fieldClass} placeholder="SS" value={prefix} onChange={(e) => setPrefix(e.target.value.toUpperCase())} maxLength={8} />
          <label className="block text-xs font-medium text-slate-600">Place of supply (state)</label>
          <SearchableSelect options={states} value={placeId} onChange={setPlaceId} placeholder="Search state" />
          <p className="text-xs font-medium text-slate-600">Supply type</p>
          <div className="flex gap-4 text-sm">
            <label className="flex items-center gap-2">
              <input type="radio" name="supply" checked={!interState} onChange={() => setInterState(false)} />
              Intra-state (CGST + SGST)
            </label>
            <label className="flex items-center gap-2">
              <input type="radio" name="supply" checked={interState} onChange={() => setInterState(true)} />
              Inter-state (IGST)
            </label>
          </div>
          {gstEnabled && (
            <>
              <label className="block text-xs font-medium text-slate-600">GST rate %</label>
              <input className={fieldClass} placeholder="18" value={gstRate} onChange={(e) => setGstRate(e.target.value)} inputMode="decimal" />
            </>
          )}
          <p className="text-sm text-slate-600">{taxHint}</p>
          <button className={btnPrimary}>{t("save")}</button>
        </form>
      </Card>
    </div>
  );
}

export function ElderHome() {
  const { t } = useT();
  const [elder, setElder] = useState<ElderDto | null>(null);
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [episodeId, setEpisodeId] = useState<number | null>(null);
  const [stars, setStars] = useState("5");
  const [comment, setComment] = useState("");
  const [msg, setMsg] = useState("");
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<ElderMeDto>("/me/elder");
    setElder(r.data.elder);
    setSos(r.data.sos);
    setEpisodeId(r.data.episodeId ?? null);
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);
  async function ping(ok: boolean) {
    if (!elder) return;
    setError("");
    await api.post(`/elders/${elder.id}/sos`, { elderId: elder.id, ok });
    setMsg(ok ? t("iamOk") : t("sos"));
    await load();
  }
  return (
    <div className="mx-auto max-w-sm space-y-4 pt-4">
      <PageHeader title={elder?.fullName ?? t("elderHome")} subtitle={elder ? `${elder.gender ?? "—"} · ${elder.age} yrs` : undefined} />
      <Err error={error} />
      {msg && <p className="text-center text-sm text-emerald-700">{msg}</p>}
      <button className="w-full rounded-2xl bg-red-600 py-6 text-xl font-semibold text-white" onClick={() => ping(false).catch((e) => setError(e.message))}>
        {t("sos")}
      </button>
      <button className="w-full rounded-2xl bg-brand-600 py-6 text-xl font-semibold text-white" onClick={() => ping(true).catch((e) => setError(e.message))}>
        {t("iamOk")}
      </button>
      {episodeId && (
        <Card>
          <p className="mb-2 text-sm font-medium">{t("rateCare")}</p>
          <form
            className="space-y-2"
            onSubmit={async (e) => {
              e.preventDefault();
              setError("");
              try {
                await api.post(`/episodes/${episodeId}/rate`, { stars: Number(stars), comment: comment || null });
                setMsg("Thank you for the rating.");
              } catch (err) {
                setError(err instanceof Error ? err.message : "Failed");
              }
            }}
          >
            <select className={fieldClass} value={stars} onChange={(e) => setStars(e.target.value)}>
              {[5, 4, 3, 2, 1].map((n) => (
                <option key={n} value={n}>
                  {n} stars
                </option>
              ))}
            </select>
            <input className={fieldClass} placeholder="Comment" value={comment} onChange={(e) => setComment(e.target.value)} />
            <button className={btnPrimary}>Save rating</button>
          </form>
        </Card>
      )}
      {sos.length === 0 ? (
        <EmptyState>No alerts recorded yet.</EmptyState>
      ) : (
        <ul className="space-y-2 text-left">
          {sos.map((s) => (
            <li key={s.id}>
              <Card className="flex items-center justify-between py-3">
                <span className="text-xs text-slate-500">{formatWhen(s.at)}</span>
                <Badge tone={s.ok ? "emerald" : "red"}>{s.ok ? t("iamOk") : t("sos")}</Badge>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function HospitalHome() {
  const [elderQ, setElderQ] = useState("");
  const [elders, setElders] = useState<{ id: number; fullName: string; age: number; city: string; familyName: string }[]>([]);
  const [elderId, setElderId] = useState("");
  const [diagnosis, setDiagnosis] = useState("");
  const [meds, setMeds] = useState("");
  const [followUp, setFollowUp] = useState("");
  const [staffId, setStaffId] = useState("");
  const [staff, setStaff] = useState<{ id: number; fullName: string; kycStatus: number }[]>([]);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  useEffect(() => {
    api.get<{ id: number; fullName: string; kycStatus: number }[]>("/org/staff").then((r) => {
      const passed = r.data.filter((s) => s.kycStatus === 1);
      setStaff(passed);
    }).catch(() => undefined);
  }, []);
  useEffect(() => {
    if (elderQ.trim().length < 2) {
      setElders([]);
      return;
    }
    api
      .get<{ id: number; fullName: string; age: number; city: string; familyName: string }[]>("/org/elders", { params: { q: elderQ.trim() } })
      .then((r) => setElders(r.data))
      .catch(() => setElders([]));
  }, [elderQ]);
  return (
    <div className="space-y-6">
      <PageHeader title="Hospital discharge" subtitle="Search the elder by name, save diagnosis and meds, optionally assign hospital staff." />
      <Err error={error} />
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      <Card>
        <form
          className="space-y-3"
          onSubmit={async (e) => {
            e.preventDefault();
            setError("");
            setSaved("");
            try {
              await api.post("/hospital/packet", {
                elderId: Number(elderId),
                diagnosis,
                meds,
                followUpOn: followUp ? new Date(followUp).toISOString() : null,
                caregiverId: staffId ? Number(staffId) : null
              });
              setSaved("Discharge packet saved.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }}
        >
          <label className="block text-xs font-medium text-slate-600">Search elder name</label>
          <input className={fieldClass} placeholder="Type 2+ letters" value={elderQ} onChange={(e) => setElderQ(e.target.value)} />
          <SearchableSelect
            options={elders.map((el) => ({ id: String(el.id), label: el.fullName, hint: `${el.age} yrs · ${el.familyName} · ${el.city}` }))}
            value={elderId}
            onChange={setElderId}
            placeholder="Pick elder"
          />
          <textarea className={fieldClass} placeholder="Diagnosis" value={diagnosis} onChange={(e) => setDiagnosis(e.target.value)} required />
          <textarea className={fieldClass} placeholder="Medicines / chart" value={meds} onChange={(e) => setMeds(e.target.value)} required />
          <label className="block text-xs font-medium text-slate-600">Follow-up date</label>
          <input className={fieldClass} type="date" value={followUp} onChange={(e) => setFollowUp(e.target.value)} />
          <select className={fieldClass} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
            <option value="">Assign hospital caregiver (optional)</option>
            {staff.map((s) => (
              <option key={s.id} value={s.id}>
                {s.fullName}
              </option>
            ))}
          </select>
          <button className={btnPrimary} disabled={!elderId}>
            Save packet
          </button>
        </form>
      </Card>
      <p className="text-sm text-slate-600">
        Open <Link className="text-brand-700" to="/hospital/visits">Visits</Link> for caregivers registered under this hospital.
      </p>
    </div>
  );
}

export function FamilyBills() {
  const [rows, setRows] = useState<InvoiceDto[]>([]);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [optOut, setOptOut] = useState(false);
  useEffect(() => {
    api.get<InvoiceDto[]>("/invoices").then((r) => setRows(r.data)).catch((e) => setError(e.message));
    api.get<{ optOut: boolean }>("/me/whatsapp-opt-out").then((r) => setOptOut(r.data.optOut)).catch((e) => setError(e.message));
  }, []);
  async function toggleWhatsApp() {
    setError("");
    setNotice("");
    try {
      const next = !optOut;
      const r = await api.put<{ optOut: boolean }>("/me/whatsapp-opt-out", {}, { params: { optOut: next } });
      setOptOut(r.data.optOut);
      setNotice(r.data.optOut ? "WhatsApp reminders turned off." : "WhatsApp reminders turned on.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  async function exportData() {
    setError("");
    setNotice("");
    try {
      const r = await api.get("/family/export", { responseType: "blob" });
      const blob = new Blob([r.data], { type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "aaosaharabane-export.xlsx";
      a.click();
      URL.revokeObjectURL(url);
      setNotice("Excel file downloaded.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Bills" subtitle="Invoices for your family episodes." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <div className="flex flex-wrap gap-2">
        <button className={btnSecondary} onClick={() => toggleWhatsApp()}>
          {optOut ? "Opt back in to WhatsApp" : "Opt out of WhatsApp"}
        </button>
        <button className={btnSecondary} onClick={() => exportData()}>
          Export my data
        </button>
      </div>
      {rows.length === 0 ? (
        <EmptyState>No invoices yet.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id}>
              <Card>
                {r.number} · ₹{r.total} {r.isCommission ? "(commission)" : ""}
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
