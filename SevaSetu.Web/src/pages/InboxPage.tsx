import { FormEvent, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, SearchableSelect, btnDanger, btnPrimary, btnSecondary, fieldClass, visitTone } from "../components/ui";
import { useT } from "../i18n";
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
} from "../api/types";
import { caregiverKind, kycStatus, requestStatus, visitStatus } from "../api/types";
import { OfflineAadhaarForm } from "../components/OfflineAadhaarForm";
import { AccountDeleteBar } from "../pages/CompliancePages";

import { PhotoThumb, formatWhen, visitLabel } from "../components/pageBits";

export function InboxPage() {
  const [rows, setRows] = useState<CareRequestDto[]>([]);
  const [staff, setStaff] = useState<{ id: number; fullName: string }[]>([]);
  const [staffId, setStaffId] = useState("");
  const [error, setError] = useState("");
  const [kycLock, setKycLock] = useState(false);
  const { role } = useAuth();
  const { t } = useT();
  useEffect(() => {
    let cancelled = false;
    (async () => {
      if (role === "Caregiver") {
        const kyc = await api.get<MyKycDto>("/me/kyc");
        if (cancelled) return;
        if (kyc.data.status !== 1) {
          setKycLock(true);
          return;
        }
      }
      api
        .get<CareRequestDto[]>("/requests")
        .then((r) => setRows(r.data))
        .catch((e) => setError(e.message));
      if (role === "AgencyAdmin") {
        api.get<{ id: number; fullName: string }[]>("/agency/staff").then((s) => {
          setStaff(s.data);
          if (s.data[0]) setStaffId(String(s.data[0].id));
        });
      }
    })().catch((e) => setError(e instanceof Error ? e.message : "Failed"));
    return () => {
      cancelled = true;
    };
  }, [role]);
  if (kycLock) {
    return (
      <div>
        <PageHeader title="Requests" subtitle={t("kycLocked")} />
        <Link className="text-brand-700" to="/caregiver/kyc">
          {t("kyc")}
        </Link>
      </div>
    );
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Requests" subtitle="Accept or decline incoming care requests." />
      <Err error={error} />
      {role === "AgencyAdmin" && (
        <select className={fieldClass} value={staffId} onChange={(e) => setStaffId(e.target.value)}>
          {staff.map((s) => (
            <option key={s.id} value={s.id}>
              {s.fullName}
            </option>
          ))}
        </select>
      )}
      {rows.length === 0 ? (
        <EmptyState>No open requests.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id}>
              <Card className="flex flex-wrap items-center justify-between gap-3">
                <p className="text-sm text-slate-800">
                  {r.elderName} · {requestStatus[r.status]}
                </p>
                <div className="flex gap-2">
                  <button
                    className={btnPrimary}
                    onClick={() => api.post(`/requests/${r.id}/respond`, null, { params: { accept: true, staffCaregiverId: staffId || undefined } }).then(() => location.reload())}
                  >
                    Accept
                  </button>
                  <button className={btnDanger} onClick={() => api.post(`/requests/${r.id}/respond`, null, { params: { accept: false } }).then(() => location.reload())}>
                    Decline
                  </button>
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
