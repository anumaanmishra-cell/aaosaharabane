import { fieldClass } from "./ui";

export function IdentityFields({
  idKind,
  setIdKind,
  aadhaar,
  setAadhaar,
  aadhaarConsent,
  setAadhaarConsent,
  altId,
  setAltId,
  field = fieldClass,
  consentLabel = "I consent to offline Aadhaar use. Aadhaar is not mandatory."
}: {
  idKind: string;
  setIdKind: (value: string) => void;
  aadhaar: string;
  setAadhaar: (value: string) => void;
  aadhaarConsent: boolean;
  setAadhaarConsent: (value: boolean) => void;
  altId: string;
  setAltId: (value: string) => void;
  field?: string;
  consentLabel?: string;
}) {
  return (
    <>
      <select className={field} value={idKind} onChange={(e) => setIdKind(e.target.value)}>
        <option value="aadhaar">Aadhaar (optional, last 4 stored)</option>
        <option value="passport">Passport</option>
        <option value="voter">Voter ID</option>
        <option value="dl">Driving licence</option>
      </select>
      {idKind === "aadhaar" ? (
        <>
          <input className={field} placeholder="Aadhaar (12 digits, we store last 4)" value={aadhaar} onChange={(e) => setAadhaar(e.target.value)} inputMode="numeric" maxLength={12} />
          <label className="flex items-start gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={aadhaarConsent} onChange={(e) => setAadhaarConsent(e.target.checked)} />
            {consentLabel}
          </label>
        </>
      ) : (
        <input className={field} placeholder="ID number" value={altId} onChange={(e) => setAltId(e.target.value)} required />
      )}
    </>
  );
}

export function CouncilFields({
  kind,
  councilName,
  setCouncilName,
  council,
  setCouncil,
  councilExpiry,
  setCouncilExpiry,
  nuid,
  setNuid,
  field = fieldClass
}: {
  kind: string;
  councilName: string;
  setCouncilName: (value: string) => void;
  council: string;
  setCouncil: (value: string) => void;
  councilExpiry: string;
  setCouncilExpiry: (value: string) => void;
  nuid: string;
  setNuid: (value: string) => void;
  field?: string;
}) {
  return (
    <>
      <input className={field} placeholder={kind === "3" ? "State physiotherapy council" : "State nursing council"} value={councilName} onChange={(e) => setCouncilName(e.target.value)} required />
      <input className={field} placeholder={kind === "3" ? "Physiotherapy council registration number" : "RN/RM number"} value={council} onChange={(e) => setCouncil(e.target.value)} required />
      <input className={field} type="date" value={councilExpiry} onChange={(e) => setCouncilExpiry(e.target.value)} required />
      {kind === "0" && <input className={field} placeholder="NUID (optional)" value={nuid} onChange={(e) => setNuid(e.target.value)} />}
    </>
  );
}
