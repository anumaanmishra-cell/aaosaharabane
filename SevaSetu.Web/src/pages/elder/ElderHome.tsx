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
  const [large, setLarge] = useState(false);
  const [coming, setComing] = useState<{ caregiverId: number; fullName: string; agencyName?: string | null; councilNumber?: string | null }[]>([]);
  const [meds, setMeds] = useState<{ id: number; drug: string; dose: string; takenByElder?: boolean }[]>([]);
  async function load() {
    const r = await api.get<ElderMeDto>("/me/elder");
    setElder(r.data.elder);
    setSos(r.data.sos);
    setEpisodeId(r.data.episodeId ?? null);
    if (r.data.episodeId) {
      const [cards, mar] = await Promise.all([
        api.get<{ caregiverId: number; fullName: string; agencyName?: string | null; councilNumber?: string | null }[]>(`/episodes/${r.data.episodeId}/caregivers`),
        api.get<{ id: number; drug: string; dose: string; takenByElder?: boolean }[]>(`/episodes/${r.data.episodeId}/mar`)
      ]);
      setComing(cards.data);
      setMeds(mar.data);
    }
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
    <div className={`mx-auto max-w-sm space-y-4 pt-4 ${large ? "text-lg" : ""}`}>
      <button className="text-sm text-brand-700" onClick={() => setLarge((v) => !v)}>{large ? "Normal type" : "Large type"}</button>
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
      {elder?.emergencyContact && (
        <a className="block w-full rounded-2xl bg-slate-800 py-4 text-center text-lg font-semibold text-white" href={`tel:${elder.emergencyContact}`}>
          Call family
        </a>
      )}
      {coming.map((c) => (
        <Card key={c.caregiverId}>
          <p className="font-medium">Who is coming</p>
          <p>{c.fullName}{c.agencyName ? ` · ${c.agencyName}` : ""}{c.councilNumber ? ` · ${c.councilNumber}` : ""}</p>
        </Card>
      ))}
      {meds.map((m) => (
        <Card key={m.id} className="flex items-center justify-between">
          <span>{m.drug} {m.dose}</span>
          <button className={btnPrimary} disabled={m.takenByElder} onClick={() => api.post(`/mar/${m.id}/taken`).then(load).catch((e) => setError(e.message))}>
            {m.takenByElder ? "Taken" : "Mark taken"}
          </button>
        </Card>
      ))}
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
