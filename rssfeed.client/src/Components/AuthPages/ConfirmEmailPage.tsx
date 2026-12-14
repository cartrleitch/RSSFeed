import { useEffect, useRef, useState } from "react";
import { Link, useSearchParams } from "react-router";
import { apiFetch } from "../../HelperFunctions/Api";
import "./AuthPages.css";
export default function ConfirmEmail() {
  const [params] = useSearchParams();
  const [status, setStatus] = useState<"working" | "ok" | "failed">("working");
  const started = useRef(false); // the token is single-use; StrictMode runs effects twice in dev

  useEffect(() => {
    if (started.current) return;
    started.current = true;
    const query = new URLSearchParams({
      userId: params.get("userId") ?? "",
      code: params.get("code") ?? "",
    });
    apiFetch(`/api/auth/confirmEmail?${query}`)
      .then((r) => setStatus(r.ok ? "ok" : "failed"))
      .catch(() => setStatus("failed"));
  }, [params]);

  const card = (title: string, body: React.ReactNode) => (
    <main className="auth-page">
      <div className="auth-card">
        <div className="auth-logo">etc.</div>
        <h1 className="auth-title">{title}</h1>
        {body}
      </div>
    </main>
  );

  if (status === "working")
    return card("Confirming…", <p className="auth-subtitle">One moment.</p>);
  return status === "ok"
    ? card(
        "Email confirmed",
        <>
          <p className="auth-success">Your account is ready.</p>
          <p className="auth-footer">
            <Link to="/login">Log in</Link>
          </p>
        </>,
      )
    : card(
        "Link not valid",
        <>
          <p className="auth-error" role="alert">
            This link is invalid or has expired.
          </p>
          <p className="auth-footer">
            <Link to="/login">Back to log in</Link>
          </p>
        </>,
      );
}
