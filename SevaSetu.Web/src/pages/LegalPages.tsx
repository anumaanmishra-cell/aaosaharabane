import { Link } from "react-router-dom";
import { Logo } from "../components/Logo";

function Shell({ title, children }: { title: string; children: React.ReactNode }) {
  return (
    <div className="mx-auto max-w-2xl px-4 py-10">
      <Link className="inline-flex items-center gap-2 text-sm text-brand-700" to="/login">
        <Logo className="h-8 w-8 rounded-lg" />
        AaoSaharaBane
      </Link>
      <h1 className="mt-4 text-2xl font-semibold text-slate-900">{title}</h1>
      <div className="prose mt-4 max-w-none space-y-3 text-sm leading-6 text-slate-700">{children}</div>
      <p className="mt-8 text-xs text-slate-500">Counsel should review this copy before a public launch. It is a product notice, not a legal opinion.</p>
    </div>
  );
}

export function PrivacyPage() {
  return (
    <Shell title="Privacy Policy">
      <p>AaoSaharaBane (SevaSetu) is a home-care marketplace. We are a data fiduciary for account, identity, and care records you put on the service.</p>
      <p>We collect name, mobile, address, PAN (for invoices), optional Aadhaar last-4 or other ID, health notes you enter, visit logs, and KYC photos. We do not run UIDAI online authentication.</p>
      <p>Purposes: matching families with caregivers/agencies/hospitals, KYC review, invoices, safety audit. We keep invoice records as required for tax. You can export or request deletion from Bills (family) or by posting delete on your account.</p>
      <p>WhatsApp reminders are off unless you opt in. Health and photo consents are separate.</p>
    </Shell>
  );
}

export function TermsPage() {
  return (
    <Shell title="Terms of use">
      <p>The platform lists independent caregivers, agencies, and hospitals. We are not a hospital and we do not employ caregivers unless a written contract says so. Families hire the listed provider.</p>
      <p>Nurses and physios must hold a current State Council registration. Attendants and ayahs must not record medicines. KYC photo review is not government verification and is not a police clearance unless that letter is uploaded.</p>
      <p>Cash/UPI is recorded on invoices. We do not collect payments on this app.</p>
      <p>Cancellation and refunds are on the <Link className="text-brand-700" to="/refund">refund page</Link>.</p>
    </Shell>
  );
}

export function RefundPage() {
  return (
    <Shell title="Refund and cancellation">
      <p>Find care shows the rate, hours, GST, platform fee, and any agency cut before you book. The app records Cash or UPI. It does not take card payments.</p>
      <p>If you cancel before the shift starts, no care charge is due. After the caregiver checks in, hours already worked are billed.</p>
      <p>A no-show marked by the family or agency is not billed as a completed shift. Ask the grievance officer if a bill does not match this rule.</p>
    </Shell>
  );
}

export function DpdpNoticePage() {
  return (
    <Shell title="DPDP notice">
      <p>This notice is separate from the rest of the site so you can give informed consent.</p>
      <p>Personal data: name, mobile, email, address, PAN, Aadhaar last 4 (optional), other ID numbers, KYC images, elder health notes, vitals, MAR, invoices, ratings.</p>
      <p>Purposes: registration, KYC, care matching, clinical logs you choose to keep, GST invoices, abuse prevention.</p>
      <p>Withdraw consent and exercise correction/erasure from your account, or write to the grievance officer. You may complain to the Data Protection Board of India.</p>
    </Shell>
  );
}

export function GrievancePage() {
  return (
    <Shell title="Grievance officer">
      <p>Grievance Officer, AaoSaharaBane</p>
      <p>Email: grievance@aaosaharabane.com</p>
      <p>Phone: 9000000099 (demo)</p>
      <p>We aim to acknowledge within 24 hours and close ordinary requests within 15 days.</p>
    </Shell>
  );
}
