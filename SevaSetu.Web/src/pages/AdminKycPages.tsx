import { useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api/client";
import { Err } from "../components/ui";
import type { AdminKycPackDto, AdminKycQueueDto, EducationDto, ExperienceDto, KycDocDto } from "../api/types";
import { caregiverKind, kycStatus } from "../api/types";
import { aadhaarSourceLabel } from "../components/OfflineAadhaarForm";
import { caregiverPassBlockers, latestKycDocs } from "../components/KycStages";

function badgeClass(status: number) {
  if (status === 1) return "bg-emerald-50 text-emerald-800 ring-emerald-200";
  if (status === 2) return "bg-red-50 text-red-800 ring-red-200";
  return "bg-amber-50 text-amber-900 ring-amber-200";
}

async function blobUrl(id: number, base: string) {
  const r = await api.get(`/${base}/${id}`, { responseType: "blob" });
  return URL.createObjectURL(r.data);
}

async function downloadDoc(id: number, label: string, base: string) {
  const r = await api.get(`/${base}/${id}`, { params: { download: true }, responseType: "blob" });
  const url = URL.createObjectURL(r.data);
  const a = document.createElement("a");
  a.href = url;
  a.download = label.replace(/\s+/g, "_") || "document";
  a.click();
  URL.revokeObjectURL(url);
}

function Row({ label, value }: { label: string; value?: string | number | null }) {
  return (
    <div className="grid grid-cols-3 gap-2 border-b border-slate-100 py-2 last:border-0">
      <dt className="text-xs font-medium uppercase tracking-wide text-slate-500">{label}</dt>
      <dd className="col-span-2 text-sm text-slate-800">{value || "—"}</dd>
    </div>
  );
}

export function DocumentViewer({
  doc,
  onClose,
  base = "kyc-docs"
}: {
  doc: KycDocDto;
  onClose: () => void;
  base?: string;
}) {
  const [src, setSrc] = useState("");
  const [error, setError] = useState("");
  useEffect(() => {
    let url = "";
    blobUrl(doc.id, base)
      .then((u) => {
        url = u;
        setSrc(u);
      })
      .catch((e) => setError(e instanceof Error ? e.message : "Could not open document"));
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [doc.id, base]);
  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-slate-900/70 p-4" onClick={onClose}>
      <div className="flex max-h-[90vh] w-full max-w-3xl flex-col overflow-hidden rounded-2xl bg-white shadow-xl" onClick={(e) => e.stopPropagation()}>
        <div className="flex items-center justify-between border-b px-4 py-3">
          <div>
            <p className="font-semibold text-slate-800">{doc.label}</p>
            <p className="text-xs text-slate-500">{doc.kind}</p>
          </div>
          <div className="flex gap-2">
            <button
              type="button"
              className="rounded-lg border border-slate-200 px-3 py-1.5 text-sm text-slate-700 hover:bg-slate-50"
              onClick={() => downloadDoc(doc.id, doc.label, base)}
            >
              Download
            </button>
            <button type="button" className="rounded-lg bg-slate-800 px-3 py-1.5 text-sm text-white" onClick={onClose}>
              Close
            </button>
          </div>
        </div>
        <div className="flex min-h-[12rem] flex-1 items-center justify-center overflow-auto bg-slate-100 p-4">
          {error && <p className="text-sm text-red-600">{error}</p>}
          {!error && !src && <p className="text-sm text-slate-500">Opening…</p>}
          {src && (doc.contentType === "application/pdf" ? (
            <iframe title={doc.label} src={src} className="h-[70vh] w-full rounded border bg-white" />
          ) : (
            <img src={src} alt={doc.label} className="max-h-[70vh] max-w-full rounded object-contain shadow" />
          ))}
        </div>
      </div>
    </div>
  );
}

export function DocTile({ doc, onOpen, base = "kyc-docs" }: { doc: KycDocDto; onOpen: () => void; base?: string }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    blobUrl(doc.id, base).then((u) => {
      url = u;
      setSrc(u);
    }).catch(() => undefined);
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [doc.id, base]);
  return (
    <button
      type="button"
      onClick={onOpen}
      className="group overflow-hidden rounded-xl border border-slate-200 bg-white text-left shadow-sm transition hover:border-brand-400 hover:shadow"
    >
      {src && doc.contentType !== "application/pdf" ? (
        <img src={src} alt={doc.label} className="h-36 w-full object-cover" />
      ) : (
        <div className="flex h-36 items-center justify-center bg-slate-50 text-xs text-slate-400">{doc.contentType === "application/pdf" ? "PDF" : doc.kind}</div>
      )}
      <div className="flex items-center justify-between px-3 py-2">
        <span className="text-sm font-medium text-slate-800">{doc.label}</span>
        <span className="text-xs text-brand-700 group-hover:underline">View</span>
      </div>
    </button>
  );
}

