export async function apiFetch(input: string, init?: RequestInit) {
  const response = await fetch(`${input}`, {
    cache: "no-store",
    ...init,
  });

  if (response.status === 401) {
    console.log("Unauthorized request. Please check your credentials.");
  }
  return response;
}
