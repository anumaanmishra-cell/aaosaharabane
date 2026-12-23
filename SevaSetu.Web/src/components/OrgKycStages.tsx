import { FormEvent, useEffect, useMemo, useState } from "react";
import { api } from "../api/client";
import type { KycDocDto, OrgKycPackDto } from "../api/types";
import AddressFields, { emptyAddress, type AddressValue } from "./AddressFields";
import { OfflineAadhaarForm } from "./OfflineAadhaarForm";
import { Card, btnPrimary, btnSecondary, fieldClass } from "./ui";

const entityTypes = [
  { id: "Proprietorship", label: "Proprietorship" },
  { id: "Partnership", label: "Partnership" },
  { id: "Llp", label: "LLP" },
  { id: "PrivateLimited", label: "Private limited" },
  { id: "Trust", label: "Trust" },
  { id: "Society", label: "Society" },
  { id: "Other", label: "Other" }
];

const docCards: { kind: string; label: string; required: (pack: OrgKycPackDto) => boolean; hint: (pack: OrgKycPackDto) => string }[] = [
  { kind: "gst", label: "GST certificate", required: () => true, hint: (p) => `GSTIN on file: ${p.gstin ?? "—"}` },
  { kind: "pan", label: "PAN card", required: () => true, hint: (p) => `PAN on file: ${p.pan ?? "—"}` },
  { kind: "cin", label: "CIN / LLPIN certificate", required: (p) => cinRequired(p.entityType), hint: (p) => `CIN on file: ${p.cin ?? "—"}` },
  { kind: "shop", label: "Shop / establishment certificate", required: (p) => !cinRequired(p.entityType), hint: () => "Shop Act or establishment registration" },
  { kind: "clinical", label: "Clinical establishment certificate", required: (p) => p.claimsClinicalNursing, hint: (p) => `Licence: ${p.clinicalLicenceNo ?? "—"}` },
  { kind: "police", label: "Police verification letter", required: () => false, hint: () => "Optional" }
];

export function cinRequired(entityType?: string | null) {
  return entityType === "Llp" || entityType === "PrivateLimited";
}

export function orgLocked(pack: OrgKycPackDto) {
  const status = Number(pack.status);
  return status === 1 || (!!pack.submittedAt && status === 0);
}

function lockReason(pack: OrgKycPackDto) {
  return Number(pack.status) === 1
    ? "This organisation is passed. The application is read-only."
    : "This application is submitted for review. Editing is locked until a Fail decision.";
}

function StageSave({ locked, busy, reason }: { locked: boolean; busy: boolean; reason: string }) {
  return (
    <div className="sticky bottom-16 z-10 -mx-5 mt-4 border-t border-slate-100 bg-white px-5 py-3 md:bottom-0">
      <button type="submit" className={btnPrimary} disabled={locked || busy}>
        {busy ? "Saving…" : "Save and continue"}
      </button>
      {locked && <p className="mt-2 text-xs text-slate-600">{reason} Save and continue is disabled.</p>}
    </div>
  );
}

export function orgSubmitBlockers(pack: OrgKycPackDto) {
  const blocks: string[] = [];
  if (!pack.name?.trim()) blocks.push("Save the organisation name.");
  if (!pack.legalName?.trim()) blocks.push("Save the legal name.");
  if (!pack.entityType?.trim()) blocks.push("Save the organisation type.");
  if (!pack.pan?.trim()) blocks.push("Save the PAN.");
  if (!pack.gstin?.trim()) blocks.push("Save the GSTIN.");
  if (cinRequired(pack.entityType) && !pack.cin?.trim()) blocks.push("Save the CIN or LLPIN.");
  if (!pack.pincode?.trim() || !pack.line1?.trim()) blocks.push("Save the registered address.");
  if (!pack.authorisedPersonName?.trim() || !pack.authorisedPersonDesignation?.trim() || !pack.authorisedPersonMobile?.trim() || !pack.authorisedPersonEmail?.trim())
    blocks.push("Save the authorised person details.");
  if (!pack.servicesSavedAt) blocks.push("Save the services stage.");
  if (pack.claimsClinicalNursing) {
    if (!pack.clinicalLicenceNo?.trim()) blocks.push("Save the clinical licence number.");
    if (!pack.clinicalLicenceAuthority?.trim()) blocks.push("Save the licence issuing authority.");
    if (!pack.clinicalLicenceExpiry) blocks.push("Save a current clinical licence expiry.");
  }
  const docs = pack.documents ?? [];
  if (!docs.some((d) => d.kind === "Gst" && d.detailsMatch)) blocks.push("Upload the GST certificate and confirm it matches the GSTIN.");
  if (!docs.some((d) => d.kind === "Pan" && d.detailsMatch)) blocks.push("Upload the PAN card and confirm it matches the PAN.");
  if (cinRequired(pack.entityType)) {
    if (!docs.some((d) => d.kind === "Cin" && d.detailsMatch)) blocks.push("Upload the CIN certificate and confirm it matches the CIN.");
  } else if (!docs.some((d) => d.kind === "Shop" && d.detailsMatch)) {
    blocks.push("Upload the shop or establishment certificate and confirm it matches.");
  }
  if (pack.claimsClinicalNursing && !docs.some((d) => d.kind === "Clinical" && d.detailsMatch))
    blocks.push("Upload the clinical establishment certificate and confirm it matches the licence.");
  return blocks;
}

