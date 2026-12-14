let onUnauthorized: (() => void) | undefined;
export function setUnauthorizedHandler(fn?: () => void) {
  onUnauthorized = fn;
}

export async function apiFetch(input: string, init?: RequestInit) {
  const response = await fetch(`${input}`, {
    cache: "no-store",
    credentials: "same-origin",
    ...init,
  });

  if (response.status === 401 && !input.startsWith("/api/auth")) {
    console.log("Unauthorized request. Please check your credentials.");
    onUnauthorized?.();
  }
  return response;
}

export async function readError(res: Response): Promise<string> {
  try {
    const body = await res.json();
    if (body.errors) {
      return (Object.values(body.errors) as string[][]).flat().join("\n");
    }
    if (body.detail == "NotAllowed") {
      return "Please confirm email first.";
    }
    if (body.detail == "LockedOut") {
      return "Your account is locked. Please try again later.";
    }
    if (res.status === 401) {
      return "Unauthorized request. Please check your credentials.";
    }
  } catch {
    return "Something went wrong.";
  }
  return res.statusText;
}
