import { useState } from "react";
import { apiFetch } from "../../HelperFunctions/Api";

export default function ResendConfirmation({ email }: { email: string }) {
  const [state, setState] = useState<"idle" | "sending" | "sent" | "error">(
    "idle",
  );

  const resend = async () => {
    setState("sending");
    try {
      const r = await apiFetch("/api/auth/resendConfirmationEmail", {
        method: "POST",
        headers: { "Content-Type": "application/json" },
        body: JSON.stringify({ email }),
      });
      setState(r.ok ? "sent" : "error");
    } catch {
      setState("error");
    }
  };

  if (state === "sent") {
    return (
      <p className="auth-success" role="status">
        If that account needs confirming, a new link is on its way.
      </p>
    );
  }
  return (
    <>
      {state === "error" && (
        <p className="auth-error" role="alert">
          Could not send the email. Try again in a minute.
        </p>
      )}
      <button
        type="button"
        className="auth-link-button"
        onClick={resend}
        disabled={state === "sending"}
      >
        Resend confirmation email
      </button>
    </>
  );
}
