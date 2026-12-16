// Controlli dei dati per creare account (RF-20, RF-35). Funzioni pure, testate in
// tests/functions/unit/accounts.test.ts.

export const EMAIL = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;
export const PASSWORD_MIN = 8;

export type StaffRole = "trainer" | "admin";

export interface StaffInput {
  email: string;
  displayName: string;
  role: StaffRole;
  /** Password iniziale; null = invito via email (l'utente sceglie la password dal link). */
  password: string | null;
  /** Ente del formatore (RF-36); null = senza ente. L'amministratore non ha ente. */
  organizationId: string | null;
}

const UUID = /^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i;

/** Corpo della richiesta di create-staff → dati controllati, oppure il messaggio d'errore. */
export function parseStaffInput(body: unknown): { ok: true; value: StaffInput } | { ok: false; message: string } {
  const b = typeof body === "object" && body !== null ? body as Record<string, unknown> : {};
  const email = typeof b.email === "string" ? b.email.trim().toLowerCase() : "";
  const displayName = typeof b.displayName === "string" ? b.displayName.trim() : "";
  const role = b.role === "admin" ? "admin" : b.role === "trainer" || b.role === undefined ? "trainer" : null;
  const password = typeof b.password === "string" && b.password !== "" ? b.password : null;
  if (!EMAIL.test(email)) return { ok: false, message: "Email non valida" };
  if (displayName.length < 1 || displayName.length > 80) {
    return { ok: false, message: "Nome: da 1 a 80 caratteri" };
  }
  if (!role) return { ok: false, message: "Ruolo non valido: trainer o admin" };
  const organizationId = typeof b.organizationId === "string" && b.organizationId !== "" ? b.organizationId : null;
  if (organizationId && !UUID.test(organizationId)) return { ok: false, message: "Ente non valido" };
  if (organizationId && role !== "trainer") {
    return { ok: false, message: "Solo i formatori appartengono a un ente" };
  }
  const bad = passwordProblem(password);
  if (bad) return { ok: false, message: bad };
  return { ok: true, value: { email, displayName, role, password, organizationId } };
}

/** null se la password va bene (o non c'è); altrimenti il messaggio. */
export function passwordProblem(password: string | null): string | null {
  if (password === null) return null;
  if (password.length < PASSWORD_MIN) return `La password deve avere almeno ${PASSWORD_MIN} caratteri`;
  if (password.length > 72) return "La password è troppo lunga: massimo 72 caratteri";
  return null;
}
