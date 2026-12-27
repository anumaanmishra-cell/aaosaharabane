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

import { PhotoThumb, formatWhen, kycTone, visitLabel } from "../../components/pageBits";

export function AgencyHome() {
  const [occ, setOcc] = useState<{ hoursRostered: number; hoursBilled: number } | null>(null);
  const [staff, setStaff] = useState<{ id: number; fullName: string; kind: number; kycStatus: number }[]>([]);
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [staffId, setStaffId] = useState("");
  const [branches, setBranches] = useState<{ id: number; name: string; city: string }[]>([]);
  const [consumables, setConsumables] = useState<{ id: number; elderId: number; item: string; quantity: number }[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [branchName, setBranchName] = useState("");
  const [branchCity, setBranchCity] = useState("Delhi NCR");
  const [item, setItem] = useState("Gloves");
  const [qty, setQty] = useState("1");
  const [elderId, setElderId] = useState("");
  const [error, setError] = useState("");
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [incidents, setIncidents] = useState<IncidentDto[]>([]);
  const { t } = useT();

  async function load() {
    const [o, s, sh, b, c, e, alerts, incidentsRes] = await Promise.all([
      api.get("/agency/occupancy"),
      api.get<{ id: number; fullName: string; kind: number; kycStatus: number }[]>("/agency/staff"),
      api.get<ShiftDto[]>("/shifts"),
      api.get<{ id: number; name: string; city: string }[]>("/agency/branches"),
      api.get<{ id: number; elderId: number; item: string; quantity: number }[]>("/agency/consumables"),
      api.get<EpisodeDto[]>("/episodes"),
      api.get<SosEventDto[]>("/desk/sos"),
      api.get<IncidentDto[]>("/desk/incidents")
    ]);
    setOcc(o.data);
    setStaff(s.data);
    setShifts(sh.data);
    setBranches(b.data);
    setConsumables(c.data);
    setEpisodes(e.data);
    setSos(alerts.data);
    setIncidents(incidentsRes.data);
    if (s.data[0] && !staffId) setStaffId(String(s.data[0].id));
    if (e.data[0] && !elderId) setElderId(String(e.data[0].elderId));
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);

  return (
    <div className="space-y-6">
      <PageHeader title="Agency" subtitle="Staff, occupancy, replacements, branches, and consumables." />
      <OrgKycBanner to="/agency/verify" />
      <Err error={error} />
      <Card>
        <p className="mb-2 text-sm font-medium text-slate-800">SOS alerts</p>
        {sos.length === 0 ? <p className="text-sm text-slate-500">No SOS for elders on this agency.</p> : (
          <ul className="space-y-1 text-sm">
            {sos.map((row) => (
              <li key={row.id}>{row.elderName} · {row.ok ? "I am ok" : "SOS"} · {formatWhen(row.at)} · location {row.location ?? "not shared"}</li>
            ))}
          </ul>
        )}
      </Card>
      <Card>
        <p className="mb-2 text-sm font-medium text-slate-800">Incidents</p>
        {incidents.length === 0 ? <p className="text-sm text-slate-500">No incidents on this agency.</p> : (
          <ul className="space-y-1 text-sm">
            {incidents.map((row) => (
              <li key={row.id}>{row.note} · {formatWhen(row.at)}</li>
            ))}
          </ul>
        )}
      </Card>
      {occ && (
        <Card>
          <p className="text-sm text-slate-600">
            Hours rostered <span className="font-medium text-slate-900">{occ.hoursRostered}</span> · billed{" "}
            <span className="font-medium text-slate-900">{occ.hoursBilled}</span>
          </p>
        </Card>
      )}
      <ul className="grid gap-2 sm:grid-cols-2">
        {staff.map((s) => (
          <li key={s.id}>
            <Card className="flex items-center justify-between py-3">
              <span className="text-sm text-slate-800">{s.fullName}</span>
              <Badge tone={kycTone(s.kycStatus)}>{kycStatus[s.kycStatus] ?? s.kycStatus}</Badge>
            </Card>
          </li>
        ))}
      </ul>
      <Card>
        <p className="mb-2 font-medium text-slate-800">{t("replace")}</p>
        <select className={`${fieldClass} mb-3`} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
        <ul className="space-y-2">
          {shifts.map((s) => (
            <li key={s.id} className="flex flex-wrap items-center justify-between gap-2 text-sm">
              <span>
                {s.caregiverName} · {formatWhen(s.slotStart)}
              </span>
              <div className="flex items-center gap-2">
                <Badge tone={visitTone(s.visitStatus)}>{visitLabel(s)}</Badge>
                <button
                  className={btnSecondary}
                  onClick={async () => {
                    try {
                      const warn = await api.get<{ warning?: string | null }>("/org/hour-warning", { params: { caregiverId: Number(staffId), start: s.slotStart, end: s.slotEnd } });
                      if (warn.data.warning && !window.confirm(warn.data.warning)) return;
                      await api.post(`/shifts/${s.id}/replace`, { newCaregiverId: Number(staffId) });
                      await load();
                    } catch (err) {
                      setError(err instanceof Error ? err.message : "Failed");
                    }
                  }}
                >
                  {t("replace")}
                </button>
              </div>
            </li>
          ))}
        </ul>
      </Card>
      <Card>
        <form
          className="space-y-2"
          onSubmit={async (e) => {
            e.preventDefault();
            await api.post("/agency/branches", { name: branchName, city: branchCity });
            setBranchName("");
            await load();
          }}
        >
          <p className="font-medium text-slate-800">{t("branches")}</p>
          <input className={fieldClass} placeholder="Name" value={branchName} onChange={(e) => setBranchName(e.target.value)} required />
          <input className={fieldClass} placeholder="City" value={branchCity} onChange={(e) => setBranchCity(e.target.value)} required />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {branches.map((b) => (
            <li key={b.id}>
              {b.name} · {b.city}
            </li>
          ))}
        </ul>
      </Card>
      <Card>
        <form
          className="space-y-2"
          onSubmit={async (e) => {
            e.preventDefault();
            await api.post("/agency/consumables", { elderId: Number(elderId), item, quantity: Number(qty) });
            await load();
          }}
        >
          <p className="font-medium text-slate-800">{t("consumables")}</p>
          <select className={fieldClass} value={elderId} onChange={(e) => setElderId(e.target.value)}>
            {episodes.map((ep) => (
              <option key={ep.id} value={ep.elderId}>
                {ep.elderName}
              </option>
            ))}
          </select>
          <input className={fieldClass} value={item} onChange={(e) => setItem(e.target.value)} required />
          <input className={fieldClass} value={qty} onChange={(e) => setQty(e.target.value)} />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {consumables.map((c) => (
            <li key={c.id}>
              {c.item} × {c.quantity}
            </li>
          ))}
        </ul>
      </Card>
    </div>
  );
}