function orgDone(pack: OrgKycPackDto) {
  return !!pack.entityType && !!pack.name && !!pack.legalName && !!pack.pan && !!pack.gstin && !!pack.pincode && !!pack.line1
    && (!cinRequired(pack.entityType) || !!pack.cin);
}

function personDone(pack: OrgKycPackDto) {
  return !!pack.authorisedPersonName && !!pack.authorisedPersonDesignation && !!pack.authorisedPersonMobile && !!pack.authorisedPersonEmail;
}

function servicesDone(pack: OrgKycPackDto) {
  if (!pack.servicesSavedAt) return false;
  if (!pack.claimsClinicalNursing) return true;
  return !!pack.clinicalLicenceNo && !!pack.clinicalLicenceAuthority && !!pack.clinicalLicenceExpiry;
}

function docsDone(pack: OrgKycPackDto) {
  return orgSubmitBlockers(pack).every((b) => !b.toLowerCase().includes("upload"));
}

export function OrgKycStages({ pack, onDone }: { pack: OrgKycPackDto; onDone: () => void }) {
  const locked = orgLocked(pack);
  const organisation = orgDone(pack);
  const person = personDone(pack);
  const services = servicesDone(pack);
  const documents = docsDone(pack);
  const auto = !organisation ? "organisation" : !person ? "person" : !services ? "services" : !documents ? "documents" : "review";
  const [picked, setPicked] = useState<string | null>(null);
  const active = picked ?? auto;
  function done() {
    setPicked(null);
    onDone();
  }
  const steps = [
    { id: "organisation", label: "Organisation", done: organisation },
    { id: "person", label: "Authorised person", done: person },
    { id: "services", label: "Services", done: services },
    { id: "documents", label: "Documents", done: documents },
    { id: "review", label: "Review and submit", done: !!pack.submittedAt || Number(pack.status) === 1 }
  ];
  return (
    <div className="space-y-4">
      <ol className="flex flex-wrap gap-2">
        {steps.map((step, index) => (
          <li key={step.id}>
            <button
              type="button"
              className={`rounded-full px-3 py-1 text-xs font-medium ${step.done ? "bg-emerald-50 text-emerald-800" : step.id === active ? "bg-brand-600 text-white" : "bg-slate-100 text-slate-600"}`}
              onClick={() => setPicked(step.id)}
            >
              {index + 1}. {step.label} · {step.done ? "Done" : step.id === active ? "Now" : "Waiting"}
            </button>
          </li>
        ))}
      </ol>
      {locked && (
        <div className="rounded-lg border border-amber-200 bg-amber-50 px-3 py-2 text-sm text-amber-950">
          <p className="font-medium">This application is read-only.</p>
          <p className="mt-1">{lockReason(pack)} Dropdowns and Save and continue stay disabled until editing is allowed.</p>
        </div>
      )}
      {active === "organisation" && <OrganisationStage pack={pack} locked={locked} onDone={done} />}
      {active === "person" && <PersonStage pack={pack} locked={locked} onDone={done} />}
      {active === "services" && <ServicesStage pack={pack} locked={locked} onDone={done} />}
      {active === "documents" && <DocumentsStage pack={pack} locked={locked} onDone={done} />}
      {active === "review" && <ReviewStage pack={pack} locked={locked} onDone={done} />}
    </div>
  );
}

