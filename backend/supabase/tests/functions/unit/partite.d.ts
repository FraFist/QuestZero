// Tipi di scripts/partite.mjs, solo per i test.
// deno-lint-ignore-file no-explicit-any
type Json = any;
export interface Partita {
  eventi: { type: string; payload: Json }[];
  outcome: "passed" | "failed" | null;
  errori: number;
  critici: number;
  aiuti: number;
  obiettivi: string[];
}
export interface Opzioni {
  variante?: string;
  errori?: string[];
  interrompi?: boolean;
  tempoMs?: number;
  tentativo?: number;
  senzaCritici?: boolean;
  guidata?: boolean;
  aiuti?: string[];
}
export function partita(catalogo: Json, regia: Json, situazione: string, opzioni?: Opzioni): Partita;
export function idSconosciuti(catalogo: Json, eventi: Partita["eventi"]): string[];
export function situazioniDi(catalogo: Json): string[];
export function critici(catalogo: Json): string[];
