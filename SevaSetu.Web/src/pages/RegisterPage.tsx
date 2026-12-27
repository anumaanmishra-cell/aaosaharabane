import { FormEvent, useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api/client";
import { homeFor, useAuth } from "../auth/AuthContext";
import AddressFields, { emptyAddress, type AddressValue } from "../components/AddressFields";
import { CouncilFields, IdentityFields } from "../components/IdentityFields";
import { Logo } from "../components/Logo";
import { btnPrimary, fieldClass } from "../components/ui";

interface RoleOption {
  id: number;
  code: string;
  displayName: string;
}

const paths: Record<string, string> = {
  caregiver: "/auth/register-caregiver",
  hospital: "/auth/register-hospital",
  agency: "/auth/register-agency",
  family: "/auth/register-family",
  elder: "/auth/register-elder"
};

export default function RegisterPage() {
  const { register } = useAuth();
  const navigate = useNavigate();
  const [roles, setRoles] = useState<RoleOption[]>([]);
  const [role, setRole] = useState("");
  const [fullName, setFullName] = useState("");
  const [phone, setPhone] = useState("");
  const [password, setPassword] = useState("");
  const [org, setOrg] = useState("");
  const [legalName, setLegalName] = useState("");
  const [pan, setPan] = useState("");
  const [aadhaar, setAadhaar] = useState("");
  const [aadhaarConsent, setAadhaarConsent] = useState(false);
  const [idKind, setIdKind] = useState("aadhaar");
  const [altId, setAltId] = useState("");
  const [councilName, setCouncilName] = useState("");
  const [council, setCouncil] = useState("");
  const [councilExpiry, setCouncilExpiry] = useState("");
  const [nuid, setNuid] = useState("");
  const [claimsClinical, setClaimsClinical] = useState(false);
  const [licenceNo, setLicenceNo] = useState("");
  const [licenceAuthority, setLicenceAuthority] = useState("");
  const [accepted, setAccepted] = useState(false);
  const [consentHealth, setConsentHealth] = useState(false);
  const [consentWhatsApp, setConsentWhatsApp] = useState(false);
  const [gstin, setGstin] = useState("");
  const [kind, setKind] = useState("1");
  const [address, setAddress] = useState<AddressValue>(emptyAddress);
  const [age, setAge] = useState("75");
  const [gender, setGender] = useState("Male");
  const [conditions, setConditions] = useState("");
  const [allergies, setAllergies] = useState("");
  const [error, setError] = useState("");

  useEffect(() => {
    api.get<RoleOption[]>("/register-roles").then((r) => {
      setRoles(r.data);
      if (r.data[0]) setRole(r.data[0].code);
    }).catch(() => setError("Could not load register options."));
  }, []);

  const orgRole = role === "agency" || role === "hospital";
  const needsPan = role === "caregiver" || orgRole;
  const needsIdentity = role === "caregiver" || role === "elder";
  const clinical = role === "caregiver" && (kind === "0" || kind === "3");

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    const path = paths[role];
    if (!path) {
      setError("Choose who you are registering as.");
      return;
    }
    try {
      const payload: Record<string, unknown> = { fullName, phone, password, address, acceptedTerms: accepted, consentWhatsApp, aadhaarConsent };
      if (role === "caregiver") Object.assign(payload, { pan, aadhaar: idKind === "aadhaar" ? aadhaar : null, idKind, altIdNumber: idKind === "aadhaar" ? null : altId, kind: Number(kind), years: 1, hourlyRate: 250, liveInOk: true, councilName: councilName || null, councilNumber: council || null, councilExpiry: councilExpiry || null, nuid: kind === "0" ? nuid || null : null });
      if (role === "agency") Object.assign(payload, { agencyName: org, legalName: legalName || org, pan, gstin, signerAadhaar: aadhaar || null, claimsClinicalNursing: claimsClinical, clinicalLicenceNo: licenceNo || null, clinicalLicenceAuthority: licenceAuthority || null });
      if (role === "hospital") Object.assign(payload, { hospitalName: org, legalName: legalName || org, pan, gstin, signerAadhaar: aadhaar || null, claimsClinicalNursing: claimsClinical, clinicalLicenceNo: licenceNo || null, clinicalLicenceAuthority: licenceAuthority || null });
      if (role === "elder") {
        payload.aadhaar = idKind === "aadhaar" ? aadhaar : null;
        payload.idKind = idKind;
        payload.altIdNumber = idKind === "aadhaar" ? null : altId;
        payload.age = Number(age);
        payload.gender = gender;
        payload.conditions = conditions || null;
        payload.allergies = allergies || null;
        payload.consentHealth = consentHealth;
      }
      if (role === "family") payload.consentHealthRecords = consentHealth;
      const next = role === "caregiver" ? "/caregiver/kyc" : role === "agency" ? "/agency/verify" : role === "hospital" ? "/hospital/verify" : homeFor(role === "elder" ? "Elder" : role === "family" ? "Family" : null);
      sessionStorage.setItem("ss_next", next);
      await register(path, payload);
      navigate(next);
    } catch (err) {
      sessionStorage.removeItem("ss_next");
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  const field = fieldClass;

  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col justify-center p-6">
      <Logo className="mb-3 h-16 w-16 rounded-2xl" />
      <h1 className="text-2xl font-semibold text-slate-900">Join AaoSaharaBane</h1>
      <p className="mt-1 text-sm text-slate-500">Register as family, elder, caregiver, agency, or hospital.</p>
      <form onSubmit={onSubmit} className="mt-4 space-y-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        {error && <p className="text-sm text-red-600">{error}</p>}
        <select className={field} value={role} onChange={(e) => setRole(e.target.value)} required>
          <option value="">Register as</option>
          {roles.map((r) => (
            <option key={r.id} value={r.code}>{r.displayName}</option>
          ))}
        </select>
        <input className={field} placeholder="Full name" value={fullName} onChange={(e) => setFullName(e.target.value)} required />
        <input className={field} placeholder="Mobile" value={phone} onChange={(e) => setPhone(e.target.value)} required />
        {role === "caregiver" && (
          <select className={field} value={kind} onChange={(e) => setKind(e.target.value)}>
            <option value="0">Nurse</option>
            <option value="1">Attendant</option>
            <option value="2">Ayah</option>
            <option value="3">Physio</option>
          </select>
        )}
        {orgRole && (
          <>
            <input className={field} placeholder={role === "agency" ? "Agency name" : "Hospital name"} value={org} onChange={(e) => setOrg(e.target.value)} required />
            <input className={field} placeholder="Legal name" value={legalName} onChange={(e) => setLegalName(e.target.value)} />
          </>
        )}
        {needsPan && <input className={field} placeholder="PAN" value={pan} onChange={(e) => setPan(e.target.value)} required maxLength={10} />}
        {clinical && (
          <CouncilFields kind={kind} councilName={councilName} setCouncilName={setCouncilName} council={council} setCouncil={setCouncil} councilExpiry={councilExpiry} setCouncilExpiry={setCouncilExpiry} nuid={nuid} setNuid={setNuid} field={field} />
        )}
        {needsIdentity && (
          <IdentityFields idKind={idKind} setIdKind={setIdKind} aadhaar={aadhaar} setAadhaar={setAadhaar} aadhaarConsent={aadhaarConsent} setAadhaarConsent={setAadhaarConsent} altId={altId} setAltId={setAltId} field={field} />
        )}
        {orgRole && (
          <input className={field} placeholder="Signer Aadhaar (optional, last 4 stored)" value={aadhaar} onChange={(e) => setAadhaar(e.target.value)} maxLength={12} inputMode="numeric" />
        )}
        {orgRole && (
          <label className="flex items-start gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={aadhaarConsent} onChange={(e) => setAadhaarConsent(e.target.checked)} />
            I consent if providing signer Aadhaar
          </label>
        )}
        {orgRole && <input className={field} placeholder="GSTIN" value={gstin} onChange={(e) => setGstin(e.target.value)} required maxLength={15} />}
        {orgRole && (
          <label className="flex items-start gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={claimsClinical} onChange={(e) => setClaimsClinical(e.target.checked)} />
            This organisation provides clinical nursing
          </label>
        )}
        {orgRole && claimsClinical && (
          <>
            <input className={field} placeholder="Clinical establishment or nursing-home licence number" value={licenceNo} onChange={(e) => setLicenceNo(e.target.value)} required />
            <input className={field} placeholder="Issuing authority" value={licenceAuthority} onChange={(e) => setLicenceAuthority(e.target.value)} required />
          </>
        )}
        {role === "elder" && (
          <>
            <input className={field} placeholder="Age" value={age} onChange={(e) => setAge(e.target.value)} required inputMode="numeric" />
            <select className={field} value={gender} onChange={(e) => setGender(e.target.value)}>
              <option value="Male">Male</option>
              <option value="Female">Female</option>
              <option value="Other">Other</option>
            </select>
            <input className={field} placeholder="Medical conditions" value={conditions} onChange={(e) => setConditions(e.target.value)} />
            <input className={field} placeholder="Allergies" value={allergies} onChange={(e) => setAllergies(e.target.value)} />
          </>
        )}
        <AddressFields value={address} onChange={setAddress} />
        <input type="password" className={field} placeholder="Password: 8+ chars, upper, lower, digit" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={8} />
        {(role === "family" || role === "elder") && (
          <label className="flex items-start gap-2 text-sm text-slate-700">
            <input type="checkbox" checked={consentHealth} onChange={(e) => setConsentHealth(e.target.checked)} required={role === "elder"} />
            I consent to health records for care matching
          </label>
        )}
        <label className="flex items-start gap-2 text-sm text-slate-700">
          <input type="checkbox" checked={consentWhatsApp} onChange={(e) => setConsentWhatsApp(e.target.checked)} />
          Opt in to WhatsApp reminders (off unless you tick)
        </label>
        <label className="flex items-start gap-2 text-sm text-slate-700">
          <input type="checkbox" checked={accepted} onChange={(e) => setAccepted(e.target.checked)} required />
          I accept the <Link className="text-brand-700" to="/terms">Terms</Link>, <Link className="text-brand-700" to="/privacy">Privacy</Link> and <Link className="text-brand-700" to="/dpdp">DPDP notice</Link>
        </label>
        <button className={`${btnPrimary} w-full`}>Register</button>
      </form>
      <Link className="mt-4 text-sm text-brand-700" to="/login">
        Back to login
      </Link>
    </div>
  );
}
