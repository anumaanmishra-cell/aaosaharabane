import { FormEvent, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api, cachedGet, invalidateGet } from "../../api/client";
import { useAuth } from "../../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, SearchableSelect, btnDanger, btnPrimary, btnSecondary, fieldClass, visitTone } from "../../components/ui";
import { useT } from "../../i18n";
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
} from "../../api/types";
import { caregiverKind, kycStatus, requestStatus, visitStatus } from "../../api/types";
import { OfflineAadhaarForm } from "../../components/OfflineAadhaarForm";
import { AccountDeleteBar } from "../../pages/CompliancePages";

import { PhotoThumb, formatWhen, kycKinds, kycTone, visitLabel } from "../../components/pageBits";
import { BackgroundForms } from "./BackgroundForms";

export function CaregiverKyc() {
  const { t } = useT();
  const [pack, setPack] = useState<MyKycDto | null>(null);
  const [error, setError] = useState("");
  const [busy, setBusy] = useState("");
  async function load(fresh = false) {
    if (fresh) invalidateGet("/me/kyc");
    setPack(await cachedGet<MyKycDto>("/me/kyc"));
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
      await load(true);
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy("");
    }
  }
  if (!pack) return <Err error={error} />;
  const nursing = pack.kind === 0 || pack.kind === 3;
  const slots = kycKinds.filter((slot) => slot.kind !== "Certificate" || nursing);
  const subtitle = pack.agencyHandles
    ? t("agencyKyc")
    : pack.kind === 0
      ? "Add your nursing qualification, council licence, and certificates. Confirm each document matches the details you typed."
      : pack.kind === 3
        ? "Add your physiotherapy qualification, council registration, and certificates. Confirm each document matches the details you typed."
        : "Add a training certificate or work record for attendant or ayah work, then confirm the document matches. A nursing council licence is not required.";
  return (
    <div className="space-y-4">
      <PageHeader title={t("kyc")} subtitle={subtitle} />
      <Badge tone={kycTone(pack.status)}>
        {kycStatus[pack.status] ?? pack.status}
        {pack.status === 2 && pack.reason ? ` · ${pack.reason}` : ""}
      </Badge>
      <Err error={error} />
      <OfflineAadhaarForm verifiedAt={pack.aadhaarVerifiedAt} verifiedName={pack.aadhaarVerifiedName} masked={pack.aadhaar} onDone={() => load(true)} />
      {(pack.kind === 0 || pack.kind === 3) && <PracticeLicenceForm pack={pack} onDone={() => load(true)} />}
      <BackgroundForms nursing={nursing} education={pack.education ?? []} experience={pack.experience ?? []} onDone={() => load(true)} />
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
              {slot.kind === "Certificate"
                ? pack.kind === 3
                  ? "State physiotherapy council certificate"
                  : pack.kind === 0
                    ? "State nursing council certificate"
                    : slot.label
                : slot.label}
            </p>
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

function PracticeLicenceForm({ pack, onDone }: { pack: MyKycDto; onDone: () => void }) {
  const physio = pack.kind === 3;
  const [name, setName] = useState(pack.councilName ?? "");
  const [number, setNumber] = useState(pack.councilNumber ?? "");
  const [expiry, setExpiry] = useState((pack.councilExpiry ?? "").slice(0, 10));
  const [nuid, setNuid] = useState(pack.nuid ?? "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(e: FormEvent) {
    e.preventDefault();
    setBusy(true);
    setError("");
    try {
      await api.post("/me/practice-licence", { councilName: name, councilNumber: number, councilExpiry: expiry, nuid: physio ? null : nuid || null });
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
        <p className="font-medium text-slate-800">{physio ? "State physiotherapy council" : "State nursing council"}</p>
        {error && <p className="text-sm text-red-600">{error}</p>}
        <input className={fieldClass} placeholder={physio ? "Council name" : "State nursing council"} value={name} onChange={(e) => setName(e.target.value)} required />
        <input className={fieldClass} placeholder={physio ? "Registration number" : "RN/RM number"} value={number} onChange={(e) => setNumber(e.target.value)} required />
        <input className={fieldClass} type="date" value={expiry} onChange={(e) => setExpiry(e.target.value)} required />
        {!physio && <input className={fieldClass} placeholder="NUID (optional)" value={nuid} onChange={(e) => setNuid(e.target.value)} />}
        <button className={btnPrimary} disabled={busy}>Save licence</button>
      </form>
    </Card>
  );
}
