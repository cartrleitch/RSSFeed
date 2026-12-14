import { useState } from "react";
import { Link, Navigate, useLocation } from "react-router";
import { useAuth } from "../../AuthContext";
import ResendConfirmation from "./ResendConfirmation";
import { NOT_CONFIRMED_MESSAGE } from "../../HelperFunctions/Api";
import "./AuthPages.css";

export default function Login() {
  const { user, login } = useAuth();
  const location = useLocation();
  const from = (location.state as { from?: string } | null)?.from ?? "/";
  const [email, setEmail] = useState("");
  const [password, setPassword] = useState("");
  const [error, setError] = useState<string | null>(null);

  if (user) return <Navigate to={from} replace />;

  const onSubmit = async (e: React.SubmitEvent<HTMLFormElement>) => {
    e.preventDefault();
    setError(await login(email, password));
  };

  return (
    <main className="auth-page">
      <form className="auth-card" onSubmit={onSubmit}>
        <div className="auth-logo">etc.</div>
        <h1 className="auth-title">Log in</h1>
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
            autoComplete="current-password"
            required
          />
        </label>
        {error && (
          <p className="auth-error" role="alert">
            {error}
          </p>
        )}
        <p>
          {" "}
          {error === NOT_CONFIRMED_MESSAGE && email && (
            <ResendConfirmation email={email} />
          )}
        </p>
        <button className="auth-button" type="submit">
          Log in
        </button>
        <p className="auth-footer">
          <Link to="/forgot-password">Forgot password?</Link>
        </p>
        <p className="auth-footer">
          <Link to="/register">Create account</Link>
        </p>
      </form>
    </main>
  );
}
