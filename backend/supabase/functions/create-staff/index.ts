// Edge Function "create-staff": l'amministratore crea un formatore o un altro amministratore.
// Requisiti: RF-35, RF-36, RF-22, RNF-11.
// Richiede il login di Supabase (verify_jwt = true): la chiama la pagina Formatori.
//
// Corpo: { "email": "...", "displayName": "Mario Rossi", "role": "trainer" | "admin",
//          "password": "facoltativa, almeno 8 caratteri", "organizationId": "ente del formatore, facoltativo" }
// - Con la password: l'account è subito attivo, l'amministratore comunica la password.
// - Senza password: invito via email (serve un servizio di posta configurato in Supabase).

import { errorResponse, json, preflight, readJson } from "../_shared/http.ts";
import { adminClient, userClient } from "../_shared/supabase.ts";
import { parseStaffInput } from "../_shared/accounts.ts";

Deno.serve(async (req) => {
  const early = preflight(req);
  if (early) return early;

  // 1. Chi chiama deve essere un amministratore.
  const authorization = req.headers.get("Authorization");
  if (!authorization) return errorResponse(401, "unauthorized", "Accesso richiesto");
  const { data: auth, error: authError } = await userClient(authorization).auth.getUser();
  if (authError || !auth.user) return errorResponse(401, "unauthorized", "Accesso richiesto");

  const db = adminClient();
  const { data: caller } = await db
    .from("profiles").select("role").eq("id", auth.user.id).maybeSingle();
  if (caller?.role !== "admin") {
    return errorResponse(403, "forbidden", "Solo un amministratore può creare formatori");
  }

  // 2. Dati del nuovo account.
  const parsed = await readJson(req);
  const input = parseStaffInput(parsed.ok ? parsed.body : null);
  if (!input.ok) return errorResponse(400, "bad_request", input.message);
  const { email, displayName, role, password, organizationId } = input.value;
  if (organizationId) {
    const { data: org } = await db.from("organizations").select("id").eq("id", organizationId).maybeSingle();
    if (!org) return errorResponse(400, "bad_request", "Ente non trovato");
  }

  // 3. Account: con password iniziale oppure con invito via email.
  const { data, error } = password
    ? await db.auth.admin.createUser({ email, password, email_confirm: true })
    : await db.auth.admin.inviteUserByEmail(email, { redirectTo: Deno.env.get("DASHBOARD_URL") ?? undefined });
  if (error || !data.user) {
    const msg = error?.message?.toLowerCase() ?? "";
    if (msg.includes("already") || msg.includes("exists")) {
      return errorResponse(409, "email_taken", "Esiste già un account con questa email");
    }
    console.error("create-staff auth:", error?.message);
    return errorResponse(500, "server_error", "Account non creato, riprova");
  }

  // 4. Profilo con ruolo e nome.
  const { error: profileError } = await db.from("profiles").insert({
    id: data.user.id,
    role,
    display_name: displayName,
    organization_id: organizationId,
  });
  if (profileError) {
    await db.auth.admin.deleteUser(data.user.id);
    console.error("profiles.insert:", profileError.message);
    return errorResponse(500, "server_error", "Account non creato, riprova");
  }

  return json({ id: data.user.id, role, displayName, organizationId, invited: !password }, 201);
});
