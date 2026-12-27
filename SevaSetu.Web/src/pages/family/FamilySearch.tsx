import { FormEvent, useEffect, useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../../api/client";
import { useAuth } from "../../auth/AuthContext";
import { Badge, Card, EmptyState, Err, PageHeader, SearchableSelect, btnDanger, btnPrimary, btnSecondary, fieldClass, visitTone } from "../../components/ui";
import { useT } from "../../i18n";
import type {
  AdlDto,
  CareLogDto,
  BookingQuoteDto,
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

export function FamilySearch() {
  const [elders, setElders] = useState<ElderDto[]>([]);
  const [caregivers, setCaregivers] = useState<DirectoryCaregiverDto[]>([]);
  const [agencies, setAgencies] = useState<DirectoryAgencyDto[]>([]);
  const [elderId, setElderId] = useState("");
  const [caregiverId, setCaregiverId] = useState("");
  const [agencyId, setAgencyId] = useState("");
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [hours, setHours] = useState("8");
  const [quote, setQuote] = useState<BookingQuoteDto | null>(null);
  const [accepted, setAccepted] = useState(false);
  const [quoteFor, setQuoteFor] = useState("");
  useEffect(() => {
    Promise.all([
      api.get<ElderDto[]>("/family/elders"),
      api.get<DirectoryCaregiverDto[]>("/directory/caregivers"),
      api.get<DirectoryAgencyDto[]>("/directory/agencies")
    ])
      .then(([e, c, a]) => {
        setElders(e.data);
        setCaregivers(c.data);
        setAgencies(a.data);
        if (e.data[0]) setElderId(String(e.data[0].id));
      })
      .catch((err) => setError(err.message));
  }, []);

  async function showQuote(nextCaregiver: string, nextAgency: string) {
    setError("");
    setAccepted(false);
    setQuote(null);
    setQuoteFor("");
    if (!nextCaregiver && !nextAgency) return;
    try {
      const r = await api.get<BookingQuoteDto>("/family/quote", {
        params: {
          caregiverId: nextCaregiver || undefined,
          agencyId: nextAgency || undefined,
          mode: 0,
          hoursOrDays: Number(hours) || 8
        }
      });
      setQuote(r.data);
      setQuoteFor(nextCaregiver ? `c${nextCaregiver}` : `a${nextAgency}`);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function book(caregiverId: number | null, agencyId: number | null, instant: boolean) {
    setError("");
    setNotice("");
    const start = new Date();
    start.setHours(start.getHours() + 3);
    const end = new Date(start.getTime() + (Number(hours) || 8) * 3600000);
    try {
      await api.post("/family/requests", {
        elderId: Number(elderId),
        caregiverId,
        agencyId,
        mode: 0,
        startAt: start.toISOString(),
        endAt: end.toISOString(),
        instantBook: instant
      });
      setNotice(instant ? "Shift booked." : "Request sent.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-6">
      <PageHeader title="Find care" subtitle="Request or instantly book a KYC-passed caregiver or agency." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <input className={fieldClass} value={hours} onChange={(e) => { setHours(e.target.value); setQuote(null); setAccepted(false); }} placeholder="Hours" inputMode="numeric" />
      <select className={fieldClass} value={elderId} onChange={(e) => setElderId(e.target.value)}>
        {elders.map((e) => (
          <option key={e.id} value={e.id}>
            {e.fullName}
          </option>
        ))}
      </select>
      <Card className="space-y-3">
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Caregiver</p>
        <SearchableSelect
          placeholder="Type to find a caregiver"
          value={caregiverId}
          onChange={(id) => { setCaregiverId(id); setAgencyId(""); showQuote(id, ""); }}
          options={caregivers.map((c) => ({
            id: String(c.id),
            label: c.fullName,
            hint: `${caregiverKind[c.kind] ?? ""} · ₹${c.hourlyRate}/hr · ₹${c.twelveHourRate ?? 0}/12h · ₹${c.liveInDayRate}/day · ${c.city}${c.identityReviewed ? " · ID reviewed" : ""}${c.councilListed ? " · council on file" : ""}${c.policeLetter ? " · police letter" : ""}`
          }))}
        />
        <div className="flex flex-wrap gap-2">
          <button className={btnSecondary} disabled={!caregiverId || !quote || quoteFor !== `c${caregiverId}` || !accepted} onClick={() => book(Number(caregiverId), null, false)}>
            Request
          </button>
          <button className={btnPrimary} disabled={!caregiverId || !quote || quoteFor !== `c${caregiverId}` || !accepted} onClick={() => book(Number(caregiverId), null, true)}>
            Instant book
          </button>
        </div>
      </Card>
      <Card className="space-y-3">
        <p className="text-sm font-medium uppercase tracking-wide text-slate-500">Agency</p>
        <SearchableSelect
          placeholder="Type to find an agency"
          value={agencyId}
          onChange={(id) => { setAgencyId(id); setCaregiverId(""); showQuote("", id); }}
          options={agencies.map((a) => ({
            id: String(a.id),
            label: a.name,
            hint: `₹${a.hourlyRate}/hr · ${a.city}${a.gstOnFile ? " · GST on file" : ""} · not government verified`
          }))}
        />
        <button className={btnPrimary} disabled={!agencyId || !quote || quoteFor !== `a${agencyId}` || !accepted} onClick={() => book(null, Number(agencyId), false)}>
          Request agency
        </button>
      </Card>
      {quote && (
        <Card className="space-y-2">
          <p className="font-medium text-slate-800">Booking quote · {quote.providerName}</p>
          <p className="text-sm text-slate-600">{quote.hoursOrDays} × ₹{quote.rate} = ₹{quote.subTotal}</p>
          <p className="text-sm text-slate-600">GST {quote.gstEnabled ? `₹${quote.gst}` : "not charged on this provider"}</p>
          <p className="text-sm text-slate-600">Platform fee ₹{quote.platformFee}</p>
          {quote.orgCutAmount > 0 && <p className="text-sm text-slate-600">Agency cut ₹{quote.orgCutAmount} ({quote.orgCutPercent}%)</p>}
          <p className="text-sm font-medium text-slate-900">Total ₹{quote.total}</p>
          <p className="text-sm text-slate-600">{quote.cancellation}</p>
          <Link className="text-sm text-brand-700" to="/refund">Refund and cancellation</Link>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={accepted} onChange={(e) => setAccepted(e.target.checked)} />
            I have read this quote and the cancellation rule
          </label>
        </Card>
      )}
    </div>
  );
}
