import { FormEvent, useEffect, useState } from "react";
import { Link, useLocation, useParams } from "react-router-dom";
import { api } from "../api/client";
import AddressFields, { emptyAddress, type AddressValue } from "../components/AddressFields";
import { Badge, Card, EmptyState, Err, PageHeader, SearchableSelect, btnPrimary, btnSecondary, fieldClass, visitTone } from "../components/ui";
import type { AdminKycPackDto, AdminKycQueueDto, InvoiceDto, StaffDto } from "../api/types";
import { caregiverKind, kycStatus, visitStatus } from "../api/types";
import { CouncilFields, IdentityFields } from "../components/IdentityFields";
import { OfflineAadhaarForm, aadhaarSourceLabel } from "../components/OfflineAadhaarForm";
import { kycKinds } from "../components/pageBits";
import { BackgroundForms } from "./caregiver/BackgroundForms";

interface ElderPick {
  id: number;
  fullName: string;
  age: number;
  city: string;
  familyId: number;
  familyName: string;
}
interface FamilyPick {
  id: number;
  fullName: string;
  phone: string;
  elders: ElderPick[];
}
interface OrgVisit {
  id: number;
  elderName: string;
  familyName: string;
  caregiverName: string;
  slotStart: string;
  slotEnd: string;
  status: number;
  checkInAt?: string | null;
  checkOutAt?: string | null;
  note?: string | null;
}
interface OrgFeedback {
  id: number;
  stars: number;
  comment?: string | null;
  raterRole: string;
  raterName: string;
  elderName: string;
  caregiverName: string;
  at: string;
}

function kycTone(status: number): "amber" | "emerald" | "red" {
  if (status === 1) return "emerald";
  if (status === 2) return "red";
  return "amber";
}

