import { FormEvent, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../../api/client";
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
import { AccountDeleteBar, OrgKycBanner } from "../../pages/CompliancePages";

import { PhotoThumb, formatWhen, visitLabel } from "../../components/pageBits";

export function HospitalHome() {
  const [elderQ, setElderQ] = useState("");
  const [elders, setElders] = useState<{ id: number; fullName: string; age: number; city: string; familyName: string }[]>([]);
  const [elderId, setElderId] = useState("");
  const [diagnosis, setDiagnosis] = useState("");
  const [meds, setMeds] = useState("");
  const [followUp, setFollowUp] = useState("");
  const [doctorName, setDoctorName] = useState("");
  const [doctorRegNo, setDoctorRegNo] = useState("");
  const [redFlag, setRedFlag] = useState("");
  const [staffId, setStaffId] = useState("");
  const [staff, setStaff] = useState<{ id: number; fullName: string; kycStatus: number }[]>([]);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [incidents, setIncidents] = useState<IncidentDto[]>([]);
  useEffect(() => {
    api.get<SosEventDto[]>("/desk/sos").then((r) => setSos(r.data)).catch(() => setSos([]));
    api.get<IncidentDto[]>("/desk/incidents").then((r) => setIncidents(r.data)).catch(() => setIncidents([]));
    api.get<{ id: number; fullName: string; kycStatus: number }[]>("/org/staff").then((r) => {
      const passed = r.data.filter((s) => s.kycStatus === 1);
      setStaff(passed);
    }).catch(() => undefined);
  }, []);
  useEffect(() => {
    if (elderQ.trim().length < 2) {
      setElders([]);
      return;
    }
    api
      .get<{ id: number; fullName: string; age: number; city: string; familyName: string }[]>("/org/elders", { params: { q: elderQ.trim() } })
      .then((r) => setElders(r.data))
      .catch(() => setElders([]));
  }, [elderQ]);
  return (
    <div className="space-y-6">
      <PageHeader title="Hospital discharge" subtitle="Only elders the family has shared with this hospital. Not a global family search." />
      <OrgKycBanner to="/hospital/verify" />
      <Err error={error} />
      <Card>
        <p className="mb-2 text-sm font-medium text-slate-800">SOS alerts</p>
        {sos.length === 0 ? <p className="text-sm text-slate-500">No SOS for elders shared with this hospital.</p> : (
          <ul className="space-y-1 text-sm">
            {sos.map((row) => (
              <li key={row.id}>{row.elderName} · {row.ok ? "I am ok" : "SOS"} · {formatWhen(row.at)} · location {row.location ?? "not shared"}</li>
            ))}
          </ul>
        )}
      </Card>
      <Card>
        <p className="mb-2 text-sm font-medium text-slate-800">Incidents</p>
        {incidents.length === 0 ? <p className="text-sm text-slate-500">No incidents on this hospital.</p> : (
          <ul className="space-y-1 text-sm">
            {incidents.map((row) => (
              <li key={row.id}>{row.note} · {formatWhen(row.at)}</li>
            ))}
          </ul>
        )}
      </Card>
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      <Card>
        <form
          className="space-y-3"
          onSubmit={async (e) => {
            e.preventDefault();
            setError("");
            setSaved("");
            try {
              await api.post("/hospital/packet", {
                elderId: Number(elderId),
                diagnosis,
                meds,
                followUpOn: followUp ? new Date(followUp).toISOString() : null,
                caregiverId: staffId ? Number(staffId) : null,
                doctorName,
                doctorRegNo,
                redFlagNotes: redFlag || null
              });
              setSaved("Discharge packet saved.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }}
        >
          <label className="block text-xs font-medium text-slate-600">Search elder name</label>
          <input className={fieldClass} placeholder="Type 2+ letters" value={elderQ} onChange={(e) => setElderQ(e.target.value)} />
          <SearchableSelect
            options={elders.map((el) => ({ id: String(el.id), label: el.fullName, hint: `${el.age} yrs · ${el.familyName} · ${el.city}` }))}
            value={elderId}
            onChange={setElderId}
            placeholder="Pick elder"
          />
          <textarea className={fieldClass} placeholder="Diagnosis" value={diagnosis} onChange={(e) => setDiagnosis(e.target.value)} required />
          <textarea className={fieldClass} placeholder="Medicines / chart" value={meds} onChange={(e) => setMeds(e.target.value)} required />
          <input className={fieldClass} placeholder="Doctor name" value={doctorName} onChange={(e) => setDoctorName(e.target.value)} required />
          <input className={fieldClass} placeholder="NMC or state medical council number" value={doctorRegNo} onChange={(e) => setDoctorRegNo(e.target.value)} required />
          <textarea className={fieldClass} placeholder="Red-flag notes" value={redFlag} onChange={(e) => setRedFlag(e.target.value)} />
          <input className={fieldClass} type="file" accept="application/pdf,image/jpeg,image/png" onChange={async (e) => {
            const file = e.target.files?.[0];
            if (!file || !elderId) return;
            const body = new FormData();
            body.append("elderId", elderId);
            body.append("file", file);
            try {
              await api.post("/hospital/packet/file", body);
              setSaved("Discharge file saved.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }} />
          <label className="block text-xs font-medium text-slate-600">Follow-up date</label>
          <input className={fieldClass} type="date" value={followUp} onChange={(e) => setFollowUp(e.target.value)} />
          <select className={fieldClass} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
            <option value="">Assign hospital caregiver (optional)</option>
            {staff.map((s) => (
              <option key={s.id} value={s.id}>
                {s.fullName}
              </option>
            ))}
          </select>
          <button className={btnPrimary} disabled={!elderId}>
            Save packet
          </button>
        </form>
      </Card>
      <p className="text-sm text-slate-600">
        Open <Link className="text-brand-700" to="/hospital/visits">Visits</Link> for caregivers registered under this hospital.
      </p>
    </div>
  );
}
