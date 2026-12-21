// Test unitari dei controlli per creare account (supabase/functions/_shared/accounts.ts).
// Requisiti: RF-35, RF-36, RF-20.

import { assert, assertEquals } from "jsr:@std/assert@1";
import { parseStaffInput, parseStudentName, passwordProblem } from "../../../functions/_shared/accounts.ts";

Deno.test("RF-35: formatore con password iniziale", () => {
  const r = parseStaffInput({ email: " Mario@Ente.IT ", displayName: " Mario Rossi ", password: "abcdefgh" });
  assert(r.ok);
  assertEquals(r.value, { email: "mario@ente.it", displayName: "Mario Rossi", role: "trainer", password: "abcdefgh", organizationId: null });
});

Deno.test("RF-35: amministratore con invito (senza password)", () => {
  const r = parseStaffInput({ email: "a@b.it", displayName: "Anna", role: "admin" });
  assert(r.ok);
  assertEquals(r.value.role, "admin");
  assertEquals(r.value.password, null);
});

Deno.test("RF-35: dati sbagliati rifiutati", () => {
  assert(!parseStaffInput({ email: "senza-chiocciola", displayName: "X" }).ok);
  assert(!parseStaffInput({ email: "a@b.it", displayName: "" }).ok);
  assert(!parseStaffInput({ email: "a@b.it", displayName: "X", role: "participant" }).ok);
  assert(!parseStaffInput({ email: "a@b.it", displayName: "X", password: "corta" }).ok);
  assert(!parseStaffInput(null).ok);
});

Deno.test("RF-36: ente solo per i formatori", () => {
  const id = "0e000000-0000-4000-8000-000000000001";
  const r = parseStaffInput({ email: "a@b.it", displayName: "X", organizationId: id });
  assert(r.ok);
  assertEquals(r.value.organizationId, id);
  assert(!parseStaffInput({ email: "a@b.it", displayName: "X", organizationId: "non-un-id" }).ok);
  assert(!parseStaffInput({ email: "a@b.it", displayName: "X", role: "admin", organizationId: id }).ok);
});

Deno.test("RF-20, RF-35: regole della password", () => {
  assertEquals(passwordProblem(null), null);
  assertEquals(passwordProblem("12345678"), null);
  assert(passwordProblem("1234567"));
  assert(passwordProblem("x".repeat(73)));
});

Deno.test("RF-20: nome e cognome dello studente facoltativi, tutti e due o nessuno", () => {
  assertEquals(parseStudentName({}), { ok: true, value: null });
  assertEquals(parseStudentName({ firstName: "  ", lastName: "" }), { ok: true, value: null });
  assertEquals(parseStudentName({ firstName: " Anna ", lastName: " Neri" }), {
    ok: true,
    value: { firstName: "Anna", lastName: "Neri" },
  });
  assertEquals(parseStudentName({ firstName: "Anna" }).ok, false);
  assertEquals(parseStudentName({ firstName: "A".repeat(61), lastName: "Neri" }).ok, false);
});
