import { FormEvent, useMemo, useState } from "react";
import { Link, useSearchParams } from "react-router-dom";
import { api } from "../api/client";
import { Logo } from "../components/Logo";
import { btnPrimary, fieldClass } from "../components/ui";

export default function ResetPasswordPage() {
  const [params] = useSearchParams();
  const initialId = useMemo(() => params.get("identifier") ?? "", [params]);
  const initialToken = useMemo(() => params.get("token") ?? "", [params]);
  const [identifier, setIdentifier] = useState(initialId);
  const [token, setToken] = useState(initialToken);
  const [password, setPassword] = useState("");
  const [message, setMessage] = useState("");
  const [error, setError] = useState("");

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    setMessage("");
    try {
      const { data } = await api.post<{ message: string }>("/auth/reset-password", { identifier, token, newPassword: password });
      setMessage(data.message);
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not reset password");
    }
  }

  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col justify-center p-6">
      <Logo className="mb-3 h-16 w-16 rounded-2xl" />
      <h1 className="text-2xl font-semibold text-slate-900">Reset password</h1>
      <p className="mb-6 text-sm text-slate-500">Use at least 8 characters with an uppercase letter, a lowercase letter, and a digit.</p>
      <form onSubmit={onSubmit} className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        {error && <p className="text-sm text-red-600">{error}</p>}
        {message && <p className="text-sm text-slate-700">{message}</p>}
        <input className={fieldClass} value={identifier} onChange={(e) => setIdentifier(e.target.value)} placeholder="Email or mobile" autoComplete="username" />
        <input className={fieldClass} value={token} onChange={(e) => setToken(e.target.value)} placeholder="Reset token" />
        <input type="password" className={fieldClass} value={password} onChange={(e) => setPassword(e.target.value)} placeholder="New password" autoComplete="new-password" minLength={8} />
        <button className={`${btnPrimary} w-full`}>Set new password</button>
      </form>
      <p className="mt-4 text-sm">
        <Link className="text-brand-700" to="/login">Back to login</Link>
      </p>
    </div>
  );
}
