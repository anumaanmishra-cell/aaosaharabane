import { FormEvent, useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api/client";
import { Logo } from "../components/Logo";
import { btnPrimary, fieldClass } from "../components/ui";

export default function ForgotPasswordPage() {
  const [identifier, setIdentifier] = useState("");
  const [message, setMessage] = useState("");
  const [devToken, setDevToken] = useState("");
  const [error, setError] = useState("");

  async function onSubmit(e: FormEvent) {
    e.preventDefault();
    setError("");
    setMessage("");
    try {
      const { data } = await api.post<{ message: string; devResetToken?: string | null }>("/auth/forgot-password", { identifier });
      setMessage(data.message);
      setDevToken(data.devResetToken ?? "");
    } catch (err) {
      setError(err instanceof Error ? err.message : "Could not start reset");
    }
  }

  return (
    <div className="mx-auto flex min-h-dvh max-w-md flex-col justify-center p-6">
      <Logo className="mb-3 h-16 w-16 rounded-2xl" />
      <h1 className="text-2xl font-semibold text-slate-900">Forgot password</h1>
      <p className="mb-6 text-sm text-slate-500">Enter the email or mobile on the account.</p>
      <form onSubmit={onSubmit} className="space-y-3 rounded-2xl border border-slate-200 bg-white p-5 shadow-sm">
        {error && <p className="text-sm text-red-600">{error}</p>}
        {message && <p className="text-sm text-slate-700">{message}</p>}
        {devToken && (
          <p className="break-all text-sm text-slate-600">
            Development reset: <Link className="text-brand-700" to={`/reset-password?identifier=${encodeURIComponent(identifier)}&token=${encodeURIComponent(devToken)}`}>open reset form</Link>
          </p>
        )}
        <input className={fieldClass} value={identifier} onChange={(e) => setIdentifier(e.target.value)} placeholder="Email or mobile" autoComplete="username" />
        <button className={`${btnPrimary} w-full`}>Send reset link</button>
      </form>
      <p className="mt-4 text-sm">
        <Link className="text-brand-700" to="/login">Back to login</Link>
      </p>
    </div>
  );
}
