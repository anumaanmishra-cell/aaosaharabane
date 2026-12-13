import { FormEvent, useEffect, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { api } from "../api/client";
import { homeFor, useAuth } from "../auth/AuthContext";
import AddressFields, { emptyAddress, type AddressValue } from "../components/AddressFields";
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
  const needsAadhaar = role === "caregiver" || role === "elder" || orgRole;

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    const path = paths[role];
    if (!path) {
      setError("Choose who you are registering as.");
      return;
    }
    try {
      const payload: Record<string, unknown> = { fullName, phone, password, address };
      if (role === "caregiver") Object.assign(payload, { pan, aadhaar, kind: Number(kind), years: 1, hourlyRate: 250, liveInOk: true });
      if (role === "agency") Object.assign(payload, { agencyName: org, legalName: legalName || org, pan, gstin, signerAadhaar: aadhaar });
      if (role === "hospital") Object.assign(payload, { hospitalName: org, legalName: legalName || org, pan, gstin, signerAadhaar: aadhaar });
      if (role === "elder") {
        payload.aadhaar = aadhaar;
        payload.age = Number(age);
        payload.gender = gender;
        payload.conditions = conditions || null;
        payload.allergies = allergies || null;
      }
      const data = await register(path, payload);
      navigate(homeFor(data.role));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  const field = fieldClass;

  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col justify-center p-6">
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
        {needsAadhaar && (
          <input
            className={field}
            placeholder={orgRole ? "Signer Aadhaar" : "Aadhaar"}
            value={aadhaar}
            onChange={(e) => setAadhaar(e.target.value)}
            required
            inputMode="numeric"
            maxLength={12}
          />
        )}
        {orgRole && <input className={field} placeholder="GSTIN" value={gstin} onChange={(e) => setGstin(e.target.value)} required maxLength={15} />}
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
        <input type="password" className={field} placeholder="Password" value={password} onChange={(e) => setPassword(e.target.value)} required minLength={6} />
        <button className={`${btnPrimary} w-full`}>Register</button>
      </form>
      <Link className="mt-4 text-sm text-brand-700" to="/login">
        Back to login
      </Link>
    </div>
  );
}
