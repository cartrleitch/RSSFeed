import { useState } from "react";
import { Link } from "react-router";
import { apiFetch, readError } from "../../HelperFunctions/Api";
import "./AuthPages.css";

export default function ForgotPasswordPage() {
  const [email, setEmail] = useState("");
  const [sent, setSent] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const onSubmit = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    setBusy(true);
    setError(null);
    try {
      const r = await apiFetch("/api/auth/forgotPassword", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email }),
      });
      if (r.ok) setSent(true);
      else setError(await readError(r));
    } catch {
      setError("Something went wrong.");
    } finally {
      setBusy(false);
    }
  };

  if (sent) {
    return (
      <main className="auth-page">
        <div className="auth-card">
          <div className="auth-logo">etc.</div>
          <h1 className="auth-title">Check your inbox</h1>
          <p className="auth-subtitle">
            If an account exists for <strong>{email}</strong>, we sent a link to
            reset the password.
          </p>
          <p className="auth-footer">
            <Link to="/login">Back to log in</Link>
          </p>
        </div>
      </main>
    );
  }

  return (
    <main className="auth-page">
      <form className="auth-card" onSubmit={onSubmit}>
        <div className="auth-logo">etc.</div>
        <h1 className="auth-title">Forgot password</h1>
        <p className="auth-subtitle">
          Enter your email and we'll send a reset link.
        </p>
        <label className="auth-field">
          Email
          <input
            className="auth-input"
            type="email"
            value={email}
            onChange={(e) => setEmail(e.target.value)}
            autoComplete="email"
            required
          />
        </label>
        {error && (
          <p className="auth-error" role="alert">
            {error}
          </p>
        )}
        <button className="auth-button" type="submit" disabled={busy}>
          Send reset link
        </button>
        <p className="auth-footer">
          <Link to="/login">Back to log in</Link>
        </p>
      </form>
    </main>
  );
}
