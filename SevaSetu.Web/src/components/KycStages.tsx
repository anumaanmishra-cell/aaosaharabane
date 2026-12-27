import { FormEvent, useState, type ReactNode } from "react";
import type { EducationDto, ExperienceDto, KycDocDto } from "../api/types";
import { api } from "../api/client";
import { OfflineAadhaarForm } from "./OfflineAadhaarForm";
import { PhotoThumb } from "./pageBits";
import { Card, btnPrimary, btnSecondary, fieldClass } from "./ui";

export type KycStagePack = {
  kind: number;
  idKind?: number;
  aadhaar?: string | null;
  aadhaarVerifiedAt?: string | null;
  aadhaarSource?: number;
  aadhaarVerifiedName?: string | null;
  offlineEkycDone?: boolean;
  councilName?: string | null;
  councilNumber?: string | null;
  councilExpiry?: string | null;
  councilCompletedAt?: string | null;
  nuid?: string | null;
  isFresher?: boolean | null;
  documents: KycDocDto[];
  education?: EducationDto[];
  experience?: ExperienceDto[];
  altIdNumber?: string | null;
};

export type KycPaths = {
  aadhaar: string;
  licence: string;
  document: string;
  education: string;
  experience: string;
  fresher: string;
};

const singletonKinds = new Set(["Aadhaar", "Selfie", "Pan", "Certificate", "Police", "Passport", "Voter", "Dl", "Id"]);

export function latestKycDocs(docs: KycDocDto[]) {
  const seen = new Set<string>();
  const out: KycDocDto[] = [];
  for (const doc of docs) {
    if (singletonKinds.has(doc.kind)) {
      if (seen.has(doc.kind)) continue;
      seen.add(doc.kind);
    }
    out.push(doc);
  }
  return out;
}

export function caregiverPassBlockers(pack: KycStagePack) {
  const blocks: string[] = [];
  const clinical = pack.kind === 0 || pack.kind === 3;
  if ((pack.idKind ?? 0) === 0) {
    if (!pack.offlineEkycDone) blocks.push("UIDAI offline eKYC. Only the last 4 digits are stored.");
  } else if (!pack.altIdNumber?.trim()) {
    blocks.push("Passport, voter ID, or driving licence number");
  }
  if (clinical) {
    if (!pack.councilCompletedAt) blocks.push(pack.kind === 3 ? "State physiotherapy council stage" : "State nursing council stage");
    if (!(pack.education ?? []).some((e) => e.detailsMatch && e.documentId))
      blocks.push(pack.kind === 3 ? "A physiotherapy qualification and certificate" : "A nursing qualification and certificate");
  } else if (!(pack.education ?? []).some((e) => e.detailsMatch && e.documentId)) {
    blocks.push("A training certificate");
  }
  if (pack.isFresher == null) blocks.push("Whether the caregiver is a fresher");
  if (pack.isFresher === false && !(pack.experience ?? []).some((e) => e.detailsMatch && e.documentId))
    blocks.push("A work record");
  if (!pack.documents.some((d) => d.kind === "Police"))
    blocks.push("A police verification letter");
  return blocks;
}

function stageState(pack: KycStagePack) {
  const clinical = pack.kind === 0 || pack.kind === 3;
  const identity = (pack.idKind ?? 0) !== 0 || !!pack.offlineEkycDone;
  const council = !clinical || !!pack.councilCompletedAt;
  const qualification = (pack.education ?? []).some((e) => e.detailsMatch && e.documentId);
  const experience = pack.isFresher === true || (pack.experience ?? []).some((e) => e.detailsMatch && e.documentId);
  const active = !identity ? "identity" : !council ? "council" : !qualification ? "qualification" : !experience ? "experience" : "done";
  return { clinical, identity, council, qualification, experience, active };
}