function OrganisationStage({ pack, locked, onDone }: { pack: OrgKycPackDto; locked: boolean; onDone: () => void }) {
  const [name, setName] = useState(pack.name ?? "");
  const [legalName, setLegalName] = useState(pack.legalName ?? "");
  const [entityType, setEntityType] = useState(pack.entityType ?? "");
  const [pan, setPan] = useState(pack.pan ?? "");
  const [gstin, setGstin] = useState(pack.gstin ?? "");
  const [cin, setCin] = useState(pack.cin ?? "");
  const [address, setAddress] = useState<AddressValue>({
    ...emptyAddress,
    countryId: pack.countryId ?? 0,
    stateId: pack.stateId ?? 0,
    districtId: pack.districtId ?? 0,
    city: pack.city ?? "",
    pincode: pack.pincode ?? "",
    houseNumber: pack.houseNumber ?? "",
    line1: pack.line1 ?? "",
    line2: pack.line2 ?? "",
    nearby: pack.nearby ?? ""
  });
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.post("/me/org-profile", { name, legalName, entityType, pan, gstin, cin: cin || null, address });
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <p className="font-medium text-slate-800">Organisation details</p>
      <p className="mt-1 text-sm text-slate-500">These values must match the certificates you upload later.</p>
      {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      <form className="mt-3 space-y-2 pb-4" onSubmit={save}>
        <input className={fieldClass} placeholder="Display name" value={name} onChange={(e) => setName(e.target.value)} required disabled={locked} />
        <input className={fieldClass} placeholder="Legal name" value={legalName} onChange={(e) => setLegalName(e.target.value)} required disabled={locked} />
        <label className="block text-sm font-medium text-slate-700">
          Organisation type
          <select className={`${fieldClass} mt-1 font-normal`} value={entityType} onChange={(e) => setEntityType(e.target.value)} required disabled={locked}>
            <option value="">Select organisation type</option>
            {entityTypes.map((t) => (
              <option key={t.id} value={t.id}>{t.label}</option>
            ))}
          </select>
        </label>
        <input className={fieldClass} placeholder="PAN" value={pan} onChange={(e) => setPan(e.target.value.toUpperCase())} maxLength={10} required disabled={locked} />
        <input className={fieldClass} placeholder="GSTIN" value={gstin} onChange={(e) => setGstin(e.target.value.toUpperCase())} maxLength={15} required disabled={locked} />
        <input className={fieldClass} placeholder={cinRequired(entityType) ? "CIN or LLPIN" : "CIN or LLPIN (optional)"} value={cin} onChange={(e) => setCin(e.target.value.toUpperCase())} required={cinRequired(entityType)} disabled={locked} />
        <fieldset disabled={locked} className="disabled:opacity-100">
          <AddressFields value={address} onChange={setAddress} />
        </fieldset>
        <StageSave locked={locked} busy={busy} reason={lockReason(pack)} />
      </form>
    </Card>
  );
}

