import { FormEvent, useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { api, cachedGet, invalidateGet } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, btnDanger, btnPrimary, fieldClass } from "../components/ui";
import { useT } from "../i18n";
import { aadhaarSourceLabel } from "../components/OfflineAadhaarForm";
import { caregiverKind, kycStatus, type KycDocDto, type OrgKycPackDto, type OrgKycQueueDto } from "../api/types";
import { DocTile, DocumentViewer } from "./AdminKycPages";
import { OrgKycStages, cinRequired, orgSubmitBlockers } from "../components/OrgKycStages";
import { ReviewerCheckList, orgCheckItems, orgReviewerBlockers } from "../components/ReviewerChecks";

function tone(status: number): "amber" | "emerald" | "red" {
  if (status === 1) return "emerald";
  if (status === 2) return "red";
  return "amber";
}

export function AdminUsersPage() {
  const { role } = useAuth();
  const [rows, setRows] = useState<{ id: string; fullName: string; email: string; phone: string; isActive: boolean; role: string }[]>([]);
  const [orgs, setOrgs] = useState<OrgKycQueueDto[]>([]);
  const [launch, setLaunch] = useState<{ demoLoginCount: number; demoLogins: string[]; seedDemoUsers: boolean; jwtKeyIsDevelopmentDefault: boolean; environment: string } | null>(null);
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<typeof rows>("/admin/users");
    setRows(r.data);
    const orgRows = await api.get<OrgKycQueueDto[]>("/admin/orgs").catch(() => ({ data: [] as OrgKycQueueDto[] }));
    setOrgs(orgRows.data);
    if (role === "PlatformAdmin") {
      const check = await api.get<typeof launch>("/admin/launch-check").catch(() => ({ data: null }));
      setLaunch(check.data);
    }
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [role]);
  async function toggle(id: string, isActive: boolean) {
    setError("");
    try {
      await api.post("/admin/users", { userId: id, isActive });
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    }
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Users" subtitle="Disable a login that should not stay on the service." />
      <Err error={error} />
      {launch && (
        <Card className="space-y-1 text-sm text-slate-700">
          <p className="font-medium text-slate-800">Launch check</p>
          <p>Demo logins found: {launch.demoLoginCount}{launch.demoLogins.length ? ` (${launch.demoLogins.join(", ")})` : ""}</p>
          <p>Seed demo users: {launch.seedDemoUsers ? "on" : "off"}</p>
          <p>Development JWT key: {launch.jwtKeyIsDevelopmentDefault ? "still in use" : "overridden"}</p>
          <p>Environment: {launch.environment}</p>
        </Card>
      )}
      <Card className="space-y-2">
        <p className="text-sm font-medium text-slate-800">Suspend an organisation</p>
        {orgs.length === 0 ? <p className="text-sm text-slate-500">No organisations to suspend.</p> : (
          <ul className="space-y-2">
            {orgs.map((org) => (
              <li key={`${org.kind}-${org.id}`} className="flex flex-wrap items-center justify-between gap-2 text-sm">
                <span>{org.name} · {org.kind}</span>
                <span className="flex gap-2">
                  <button className={btnDanger} onClick={() => api.post("/admin/orgs/suspend", { kind: org.kind, id: org.id, suspended: true }).then(() => setError("")).catch((e) => setError(e.message))}>Suspend</button>
                  <button className={btnPrimary} onClick={() => api.post("/admin/orgs/suspend", { kind: org.kind, id: org.id, suspended: false }).catch((e) => setError(e.message))}>Unsuspend</button>
                </span>
              </li>
            ))}
          </ul>
        )}
      </Card>
      <ul className="space-y-2">
        {rows.map((u) => (
          <li key={u.id}>
            <Card className="flex flex-wrap items-center justify-between gap-2 py-3">
              <div>
                <p className="text-sm font-medium text-slate-800">{u.fullName}</p>
                <p className="text-xs text-slate-500">
                  {u.role} · {u.email} · {u.phone}
                </p>
              </div>
              <button className={u.isActive ? btnDanger : btnPrimary} onClick={() => toggle(u.id, !u.isActive)}>
                {u.isActive ? "Disable" : "Enable"}
              </button>
            </Card>
          </li>
        ))}
      </ul>
    </div>
  );
}