export function OrgStaffPage() {
  const location = useLocation();
  const staffBase = location.pathname.startsWith("/hospital") ? "/hospital" : "/agency";
  const [staff, setStaff] = useState<StaffDto[]>([]);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  const [fullName, setFullName] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [kind, setKind] = useState("0");
  const [years, setYears] = useState("3");
  const [languages, setLanguages] = useState("Hindi, English");
  const [gender, setGender] = useState("Female");
  const [hourly, setHourly] = useState("300");
  const [pan, setPan] = useState("");
  const [aadhaar, setAadhaar] = useState("");
  const [aadhaarConsent, setAadhaarConsent] = useState(false);
  const [idKind, setIdKind] = useState("aadhaar");
  const [altId, setAltId] = useState("");
  const [councilName, setCouncilName] = useState("");
  const [council, setCouncil] = useState("");
  const [councilExpiry, setCouncilExpiry] = useState("");
  const [nuid, setNuid] = useState("");
  const [liveInOk, setLiveInOk] = useState(true);
  const [address, setAddress] = useState<AddressValue>(emptyAddress);

  async function load() {
    const r = await api.get<StaffDto[]>("/org/staff");
    setStaff(r.data);
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);

  async function add(e: FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    try {
      await api.post("/org/staff", {
        fullName,
        phone,
        password,
        address,
        pan,
        aadhaar: idKind === "aadhaar" ? aadhaar : null,
        aadhaarConsent,
        idKind,
        altIdNumber: idKind === "aadhaar" ? null : altId,
        councilName: councilName || null,
        councilNumber: council || null,
        councilExpiry: councilExpiry || null,
        nuid: kind === "0" ? nuid || null : null,
        kind: Number(kind),
        years: Number(years),
        languages,
        gender,
        hourlyRate: Number(hourly),
        liveInOk
      });
      setSaved("Caregiver added. Complete their KYC from the list.");
      setFullName("");
      setPhone("");
      setPassword("");
      setPan("");
      setAadhaar("");
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="Staff" subtitle="Complete KYC for each caregiver, then Pass or Fail it." />
      <Err error={error} />
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      {staff.length === 0 ? (
        <EmptyState>No staff yet. Add a caregiver below.</EmptyState>
      ) : (
        <ul className="grid gap-2 sm:grid-cols-2">
          {staff.map((s) => (
            <li key={s.id}>
              <Card className="flex items-center justify-between py-3">
                <div>
                  <p className="text-sm text-slate-800">{s.fullName}</p>
                  <p className="text-xs text-slate-500">
                    {caregiverKind[s.kind] ?? s.kind}
                    {s.phone ? ` · ${s.phone}` : ""}
                  </p>
                </div>
                <div className="flex flex-col items-end gap-2">
                  <Badge tone={kycTone(s.kycStatus)}>{kycStatus[s.kycStatus] ?? s.kycStatus}</Badge>
                  {s.kycStatus !== 1 && (
                    <Link className="text-sm text-brand-700" to={`${staffBase}/kyc/${s.id}`}>
                      Complete KYC
                    </Link>
                  )}
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <Card>
        <p className="mb-3 font-medium text-slate-800">Add caregiver</p>
        <form className="space-y-3" onSubmit={add}>
          <input className={fieldClass} placeholder="Full name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
          <input className={fieldClass} placeholder="Mobile" value={phone} onChange={(e) => setPhone(e.target.value)} required />
          <input className={fieldClass} type="password" placeholder="Password" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={6} />
          <select className={fieldClass} value={kind} onChange={(e) => setKind(e.target.value)}>
            <option value="0">Nurse</option>
            <option value="1">Attendant</option>
            <option value="2">Ayah</option>
            <option value="3">Physio</option>
          </select>
          <input className={fieldClass} placeholder="Years" value={years} onChange={(e) => setYears(e.target.value)} inputMode="numeric" />
          <input className={fieldClass} placeholder="Languages" value={languages} onChange={(e) => setLanguages(e.target.value)} />
          <select className={fieldClass} value={gender} onChange={(e) => setGender(e.target.value)}>
            <option>Female</option>
            <option>Male</option>
            <option>Other</option>
          </select>
          <input className={fieldClass} placeholder="Hourly rate" value={hourly} onChange={(e) => setHourly(e.target.value)} inputMode="decimal" />
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={liveInOk} onChange={(e) => setLiveInOk(e.target.checked)} />
            Live-in ok
          </label>
          {(kind === "0" || kind === "3") && (
            <CouncilFields kind={kind} councilName={councilName} setCouncilName={setCouncilName} council={council} setCouncil={setCouncil} councilExpiry={councilExpiry} setCouncilExpiry={setCouncilExpiry} nuid={nuid} setNuid={setNuid} />
          )}
          <input className={fieldClass} placeholder="PAN" value={pan} onChange={(e) => setPan(e.target.value.toUpperCase())} required maxLength={10} />
          <IdentityFields idKind={idKind} setIdKind={setIdKind} aadhaar={aadhaar} setAadhaar={setAadhaar} aadhaarConsent={aadhaarConsent} setAadhaarConsent={setAadhaarConsent} altId={altId} setAltId={setAltId} consentLabel="Aadhaar consent" />
          <AddressFields value={address} onChange={setAddress} />
          <button className={btnPrimary}>Add caregiver</button>
        </form>
      </Card>
    </div>
  );
}

export function OrgKycQueue({ base }: { base: string }) {
  const [queue, setQueue] = useState<AdminKycQueueDto[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    api.get<AdminKycQueueDto[]>("/org/kyc").then((r) => setQueue(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  return (
    <div>
      <PageHeader title="KYC review" subtitle="Pending staff, including those who have not uploaded a document yet." />
      <Err error={error} />
      {queue.length === 0 ? (
        <EmptyState>No staff waiting. Add a caregiver, then complete their KYC.</EmptyState>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {queue.map((q) => (
            <li key={q.id}>
              <Card>
                <p className="font-semibold text-slate-900">{q.fullName}</p>
                <p className="text-sm text-slate-600">
                  {caregiverKind[q.kind] ?? q.kind} · {q.city}
                </p>
                <p className="text-sm text-slate-500">
                  {q.phone} · {q.documentCount} document{q.documentCount === 1 ? "" : "s"}
                </p>
                <Link className={`${btnPrimary} mt-3 inline-flex`} to={`${base}/kyc/${q.id}`}>
                  Review
                </Link>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function OrgKycPack({ base }: { base: string }) {
  const { id } = useParams();
  const [pack, setPack] = useState<AdminKycPackDto | null>(null);
  const [reason, setReason] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  function load() {
    if (!id) return;
    api.get<AdminKycPackDto>(`/org/kyc/${id}`).then((r) => setPack(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }
  useEffect(() => {
    load();
  }, [id]);
  async function decide(status: number) {
    if (!id) return;
    setError("");
    setBusy(true);
    try {
      await api.post(`/org/kyc/${id}`, { status, reason: status === 2 ? reason : undefined });
      load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  if (!pack) return <Err error={error} />;
  return (
    <div className="space-y-4">
      <Link className="text-sm text-brand-700" to={`${base}/kyc`}>
        Back to KYC
      </Link>
      <PageHeader title={pack.fullName} subtitle={`${pack.phone} · ${caregiverKind[pack.kind]}`} />
      <Badge tone={kycTone(pack.status)}>{kycStatus[pack.status] ?? pack.status}</Badge>
      <Err error={error} />
      {pack.status === 2 && pack.reason && <p className="text-sm text-red-800">Last fail reason: {pack.reason}</p>}
      <Card>
        <p className="text-sm text-slate-700">PAN {pack.pan ?? "—"} · Aadhaar {pack.aadhaar ?? "—"} · {aadhaarSourceLabel(pack.aadhaarSource)}{pack.aadhaarVerifiedName ? ` · ${pack.aadhaarVerifiedName}` : ""}</p>
        <p className="text-sm text-slate-700">{pack.kind === 3 ? "Physiotherapy council" : "Nursing council"} {pack.councilName ?? "—"} · {pack.kind === 3 ? "Reg. no." : "RN/RM"} {pack.councilNumber ?? "—"} · Expiry {pack.councilExpiry?.slice(0, 10) ?? "—"}{pack.kind === 0 ? ` · NUID ${pack.nuid ?? "—"}` : ""}</p>
        <p className="mt-1 text-sm text-slate-600">
          {[pack.houseNumber, pack.line1, pack.city, pack.state, pack.pincode].filter(Boolean).join(", ")}
        </p>
      </Card>
      <StaffKycEditor id={id ?? ""} pack={pack} onDone={load} />
      <StaffPassChecklist pack={pack} />
      <div className="grid gap-3 sm:grid-cols-2">
        {pack.documents.map((d) => (
          <OrgDocTile key={d.id} id={d.id} label={d.label} kind={d.kind} />
        ))}
      </div>
      <Card>
        <input className={`${fieldClass} mb-3`} placeholder="Fail reason (required when failing)" value={reason} onChange={(e) => setReason(e.target.value)} />
        <div className="flex gap-2">
          <button type="button" disabled={busy} className="rounded-lg bg-emerald-600 px-4 py-2 text-sm text-white disabled:opacity-50" onClick={() => decide(1)}>
            Pass
          </button>
          <button type="button" disabled={busy} className="rounded-lg bg-red-600 px-4 py-2 text-sm text-white disabled:opacity-50" onClick={() => decide(2)}>
            Fail
          </button>
        </div>
      </Card>
    </div>
  );
}

function StaffKycEditor({ id, pack, onDone }: { id: string; pack: AdminKycPackDto; onDone: () => void }) {
  const nursing = pack.kind === 0 || pack.kind === 3;
  const slots = kycKinds.filter((slot) => slot.kind !== "Certificate" || nursing);
  const base = `/org/staff/${id}/kyc`;
  const [name, setName] = useState(pack.councilName ?? "");
  const [number, setNumber] = useState(pack.councilNumber ?? "");
  const [expiry, setExpiry] = useState((pack.councilExpiry ?? "").slice(0, 10));
  const [nuid, setNuid] = useState(pack.nuid ?? "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState("");
  async function saveLicence(e: FormEvent) {
    e.preventDefault();
    setError("");
    try {
      await api.post(`/org/staff/${id}/practice-licence`, { councilName: name, councilNumber: number, councilExpiry: expiry, nuid: pack.kind === 0 ? nuid || null : null });
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  async function upload(kind: string, file: File | undefined) {
    if (!file) return;
    setBusy(kind);
    setError("");
    const body = new FormData();
    body.append("file", file);
    body.append("kind", kind);
    try {
      await api.post(base, body);
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy("");
    }
  }
  return (
    <div className="space-y-4">
      <Err error={error} />
      <OfflineAadhaarForm
        verifiedAt={pack.aadhaarVerifiedAt}
        verifiedName={pack.aadhaarVerifiedName}
        masked={pack.aadhaar}
        postTo={`/org/staff/${id}/aadhaar-offline`}
        onDone={onDone}
      />
      {nursing && (
        <Card>
          <form className="space-y-2" onSubmit={saveLicence}>
            <p className="font-medium text-slate-800">{pack.kind === 3 ? "State physiotherapy council" : "State nursing council"}</p>
            <input className={fieldClass} placeholder={pack.kind === 3 ? "Council name" : "State nursing council"} value={name} onChange={(e) => setName(e.target.value)} required />
            <input className={fieldClass} placeholder={pack.kind === 3 ? "Registration number" : "RN/RM number"} value={number} onChange={(e) => setNumber(e.target.value)} required />
            <input className={fieldClass} type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} required />
            {pack.kind === 0 && <input className={fieldClass} placeholder="NUID (optional)" value={nuid} onChange={(e) => setNuid(e.target.value)} />}
            <button className={btnPrimary}>Save licence</button>
          </form>
        </Card>
      )}
      <BackgroundForms nursing={nursing} education={pack.education ?? []} experience={pack.experience ?? []} onDone={onDone} base={base} />
      {slots.map((slot) => (
        <Card key={slot.kind}>
          <form
            className="space-y-2"
            onSubmit={(e) => {
              e.preventDefault();
              const input = (e.target as HTMLFormElement).elements.namedItem("file") as HTMLInputElement;
              upload(slot.kind, input.files?.[0]);
            }}
          >
            <p className="font-medium text-slate-800">
              {slot.kind === "Certificate" ? (pack.kind === 3 ? "State physiotherapy council certificate" : "State nursing council certificate") : slot.label}
            </p>
            <input name="file" type="file" accept="image/jpeg,image/png,image/webp" required />
            <button className={btnPrimary} disabled={busy === slot.kind}>Save</button>
          </form>
        </Card>
      ))}
    </div>
  );
}

function StaffPassChecklist({ pack }: { pack: AdminKycPackDto }) {
  const blocks: string[] = [];
  const clinical = pack.kind === 0 || pack.kind === 3;
  if (clinical) {
    if (!pack.councilName?.trim()) blocks.push(pack.kind === 3 ? "State physiotherapy council name" : "State nursing council name");
    if (!pack.councilNumber?.trim()) blocks.push(pack.kind === 3 ? "Physiotherapy council number" : "RN/RM number");
    const expiry = pack.councilExpiry?.slice(0, 10);
    const today = new Date().toISOString().slice(0, 10);
    if (!expiry || expiry < today) blocks.push("A council expiry that is today or later");
    if (!pack.documents.some((d) => d.kind === "Certificate")) blocks.push("Council certificate photo");
    if (!(pack.education ?? []).some((e) => e.detailsMatch && e.documentId))
      blocks.push(pack.kind === 3 ? "A confirmed physiotherapy qualification and certificate" : "A confirmed nursing qualification and certificate");
  }
  if ((pack.kind === 1 || pack.kind === 2) && !(pack.education ?? []).some((e) => e.detailsMatch && e.documentId) && !(pack.experience ?? []).some((e) => e.detailsMatch && e.documentId))
    blocks.push("A confirmed training certificate or work record");
  if ((pack.idKind ?? 0) === 0) {
    if (!pack.aadhaarVerifiedAt || !pack.aadhaarSource) blocks.push("UIDAI offline eKYC. Only the last 4 digits are stored.");
  } else if (!pack.altIdNumber?.trim()) {
    blocks.push("Passport, voter ID, or driving licence number");
  }
  if (blocks.length === 0) return <p className="text-sm text-emerald-700">Nothing is blocking Pass.</p>;
  return (
    <div className="rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-950">
      <p className="font-medium">Pass is blocked until:</p>
      <ul className="mt-1 list-disc pl-5">
        {blocks.map((b) => (
          <li key={b}>{b}</li>
        ))}
      </ul>
    </div>
  );
}

function OrgDocTile({ id, label, kind }: { id: number; label: string; kind: string }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    api.get(`/kyc-docs/${id}`, { responseType: "blob" }).then((r) => {
      url = URL.createObjectURL(r.data);
      setSrc(url);
    }).catch(() => undefined);
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [id]);
  return (
    <Card>
      <p className="mb-2 text-sm font-medium">{label}</p>
      {src ? <img src={src} alt={kind} className="max-h-48 w-full rounded object-contain" /> : <p className="text-xs text-slate-500">{kind}</p>}
    </Card>
  );
}

export function OrgAssignPage() {
  const [staff, setStaff] = useState<StaffDto[]>([]);
  const [staffId, setStaffId] = useState("");
  const [elderQ, setElderQ] = useState("");
  const [elders, setElders] = useState<ElderPick[]>([]);
  const [elderId, setElderId] = useState("");
  const [famQ, setFamQ] = useState("");
  const [families, setFamilies] = useState<FamilyPick[]>([]);
  const [startAt, setStartAt] = useState("");
  const [endAt, setEndAt] = useState("");
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");

  useEffect(() => {
    api.get<StaffDto[]>("/org/staff").then((r) => {
      const passed = r.data.filter((s) => s.kycStatus === 1);
      setStaff(passed);
      if (passed[0]) setStaffId(String(passed[0].id));
    }).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  useEffect(() => {
    if (elderQ.trim().length < 2) {
      setElders([]);
      return;
    }
    api.get<ElderPick[]>("/org/elders", { params: { q: elderQ.trim() } }).then((r) => setElders(r.data)).catch(() => setElders([]));
  }, [elderQ]);
  useEffect(() => {
    if (famQ.trim().length < 2) {
      setFamilies([]);
      return;
    }
    api.get<FamilyPick[]>("/org/families", { params: { q: famQ.trim() } }).then((r) => setFamilies(r.data)).catch(() => setFamilies([]));
  }, [famQ]);

  const elderOptions = [
    ...elders.map((e) => ({ id: String(e.id), label: e.fullName, hint: `${e.age} yrs · ${e.familyName} · ${e.city}` })),
    ...families.flatMap((f) => f.elders.map((e) => ({ id: String(e.id), label: e.fullName, hint: `Family ${f.fullName} · ${f.phone}` })))
  ];

  async function assign(e: FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    try {
      await api.post("/org/assign", {
        elderId: Number(elderId),
        caregiverId: Number(staffId),
        startAt: new Date(startAt).toISOString(),
        endAt: new Date(endAt).toISOString()
      });
      setSaved("Assigned. A scheduled visit was created.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-4">
      <PageHeader title="Assign care" subtitle="Search an elder by name, or a family by name or phone, then assign a KYC-passed caregiver." />
      <Err error={error} />
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      <Card>
        <form className="space-y-3" onSubmit={assign}>
          <label className="block text-xs font-medium text-slate-600">Search elder name (2+ letters)</label>
          <input className={fieldClass} placeholder="Elder name" value={elderQ} onChange={(e) => setElderQ(e.target.value)} />
          <label className="block text-xs font-medium text-slate-600">Or search family name / phone</label>
          <input className={fieldClass} placeholder="Family or phone" value={famQ} onChange={(e) => setFamQ(e.target.value)} />
          <SearchableSelect options={elderOptions} value={elderId} onChange={setElderId} placeholder="Pick elder" />
          <select className={fieldClass} value={staffId} onChange={(e) => setStaffId(e.target.value)} required>
            <option value="">KYC-passed caregiver</option>
            {staff.map((s) => (
              <option key={s.id} value={s.id}>
                {s.fullName}
              </option>
            ))}
          </select>
          {staff.length === 0 && <p className="text-sm text-amber-800">No passed staff yet. Add a caregiver and Pass KYC first.</p>}
          <input className={fieldClass} type="datetime-local" value={startAt} onChange={(e) => setStartAt(e.target.value)} required />
          <input className={fieldClass} type="datetime-local" value={endAt} onChange={(e) => setEndAt(e.target.value)} required />
          <button className={btnPrimary} disabled={!elderId || !staffId}>
            Assign
          </button>
        </form>
      </Card>
    </div>
  );
}

export function OrgVisitsPage() {
  const [staff, setStaff] = useState<StaffDto[]>([]);
  const [rows, setRows] = useState<OrgVisit[]>([]);
  const [caregiverId, setCaregiverId] = useState("");
  const [status, setStatus] = useState("");
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<OrgVisit[]>("/org/visits", {
      params: {
        caregiverId: caregiverId || undefined,
        status: status === "" ? undefined : Number(status)
      }
    });
    setRows(r.data);
  }
  useEffect(() => {
    api.get<StaffDto[]>("/org/staff").then((r) => setStaff(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [caregiverId, status]);
  return (
    <div className="space-y-4">
      <PageHeader title="Visits" subtitle="Visits by caregivers belonging to you." />
      <Err error={error} />
      <div className="grid gap-2 sm:grid-cols-2">
        <select className={fieldClass} value={caregiverId} onChange={(e) => setCaregiverId(e.target.value)}>
          <option value="">All caregivers</option>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
        <select className={fieldClass} value={status} onChange={(e) => setStatus(e.target.value)}>
          <option value="">All statuses</option>
          {visitStatus.map((label, i) => (
            <option key={i} value={i}>
              {label}
            </option>
          ))}
        </select>
      </div>
      {rows.length === 0 ? (
        <EmptyState>No visits for this filter.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((v) => (
            <li key={v.id}>
              <Card className="flex flex-wrap items-center justify-between gap-2 py-3">
                <div>
                  <p className="text-sm text-slate-800">
                    {v.elderName} · {v.caregiverName}
                  </p>
                  <p className="text-xs text-slate-500">
                    Family {v.familyName} · {new Date(v.slotStart).toLocaleString()}
                  </p>
                </div>
                <Badge tone={visitTone(v.status)}>{visitStatus[v.status] ?? v.status}</Badge>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function OrgFeedbackPage() {
  const [staff, setStaff] = useState<StaffDto[]>([]);
  const [rows, setRows] = useState<OrgFeedback[]>([]);
  const [caregiverId, setCaregiverId] = useState("");
  const [q, setQ] = useState("");
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<OrgFeedback[]>("/org/feedback", { params: { caregiverId: caregiverId || undefined, q: q.trim() || undefined } });
    setRows(r.data);
  }
  useEffect(() => {
    api.get<StaffDto[]>("/org/staff").then((r) => setStaff(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [caregiverId]);
  return (
    <div className="space-y-4">
      <PageHeader title="Feedback" subtitle="Ratings from family and elder for your caregivers." />
      <Err error={error} />
      <div className="grid gap-2 sm:grid-cols-2">
        <select className={fieldClass} value={caregiverId} onChange={(e) => setCaregiverId(e.target.value)}>
          <option value="">All caregivers</option>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
        <form
          className="flex gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            load().catch((err) => setError(err instanceof Error ? err.message : "Failed"));
          }}
        >
          <input className={fieldClass} placeholder="Elder or comment" value={q} onChange={(e) => setQ(e.target.value)} />
          <button className={btnSecondary} type="submit">
            Search
          </button>
        </form>
      </div>
      {rows.length === 0 ? (
        <EmptyState>No ratings yet.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id}>
              <Card>
                <p className="text-sm font-medium text-slate-800">
                  {r.stars}/5 · {r.elderName} · {r.caregiverName}
                </p>
                <p className="text-xs text-slate-500">
                  {r.raterRole} {r.raterName} · {new Date(r.at).toLocaleString()}
                </p>
                {r.comment && <p className="mt-1 text-sm text-slate-700">{r.comment}</p>}
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function OrgPaymentsPage() {
  const [rows, setRows] = useState<InvoiceDto[]>([]);
  const [q, setQ] = useState("");
  const [status, setStatus] = useState("");
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<InvoiceDto[]>("/org/invoices", {
      params: { q: q.trim() || undefined, paymentStatus: status === "" ? undefined : Number(status) }
    });
    setRows(r.data);
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [status]);
  return (
    <div className="space-y-4">
      <PageHeader title="Payments" subtitle="Paid or unpaid invoices for families and elders on your service. No online collection here." />
      <Err error={error} />
      <div className="grid gap-2 sm:grid-cols-2">
        <form
          className="flex gap-2"
          onSubmit={(e) => {
            e.preventDefault();
            load().catch((err) => setError(err instanceof Error ? err.message : "Failed"));
          }}
        >
          <input className={fieldClass} placeholder="Elder, family, or invoice no." value={q} onChange={(e) => setQ(e.target.value)} />
          <button className={btnSecondary} type="submit">
            Search
          </button>
        </form>
        <select className={fieldClass} value={status} onChange={(e) => setStatus(e.target.value)}>
          <option value="">All</option>
          <option value="0">Unpaid</option>
          <option value="1">Paid</option>
        </select>
      </div>
      {rows.length === 0 ? (
        <EmptyState>No invoices match.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((inv) => (
            <li key={inv.id}>
              <Card className="flex flex-wrap items-center justify-between gap-2 py-3">
                <div>
                  <p className="text-sm text-slate-800">
                    {inv.number} · {inv.elderName ?? "Elder"} · {inv.familyName ?? "Family"}
                  </p>
                  <p className="text-xs text-slate-500">
                    ₹{inv.total} · {inv.gstEnabledSnapshot ? "GST" : "simple bill"}
                  </p>
                </div>
                <Badge tone={inv.paymentStatus === 1 ? "emerald" : "amber"}>{inv.paymentStatus === 1 ? "Paid" : "Unpaid"}</Badge>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