export function KycStages({ pack, paths, onDone }: { pack: KycStagePack; paths: KycPaths; onDone: () => void }) {
  const [notice, setNotice] = useState("");
  const state = stageState(pack);
  const experienceSkipped = pack.isFresher === true;
  const steps = [
    { id: "identity", label: (pack.idKind ?? 0) === 0 ? "UIDAI offline eKYC" : "Identity", done: state.identity, skipped: false },
    ...(state.clinical ? [{ id: "council", label: pack.kind === 3 ? "State physiotherapy council" : "State nursing council", done: state.council, skipped: false }] : []),
    { id: "qualification", label: state.clinical ? "Qualification" : "Training", done: state.qualification, skipped: false },
    { id: "experience", label: "Work experience", done: state.experience && !experienceSkipped, skipped: experienceSkipped }
  ];
  function saved(message: string) {
    setNotice(message);
    onDone();
  }
  return (
    <div className="space-y-4">
      <ol className="flex flex-wrap gap-2">
        {steps.map((step, index) => (
          <li key={step.id} className={`rounded-full px-3 py-1 text-xs font-medium ${step.skipped || step.done ? "bg-emerald-50 text-emerald-800" : step.id === state.active ? "bg-brand-600 text-white" : "bg-slate-100 text-slate-600"}`}>
            {index + 1}. {step.label} · {step.skipped ? "Skipped" : step.done ? "Done" : step.id === state.active ? "Now" : "Waiting"}
          </li>
        ))}
      </ol>
      {notice && <p className="rounded-lg bg-emerald-50 px-3 py-2 text-sm text-emerald-800">{notice}</p>}
      {state.active === "identity" && (
        <OfflineAadhaarForm
          verifiedAt={pack.aadhaarVerifiedAt}
          verifiedName={pack.aadhaarVerifiedName}
          masked={pack.aadhaar}
          postTo={paths.aadhaar}
          onDone={() => saved("UIDAI offline eKYC is done.")}
        />
      )}
      {state.identity && (pack.idKind ?? 0) === 0 && pack.offlineEkycDone && state.active !== "identity" && (
        <p className="text-sm text-emerald-700">UIDAI offline eKYC · Done{pack.aadhaarVerifiedName ? ` as ${pack.aadhaarVerifiedName}` : ""} · {pack.aadhaar ?? ""}</p>
      )}
      {state.active === "council" && (
        <CouncilStage pack={pack} paths={paths} onSaved={saved} />
      )}
      {(state.active === "qualification" || state.active === "done") && (
        <QualificationStage pack={pack} paths={paths} onSaved={saved} adding={state.active === "done"} />
      )}
      {(state.active === "experience" || state.active === "done") && (
        <ExperienceStage pack={pack} paths={paths} onSaved={saved} />
      )}
      {(state.active === "done" || pack.documents.some((d) => d.kind === "Police")) && (
        <FileForm
          label="Police verification letter"
          existing={pack.documents.find((d) => d.kind === "Police")}
          onUpload={async (file) => {
            const body = new FormData();
            body.append("file", file);
            body.append("kind", "Police");
            await api.post(paths.document, body);
            saved("Police letter uploaded.");
          }}
        />
      )}
      {state.active === "done" && <p className="text-sm text-slate-600">All stages are done. An admin still reviews the profile before Pass.</p>}
    </div>
  );
}

function CouncilStage({ pack, paths, onSaved }: { pack: KycStagePack; paths: KycPaths; onSaved: (message: string) => void }) {
  const physio = pack.kind === 3;
  const [name, setName] = useState(pack.councilName ?? "");
  const [number, setNumber] = useState(pack.councilNumber ?? "");
  const [expiry, setExpiry] = useState((pack.councilExpiry ?? "").slice(0, 10));
  const [nuid, setNuid] = useState(pack.nuid ?? "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const certificate = pack.documents.find((d) => d.kind === "Certificate");
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.post(paths.licence, { councilName: name, councilNumber: number, councilExpiry: expiry, nuid: physio ? null : nuid || null });
      onSaved("Council details saved.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <form className="space-y-2" onSubmit={save}>
        <p className="font-medium text-slate-800">{physio ? "State physiotherapy council" : "State nursing council"}</p>
        {error && <p className="text-sm text-red-600">{error}</p>}
        <input className={fieldClass} placeholder={physio ? "Council name" : "State nursing council"} value={name} onChange={(e) => setName(e.target.value)} required />
        <input className={fieldClass} placeholder={physio ? "Registration number" : "RN/RM number"} value={number} onChange={(e) => setNumber(e.target.value)} required />
        <input className={fieldClass} type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} required />
        {!physio && <input className={fieldClass} placeholder="NUID (optional)" value={nuid} onChange={(e) => setNuid(e.target.value)} />}
        <button className={btnPrimary} disabled={busy}>Save licence</button>
      </form>
      {!physio && name.trim() && number.trim() && (
        <p className="mt-3 text-sm text-slate-600">
          <a className="text-brand-700" href="https://nrts.indiannursingcouncil.gov.in" target="_blank" rel="noreferrer">Check this registration online</a>
          . Opens the Indian Nursing Council NRTS page. Use Check NUID Status. Opening the page does not mark this stage done.
        </p>
      )}
      {physio && (
        <p className="mt-3 text-sm text-slate-600">Upload the state physiotherapy council certificate. An admin still reviews it.</p>
      )}
      <CertificateUpload paths={paths} certificate={certificate} onSaved={onSaved} label={physio ? "State physiotherapy council certificate" : "State nursing council certificate"} />
    </Card>
  );
}

