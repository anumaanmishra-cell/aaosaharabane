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

export function ElderHome() {
  const { t } = useT();
  const [elder, setElder] = useState<ElderDto | null>(null);
  const [sos, setSos] = useState<SosEventDto[]>([]);
  const [episodeId, setEpisodeId] = useState<number | null>(null);
  const [stars, setStars] = useState("5");
  const [comment, setComment] = useState("");
  const [msg, setMsg] = useState("");
  const [error, setError] = useState("");
  async function load() {
    const r = await api.get<ElderMeDto>("/me/elder");
    setElder(r.data.elder);
    setSos(r.data.sos);
    setEpisodeId(r.data.episodeId ?? null);
  }
  useEffect(() => {
    load().catch((err) => setError(err.message));
  }, []);
  async function ping(ok: boolean) {
    if (!elder) return;
    setError("");
    await api.post(`/elders/${elder.id}/sos`, { elderId: elder.id, ok });
    setMsg(ok ? t("iamOk") : t("sos"));
    await load();
  }
  return (
    <div className="mx-auto max-w-sm space-y-4 pt-4">
      <PageHeader title={elder?.fullName ?? t("elderHome")} subtitle={elder ? `${elder.gender ?? "—"} · ${elder.age} yrs` : undefined} />
      <Err error={error} />
      {msg && <p className="text-center text-sm text-emerald-700">{msg}</p>}
      <OfflineAadhaarForm verifiedAt={elder?.aadhaarVerifiedAt} verifiedName={elder?.aadhaarVerifiedName} masked={elder?.aadhaar} onDone={() => load()} />
      <button className="w-full rounded-2xl bg-red-600 py-6 text-xl font-semibold text-white" onClick={() => ping(false).catch((e) => setError(e.message))}>
        {t("sos")}
      </button>
      <button className="w-full rounded-2xl bg-brand-600 py-6 text-xl font-semibold text-white" onClick={() => ping(true).catch((e) => setError(e.message))}>
        {t("iamOk")}
      </button>
      {episodeId && (
        <Card>
          <p className="mb-2 text-sm font-medium">{t("rateCare")}</p>
          <form
            className="space-y-2"
            onSubmit={async (e) => {
              e.preventDefault();
              setError("");
              try {
                await api.post(`/episodes/${episodeId}/rate`, { stars: Number(stars), comment: comment || null });
                setMsg("Thank you for the rating.");
              } catch (err) {
                setError(err instanceof Error ? err.message : "Failed");
              }
            }}
          >
            <select className={fieldClass} value={stars} onChange={(e) => setStars(e.target.value)}>
              {[5, 4, 3, 2, 1].map((n) => (
                <option key={n} value={n}>
                  {n} stars
                </option>
              ))}
            </select>
            <input className={fieldClass} placeholder="Comment" value={comment} onChange={(e) => setComment(e.target.value)} />
            <button className={btnPrimary}>Save rating</button>
          </form>
        </Card>
      )}
      {sos.length === 0 ? (
        <EmptyState>No alerts recorded yet.</EmptyState>
      ) : (
        <ul className="space-y-2 text-left">
          {sos.map((s) => (
            <li key={s.id}>
              <Card className="flex items-center justify-between py-3">
                <span className="text-xs text-slate-500">{formatWhen(s.at)}</span>
                <Badge tone={s.ok ? "emerald" : "red"}>{s.ok ? t("iamOk") : t("sos")}</Badge>
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
