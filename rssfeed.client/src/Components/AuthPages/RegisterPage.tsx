import { useState } from "react";
import { Link, Navigate, useLocation } from "react-router";
import { useAuth } from "../../AuthContext";
import "./AuthPages.css";

export default function Login() {
  const { user, register } = useAuth();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? "/";
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);
  const [sent, setSent] = useState(false);

  if (user) return <Navigate to={from} replace />;

  const onSubmit = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    setError(await register(email, password));
    if (!error) {
      setSent(true);
    }
  };

  if (sent) {
    return (
      <main className="auth-page">
        <div className="auth-card">
          <div className="auth-logo">etc.</div>
          <h1 className="auth-title">Check your inbox</h1>
          <p className="auth-subtitle">
            We sent a confirmation link to <strong>{email}</strong>. Click it to
            activate your account, then log in.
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
        <h1 className="auth-title">Create account</h1>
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
        <label className="auth-field">
          Password
          <input
            className="auth-input"
            type="password"
            value={password}
            onChange={(e) => setPassword(e.target.value)}
            autoComplete="new-password"
            minLength={10}
            required
          />
        </label>
        {error && (
          <p className="auth-error" role="alert">
            {error}
          </p>
        )}
        <button className="auth-button" type="submit">
          Register
        </button>
        <p className="auth-footer">
          <Link to="/login">Already have an account? Log in</Link>
        </p>
      </form>
    </main>
  );
}
