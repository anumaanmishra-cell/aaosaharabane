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

export function GstForm() {
  const { t } = useT();
  const [gstEnabled, setGstEnabled] = useState(false);
  const [gstin, setGstin] = useState("");
  const [legalName, setLegalName] = useState("");
  const [address, setAddress] = useState("");
  const [pan, setPan] = useState("");
  const [sac, setSac] = useState("9993");
  const [interState, setInterState] = useState(false);
  const [gstRate, setGstRate] = useState("18");
  const [placeId, setPlaceId] = useState("");
  const [prefix, setPrefix] = useState("SS");
  const [states, setStates] = useState<{ id: string; label: string }[]>([]);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");
  useEffect(() => {
    api
      .get<{
        gstEnabled: boolean;
        gstin?: string | null;
        legalName?: string | null;
        address?: string | null;
        pan?: string | null;
        sac: string;
        interState: boolean;
        gstRatePercent: number;
        placeOfSupplyStateId?: number | null;
        invoicePrefix?: string | null;
      }>("/me/gst")
      .then((r) => {
        setGstEnabled(r.data.gstEnabled);
        setGstin(r.data.gstin ?? "");
        setLegalName(r.data.legalName ?? "");
        setAddress(r.data.address ?? "");
        setPan(r.data.pan ?? "");
        setSac(r.data.sac || "9993");
        setInterState(r.data.interState);
        setGstRate(String(r.data.gstRatePercent || 18));
        setPlaceId(r.data.placeOfSupplyStateId ? String(r.data.placeOfSupplyStateId) : "");
        setPrefix(r.data.invoicePrefix || "SS");
      })
      .catch((err) => setError(err.message));
  }, []);
  useEffect(() => {
    api
      .get<{ id: number; name: string; iso2?: string }[]>("/geo/countries")
      .then(async (r) => {
        const india = r.data.find((c) => c.iso2 === "IN") ?? r.data[0];
        if (!india) return;
        const statesRes = await api.get<{ id: number; name: string }[]>("/geo/states", { params: { countryId: india.id } });
        setStates(statesRes.data.map((s) => ({ id: String(s.id), label: s.name })));
      })
      .catch(() => undefined);
  }, []);
  const rate = Number(gstRate) || 0;
  const half = Math.round((rate / 2) * 100) / 100;
  const taxHint = !gstEnabled
    ? "New bills will be a bill of supply (no GST)."
    : interState
      ? `New tax invoices will charge IGST ${rate}%.`
      : `New tax invoices will charge CGST ${half}% + SGST ${rate - half}%.`;
  return (
    <div>
      <PageHeader title={t("gst")} subtitle="These settings snapshot onto new invoices." />
      <Card>
        <form
          className="space-y-3"
          onSubmit={async (e) => {
            e.preventDefault();
            setError("");
            setSaved("");
            try {
              await api.put("/me/gst", {
                gstEnabled,
                gstin,
                legalName,
                address,
                pan,
                sac,
                interState,
                gstRatePercent: Number(gstRate),
                placeOfSupplyStateId: placeId ? Number(placeId) : null,
                invoicePrefix: prefix
              });
              setSaved("Saved. New invoices will snapshot this GST setting.");
            } catch (err) {
              setError(err instanceof Error ? err.message : "Failed");
            }
          }}
        >
          <Err error={error} />
          {saved && <p className="text-sm text-emerald-700">{saved}</p>}
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={gstEnabled} onChange={(e) => setGstEnabled(e.target.checked)} />
            Charge GST on new tax invoices
          </label>
          <label className="block text-xs font-medium text-slate-600">GSTIN {gstEnabled ? "(required)" : ""}</label>
          <input className={fieldClass} placeholder="22AAAAA0000A1Z5" value={gstin} onChange={(e) => setGstin(e.target.value.toUpperCase())} maxLength={15} required={gstEnabled} />
          <label className="block text-xs font-medium text-slate-600">PAN {gstEnabled ? "(required)" : ""}</label>
          <input className={fieldClass} placeholder="ABCDE1234F" value={pan} onChange={(e) => setPan(e.target.value.toUpperCase())} maxLength={10} required={gstEnabled} />
          <label className="block text-xs font-medium text-slate-600">Legal name</label>
          <input className={fieldClass} placeholder="Legal name" value={legalName} onChange={(e) => setLegalName(e.target.value)} />
          <label className="block text-xs font-medium text-slate-600">Address on invoice</label>
          <input className={fieldClass} placeholder="Address" value={address} onChange={(e) => setAddress(e.target.value)} />
          <label className="block text-xs font-medium text-slate-600">SAC (nursing / health services)</label>
          <input className={fieldClass} placeholder="9993" value={sac} onChange={(e) => setSac(e.target.value)} maxLength={6} />
          <label className="block text-xs font-medium text-slate-600">Invoice prefix</label>
          <input className={fieldClass} placeholder="SS" value={prefix} onChange={(e) => setPrefix(e.target.value.toUpperCase())} maxLength={8} />
          <label className="block text-xs font-medium text-slate-600">Place of supply (state)</label>
          <SearchableSelect options={states} value={placeId} onChange={setPlaceId} placeholder="Search state" />
          <p className="text-xs font-medium text-slate-600">Supply type</p>
          <div className="flex gap-4 text-sm">
            <label className="flex items-center gap-2">
              <input type="radio" name="supply" checked={!interState} onChange={() => setInterState(false)} />
              Intra-state (CGST + SGST)
            </label>
            <label className="flex items-center gap-2">
              <input type="radio" name="supply" checked={interState} onChange={() => setInterState(true)} />
              Inter-state (IGST)
            </label>
          </div>
          {gstEnabled && (
            <>
              <label className="block text-xs font-medium text-slate-600">GST rate %</label>
              <input className={fieldClass} placeholder="18" value={gstRate} onChange={(e) => setGstRate(e.target.value)} inputMode="decimal" />
            </>
          )}
          <p className="text-sm text-slate-600">{taxHint}</p>
          <button className={btnPrimary}>{t("save")}</button>
        </form>
      </Card>
    </div>
  );
}
