import { useState } from "react";
import { api } from "../api/client";
import type { AdminKycPackDto, OrgKycPackDto, ReviewerCheckDto } from "../api/types";
import { cinRequired } from "./OrgKycStages";
import { btnPrimary, btnSecondary, fieldClass } from "./ui";

export const lookupLinks = {
  nursing: "https://nrts.indiannursingcouncil.gov.in",
  gstin: "https://services.gst.gov.in/services/searchtp",
  pan: "https://eportal.incometax.gov.in/iec/foservices/#/pre-login/verifyYourPAN",
  cin: "https://www.mca.gov.in/content/mca/global/en/mca/master-data/MDS.html"
};

export type ReviewerCheckItem = {
  kind: string;
  title: string;
  detail: string;
  href?: string;
  linkLabel?: string;
};

export function caregiverCheckItems(pack: AdminKycPackDto): ReviewerCheckItem[] {
  const items: ReviewerCheckItem[] = [
    {
      kind: "identity",
      title: "Identity",
      detail: pack.offlineEkycDone
        ? `UIDAI offline eKYC · ${pack.aadhaarVerifiedName ?? pack.fullName} · ${pack.aadhaar ?? "—"}`
        : `Other ID · ${pack.altIdNumber ?? "—"}`
    }
  ];
  if (pack.pan?.trim()) {
    items.push({
      kind: "pan",
      title: "PAN",
      detail: pack.pan,
      href: lookupLinks.pan,
      linkLabel: "Open PAN verify"
    });
  }
  if (pack.kind === 0) {
    items.push({
      kind: "nursing",
      title: "Nursing register",
      detail: `${pack.aadhaarVerifiedName || pack.fullName} · ${pack.councilName ?? "—"} · RN/RM ${pack.councilNumber ?? "—"}${pack.nuid ? ` · NUID ${pack.nuid}` : ""}`,
      href: lookupLinks.nursing,
      linkLabel: "Open the government register"
    });
  }
  if (pack.kind === 3) {
    items.push({
      kind: "physioCouncil",
      title: "Physiotherapy council certificate",
      detail: `${pack.councilName ?? "—"} · ${pack.councilNumber ?? "—"} · expiry ${pack.councilExpiry?.slice(0, 10) ?? "—"}`
    });
  }
  items.push({
    kind: "police",
    title: "Police verification letter",
    detail: pack.documents.some((d) => d.kind === "Police") ? "Police letter uploaded" : "Police letter not uploaded yet"
  });
  return items;
}

export function orgCheckItems(pack: OrgKycPackDto): ReviewerCheckItem[] {
  const items: ReviewerCheckItem[] = [
    {
      kind: "gstin",
      title: "GSTIN",
      detail: pack.gstin ?? "—",
      href: lookupLinks.gstin,
      linkLabel: "Search GST taxpayer"
    },
    {
      kind: "pan",
      title: "PAN",
      detail: pack.pan ?? "—",
      href: lookupLinks.pan,
      linkLabel: "Open PAN verify"
    }
  ];
  if (cinRequired(pack.entityType)) {
    items.push({
      kind: "cin",
      title: "CIN or LLPIN",
      detail: pack.cin ?? "—",
      href: lookupLinks.cin,
      linkLabel: "Open MCA master data"
    });
  }
  if (pack.claimsClinicalNursing) {
    items.push({
      kind: "clinicalLicence",
      title: "Clinical licence",
      detail: `${pack.clinicalLicenceNo ?? "—"} · ${pack.clinicalLicenceAuthority ?? "—"}${pack.clinicalLicenceExpiry ? ` · expires ${pack.clinicalLicenceExpiry.slice(0, 10)}` : ""}`
    });
  }
  return items;
}

export function checkMatched(checks: ReviewerCheckDto[] | null | undefined, kind: string) {
  return !!checks?.some((c) => c.kind === kind && c.matched);
}

export function caregiverReviewerBlockers(pack: AdminKycPackDto) {
  return caregiverCheckItems(pack)
    .filter((item) => !checkMatched(pack.reviewerChecks, item.kind))
    .map((item) => `Reviewer records that ${item.title} matched`);
}

export function orgReviewerBlockers(pack: OrgKycPackDto) {
  return orgCheckItems(pack)
    .filter((item) => !checkMatched(pack.reviewerChecks, item.kind))
    .map((item) => `Reviewer records that ${item.title} matched`);
}

export function ReviewerCheckList({
  items,
  checks,
  savePath,
  locked,
  onSaved
}: {
  items: ReviewerCheckItem[];
  checks?: ReviewerCheckDto[] | null;
  savePath: string;
  locked?: boolean;
  onSaved: () => void;
}) {
  return (
    <section className="rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
      <h3 className="font-semibold text-slate-900">Reviewer checks</h3>
      <p className="mt-1 text-sm text-slate-500">Open the official lookup where one is listed, compare it with the saved details, then record Matched or Not matched. Pass stays blocked until every required check is Matched.</p>
      <ul className="mt-4 space-y-4">
        {items.map((item) => (
          <li key={item.kind}>
            <ReviewerCheckRow item={item} saved={checks?.find((c) => c.kind === item.kind)} savePath={savePath} locked={locked} onSaved={onSaved} />
          </li>
        ))}
      </ul>
    </section>
  );
}

function ReviewerCheckRow({
  item,
  saved,
  savePath,
  locked,
  onSaved
}: {
  item: ReviewerCheckItem;
  saved?: ReviewerCheckDto;
  savePath: string;
  locked?: boolean;
  onSaved: () => void;
}) {
  const [note, setNote] = useState(saved?.note ?? "");
  const [error, setError] = useState("");
  const [busy, setBusy] = useState(false);
  async function save(matched: boolean) {
    setBusy(true);
    setError("");
    try {
      await api.post(savePath, { kind: item.kind, matched, note: note || null });
      onSaved();
    } catch (e) {
      setError(e instanceof Error ? e.message : "Failed");
    } finally {
      setBusy(false);
    }
  }
  return (
    <div className="rounded-xl border border-slate-100 p-3">
      <p className="font-medium text-slate-800">{item.title}</p>
      <p className="mt-1 text-sm text-slate-600">{item.detail}</p>
      {item.href && (
        <a className="mt-2 inline-flex text-sm text-brand-700" href={item.href} target="_blank" rel="noreferrer">
          {item.linkLabel}
        </a>
      )}
      {saved && (
        <p className={`mt-2 text-xs ${saved.matched ? "text-emerald-700" : "text-amber-800"}`}>
          Last result: {saved.matched ? "Matched" : "Not matched"} · {saved.at.slice(0, 10)}
        </p>
      )}
      {error && <p className="mt-2 text-sm text-red-600">{error}</p>}
      {!locked && (
        <div className="mt-3 space-y-2">
          <input className={fieldClass} placeholder="Note (optional)" value={note} onChange={(e) => setNote(e.target.value)} maxLength={400} />
          <div className="flex flex-wrap gap-2">
            <button type="button" className={btnPrimary} disabled={busy} onClick={() => save(true)}>Matched</button>
            <button type="button" className={btnSecondary} disabled={busy} onClick={() => save(false)}>Not matched</button>
          </div>
        </div>
      )}
    </div>
  );
}
