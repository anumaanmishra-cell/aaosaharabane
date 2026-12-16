import { FormEvent, useEffect, useState } from "react";
import { Link, useNavigate, useParams } from "react-router-dom";
import { api, cachedGet, invalidateGet } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, btnDanger, btnPrimary, fieldClass } from "../components/ui";
import { useT } from "../i18n";
import { OfflineAadhaarForm, aadhaarSourceLabel } from "../components/OfflineAadhaarForm";
import { caregiverKind, kycStatus, type KycDocDto, type OrgKycPackDto } from "../api/types";
import { DocTile, DocumentViewer } from "./AdminKycPages";

function tone(status: number): "amber" | "emerald" | "red" {
  if (status === 1) return "emerald";
  if (status === 2) return "red";
  return "amber";
}

export function AdminUsersPage() {
  const [rows, setRows] = useState<{ id: string; fullName: string; email: string; phone: string; isActive: boolean; role: string }[]>([]);
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<typeof rows>("/admin/users");
    setRows(r.data);
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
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
  const [rows, setRows] = useState<{ kind: string; id: number; name: string; city: string; status: number; documentCount: number }[]>([]);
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
                <p className="text-sm text-slate-500">{r.kind} · {r.city} · {r.documentCount} docs</p>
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
      <p className="text-sm text-slate-600">CIN {pack.cin ?? "—"} · Clinical nursing claimed: {pack.claimsClinicalNursing ? "yes" : "no"}</p>
      <p className="text-sm text-slate-600">Licence {pack.clinicalLicenceNo ?? "—"} · {pack.clinicalLicenceAuthority ?? "—"}</p>
      <p className="text-sm text-slate-600">Signer Aadhaar {pack.signerAadhaar ?? "—"} · {aadhaarSourceLabel(pack.aadhaarSource)}{pack.aadhaarVerifiedName ? ` · ${pack.aadhaarVerifiedName}` : ""}{pack.aadhaarVerifiedAt ? ` · ${pack.aadhaarVerifiedAt.slice(0, 10)}` : ""}</p>
      <OrgPassChecklist pack={pack} />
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
  const [claims, setClaims] = useState(false);
  const [licenceNo, setLicenceNo] = useState("");
  const [licenceAuthority, setLicenceAuthority] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState("");
  async function load(fresh = false) {
    if (fresh) invalidateGet("/me/org-kyc");
    const data = await cachedGet<OrgKycPackDto>("/me/org-kyc");
    setPack(data);
    setClaims(!!data.claimsClinicalNursing);
    setLicenceNo(data.clinicalLicenceNo ?? "");
    setLicenceAuthority(data.clinicalLicenceAuthority ?? "");
  }
  async function saveLicence(e: FormEvent) {
    e.preventDefault();
    setError("");
    try {
      const r = await api.post<OrgKycPackDto>("/me/org-licence", { claimsClinicalNursing: claims, clinicalLicenceNo: licenceNo || null, clinicalLicenceAuthority: licenceAuthority || null });
      invalidateGet("/me/org-kyc");
      setPack(r.data);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  useEffect(() => {
    load().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  async function confirmDoc(id: number) {
    setError("");
    try {
      await api.post(`/me/org-kyc/${id}/confirm`);
      await load(true);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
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
      await api.post("/me/org-kyc", body);
      await load(true);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy("");
    }
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Organisation KYC" subtitle="Upload GST, PAN, optional CIN / shop / clinical licence. Directory listing waits for platform Pass. This is not a government badge." />
      <Err error={error} />
      {pack && <Badge tone={tone(pack.status)}>{kycStatus[pack.status] ?? pack.status}</Badge>}
      {pack?.reason && <p className="text-sm text-red-700">{pack.reason}</p>}
      <p className="text-sm text-slate-600">GSTIN on file: {pack?.gstin ?? "—"}</p>
      <OfflineAadhaarForm verifiedAt={pack?.aadhaarVerifiedAt} verifiedName={pack?.aadhaarVerifiedName} masked={pack?.signerAadhaar} onDone={() => load(true)} />
      <form className="space-y-2" onSubmit={saveLicence}>
        <label className="flex items-start gap-2 text-sm text-slate-700">
          <input type="checkbox" checked={claims} onChange={(e) => setClaims(e.target.checked)} />
          This organisation provides clinical nursing
        </label>
        {claims && (
          <>
            <input className={fieldClass} placeholder="Clinical establishment or nursing-home licence number" value={licenceNo} onChange={(e) => setLicenceNo(e.target.value)} required />
            <input className={fieldClass} placeholder="Issuing authority" value={licenceAuthority} onChange={(e) => setLicenceAuthority(e.target.value)} required />
          </>
        )}
        <button className={btnPrimary}>Save licence</button>
      </form>
      {["gst", "pan", "cin", "shop", "clinical", "police"].map((k) => (
        <label key={k} className="block text-sm">
          {k} {busy === k ? "…" : ""}
          <input className="mt-1 block" type="file" accept="image/jpeg,image/png,image/webp" onChange={(e) => upload(k, e.target.files?.[0])} />
        </label>
      ))}
      <ul className="space-y-3">
        {pack?.documents.map((d) => (
          <li key={d.id} className="rounded-xl border border-slate-100 p-3">
            <p className="text-sm text-slate-800">{d.label}</p>
            <OrgPhoto id={d.id} />
            {d.detailsMatch ? (
              <p className="mt-2 text-xs font-medium text-emerald-700">Details match this document</p>
            ) : (
              <button type="button" className={`${btnPrimary} mt-2`} onClick={() => confirmDoc(d.id)}>
                Details match this document
              </button>
            )}
          </li>
        ))}
      </ul>
    </div>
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
  const blocks: string[] = [];
  if (!pack.gstin?.trim()) blocks.push("GSTIN on the profile");
  if (!pack.documents.some((d) => d.kind === "Gst" && d.detailsMatch)) blocks.push("A GST certificate confirmed to match the GSTIN");
  if (pack.claimsClinicalNursing) {
    if (!pack.clinicalLicenceNo?.trim()) blocks.push("Clinical establishment or nursing-home licence number");
    if (!pack.clinicalLicenceAuthority?.trim()) blocks.push("Licence issuing authority");
    if (!pack.documents.some((d) => d.kind === "Clinical" && d.detailsMatch)) blocks.push("A clinical certificate confirmed to match the licence");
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

function OrgPhoto({ id }: { id: number }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    api.get(`/org-docs/${id}`, { responseType: "blob" }).then((r) => {
      url = URL.createObjectURL(r.data);
      setSrc(url);
    }).catch(() => undefined);
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [id]);
  if (!src) return null;
  return <img src={src} alt="" className="mt-2 h-24 w-24 rounded-xl object-cover" />;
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
