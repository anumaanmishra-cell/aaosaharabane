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
import { AccountDeleteBar } from "../../pages/CompliancePages";

import { PhotoThumb, formatWhen, visitLabel } from "../../components/pageBits";

export function FamilyHome() {
  const [elders, setElders] = useState<ElderDto[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [name, setName] = useState("");
  const [age, setAge] = useState("78");
  const [gender, setGender] = useState("Male");
  const [address, setAddress] = useState("");
  const [conditions, setConditions] = useState("");
  const [allergies, setAllergies] = useState("");
  const [emergency, setEmergency] = useState("");
  const [consentHealth, setConsentHealth] = useState(false);
  const [consentPhotos, setConsentPhotos] = useState(false);
  const [hospitals, setHospitals] = useState<{ id: number; name: string }[]>([]);
  const [shareElder, setShareElder] = useState("");
  const [shareHospital, setShareHospital] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [notices, setNotices] = useState<{ id: number; message: string; at: string }[]>([]);

  async function load() {
    const [e, ep, s, h, n] = await Promise.all([
      api.get<ElderDto[]>("/family/elders"),
      api.get<EpisodeDto[]>("/episodes"),
      api.get<SosEventDto[]>("/family/sos"),
      api.get<{ id: number; name: string }[]>("/hospitals").catch(() => ({ data: [] as { id: number; name: string }[] })),
      api.get<{ id: number; message: string; at: string }[]>("/family/notices").catch(() => ({ data: [] as { id: number; message: string; at: string }[] }))
    ]);
    setHospitals(h.data);
    setElders(e.data);
    setEpisodes(ep.data);
    setSos(s.data);
    setNotices(n.data);
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);

  async function add(ev: FormEvent) {
    ev.preventDefault();
    setError("");
    setNotice("");
    try {
      await api.post("/family/elders", {
        fullName: name,
        age: Number(age),
        gender,
        address,
        city: "Delhi NCR",
        conditions: conditions || null,
        allergies: allergies || null,
        emergencyContact: emergency || null,
        consentHealth,
        consentPhotos
      });
      setName("");
      setConditions("");
      setAllergies("");
      setEmergency("");
      setAddress("");
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function raiseSos(el: ElderDto) {
    setError("");
    setNotice("");
    try {
      await api.post(`/elders/${el.id}/sos`, { elderId: el.id, ok: false });
      setNotice(`SOS recorded for ${el.fullName}.`);
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="Home" subtitle="Elders in your family, SOS alerts, and open care episodes." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <Card>
        <p className="mb-3 text-sm font-medium text-slate-800">Add elder</p>
        <form onSubmit={add} className="grid gap-2 sm:grid-cols-2">
          <input className={fieldClass} placeholder="Full name" value={name} onChange={(e) => setName(e.target.value)} required />
          <input className={fieldClass} placeholder="Age" value={age} onChange={(e) => setAge(e.target.value)} required inputMode="numeric" />
          <select className={fieldClass} value={gender} onChange={(e) => setGender(e.target.value)}>
            <option value="Male">Male</option>
            <option value="Female">Female</option>
            <option value="Other">Other</option>
          </select>
          <input className={fieldClass} placeholder="Emergency contact" value={emergency} onChange={(e) => setEmergency(e.target.value)} />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Address" value={address} onChange={(e) => setAddress(e.target.value)} required />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Medical conditions" value={conditions} onChange={(e) => setConditions(e.target.value)} />
          <input className={`${fieldClass} sm:col-span-2`} placeholder="Allergies" value={allergies} onChange={(e) => setAllergies(e.target.value)} />
          <label className="flex items-center gap-2 text-sm sm:col-span-2">
            <input type="checkbox" checked={consentHealth} onChange={(e) => setConsentHealth(e.target.checked)} required />
            Health-data consent (required)
          </label>
          <label className="flex items-center gap-2 text-sm sm:col-span-2">
            <input type="checkbox" checked={consentPhotos} onChange={(e) => setConsentPhotos(e.target.checked)} />
            Photo consent (wound/ID)
          </label>
          <p className="sm:col-span-2 text-xs text-slate-500">Adults 18+ only. This is not government-verified care.</p>
          <div className="sm:col-span-2">
            <button className={btnPrimary}>Save</button>
          </div>
        </form>
      </Card>
      {elders.length === 0 ? (
        <EmptyState>No elders yet. Add one above.</EmptyState>
      ) : (
        <ul className="grid gap-3 sm:grid-cols-2">
          {elders.map((el) => (
            <li key={el.id}>
              <Card>
                <p className="text-lg font-semibold text-slate-900">{el.fullName}</p>
                <p className="mt-1 text-sm text-slate-600">
                  {el.gender ?? "—"} · {el.age} yrs
                </p>
                {el.conditions && <p className="mt-1 text-sm text-slate-600">{el.conditions}</p>}
                {el.allergies && <p className="text-xs text-slate-500">Allergies: {el.allergies}</p>}
                <p className="mt-2 text-xs text-slate-500">
                  Health consent {el.consentHealth ? "on" : "withdrawn"} · photo consent {el.consentPhotos ? "on" : "withdrawn"}
                </p>
                <div className="mt-3 flex flex-wrap gap-2">
                  <button type="button" className={btnDanger} onClick={() => raiseSos(el)}>
                    SOS
                  </button>
                  <button
                    type="button"
                    className={btnSecondary}
                    onClick={async () => {
                      setError("");
                      try {
                        await api.put(`/family/elders/${el.id}/consent`, { consentHealth: !el.consentHealth, consentPhotos: el.consentPhotos });
                        await load();
                      } catch (err) {
                        setError(err instanceof Error ? err.message : "Failed");
                      }
                    }}
                  >
                    {el.consentHealth ? "Withdraw health consent" : "Give health consent"}
                  </button>
                  <button
                    type="button"
                    className={btnSecondary}
                    onClick={async () => {
                      setError("");
                      try {
                        await api.put(`/family/elders/${el.id}/consent`, { consentHealth: el.consentHealth, consentPhotos: !el.consentPhotos });
                        await load();
                      } catch (err) {
                        setError(err instanceof Error ? err.message : "Failed");
                      }
                    }}
                  >
                    {el.consentPhotos ? "Withdraw photo consent" : "Give photo consent"}
                  </button>
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <Card>
        <p className="mb-3 text-sm font-medium text-slate-800">Share elder with a verified hospital</p>
        <form
          className="grid gap-2 sm:grid-cols-2"
          onSubmit={async (e) => {
            e.preventDefault();
            setError("");
            setNotice("");
            try {
              await api.post("/family/share-hospital", { elderId: Number(shareElder), hospitalId: Number(shareHospital) });
              setNotice("Hospital can now see this elder for discharge.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }}
        >
          <select className={fieldClass} value={shareElder} onChange={(e) => setShareElder(e.target.value)} required>
            <option value="">Elder</option>
            {elders.map((el) => (
              <option key={el.id} value={el.id}>{el.fullName}</option>
            ))}
          </select>
          <select className={fieldClass} value={shareHospital} onChange={(e) => setShareHospital(e.target.value)} required>
            <option value="">Hospital</option>
            {hospitals.map((h) => (
              <option key={h.id} value={h.id}>{h.name}</option>
            ))}
          </select>
          <div className="sm:col-span-2">
            <button className={btnSecondary}>Share</button>
          </div>
        </form>
      </Card>
      {notices.length > 0 && (
        <Card>
          <p className="mb-2 text-sm font-medium text-slate-800">Notices</p>
          <ul className="space-y-1 text-sm text-slate-600">
            {notices.map((row) => (
              <li key={row.id}>{row.message}</li>
            ))}
          </ul>
        </Card>
      )}
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">SOS alerts</h3>
        {sos.length === 0 ? (
          <EmptyState>No SOS events yet.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {sos.map((s) => (
              <li key={s.id}>
                <Card className="flex items-center justify-between py-3">
                  <div>
                    <p className="font-medium text-slate-900">{s.elderName}</p>
                    <p className="text-xs text-slate-500">{formatWhen(s.at)} · location {s.location ?? "not shared"}</p>
                  </div>
                  <Badge tone={s.ok ? "emerald" : "red"}>{s.ok ? "I am ok" : "SOS"}</Badge>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Episodes</h3>
        {episodes.length === 0 ? (
          <EmptyState>No care episodes yet. Book from Find care.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {episodes.map((ep) => (
              <li key={ep.id}>
                <Card>
                  <Link className="font-medium text-brand-700" to={`/family/episodes/${ep.id}`}>
                    {ep.elderName} · {ep.planTemplate}
                  </Link>
                </Card>
              </li>
            ))}
          </ul>
        )}
      </div>
    </div>
  );
}