function CertificateUpload({ paths, certificate, onSaved, label }: { paths: KycPaths; certificate?: KycDocDto; onSaved: (message: string) => void; label: string }) {
  return (
    <FileForm
      label={label}
      existing={certificate}
      onUpload={async (file) => {
        const body = new FormData();
        body.append("file", file);
        body.append("kind", "Certificate");
        await api.post(paths.document, body);
        onSaved("Certificate uploaded.");
      }}
    />
  );
}

function QualificationStage({ pack, paths, onSaved, adding }: { pack: KycStagePack; paths: KycPaths; onSaved: (message: string) => void; adding: boolean }) {
  const clinical = pack.kind === 0 || pack.kind === 3;
  const [qualification, setQualification] = useState("");
  const [institute, setInstitute] = useState("");
  const [year, setYear] = useState("");
  const rows = pack.education ?? [];
  return (
    <Card>
      <p className="font-medium text-slate-800">{clinical ? "Nursing or clinical qualification" : "Training or school"}</p>
      <p className="text-sm text-slate-500">You can add more than one. Each save keeps its own certificate.</p>
      <RecordList
        rows={rows.map((r) => ({
          id: r.id,
          title: `${r.qualification} · ${r.institute} · ${r.yearCompleted}`,
          documentId: r.documentId,
          detailsMatch: r.detailsMatch,
          confirmPath: `${paths.education}/${r.id}/confirm`
        }))}
        onDone={() => onSaved("Qualification confirmed.")}
      />
      <FileForm
        label={adding ? "Add another qualification" : "Qualification certificate"}
        fields={
          <>
            <input className={fieldClass} placeholder={clinical ? "GNM, BSc Nursing, or degree" : "Training or class"} value={qualification} onChange={(e) => setQualification(e.target.value)} required />
            <input className={fieldClass} placeholder="Institute or school" value={institute} onChange={(e) => setInstitute(e.target.value)} required />
            <input className={fieldClass} placeholder="Year completed" inputMode="numeric" value={year} onChange={(e) => setYear(e.target.value)} required />
          </>
        }
        onUpload={async (file) => {
          const body = new FormData();
          body.append("qualification", qualification);
          body.append("institute", institute);
          body.append("year", year);
          body.append("file", file);
          await api.post(paths.education, body);
          setQualification("");
          setInstitute("");
          setYear("");
          onSaved("Qualification saved.");
        }}
      />
    </Card>
  );
}

