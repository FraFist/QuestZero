/**
 * Rete da cui arriva la richiesta, per i limiti di frequenza. cf-connecting-ip lo scrive Cloudflare,
 * che sta davanti a Supabase. In x-forwarded-for i primi valori li può inventare chi chiama: si usa
 * l'ultimo, aggiunto dal server. null se non c'è (per esempio in locale).
 */
export function clientOrigin(req: Request): string | null {
  const direct = req.headers.get("cf-connecting-ip")?.trim();
  if (direct) return direct;
  return req.headers.get("x-forwarded-for")?.split(",").at(-1)?.trim() || null;
}