function PersonStage({ pack, locked, onDone }: { pack: OrgKycPackDto; locked: boolean; onDone: () => void }) {
  const [name, setName] = useState(pack.authorisedPersonName || pack.contactName || "");
  const [designation, setDesignation] = useState(pack.authorisedPersonDesignation ?? "");
  const [mobile, setMobile] = useState(pack.authorisedPersonMobile || pack.contactPhone || "");
  const [email, setEmail] = useState(pack.authorisedPersonEmail ?? "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.post("/me/org-authorised-person", { name, designation, mobile, email });
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="space-y-4">
      <Card>
        <p className="font-medium text-slate-800">Authorised person</p>
        <p className="mt-1 text-sm text-slate-500">The person who can sign for this hospital or agency.</p>
        {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
        <form className="mt-3 space-y-2 pb-4" onSubmit={save}>
          <input className={fieldClass} placeholder="Full name" value={name} onChange={(e) => setName(e.target.value)} required disabled={locked} />
          <input className={fieldClass} placeholder="Designation" value={designation} onChange={(e) => setDesignation(e.target.value)} required disabled={locked} />
          <input className={fieldClass} placeholder="Mobile" value={mobile} onChange={(e) => setMobile(e.target.value)} required disabled={locked} />
          <input className={fieldClass} placeholder="Official email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} required disabled={locked} />
          <StageSave locked={locked} busy={busy} reason={lockReason(pack)} />
        </form>
      </Card>
      {!locked && (
        <OfflineAadhaarForm verifiedAt={pack.aadhaarVerifiedAt} verifiedName={pack.aadhaarVerifiedName} masked={pack.signerAadhaar} onDone={onDone} />
      )}
      {locked && pack.aadhaarVerifiedAt && (
        <p className="text-sm text-emerald-700">Signer UIDAI offline eKYC · Done{pack.aadhaarVerifiedName ? ` as ${pack.aadhaarVerifiedName}` : ""}</p>
      )}
    </div>
  );
}

function ServicesStage({ pack, locked, onDone }: { pack: OrgKycPackDto; locked: boolean; onDone: () => void }) {
  const [claims, setClaims] = useState(!!pack.claimsClinicalNursing);
  const [licenceNo, setLicenceNo] = useState(pack.clinicalLicenceNo ?? "");
  const [authority, setAuthority] = useState(pack.clinicalLicenceAuthority ?? "");
  const [expiry, setExpiry] = useState(pack.clinicalLicenceExpiry ? pack.clinicalLicenceExpiry.slice(0, 10) : "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.post("/me/org-licence", {
        claimsClinicalNursing: claims,
        clinicalLicenceNo: claims ? licenceNo : null,
        clinicalLicenceAuthority: claims ? authority : null,
        clinicalLicenceExpiry: claims ? expiry : null
      });
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <p className="font-medium text-slate-800">Services</p>
      <p className="mt-1 text-sm text-slate-500">Say whether this organisation provides clinical nursing, then save.</p>
      {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      <form className="mt-3 space-y-2 pb-4" onSubmit={save}>
        <label className="flex items-start gap-2 text-sm text-slate-700">
          <input type="checkbox" checked={claims} onChange={(e) => setClaims(e.target.checked)} disabled={locked} />
          This organisation provides clinical nursing
        </label>
        {claims && (
          <>
            <input className={fieldClass} placeholder="Clinical establishment or nursing-home licence number" value={licenceNo} onChange={(e) => setLicenceNo(e.target.value)} required disabled={locked} />
            <input className={fieldClass} placeholder="Issuing authority" value={authority} onChange={(e) => setAuthority(e.target.value)} required disabled={locked} />
            <input className={fieldClass} type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} required disabled={locked} />
          </>
        )}
        <StageSave locked={locked} busy={busy} reason={lockReason(pack)} />
      </form>
    </Card>
  );
}

function DocumentsStage({ pack, locked, onDone }: { pack: OrgKycPackDto; locked: boolean; onDone: () => void }) {
  const latest = useMemo(() => {
    const map = new Map<string, KycDocDto>();
    for (const doc of pack.documents ?? []) {
      const key = doc.kind.toLowerCase();
      if (!map.has(key)) map.set(key, doc);
    }
    return map;
  }, [pack.documents]);
  return (
    <div className="space-y-3">
      <p className="text-sm text-slate-600">Upload a JPEG, PNG, WebP, or PDF, up to 5 MB. Choose the file, check the preview, then Upload.</p>
      {docCards.filter((card) => card.kind !== "clinical" || pack.claimsClinicalNursing).map((card) => (
        <DocCard key={card.kind} card={card} pack={pack} existing={latest.get(card.kind)} locked={locked} onDone={onDone} />
      ))}
    </div>
  );
}

