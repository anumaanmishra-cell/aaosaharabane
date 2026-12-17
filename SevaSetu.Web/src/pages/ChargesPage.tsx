import { FormEvent, useEffect, useState } from "react";
import { api } from "../api/client";
import { useAuth } from "../auth/AuthContext";
import { Err, PageHeader, btnPrimary, fieldClass } from "../components/ui";

type Payment = { upiId?: string | null; payeeName?: string | null; note?: string | null; hasQr: boolean };

export function PayQr({ path, label }: { path: string; label: string }) {
  const [src, setSrc] = useState("");
  useEffect(() => {
    let url = "";
    api.get(path, { responseType: "blob" })
      .then((r) => {
        url = URL.createObjectURL(r.data);
        setSrc(url);
      })
      .catch(() => setSrc(""));
    return () => {
      if (url) URL.revokeObjectURL(url);
    };
  }, [path]);
  if (!src) return null;
  return <img src={src} alt={label} className="mt-2 h-40 w-40 rounded border border-slate-200 object-contain" />;
}

export function ChargesPage() {
  const { role } = useAuth();
  const organisation = role === "AgencyAdmin" || role === "HospitalCoordinator";
  const [hourly, setHourly] = useState("");
  const [twelve, setTwelve] = useState("");
  const [liveIn, setLiveIn] = useState("");
  const [cut, setCut] = useState("20");
  const [upi, setUpi] = useState("");
  const [payee, setPayee] = useState("");
  const [note, setNote] = useState("");
  const [hasQr, setHasQr] = useState(false);
  const [qrTick, setQrTick] = useState(0);
  const [error, setError] = useState("");
  const [saved, setSaved] = useState("");

  useEffect(() => {
    if (!organisation) {
      api.get<{ hourlyRate: number; twelveHourRate: number; liveInDayRate: number }>("/me/charges").then((r) => {
        setHourly(String(r.data.hourlyRate));
        setTwelve(String(r.data.twelveHourRate));
        setLiveIn(String(r.data.liveInDayRate));
      }).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
    } else {
      api.get<{ staffCutPercent: number }>("/me/org-cut").then((r) => setCut(String(r.data.staffCutPercent))).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
    }
    api.get<Payment>("/me/payment-details").then((r) => {
      setUpi(r.data.upiId ?? "");
      setPayee(r.data.payeeName ?? "");
      setNote(r.data.note ?? "");
      setHasQr(r.data.hasQr);
    }).catch((e) => setError(e instanceof Error ? e.message : "Failed"));
  }, [organisation]);

  async function savePrices(e: FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    try {
      await api.put("/me/charges", { hourlyRate: Number(hourly), twelveHourRate: Number(twelve), liveInDayRate: Number(liveIn) });
      setSaved("Prices saved. You can change them again whenever you want. Bills already issued keep the old price.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function saveCut(e: FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    try {
      await api.put("/me/org-cut", { staffCutPercent: Number(cut) });
      setSaved("Cut saved. You can change it again whenever you want. Bills already issued keep the old cut.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function savePay(e: FormEvent) {
    e.preventDefault();
    setError("");
    setSaved("");
    try {
      const r = await api.put<Payment>("/me/payment-details", { upiId: upi || null, payeeName: payee || null, note: note || null });
      setHasQr(r.data.hasQr);
      setSaved("Payment details saved.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  async function uploadQr(file: File | undefined) {
    if (!file) return;
    setError("");
    setSaved("");
    const body = new FormData();
    body.append("file", file);
    try {
      await api.post("/me/payment-qr", body);
      setHasQr(true);
      setQrTick((n) => n + 1);
      setSaved("Payment QR saved.");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed");
    }
  }

  return (
    <div className="space-y-4">
      <PageHeader
        title={organisation ? "Charges and payment" : "Your charges"}
        subtitle={organisation
          ? "Set the cut you keep from each staff bill, and the QR families use to pay this organisation."
          : "Set a price for each service. You can change these whenever you want."}
      />
      <Err error={error} />
      {saved && <p className="text-sm text-emerald-700">{saved}</p>}
      {!organisation && (
        <form className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5" onSubmit={savePrices}>
          <h3 className="font-semibold text-slate-900">Service prices</h3>
          <label className="block text-xs font-medium text-slate-600">Hourly (₹)</label>
          <input className={fieldClass} type="number" min="1" step="1" value={hourly} onChange={(e) => setHourly(e.target.value)} required />
          <label className="block text-xs font-medium text-slate-600">12-hour shift (₹)</label>
          <input className={fieldClass} type="number" min="1" step="1" value={twelve} onChange={(e) => setTwelve(e.target.value)} required />
          <label className="block text-xs font-medium text-slate-600">Live-in day (₹)</label>
          <input className={fieldClass} type="number" min="1" step="1" value={liveIn} onChange={(e) => setLiveIn(e.target.value)} required />
          <button className={btnPrimary}>Save prices</button>
        </form>
      )}
      {role === "AgencyAdmin" && (
        <form className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5" onSubmit={savePrices}>
          <h3 className="font-semibold text-slate-900">Your own service prices</h3>
          <p className="text-sm text-slate-600">These are the prices used when you are the assigned caregiver. Your staff set their own prices.</p>
          <AgencyOwnPrices hourly={hourly} twelve={twelve} liveIn={liveIn} setHourly={setHourly} setTwelve={setTwelve} setLiveIn={setLiveIn} onLoad={() => {
            api.get<{ hourlyRate: number; twelveHourRate: number; liveInDayRate: number }>("/me/charges").then((r) => {
              setHourly(String(r.data.hourlyRate));
              setTwelve(String(r.data.twelveHourRate));
              setLiveIn(String(r.data.liveInDayRate));
            }).catch(() => undefined);
          }} />
          <button className={btnPrimary}>Save prices</button>
        </form>
      )}
      {organisation && (
        <form className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5" onSubmit={saveCut}>
          <h3 className="font-semibold text-slate-900">Your cut</h3>
          <p className="text-sm text-slate-600">A percent of the staff member’s service price, from 10% to 50%. The 10% platform fee is owed from this cut, not charged again to the caregiver.</p>
          <label className="block text-xs font-medium text-slate-600">Cut (%)</label>
          <input className={fieldClass} type="number" min="10" max="50" step="1" value={cut} onChange={(e) => setCut(e.target.value)} required />
          <button className={btnPrimary}>Save cut</button>
        </form>
      )}
      <form className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5" onSubmit={savePay}>
        <h3 className="font-semibold text-slate-900">How families pay</h3>
        <p className="text-sm text-slate-600">
          {organisation
            ? "This QR and UPI are used for every caregiver who works here."
            : "If you work for an agency or hospital, families pay that organisation. Your own QR is used when you work on your own."}
        </p>
        <label className="block text-xs font-medium text-slate-600">Name on the payment</label>
        <input className={fieldClass} value={payee} onChange={(e) => setPayee(e.target.value)} maxLength={120} />
        <label className="block text-xs font-medium text-slate-600">UPI id</label>
        <input className={fieldClass} value={upi} onChange={(e) => setUpi(e.target.value)} placeholder="name@bank" maxLength={100} />
        <label className="block text-xs font-medium text-slate-600">Note</label>
        <input className={fieldClass} value={note} onChange={(e) => setNote(e.target.value)} maxLength={240} />
        <button className={btnPrimary}>Save payment details</button>
        <label className="block text-xs font-medium text-slate-600">Payment QR</label>
        <input className={fieldClass} type="file" accept="image/jpeg,image/png,image/webp" onChange={(e) => uploadQr(e.target.files?.[0])} />
        {hasQr && <PayQr key={qrTick} path="/me/payment-qr" label="Payment QR" />}
      </form>
    </div>
  );
}

function AgencyOwnPrices({
  hourly, twelve, liveIn, setHourly, setTwelve, setLiveIn, onLoad
}: {
  hourly: string;
  twelve: string;
  liveIn: string;
  setHourly: (v: string) => void;
  setTwelve: (v: string) => void;
  setLiveIn: (v: string) => void;
  onLoad: () => void;
}) {
  useEffect(() => { onLoad(); }, []);
  return (
    <>
      <label className="block text-xs font-medium text-slate-600">Hourly (₹)</label>
      <input className={fieldClass} type="number" min="1" step="1" value={hourly} onChange={(e) => setHourly(e.target.value)} required />
      <label className="block text-xs font-medium text-slate-600">12-hour shift (₹)</label>
      <input className={fieldClass} type="number" min="1" step="1" value={twelve} onChange={(e) => setTwelve(e.target.value)} required />
      <label className="block text-xs font-medium text-slate-600">Live-in day (₹)</label>
      <input className={fieldClass} type="number" min="1" step="1" value={liveIn} onChange={(e) => setLiveIn(e.target.value)} required />
    </>
  );
}
