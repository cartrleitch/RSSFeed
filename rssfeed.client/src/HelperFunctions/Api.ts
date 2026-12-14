export const NOT_CONFIRMED_MESSAGE = "Please confirm email first.";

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
    console.log("Email or password is incorrect.");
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
      return "Email or password is incorrect.";
    }
    if (res.status === 403) {
      return "You are not authorized to perform this action.";
    }
    if (res.status === 429) {
      return "You are sending too many requests. Please try again later.";
    }
  } catch {
    return "Something went wrong.";
  }
  return res.statusText;
}
