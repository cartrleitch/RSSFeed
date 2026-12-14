import { useState } from "react";
import { useAuth } from "../../AuthContext";
import { apiFetch, readError } from "../../HelperFunctions/Api";
import "./ProfilePage.css";

export default function ProfilePage() {
  const { user } = useAuth();
  const [current, setCurrent] = useState("");
  const [next, setNext] = useState("");
  const [confirm, setConfirm] = useState("");
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState<string | null>(null);
  const [saved, setSaved] = useState(false);

  const onSubmit = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    setSaved(false);
    if (next !== confirm) {
      setError("New passwords do not match.");
      return;
    }
    setBusy(true);
    setError(null);
    try {
      const r = await apiFetch("/api/auth/change-password", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ currentPassword: current, newPassword: next }),
      });
      if (r.ok) {
        setSaved(true);
        setCurrent("");
        setNext("");
        setConfirm("");
      } else {
        setError(await readError(r));
      }
    } catch {
      setError("Something went wrong.");
    } finally {
      setBusy(false);
    }
  };

  return (
    <main className="app-main" aria-labelledby="profileTitle">
      <header className="page-header">
        <h1 id="profileTitle" className="page-title">
          Profile
        </h1>
      </header>

      <div className="profile-body">
        <section className="profile-card" aria-labelledby="accountHeading">
          <h2 id="accountHeading">Account</h2>
          <div className="profile-row">
            <span className="profile-label">Email</span>
            <span className="profile-value">{user?.email}</span>
          </div>
        </section>

        <form className="profile-card" onSubmit={onSubmit}>
          <h2>Change password</h2>
          <label className="profile-field">
            Current password
            <input
              className="profile-input"
              type="password"
              value={current}
              onChange={(e) => setCurrent(e.target.value)}
              autoComplete="current-password"
              required
            />
          </label>
          <label className="profile-field">
            New password
            <input
              className="profile-input"
              type="password"
              value={next}
              onChange={(e) => setNext(e.target.value)}
              autoComplete="new-password"
              minLength={10}
              required
            />
            <span className="profile-hint">
              At least 10 characters, with upper and lower case, a number and a
              symbol.
            </span>
          </label>
          <label className="profile-field">
            Confirm new password
            <input
              className="profile-input"
              type="password"
              value={confirm}
              onChange={(e) => setConfirm(e.target.value)}
              autoComplete="new-password"
              required
            />
          </label>
          {error && (
            <p className="profile-error" role="alert">
              {error}
            </p>
          )}
          {saved && (
            <p className="profile-success" role="status">
              Password updated.
            </p>
          )}
          <button className="profile-button" type="submit" disabled={busy}>
            Update password
          </button>
        </form>
      </div>
    </main>
  );
}