export function AdminOrgQueue() {
  const [rows, setRows] = useState<OrgKycQueueDto[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    api.get<typeof rows>("/admin/orgs").then((r) => setRows(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  return (
    <div className="space-y-4">
      <PageHeader title="Agency and hospital KYC" subtitle="Open an organisation to review its documents and the caregivers who work there." />
      <Err error={error} />
      {rows.length === 0 ? <EmptyState>No organisations.</EmptyState> : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {rows.map((r) => (
            <li key={`${r.kind}-${r.id}`}>
              <Card>
                <p className="font-medium text-slate-900">{r.name}</p>
                <p className="text-sm text-slate-500">{r.kind} · {r.city} · {r.documentCount} docs{r.submittedAt ? " · Submitted" : r.status === 0 ? " · Not submitted" : ""}</p>
                <Badge tone={tone(r.status)}>{kycStatus[r.status] ?? r.status}</Badge>
                <Link className="mt-3 inline-block text-sm text-brand-700" to={`/admin/orgs/${r.kind}/${r.id}`}>Open</Link>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}

export function AdminOrgPack() {
  const { kind = "agency", id = "0" } = useParams();
  const [pack, setPack] = useState<OrgKycPackDto | null>(null);
  const [reason, setReason] = useState("");
  const [error, setError] = useState("");
  const [openDoc, setOpenDoc] = useState<KycDocDto | null>(null);
  function load() {
    return api.get<OrgKycPackDto>(`/admin/orgs/${kind}/${id}`).then((r) => setPack(r.data));
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [kind, id]);
  async function decide(status: number) {
    setError("");
    try {
      await api.post(`/admin/orgs/${kind}/${id}`, { status, reason: status === 2 ? reason : undefined });
      await load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    }
  }
  if (!pack) return <Err error={error} />;
  const staff = pack.staff ?? [];
  return (
    <div className="space-y-4">
      {openDoc && <DocumentViewer doc={openDoc} base="org-docs" onClose={() => setOpenDoc(null)} />}
      <Link className="text-sm text-brand-700" to="/admin/orgs">Back</Link>
      <PageHeader title={pack.name} subtitle={`${pack.legalName ?? ""} · GSTIN ${pack.gstin ?? "—"} · PAN ${pack.pan ?? "—"}`} />
      <Badge tone={tone(pack.status)}>{kycStatus[pack.status] ?? pack.status}</Badge>
      <Err error={error} />
      <p className="text-sm text-slate-600">Type {pack.entityType ?? "—"} · CIN {pack.cin ?? "—"} · Clinical nursing claimed: {pack.claimsClinicalNursing ? "yes" : "no"}</p>
      <p className="text-sm text-slate-600">Licence {pack.clinicalLicenceNo ?? "—"} · {pack.clinicalLicenceAuthority ?? "—"}{pack.clinicalLicenceExpiry ? ` · expires ${pack.clinicalLicenceExpiry.slice(0, 10)}` : ""}</p>
      <p className="text-sm text-slate-600">Authorised person {pack.authorisedPersonName ?? "—"} · {pack.authorisedPersonDesignation ?? "—"} · {pack.authorisedPersonMobile ?? "—"} · {pack.authorisedPersonEmail ?? "—"}</p>
      <p className="text-sm text-slate-600">Address {pack.address ?? ([pack.houseNumber, pack.line1, pack.city, pack.pincode].filter(Boolean).join(", ") || "—")}</p>
      <p className="text-sm text-slate-600">Submitted {pack.submittedAt ? pack.submittedAt.slice(0, 10) : "not yet"}</p>
      <p className="text-sm text-slate-600">Signer Aadhaar {pack.signerAadhaar ?? "—"} · {aadhaarSourceLabel(pack.aadhaarSource)}{pack.aadhaarVerifiedName ? ` · ${pack.aadhaarVerifiedName}` : ""}{pack.aadhaarVerifiedAt ? ` · ${pack.aadhaarVerifiedAt.slice(0, 10)}` : ""}</p>
      <OrgPassChecklist pack={pack} />
      <ReviewerCheckList
        items={orgCheckItems(pack)}
        checks={pack.reviewerChecks}
        savePath={`/admin/orgs/${kind}/${id}/checks`}
        locked={pack.status === 1}
        onSaved={() => load().catch((e) => setError(e instanceof Error ? e.message : "Failed"))}
      />
      <section>
        <h3 className="mb-2 font-semibold text-slate-900">Documents</h3>
        {pack.documents.length === 0 ? (
          <p className="text-sm text-slate-500">No documents uploaded.</p>
        ) : (
          <div className="grid gap-3 sm:grid-cols-2">
            {pack.documents.map((d) => (
              <div key={d.id}>
                <DocTile doc={d} base="org-docs" onOpen={() => setOpenDoc(d)} />
                <p className={`mt-1 text-xs ${d.detailsMatch ? "text-emerald-700" : "text-amber-800"}`}>
                  {d.detailsMatch ? "Confirmed" : "Not confirmed"}
                </p>
              </div>
            ))}
          </div>
        )}
      </section>
      <section>
        <h3 className="font-semibold text-slate-900">Caregivers</h3>
        <p className="mt-1 text-sm text-slate-500">Nurses, attendants, ayahs, and physios who work for this {pack.kind}.</p>
        {staff.length === 0 ? (
          <p className="mt-3 text-sm text-slate-500">No caregivers linked yet.</p>
        ) : (
          <ul className="mt-3 grid gap-3 sm:grid-cols-2">
            {staff.map((s) => (
              <li key={s.id} className="rounded-2xl border border-slate-200 bg-white p-4">
                <p className="font-medium text-slate-900">{s.fullName}</p>
                <p className="text-sm text-slate-600">{caregiverKind[s.kind] ?? s.kind}{s.phone ? ` · ${s.phone}` : ""}</p>
                <Badge tone={tone(s.kycStatus)}>{kycStatus[s.kycStatus] ?? s.kycStatus}</Badge>
                <Link className="mt-3 inline-block text-sm text-brand-700" to={`/admin/kyc/${s.id}`}>Review</Link>
              </li>
            ))}
          </ul>
        )}
      </section>
      <input className={fieldClass} placeholder="Fail reason" value={reason} onChange={(e) => setReason(e.target.value)} />
      <div className="flex gap-2">
        <button className="rounded-lg bg-emerald-600 px-4 py-2 text-sm text-white" onClick={() => decide(1)}>Pass</button>
        <button className="rounded-lg bg-red-600 px-4 py-2 text-sm text-white" onClick={() => decide(2)}>Fail</button>
      </div>
    </div>
  );
}

export function OrgVerifyPage() {
  const [pack, setPack] = useState<OrgKycPackDto | null>(null);
  const [error, setError] = useState("");
  async function load(fresh = false) {
    if (fresh) invalidateGet("/me/org-kyc");
    setPack(await cachedGet<OrgKycPackDto>("/me/org-kyc"));
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  return (
    <div className="space-y-4">
      <PageHeader title="Organisation KYC" subtitle="Complete one stage at a time. Save each section, upload the required documents, then submit for platform review. This is not a government badge." />
      <Err error={error} />
      {pack && <Badge tone={tone(pack.status)}>{kycStatus[pack.status] ?? pack.status}</Badge>}
      {pack?.reason && <p className="text-sm text-red-700">{pack.reason}</p>}
      {pack && <OrgKycStages pack={pack} onDone={() => load(true).catch((e) => setError(e instanceof Error ? e.message : "Failed"))} />}
      <OrgOpsForm />
    </div>
  );
}

function OrgOpsForm() {
  const [licence, setLicence] = useState("");
  const [sla, setSla] = useState("");
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  useEffect(() => {
    api.get<{ manpowerLicence?: string | null; slaNote?: string | null }>("/org/ops").then((r) => {
      setLicence(r.data.manpowerLicence ?? "");
      setSla(r.data.slaNote ?? "");
    }).catch(() => undefined);
  }, []);
  return (
    <Card className="space-y-2">
      <p className="font-medium text-slate-800">Manpower licence and SLA</p>
      <Err error={error} />
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      <input className={fieldClass} placeholder="Manpower agency licence" value={licence} onChange={(e) => setLicence(e.target.value)} />
      <textarea className={fieldClass} placeholder="SLA note" value={sla} onChange={(e) => setSla(e.target.value)} />
      <button className={btnPrimary} onClick={() => api.put("/org/ops", { manpowerLicence: licence, slaNote: sla }).then(() => setSaved("Saved.")).catch((e) => setError(e.message))}>Save</button>
    </Card>
  );
}

export function OrgKycBanner({ to }: { to: string }) {
  const { t } = useT();
  const [pack, setPack] = useState<OrgKycPackDto | null>(null);
  useEffect(() => {
    cachedGet<OrgKycPackDto>("/me/org-kyc").then(setPack).catch(() => undefined);
  }, []);
  if (!pack || pack.status === 1) return null;
  return (
    <Card>
      <p className="font-medium text-slate-800">{t("completeKyc")}</p>
      <p className="mt-1 text-sm text-slate-600">
        <Badge tone={tone(pack.status)}>{kycStatus[pack.status] ?? pack.status}</Badge>
        {pack.status === 2 && pack.reason ? ` ${pack.reason}` : ""}
      </p>
      <Link className={`${btnPrimary} mt-3 inline-flex`} to={to}>
        {t("completeKyc")}
      </Link>
    </Card>
  );
}

function OrgPassChecklist({ pack }: { pack: OrgKycPackDto }) {
  const blocks = orgSubmitBlockers(pack);
  if (!pack.submittedAt) blocks.unshift("The organisation submits the application");
  if (cinRequired(pack.entityType) && !pack.cin?.trim() && !blocks.includes("Save the CIN or LLPIN."))
    blocks.push("CIN or LLPIN");
  blocks.push(...orgReviewerBlockers(pack));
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

export function AccountDeleteBar() {
  const { logout } = useAuth();
  const navigate = useNavigate();
  const [error, setError] = useState("");
  async function del(e: FormEvent) {
    e.preventDefault();
    if (!window.confirm("Delete this account? Invoices may be kept for tax. Identity fields are cleared and login is disabled.")) return;
    setError("");
    try {
      await api.post("/me/delete");
      await logout();
      navigate("/login");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  return (
    <form onSubmit={del} className="space-y-2">
      <Err error={error} />
      <button className={btnDanger}>Delete my account</button>
    </form>
  );
}
