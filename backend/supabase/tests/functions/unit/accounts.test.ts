// Test unitari dei controlli per creare account (supabase/functions/_shared/accounts.ts).
// Requisiti: RF-35, RF-20.

import { assert, assertEquals } from "jsr:@std/assert@1";
import { parseStaffInput, passwordProblem } from "../../../functions/_shared/accounts.ts";

Deno.test("RF-35: formatore con password iniziale", () => {
  const r = parseStaffInput({ email: " Mario@Ente.IT ", displayName: " Mario Rossi ", password: "abcdefgh" });
  assert(r.ok);
  assertEquals(r.value, { email: "mario@ente.it", displayName: "Mario Rossi", role: "trainer", password: "abcdefgh" });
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

Deno.test("RF-20, RF-35: regole della password", () => {
  assertEquals(passwordProblem(null), null);
  assertEquals(passwordProblem("12345678"), null);
  assert(passwordProblem("1234567"));
  assert(passwordProblem("x".repeat(73)));
});
