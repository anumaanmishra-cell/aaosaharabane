import { FormEvent, useState } from "react";
import { Link, useNavigate } from "react-router-dom";
import { homeFor, useAuth } from "../auth/AuthContext";
import { Logo } from "../components/Logo";
import { btnPrimary, fieldClass } from "../components/ui";

export default function LoginPage() {
  const { login, completeOtp } = useAuth();
  const navigate = useNavigate();
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [challengeId, setChallengeId] = useState("");
  const [code, setCode] = useState("");
  const [devOtp, setDevOtp] = useState("");
  const [error, setError] = useState("");

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    try {
      if (challengeId) {
        const data = await completeOtp(challengeId, code);
        navigate(homeFor(data.role));
        return;
      }
      const data = await login(email, password);
      if (data.requiresOtp && data.challengeId) {
        setChallengeId(data.challengeId);
        setDevOtp(data.devOtp ?? "");
        return;
      }
      navigate(homeFor(data.role));
    } catch (err) {
      setError(err instanceof Error ? err.message : "Login failed");
    }
  }

  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col justify-center p-6">
      <Logo className="mb-3 h-16 w-16 rounded-2xl" />
      <h1 className="text-2xl font-semibold text-slate-900">AaoSaharaBane</h1>
      <p className="mb-6 text-sm text-slate-500">Home nursing and elder care</p>
      <form onSubmit={onSubmit} className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        {error && <p className="text-sm text-red-600">{error}</p>}
        {!challengeId ? (
          <>
            <input className={fieldClass} value={email} onChange={(e) => setEmail(e.target.value)} placeholder="Email or mobile" autoComplete="username" />
            <input type="password" className={fieldClass} value={password} onChange={(e) => setPassword(e.target.value)} placeholder="Password" autoComplete="current-password" />
          </>
        ) : (
          <>
            <p className="text-sm text-slate-600">Enter the one-time code.</p>
            {devOtp && <p className="text-sm text-slate-600">Development code: {devOtp}</p>}
            <input className={fieldClass} value={code} onChange={(e) => setCode(e.target.value)} placeholder="6-digit code" inputMode="numeric" />
          </>
        )}
        <button className={`${btnPrimary} w-full`}>Login</button>
      </form>
      <p className="mt-4 text-sm">
        New here? <Link className="text-brand-700" to="/register">Register</Link>
        {" · "}
        <Link className="text-brand-700" to="/forgot-password">Forgot password</Link>
      </p>
      <p className="mt-3 text-xs text-slate-500">
        <Link className="text-brand-700" to="/privacy">Privacy</Link> · <Link className="text-brand-700" to="/terms">Terms</Link> · <Link className="text-brand-700" to="/refund">Refund</Link> · <Link className="text-brand-700" to="/dpdp">DPDP</Link> · <Link className="text-brand-700" to="/grievance">Grievance</Link>
      </p>
    </div>
  );
}