function ExperienceStage({ pack, paths, onSaved }: { pack: KycStagePack; paths: KycPaths; onSaved: (message: string) => void }) {
  const fresher = pack.isFresher === true;
  const [worked, setWorked] = useState(pack.isFresher === false);
  const [employer, setEmployer] = useState("");
  const [roleTitle, setRoleTitle] = useState("");
  const [startedOn, setStartedOn] = useState("");
  const [endedOn, setEndedOn] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  const rows = pack.experience ?? [];
  async function skip() {
    setBusy(true);
    setError("");
    setWorked(false);
    try {
      await api.post(paths.fresher, { isFresher: true });
      onSaved("Work experience skipped. This person is a fresher.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <p className="font-medium text-slate-800">Work experience</p>
      {fresher ? (
        <p className="text-sm text-emerald-700">Skipped because this person is a fresher.</p>
      ) : (
        <p className="text-sm text-slate-500">Skip this stage for a fresher. Someone who has worked can add more than one record.</p>
      )}
      {error && <p className="text-sm text-red-600">{error}</p>}
      <div className="flex flex-wrap gap-2">
        {!fresher && (
          <button type="button" className={btnPrimary} disabled={busy} onClick={skip}>Skip</button>
        )}
        <button type="button" className={btnSecondary} onClick={() => setWorked(true)}>I have worked</button>
      </div>
      <RecordList
        rows={rows.map((r) => ({
          id: r.id,
          title: `${r.roleTitle} at ${r.employer} · ${r.startedOn.slice(0, 10)}${r.endedOn ? ` to ${r.endedOn.slice(0, 10)}` : " to now"}`,
          documentId: r.documentId,
          detailsMatch: r.detailsMatch,
          confirmPath: `${paths.experience}/${r.id}/confirm`
        }))}
        onDone={() => onSaved("Work record confirmed.")}
      />
      {worked && (
        <FileForm
          label="Add a work record"
          fields={
            <>
              <input className={fieldClass} placeholder="Employer or household" value={employer} onChange={(e) => setEmployer(e.target.value)} required />
              <input className={fieldClass} placeholder="Role" value={roleTitle} onChange={(e) => setRoleTitle(e.target.value)} required />
              <input className={fieldClass} type="date" value={startedOn} onChange={(e) => setStartedOn(e.target.value)} required />
              <input className={fieldClass} type="date" value={endedOn} onChange={(e) => setEndedOn(e.target.value)} />
            </>
          }
          onUpload={async (file) => {
            const body = new FormData();
            body.append("employer", employer);
            body.append("roleTitle", roleTitle);
            body.append("startedOn", startedOn);
            if (endedOn) body.append("endedOn", endedOn);
            body.append("file", file);
            await api.post(paths.experience, body);
            setEmployer("");
            setRoleTitle("");
            setStartedOn("");
            setEndedOn("");
            onSaved("Work record saved.");
          }}
        />
      )}
    </Card>
  );
}

function FileForm({
  label,
  fields,
  existing,
  onUpload
}: {
  label: string;
  fields?: ReactNode;
  existing?: KycDocDto;
  onUpload: (file: File) => Promise<void>;
}) {
  const [file, setFile] = useState<File | null>(null);
  const [ask, setAsk] = useState(false);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  function prepare(e: FormEvent) {
    e.preventDefault();
    const input = (e.target as HTMLFormElement).elements.namedItem("file") as HTMLInputElement;
    const chosen = input.files?.[0] ?? null;
    if (!chosen) return;
    setFile(chosen);
    setError("");
    setAsk(true);
  }
  async function confirm() {
    if (!file) return;
    setBusy(true);
    setError("");
    try {
      await onUpload(file);
      setAsk(false);
      setFile(null);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <form className="mt-3 space-y-2" onSubmit={prepare}>
      <p className="text-sm font-medium text-slate-800">{label}</p>
      {existing && (
        <div>
          <p className="text-xs text-slate-500">Latest file</p>
          <PhotoThumb id={existing.id} kind={existing.label} path="kyc-docs" />
        </div>
      )}
      {fields}
      <input name="file" type="file" accept="image/jpeg,image/png,image/webp" required={!ask} />
      {!ask && <button className={btnPrimary}>Continue</button>}
      {ask && file && (
        <div className="rounded-xl bg-slate-50 p-3">
          <p className="text-sm text-slate-700">Upload {file.name}?</p>
          {error && <p className="mt-1 text-sm text-red-600">{error}</p>}
          <div className="mt-2 flex gap-2">
            <button type="button" className={btnPrimary} disabled={busy} onClick={confirm}>{busy ? "Uploading…" : "Upload"}</button>
            <button type="button" className={btnSecondary} disabled={busy} onClick={() => { setAsk(false); setError(""); }}>Cancel</button>
          </div>
        </div>
      )}
    </form>
  );
}

function RecordList({
  rows,
  onDone
}: {
  rows: { id: number; title: string; documentId?: number | null; detailsMatch: boolean; confirmPath: string }[];
  onDone: () => void;
}) {
  const [error, setError] = useState("");
  async function confirm(path: string) {
    setError("");
    try {
      await api.post(path, {});
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  if (rows.length === 0) return null;
  return (
    <ul className="mt-3 space-y-3">
      {error && <p className="text-sm text-red-600">{error}</p>}
      {rows.map((r) => (
        <li key={r.id} className="rounded-xl border border-slate-100 p-3">
          <p className="text-sm text-slate-800">{r.title}</p>
          {r.documentId ? <PhotoThumb id={r.documentId} kind="document" path="kyc-docs" /> : null}
          {r.detailsMatch ? (
            <p className="mt-2 text-xs font-medium text-emerald-700">Saved</p>
          ) : (
            <button type="button" className={`${btnPrimary} mt-2`} onClick={() => confirm(r.confirmPath)}>Confirm this record</button>
          )}
        </li>
      ))}
    </ul>
  );
}
