import { useState } from "react";
import { Link, Navigate, useLocation } from "react-router";
import { useAuth } from "../../AuthContext";
import ResendConfirmation from "./ResendConfirmation";
import "./AuthPages.css";

export default function RegisterPage() {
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
    const err = await register(email, password);
    setError(err);
    if (!err) setSent(true);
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
          <ResendConfirmation email={email} />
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
        <div className="auth-tooltip-wrap">
          <label className="auth-field">
            Password
            <input
              className="auth-input"
              type="password"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              autoComplete="new-password"
              aria-describedby="password-requirements"
              minLength={10}
              required
            />
          </label>
          <div
            id="password-requirements"
            role="tooltip"
            className="auth-tooltip"
          >
            <strong>Password must have:</strong>
            <ul>
              <li>At least 10 characters</li>
              <li>An uppercase letter (A–Z)</li>
              <li>A lowercase letter (a–z)</li>
              <li>A number (0–9)</li>
              <li>A symbol (for example ! @ # $)</li>
            </ul>
          </div>
        </div>
        {error && (
          <p className="auth-error" role="alert">
            {error}
          </p>
        )}
        {error && /already taken/i.test(error) && (
          <>
            <p className="auth-subtitle">Haven't confirmed yet?</p>
            <ResendConfirmation email={email} />
          </>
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
