import { FormEvent, useState } from "react";
import { api } from "../../api/client";
import type { EducationDto, ExperienceDto } from "../../api/types";
import { PhotoThumb } from "../../components/pageBits";
import { Card, btnPrimary, fieldClass } from "../../components/ui";

export function BackgroundForms({
  nursing,
  education,
  experience,
  onDone,
  base = "/me/kyc"
}: {
  nursing: boolean;
  education: EducationDto[];
  experience: ExperienceDto[];
  onDone: () => void;
  base?: string;
}) {
  return (
    <div className="space-y-4">
      <EducationForm nursing={nursing} rows={education} onDone={onDone} base={base} />
      <ExperienceForm nursing={nursing} rows={experience} onDone={onDone} base={base} />
    </div>
  );
}

function EducationForm({ nursing, rows, onDone, base }: { nursing: boolean; rows: EducationDto[]; onDone: () => void; base: string }) {
  const [qualification, setQualification] = useState("");
  const [institute, setInstitute] = useState("");
  const [year, setYear] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    const input = (e.target as HTMLFormElement).elements.namedItem("file") as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    setBusy(true);
    setError("");
    const body = new FormData();
    body.append("qualification", qualification);
    body.append("institute", institute);
    body.append("year", year);
    body.append("file", file);
    try {
      await api.post(`${base}/education`, body);
      setQualification("");
      setInstitute("");
      setYear("");
      input.value = "";
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <form className="space-y-2" onSubmit={save}>
        <p className="font-medium text-slate-800">{nursing ? "Nursing or clinical qualification" : "Training or school"}</p>
        <p className="text-sm text-slate-500">
          {nursing
            ? "Required. Enter the qualification, then confirm the certificate photo matches those details."
            : "Optional if you add a confirmed work record. A nursing council licence is not required for attendant or ayah work."}
        </p>
        {error && <p className="text-sm text-red-600">{error}</p>}
        <input className={fieldClass} placeholder={nursing ? "GNM, BSc Nursing, or degree" : "Training or class"} value={qualification} onChange={(e) => setQualification(e.target.value)} required />
        <input className={fieldClass} placeholder="Institute or school" value={institute} onChange={(e) => setInstitute(e.target.value)} required />
        <input className={fieldClass} placeholder="Year completed" inputMode="numeric" value={year} onChange={(e) => setYear(e.target.value)} required />
        <input name="file" type="file" accept="image/jpeg,image/png,image/webp" required />
        <button className={btnPrimary} disabled={busy}>Save qualification</button>
      </form>
      <RecordList
        rows={rows.map((r) => ({
          id: r.id,
          title: `${r.qualification} · ${r.institute} · ${r.yearCompleted}`,
          documentId: r.documentId,
          detailsMatch: r.detailsMatch,
          confirmPath: `${base}/education/${r.id}/confirm`
        }))}
        onDone={onDone}
      />
    </Card>
  );
}

function ExperienceForm({ nursing, rows, onDone, base }: { nursing: boolean; rows: ExperienceDto[]; onDone: () => void; base: string }) {
  const [employer, setEmployer] = useState("");
  const [roleTitle, setRoleTitle] = useState("");
  const [startedOn, setStartedOn] = useState("");
  const [endedOn, setEndedOn] = useState("");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    const input = (e.target as HTMLFormElement).elements.namedItem("file") as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) return;
    setBusy(true);
    setError("");
    const body = new FormData();
    body.append("employer", employer);
    body.append("roleTitle", roleTitle);
    body.append("startedOn", startedOn);
    if (endedOn) body.append("endedOn", endedOn);
    body.append("file", file);
    try {
      await api.post(`${base}/experience`, body);
      setEmployer("");
      setRoleTitle("");
      setStartedOn("");
      setEndedOn("");
      input.value = "";
      onDone();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <Card>
      <form className="space-y-2" onSubmit={save}>
        <p className="font-medium text-slate-800">{nursing ? "Work experience (optional)" : "Work experience"}</p>
        <p className="text-sm text-slate-500">
          {nursing
            ? "Add a hospital or clinic and a letter or certificate, then confirm it matches."
            : "Required unless a training certificate is confirmed. Add the household or employer and a supporting photo."}
        </p>
        {error && <p className="text-sm text-red-600">{error}</p>}
        <input className={fieldClass} placeholder="Employer or household" value={employer} onChange={(e) => setEmployer(e.target.value)} required />
        <input className={fieldClass} placeholder="Role" value={roleTitle} onChange={(e) => setRoleTitle(e.target.value)} required />
        <input className={fieldClass} type="date" value={startedOn} onChange={(e) => setStartedOn(e.target.value)} required />
        <input className={fieldClass} type="date" value={endedOn} onChange={(e) => setEndedOn(e.target.value)} />
        <input name="file" type="file" accept="image/jpeg,image/png,image/webp" required />
        <button className={btnPrimary} disabled={busy}>Save experience</button>
      </form>
      <RecordList
        rows={rows.map((r) => ({
          id: r.id,
          title: `${r.roleTitle} at ${r.employer} · ${r.startedOn.slice(0, 10)}${r.endedOn ? ` to ${r.endedOn.slice(0, 10)}` : " to now"}`,
          documentId: r.documentId,
          detailsMatch: r.detailsMatch,
          confirmPath: `${base}/experience/${r.id}/confirm`
        }))}
        onDone={onDone}
      />
    </Card>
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
    <ul className="mt-4 space-y-3">
      {error && <p className="text-sm text-red-600">{error}</p>}
      {rows.map((r) => (
        <li key={r.id} className="rounded-xl border border-slate-100 p-3">
          <p className="text-sm text-slate-800">{r.title}</p>
          {r.documentId ? <PhotoThumb id={r.documentId} kind="document" path="kyc-docs" /> : null}
          {r.detailsMatch ? (
            <p className="mt-2 text-xs font-medium text-emerald-700">Details match this document</p>
          ) : (
            <button type="button" className={`${btnPrimary} mt-2`} onClick={() => confirm(r.confirmPath)}>
              Details match this document
            </button>
          )}
        </li>
      ))}
    </ul>
  );
}
