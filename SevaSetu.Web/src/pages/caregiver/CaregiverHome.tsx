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

import { PhotoThumb, formatWhen, kycTone, visitLabel } from "../../components/pageBits";

export function CaregiverHome() {
  const [shifts, setShifts] = useState<ShiftDto[]>([]);
  const [episodes, setEpisodes] = useState<EpisodeDto[]>([]);
  const [blocks, setBlocks] = useState<{ id: number; startAt: string; endAt: string }[]>([]);
  const [startAt, setStartAt] = useState("");
  const [endAt, setEndAt] = useState("");
  const [kyc, setKyc] = useState<MyKycDto | null>(null);
  const [error, setError] = useState("");
  const { t } = useT();
  async function load() {
    const [s, e, b, k] = await Promise.all([
      api.get<ShiftDto[]>("/shifts"),
      api.get<EpisodeDto[]>("/episodes"),
      api.get<{ id: number; startAt: string; endAt: string }[]>("/calendar/blocks"),
      api.get<MyKycDto>("/me/kyc")
    ]);
    setShifts(s.data);
    setEpisodes(e.data);
    setBlocks(b.data);
    setKyc(k.data);
  }
  useEffect(() => {
    load().catch((err) => setError(err instanceof Error ? err.message : "Failed"));
  }, []);

  async function act(fn: () => Promise<unknown>) {
    setError("");
    try {
      await fn();
      await load();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="My shifts" subtitle="Check in and out of your own visits." />
      {kyc && kyc.status !== 1 && (
        <Card>
          <p className="font-medium text-slate-800">{t("completeKyc")}</p>
          <p className="mt-1 text-sm text-slate-600">
            <Badge tone={kycTone(kyc.status)}>{kycStatus[kyc.status] ?? kyc.status}</Badge>
            {kyc.status === 2 && kyc.reason ? ` ${kyc.reason}` : ""}
          </p>
          <Link className={`${btnPrimary} mt-3 inline-flex`} to="/caregiver/kyc">
            {t("completeKyc")}
          </Link>
        </Card>
      )}
      <Err error={error} />
      {shifts.length === 0 ? (
        <EmptyState>No shifts on your roster.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {shifts.map((s) => (
            <li key={s.id}>
              <Card className="flex flex-wrap items-center justify-between gap-3">
                <div>
                  <p className="text-sm font-medium text-slate-800">{formatWhen(s.slotStart)}</p>
                  <Link className="text-sm text-brand-700" to={`/caregiver/episodes/${s.episodeId}`}>
                    Open episode
                  </Link>
                </div>
                <div className="flex flex-wrap items-center gap-2">
                  <Badge tone={visitTone(s.visitStatus)}>{visitLabel(s)}</Badge>
                  {s.visitStatus !== 1 && s.visitStatus !== 2 && (
                    <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-in`, {}))}>
                      Check in
                    </button>
                  )}
                  {s.visitStatus === 1 && (
                    <button className={btnPrimary} onClick={() => act(() => api.post(`/shifts/${s.id}/check-out`, {}))}>
                      Check out
                    </button>
                  )}
                </div>
              </Card>
            </li>
          ))}
        </ul>
      )}
      <Card>
        <form
          className="space-y-2"
          onSubmit={(e) => {
            e.preventDefault();
            act(() => api.post("/calendar/block", { startAt: new Date(startAt).toISOString(), endAt: new Date(endAt).toISOString() }));
          }}
        >
          <p className="font-medium text-slate-800">{t("blockLeave")}</p>
          <input className={fieldClass} type="datetime-local" value={startAt} onChange={(e) => setStartAt(e.target.value)} required />
          <input className={fieldClass} type="datetime-local" value={endAt} onChange={(e) => setEndAt(e.target.value)} required />
          <button className={btnPrimary}>{t("save")}</button>
        </form>
        <ul className="mt-3 space-y-1 text-sm text-slate-600">
          {blocks.map((b) => (
            <li key={b.id}>
              {formatWhen(b.startAt)} → {formatWhen(b.endAt)}
            </li>
          ))}
        </ul>
      </Card>
      <div>
        <h3 className="mb-3 text-sm font-medium uppercase tracking-wide text-slate-500">Episodes</h3>
        {episodes.length === 0 ? (
          <EmptyState>No episodes assigned.</EmptyState>
        ) : (
          <ul className="space-y-2">
            {episodes.map((e) => (
              <li key={e.id}>
                <Card>
                  <Link className="font-medium text-brand-700" to={`/caregiver/episodes/${e.id}`}>
                    {e.elderName}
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
