import { useEffect, useState } from "react";
import { api } from "../api/client";

export interface AddressValue {
  countryId: number;
  stateId: number;
  districtId: number;
  city: string;
  pincode: string;
  houseNumber: string;
  line1: string;
  line2: string;
  nearby: string;
}

interface GeoItem {
  id: number;
  name: string;
  iso2?: string;
  code?: string;
}

const empty: AddressValue = {
  countryId: 0,
  stateId: 0,
  districtId: 0,
  city: "",
  pincode: "",
  houseNumber: "",
  line1: "",
  line2: "",
  nearby: ""
};

export default function AddressFields({ value, onChange }: { value: AddressValue; onChange: (v: AddressValue) => void }) {
  const [countries, setCountries] = useState<GeoItem[]>([]);
  const [states, setStates] = useState<GeoItem[]>([]);
  const [districts, setDistricts] = useState<GeoItem[]>([]);

  useEffect(() => {
    api.get<GeoItem[]>("/geo/countries").then((r) => {
      setCountries(r.data);
      const india = r.data.find((c) => c.iso2 === "IN") ?? r.data[0];
      if (india && !value.countryId) onChange({ ...value, countryId: india.id, stateId: 0, districtId: 0 });
    }).catch(() => undefined);
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, []);

  useEffect(() => {
    if (!value.countryId) {
      setStates([]);
      return;
    }
    api.get<GeoItem[]>("/geo/states", { params: { countryId: value.countryId } }).then((r) => setStates(r.data)).catch(() => setStates([]));
  }, [value.countryId]);

  useEffect(() => {
    if (!value.stateId) {
      setDistricts([]);
      return;
    }
    api.get<GeoItem[]>("/geo/districts", { params: { stateId: value.stateId } }).then((r) => setDistricts(r.data)).catch(() => setDistricts([]));
  }, [value.stateId]);

  const field = "w-full rounded-lg border px-3 py-2 disabled:cursor-not-allowed disabled:bg-slate-100 disabled:text-slate-500";

  return (
    <div className="space-y-3">
      <label className="block text-sm font-medium text-slate-700">
        Country
        <select className={`${field} mt-1 font-normal`} value={value.countryId || ""} required onChange={(e) => onChange({ ...value, countryId: Number(e.target.value), stateId: 0, districtId: 0 })}>
          <option value="">Country</option>
          {countries.map((c) => (
            <option key={c.id} value={c.id}>{c.name}</option>
          ))}
        </select>
      </label>
      <label className="block text-sm font-medium text-slate-700">
        State
        <select className={`${field} mt-1 font-normal`} value={value.stateId || ""} required disabled={!value.countryId} onChange={(e) => onChange({ ...value, stateId: Number(e.target.value), districtId: 0 })}>
          <option value="">State</option>
          {states.map((s) => (
            <option key={s.id} value={s.id}>{s.name}</option>
          ))}
        </select>
      </label>
      <label className="block text-sm font-medium text-slate-700">
        District
        <select className={`${field} mt-1 font-normal`} value={value.districtId || ""} required disabled={!value.stateId} onChange={(e) => onChange({ ...value, districtId: Number(e.target.value) })}>
          <option value="">District</option>
          {districts.map((d) => (
            <option key={d.id} value={d.id}>{d.name}</option>
          ))}
        </select>
      </label>
      <input className={field} placeholder="City" value={value.city} required onChange={(e) => onChange({ ...value, city: e.target.value })} />
      <input className={field} placeholder="Pincode" value={value.pincode} required inputMode="numeric" maxLength={6} onChange={(e) => onChange({ ...value, pincode: e.target.value })} />
      <input className={field} placeholder="House number" value={value.houseNumber} required onChange={(e) => onChange({ ...value, houseNumber: e.target.value })} />
      <input className={field} placeholder="Address line 1" value={value.line1} required onChange={(e) => onChange({ ...value, line1: e.target.value })} />
      <input className={field} placeholder="Address line 2" value={value.line2} onChange={(e) => onChange({ ...value, line2: e.target.value })} />
      <input className={field} placeholder="Nearby / landmark" value={value.nearby} onChange={(e) => onChange({ ...value, nearby: e.target.value })} />
    </div>
  );
}

export { empty as emptyAddress };