export function AdminHome() {
  const [queue, setQueue] = useState<AdminKycQueueDto[]>([]);
  const [error, setError] = useState("");
  useEffect(() => {
    api.get<AdminKycQueueDto[]>("/admin/kyc").then((r) => setQueue(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, []);
  return (
    <div>
      <div className="mb-6">
        <h2 className="text-2xl font-semibold text-slate-900">KYC review</h2>
        <p className="mt-1 text-sm text-slate-500">Independent caregivers waiting for document verification.</p>
      </div>
      <Err error={error} />
      {queue.length === 0 && !error && (
        <div className="rounded-2xl border border-dashed border-slate-200 bg-white px-6 py-12 text-center">
          <p className="text-sm text-slate-500">No independent packs waiting.</p>
        </div>
      )}
      <ul className="grid gap-3 sm:grid-cols-2">
        {queue.map((q) => (
          <li key={q.id} className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
            <p className="text-lg font-semibold text-slate-900">{q.fullName}</p>
            <p className="mt-1 text-sm text-slate-600">
              {caregiverKind[q.kind] ?? q.kind} · {q.city}
            </p>
            <p className="text-sm text-slate-500">{q.phone} · {q.documentCount} document{q.documentCount === 1 ? "" : "s"}</p>
            <Link
              className="mt-4 inline-flex rounded-lg bg-brand-600 px-4 py-2 text-sm font-medium text-white hover:bg-brand-700"
              to={`/admin/kyc/${q.id}`}
            >
              Review
            </Link>
          </li>
        ))}
      </ul>
      <Link className="mt-6 inline-block text-sm text-brand-700" to="/admin/audit">
        Audit log
      </Link>
    </div>
  );
}

export function AdminKycPack() {
  const { id } = useParams();
  const [pack, setPack] = useState<AdminKycPackDto | null>(null);
  const [reason, setReason] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const [openDoc, setOpenDoc] = useState<KycDocDto | null>(null);
  const [showProfile, setShowProfile] = useState(true);

  function load() {
    if (!id) return;
    api.get<AdminKycPackDto>(`/admin/kyc/${id}`).then((r) => setPack(r.data)).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }
  useEffect(() => {
    load();
  }, [id]);

  async function decide(status: number) {
    if (!id) return;
    setError("");
    setBusy(true);
    try {
      await api.post(`/admin/kyc/${id}`, { status, reason: status === 2 ? reason : undefined });
      load();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy(false);
    }
  }

  if (!pack) return <Err error={error} />;
  const address = [pack.houseNumber, pack.line1, pack.line2, pack.nearby, pack.city, pack.district, pack.state, pack.country, pack.pincode]
    .filter((p) => p && String(p).trim())
    .join(", ");

  return (
    <div>
      {openDoc && <DocumentViewer doc={openDoc} onClose={() => setOpenDoc(null)} />}
      <Link className="mb-4 inline-block text-sm text-brand-700" to={pack.orgKind && pack.orgId ? `/admin/orgs/${pack.orgKind}/${pack.orgId}` : "/admin"}>
        {pack.orgName ? `← Back to ${pack.orgName}` : "← Back to queue"}
      </Link>
      <div className="mb-6 flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="text-2xl font-semibold text-slate-900">{pack.fullName}</h2>
          <p className="mt-1 text-sm text-slate-500">{pack.phone} · {caregiverKind[pack.kind]}</p>
          {pack.orgName && (
            <p className="mt-1 text-sm text-slate-600">Works for {pack.orgName}</p>
          )}
        </div>
        <span className={`rounded-full px-3 py-1 text-xs font-semibold ring-1 ${badgeClass(pack.status)}`}>
          {kycStatus[pack.status] ?? pack.status}
        </span>
      </div>
      <Err error={error} />
      {pack.status === 2 && pack.reason && (
        <p className="mb-4 rounded-lg bg-red-50 px-3 py-2 text-sm text-red-800">Last fail reason: {pack.reason}</p>
      )}

      <div className="grid gap-6 lg:grid-cols-2">
        <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
          <div className="mb-3 flex items-center justify-between">
            <h3 className="font-semibold text-slate-900">Profile details</h3>
            <button type="button" className="text-sm text-brand-700" onClick={() => setShowProfile((v) => !v)}>
              {showProfile ? "Hide" : "Open profile details"}
            </button>
          </div>
          {showProfile && (
            <dl>
              <Row label="Kind" value={`${caregiverKind[pack.kind] ?? pack.kind} · ${pack.years} years`} />
              <Row label="Languages" value={pack.languages} />
              <Row label="Gender" value={pack.gender} />
              <Row label="Rates" value={`₹${pack.hourlyRate}/hr · live-in ₹${pack.liveInDayRate}/day${pack.liveInOk ? "" : " · no live-in"}`} />
              <Row label="PAN" value={pack.pan} />
              <Row label="Aadhaar (last 4)" value={pack.aadhaar} />
              <Row label="Aadhaar check" value={pack.offlineEkycDone ? "UIDAI offline eKYC · Done" : aadhaarSourceLabel(pack.aadhaarSource)} />
              <Row label="Council stage" value={pack.kind === 1 || pack.kind === 2 ? "Not required" : pack.councilCompletedAt ? "Done" : "Not done"} />
              <Row label="Work experience" value={pack.isFresher == null ? "Not answered" : pack.isFresher ? "Skipped" : "Has worked"} />
              <Row label="Verified name" value={pack.aadhaarVerifiedName} />
              <Row label="Verified on" value={pack.aadhaarVerifiedAt?.slice(0, 10)} />
              <Row label="Other ID" value={pack.altIdNumber} />
              <Row label="Council" value={pack.councilName} />
              <Row label={pack.kind === 3 ? "Physiotherapy council no." : "RN/RM"} value={pack.councilNumber} />
              <Row label="Council expiry" value={pack.councilExpiry?.slice(0, 10)} />
              {pack.kind === 0 && <Row label="NUID" value={pack.nuid} />}
              <Row label="Police letter flag" value={pack.backgroundCheckFlag ? "yes" : "no"} />
              <Row label="Mobile" value={pack.phone} />
              <Row label="Address" value={address} />
            </dl>
          )}
        </section>

        <section>
          <h3 className="mb-3 font-semibold text-slate-900">Documents</h3>
          <p className="mb-3 text-sm text-slate-500">Click a document to view it full size. Download from the viewer, then match it to the profile.</p>
          {pack.documents.length === 0 ? (
            <p className="rounded-xl border border-dashed border-slate-200 bg-white p-6 text-sm text-slate-500">No documents uploaded.</p>
          ) : (
            <div className="grid gap-3 sm:grid-cols-2">
              {latestKycDocs(pack.documents).map((d) => (
                <DocTile key={d.id} doc={d} onOpen={() => setOpenDoc(d)} />
              ))}
            </div>
          )}
        </section>
      </div>

      {pack.kind === 0 && <CouncilRegisterCheck pack={pack} />}

      <BackgroundReview title="Education and training" rows={(pack.education ?? []).map((r: EducationDto) => ({
        id: r.id,
        text: `${r.qualification} · ${r.institute} · ${r.yearCompleted}`,
        documentId: r.documentId,
        detailsMatch: r.detailsMatch
      }))} documents={pack.documents} onOpen={setOpenDoc} />
      <BackgroundReview title="Work experience" rows={(pack.experience ?? []).map((r: ExperienceDto) => ({
        id: r.id,
        text: `${r.roleTitle} at ${r.employer} · ${r.startedOn.slice(0, 10)}${r.endedOn ? ` to ${r.endedOn.slice(0, 10)}` : " to now"}`,
        documentId: r.documentId,
        detailsMatch: r.detailsMatch
      }))} documents={pack.documents} onOpen={setOpenDoc} />

      <section className="mt-6 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        <h3 className="mb-2 font-semibold text-slate-900">Decision</h3>
        <p className="mb-3 text-sm text-slate-500">Match each confirmed document to the details above, then pass or fail.</p>
        <PassChecklist pack={pack} />
        <input
          className="mb-3 w-full rounded-lg border border-slate-200 px-3 py-2 text-sm"
          placeholder="Fail reason (required when failing)"
          value={reason}
          onChange={(e) => setReason(e.target.value)}
        />
        <div className="flex flex-wrap gap-2">
          <button
            type="button"
            disabled={busy}
            className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-medium text-white disabled:opacity-50"
            onClick={() => decide(1)}
          >
            Pass
          </button>
          <button
            type="button"
            disabled={busy}
            className="rounded-lg bg-red-600 px-4 py-2 text-sm font-medium text-white disabled:opacity-50"
            onClick={() => decide(2)}
          >
            Fail
          </button>
        </div>
      </section>
    </div>
  );
}

function CouncilRegisterCheck({ pack }: { pack: AdminKycPackDto }) {
  const name = pack.aadhaarVerifiedName || pack.fullName;
  return (
    <section className="mt-6 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <h3 className="font-semibold text-slate-900">State nursing council check</h3>
      <p className="mt-2 text-sm text-slate-600">
        Open the Indian Nursing Council register and match the name, council, and RN/RM below. This is an extra check. Opening the register does not Pass or Fail this person.
      </p>
      <dl className="mt-3">
        <Row label="Name to match" value={name} />
        <Row label="Council" value={pack.councilName} />
        <Row label="RN/RM" value={pack.councilNumber} />
        <Row label="NUID" value={pack.nuid} />
      </dl>
      <a
        className="mt-3 inline-flex rounded-lg border border-brand-600 px-4 py-2 text-sm font-medium text-brand-700 hover:bg-brand-50"
        href="https://nrts.indiannursingcouncil.gov.in"
        target="_blank"
        rel="noreferrer"
      >
        Open the government register
      </a>
      <p className="mt-2 text-xs text-slate-500">On that page, use Check NUID Status. Compare the name and the state council with this profile.</p>
    </section>
  );
}

function PassChecklist({ pack }: { pack: AdminKycPackDto }) {
  const blocks = passBlockers(pack);
  if (blocks.length === 0) return <p className="mb-3 text-sm text-emerald-700">Nothing is blocking Pass.</p>;
  return (
    <div className="mb-3 rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-950">
      <p className="font-medium">Pass is blocked until:</p>
      <ul className="mt-1 list-disc pl-5">
        {blocks.map((b) => (
          <li key={b}>{b}</li>
        ))}
      </ul>
    </div>
  );
}

function passBlockers(pack: AdminKycPackDto) {
  return caregiverPassBlockers(pack);
}

function BackgroundReview({
  title,
  rows,
  documents,
  onOpen
}: {
  title: string;
  rows: { id: number; text: string; documentId?: number | null; detailsMatch: boolean }[];
  documents: KycDocDto[];
  onOpen: (doc: KycDocDto) => void;
}) {
  return (
    <section className="mt-6 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <h3 className="mb-3 font-semibold text-slate-900">{title}</h3>
      {rows.length === 0 ? (
        <p className="text-sm text-slate-500">None added yet.</p>
      ) : (
        <ul className="space-y-3">
          {rows.map((r) => {
            const doc = documents.find((d) => d.id === r.documentId);
            return (
              <li key={r.id} className="flex flex-wrap items-center justify-between gap-2 border-b border-slate-100 pb-3 last:border-0">
                <div>
                  <p className="text-sm text-slate-800">{r.text}</p>
                  <p className={`text-xs ${r.detailsMatch ? "text-emerald-700" : "text-amber-800"}`}>
                    {r.detailsMatch ? "Caregiver confirmed the document matches these details" : "Not confirmed against the document"}
                  </p>
                </div>
                {doc && (
                  <button type="button" className="text-sm text-brand-700" onClick={() => onOpen(doc)}>
                    View document
                  </button>
                )}
              </li>
            );
          })}
        </ul>
      )}
    </section>
  );
}
