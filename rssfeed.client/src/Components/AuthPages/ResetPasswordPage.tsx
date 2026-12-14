import { useState } from "react";
import { Link, useSearchParams } from "react-router";
import { apiFetch, readError } from "../../HelperFunctions/Api";
import "./AuthPages.css";

export default function ResetPasswordPage() {
  const [params] = useSearchParams();
  const email = params.get("email");
  const code = params.get("code");
  const [password, setPassword] = useState("");
  const [confirm, setConfirm] = useState("");
  const [done, setDone] = useState(false);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);

  const shell = (title: string, body: React.ReactNode) => (
    <main className="auth-page">
      <div className="auth-card">
        <div className="auth-logo">etc.</div>
        <h1 className="auth-title">{title}</h1>
        {body}
      </div>
    </main>
  );

  if (!email || !code) {
    return shell(
      "Link not valid",
      <>
        <p className="auth-error" role="alert">
          This reset link is incomplete.
        </p>
        <p className="auth-footer">
          <Link to="/forgot-password">Request a new link</Link>
        </p>
      </>,
    );
  }

  if (done) {
    return shell(
      "Password updated",
      <>
        <p className="auth-success">
          You can now log in with your new password.
        </p>
        <p className="auth-footer">
          <Link to="/login">Log in</Link>
        </p>
      </>,
    );
  }

  const onSubmit = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    if (password !== confirm) {
      setError("Passwords do not match.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const r = await apiFetch("/api/auth/resetPassword", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email, resetCode: code, newPassword: password }),
      });
      if (r.ok) setDone(true);
      else setError(await readError(r));
    } catch {
      setError("Something went wrong.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="auth-page">
      <form className="auth-card" onSubmit={onSubmit}>
        <div className="auth-logo">etc.</div>
        <h1 className="auth-title">Choose a new password</h1>
        <label className="auth-field">
          New password
          <input
            className="auth-input"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="new-password"
            minLength={10}
            required
          />
          <span className="auth-hint">
            At least 10 characters, with upper and lower case, a number and a
            symbol.
          </span>
        </label>
        <label className="auth-field">
          Confirm password
          <input
            className="auth-input"
            type="password"
            value={confirm}
            onChange={(e) => setConfirm(e.target.value)}
            autoComplete="new-password"
            required
          />
        </label>
        {error && (
          <p className="auth-error" role="alert">
            {error}
          </p>
        )}
        <button className="auth-button" type="submit" disabled={busy}>
          Update password
        </button>
        <p className="auth-footer">
          <Link to="/forgot-password">Request a new link</Link>
        </p>
      </form>
    </main>
  );
}