function DocCard({
  card,
  pack,
  existing,
  locked,
  onDone
}: {
  card: (typeof docCards)[number];
  pack: OrgKycPackDto;
  existing?: KycDocDto;
  locked: boolean;
  onDone: () => void;
}) {
  const [file, setFile] = useState<File | null>(null);
  const [preview, setPreview] = useState("");
  const [ask, setAsk] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  function choose(next: File | undefined) {
    if (preview) URL.revokeObjectURL(preview);
    if (!next) {
      setFile(null);
      setPreview("");
      setAsk(false);
      return;
    }
    setFile(next);
    setPreview(URL.createObjectURL(next));
    setAsk(true);
    setError("");
  }
  async function upload() {
    if (!file) return;
    setBusy(true);
    setError("");
    const body = new FormData();
    body.append("file", file);
    body.append("kind", card.kind);
    try {
      await api.post("/me/org-kyc", body);
      choose(undefined);
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  async function confirm() {
    if (!existing) return;
    setError("");
    try {
      await api.post(`/me/org-kyc/${existing.id}/confirm`);
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  return (
    <Card>
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="font-medium text-slate-800">{card.label}</p>
        <span className={`text-xs font-medium ${card.required(pack) ? "text-amber-800" : "text-slate-500"}`}>{card.required(pack) ? "Required" : "Optional"}</span>
      </div>
      <p className="mt-1 text-sm text-slate-500">{card.hint(pack)}</p>
      {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      {existing && <StoredPreview doc={existing} />}
      {existing && (
        existing.detailsMatch ? (
          <p className="mt-2 text-xs font-medium text-emerald-700">Details match this document</p>
        ) : !locked ? (
          <button type="button" className={`${btnPrimary} mt-2`} onClick={confirm}>Confirm details match</button>
        ) : (
          <p className="mt-2 text-xs text-amber-800">Not confirmed</p>
        )
      )}
      {!locked && (
        <div className="mt-3 space-y-2">
          <input className="block text-sm" type="file" accept="image/jpeg,image/png,image/webp,application/pdf" onChange={(e) => choose(e.target.files?.[0])} />
          {ask && file && (
            <div className="rounded-xl bg-slate-50 p-3">
              <p className="text-sm text-slate-700">Upload {file.name}?</p>
              {preview && (file.type === "application/pdf" ? (
                <iframe title={file.name} src={preview} className="mt-2 h-48 w-full rounded border" />
              ) : (
                <img src={preview} alt="" className="mt-2 max-h-40 rounded object-contain" />
              ))}
              <div className="mt-2 flex gap-2">
                <button type="button" className={btnPrimary} disabled={busy} onClick={upload}>{busy ? "Uploading…" : "Upload"}</button>
                <button type="button" className={btnSecondary} disabled={busy} onClick={() => choose(undefined)}>Cancel</button>
              </div>
            </div>
          )}
        </div>
      )}
    </Card>
  );
}

function StoredPreview({ doc }: { doc: KycDocDto }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    api.get(`/org-docs/${doc.id}`, { responseType: "blob" }).then((r) => {
      url = URL.createObjectURL(r.data);
      setSrc(url);
    }).catch(() => undefined);
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [doc.id]);
  if (!src) return <p className="mt-2 text-xs text-slate-500">Opening latest file…</p>;
  if (doc.contentType === "application/pdf") return <iframe title={doc.label} src={src} className="mt-2 h-48 w-full rounded border" />;
  return <img src={src} alt={doc.label} className="mt-2 max-h-40 rounded object-contain" />;
}

function ReviewStage({ pack, locked, onDone }: { pack: OrgKycPackDto; locked: boolean; onDone: () => void }) {
  const blocks = orgSubmitBlockers(pack);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function submit() {
    setBusy(true);
    setError("");
    try {
      await api.post("/me/org-kyc/submit");
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <p className="font-medium text-slate-800">Review and submit</p>
      <p className="mt-1 text-sm text-slate-500">Submit sends this pack to the platform admin. Directory listing waits for Pass.</p>
      {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      {blocks.length === 0 ? (
        <p className="mt-3 text-sm text-emerald-700">Nothing is blocking submit.</p>
      ) : (
        <div className="mt-3 rounded-lg bg-amber-50 px-3 py-2 text-sm text-amber-950">
          <p className="font-medium">Submit is blocked until:</p>
          <ul className="mt-1 list-disc pl-5">
            {blocks.map((b) => (
              <li key={b}>{b}</li>
            ))}
          </ul>
        </div>
      )}
      {pack.submittedAt && Number(pack.status) === 0 && <p className="mt-3 text-sm text-slate-700">Submitted on {pack.submittedAt.slice(0, 10)}. Waiting for review.</p>}
      <div className="sticky bottom-16 z-10 -mx-5 mt-4 border-t border-slate-100 bg-white px-5 py-3 md:bottom-0">
        <button type="button" className={btnPrimary} disabled={locked || busy || blocks.length > 0} onClick={submit}>
          {busy ? "Submitting…" : "Submit for review"}
        </button>
        {locked && <p className="mt-2 text-xs text-slate-600">{lockReason(pack)} Submit for review is disabled.</p>}
      </div>
    </Card>
  );
}
