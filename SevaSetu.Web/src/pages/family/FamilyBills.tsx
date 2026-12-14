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

export function FamilyBills() {
  const [rows, setRows] = useState<InvoiceDto[]>([]);
  const [error, setError] = useState("");
  const [notice, setNotice] = useState("");
  const [optOut, setOptOut] = useState(false);
  useEffect(() => {
    api.get<InvoiceDto[]>("/invoices").then((r) => setRows(r.data)).catch((e) => setError(e.message));
    api.get<{ optOut: boolean }>("/me/whatsapp-opt-out").then((r) => setOptOut(r.data.optOut)).catch((e) => setError(e.message));
  }, []);
  async function toggleWhatsApp() {
    setError("");
    setNotice("");
    try {
      const next = !optOut;
      const r = await api.put<{ optOut: boolean }>("/me/whatsapp-opt-out", {}, { params: { optOut: next } });
      setOptOut(r.data.optOut);
      setNotice(r.data.optOut ? "WhatsApp reminders turned off." : "WhatsApp reminders turned on.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  async function exportData() {
    setError("");
    setNotice("");
    try {
      const r = await api.get("/family/export", { responseType: "blob" });
      const blob = new Blob([r.data], { type: "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = "aaosaharabane-export.xlsx";
      a.click();
      URL.revokeObjectURL(url);
      setNotice("Excel file downloaded.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }
  return (
    <div className="space-y-4">
      <PageHeader title="Bills" subtitle="Invoices for your family episodes." />
      <Err error={error} />
      {notice && <p className="text-sm text-emerald-700">{notice}</p>}
      <div className="flex flex-wrap gap-2">
        <button className={btnSecondary} onClick={() => toggleWhatsApp()}>
          {optOut ? "Opt back in to WhatsApp" : "Opt out of WhatsApp"}
        </button>
        <button className={btnSecondary} onClick={() => exportData()}>
          Export my data
        </button>
      </div>
      <AccountDeleteBar />
      {rows.length === 0 ? (
        <EmptyState>No invoices yet.</EmptyState>
      ) : (
        <ul className="space-y-2">
          {rows.map((r) => (
            <li key={r.id}>
              <Card>
                {r.number} · ₹{r.total} {r.isCommission ? "(commission)" : ""}
              </Card>
            </li>
          ))}
        </ul>
      )}
    </div>
  );
}
