// Rete di chi chiama, per il limite ai codici sbagliati (RNF-11, migrazione 29).
import { assertEquals } from "jsr:@std/assert@1";
import { clientOrigin } from "../../../functions/_shared/origin.ts";

const req = (headers: Record<string, string>) => new Request("http://test.local", { headers });

Deno.test("clientOrigin: vale l'indirizzo scritto da Cloudflare", () => {
  assertEquals(clientOrigin(req({ "cf-connecting-ip": "203.0.113.7", "x-forwarded-for": "1.1.1.1" })), "203.0.113.7");
});

Deno.test("clientOrigin: di x-forwarded-for conta l'ultimo, non quello inventato da chi chiama", () => {
  assertEquals(clientOrigin(req({ "x-forwarded-for": "inventato, 203.0.113.7" })), "203.0.113.7");
});

Deno.test("clientOrigin: senza intestazioni non si inventa niente", () => {
  assertEquals(clientOrigin(req({})), null);
});
