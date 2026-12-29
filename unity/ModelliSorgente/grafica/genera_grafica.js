// Disegna etichette, scale graduate e cartelli come PNG. Uso: node genera_grafica.js <cartella uscita> <cartella iso-safety-signs/assets>
const { chromium } = require('playwright');
const fs = require('fs'), path = require('path');
const [out, iso] = process.argv.slice(2);
const flame = 'M0,-46 C10,-30 30,-22 26,4 C24,20 12,28 0,28 C-14,28 -26,18 -25,2 C-24,-10 -14,-14 -14,-26 C-6,-20 -4,-12 -4,-8 C4,-16 6,-30 0,-46Z';
const cls = (l, body) => `<svg viewBox="0 0 120 120" class="cls"><rect x="4" y="4" width="112" height="112" rx="5" fill="none" stroke="#fff" stroke-width="5"/>${body}<rect x="70" y="10" width="40" height="42" fill="#fff"/><text x="90" y="44" font-size="38" font-weight="800" text-anchor="middle" fill="var(--bg)">${l}</text></svg>`;
const A = cls('A', `<path d="${flame}" transform="translate(42,58) scale(.95)" fill="#fff"/><g stroke="#fff" stroke-width="7" stroke-linecap="round"><path d="M16 106 L78 90M16 90 L78 106M50 108 L104 84M56 84L104 106"/></g>`);
const B = cls('B', `<path d="${flame}" transform="translate(40,54) scale(.85)" fill="#fff"/><path d="M52 66 l28 -10 l24 30 l-28 12z" fill="none" stroke="#fff" stroke-width="5"/><path d="M12 106 C30 92 50 110 70 100 S100 108 108 104 L108 110 L12 110Z" fill="#fff"/>`);
const C = cls('C', `<path d="${flame}" transform="translate(44,52) scale(.95)" fill="#fff"/><path d="M12 100h52v-14h14v14h30" fill="none" stroke="#fff" stroke-width="8"/>`);
const step = [
 `<svg viewBox="0 0 120 120" class="st"><rect x="42" y="52" width="34" height="58" rx="9" fill="#fff"/><path d="M52 50h14v-8h34l8 7M54 38l40 -16" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round"/><circle cx="26" cy="42" r="11" fill="none" stroke="#fff" stroke-width="5"/><path d="M37 42h16M14 66l-8 8M22 70l-4 12" stroke="#fff" stroke-width="5"/></svg>`,
 `<svg viewBox="0 0 120 120" class="st"><rect x="62" y="44" width="34" height="66" rx="9" fill="#fff"/><path d="M70 40h16v-10h22M66 32C30 20 26 50 20 66" stroke="#fff" stroke-width="6" fill="none" stroke-linecap="round"/><path d="M26 62l-14 -5l-7 22l12 4z" fill="#fff"/><path d="M34 66 q10 4 6 14 l-20 -4" fill="#fff"/></svg>`,
 `<svg viewBox="0 0 120 120" class="st"><rect x="72" y="40" width="30" height="62" rx="8" fill="#fff"/><path d="M78 36h16v-8h20M100 12v10M94 18l6 7l6 -7M76 30C54 20 52 46 50 54" stroke="#fff" stroke-width="5" fill="none" stroke-linecap="round"/><path d="M50 58L18 90M52 64L30 100" stroke="#fff" stroke-width="4" stroke-dasharray="6 5"/><path d="${flame}" transform="translate(18,92) scale(.55)" fill="#fff"/></svg>`];
function label(o) {
  return { w: 250, h: 262, scale: 8, html: `<style>
  :root{--bg:${o.bg}} body{background:transparent;color:#fff;font-family:'Inter';font-weight:600}
  .l{width:250px;height:262px;display:flex;flex-direction:column;box-sizing:border-box;padding:3px 6px;text-align:center}
  h1{font-size:29px;line-height:28px;margin:0;font-weight:800;letter-spacing:.6px}
  .r{display:flex;justify-content:space-between;font-size:13px;font-weight:800;border-top:1.4px solid #fff;border-bottom:1.4px solid #fff;padding:2px 3px;margin-top:2px}
  .ist{display:flex;margin:4px 0 2px;gap:5px} .ist div{flex:1;font-size:6.9px;line-height:8px;font-weight:700} .st{height:36px;display:block;margin:0 auto 1px}
  .n{display:inline-block;font-size:9px;font-weight:800}
  .c{display:flex;justify-content:center;gap:10px;margin:3px 0} .cls{height:37px} .no{position:relative;display:inline-block}
  .av{border:1.4px solid #fff;font-size:8.6px;line-height:10.4px;font-weight:800;padding:2px 4px;margin:2px 0}
  .p{font-size:5.5px;line-height:6.9px;text-align:left;font-weight:500;margin-top:2px}
  .f{margin-top:auto;border-top:1.2px solid #fff;font-size:5.6px;display:flex;justify-content:space-between;padding-top:2px}
  </style><div class="l"><h1>ESTINTORE</h1><div class="r"><span>${o.tipo}</span><span>${o.classe}</span></div>
  <div class="ist">${['TOGLIERE LA SPINA DI SICUREZZA', o.lancia, 'PREMERE A FONDO LA LEVA E DIRIGERE IL GETTO ALLA BASE DELLE FIAMME'].map((t, i) => `<div>${step[i]}<span class="n">${i + 1}.</span> ${t}</div>`).join('')}</div>
  <div class="c">${o.cl.map(k => ({ A, B, C })[k]).join('')}</div>
  <div class="av">${o.avv}</div>
  <div class="p">${o.info}</div>
  <div class="f"><span>MODELLO DIDATTICO QUESTZERO</span><span>UNI EN 3-7</span><span>${o.cod}</span></div></div>` };
}
const E = {
 et_polvere: label({ bg: '#a5120f', tipo: '6 kg POLVERE', classe: '34A 233B C', lancia: 'IMPUGNARE LA LANCIA', cl: ['A', 'B', 'C'], cod: 'QZ-P6',
   avv: 'UTILIZZABILE SU APPARECCHIATURE ELETTRICHE SOTTO TENSIONE FINO A 1000 V, A DISTANZA DI 1 m', info: 'DOPO L’UTILIZZO IN LOCALI CHIUSI AREARE. RICARICARE DOPO L’USO ANCHE PARZIALE. VERIFICARE PERIODICAMENTE LA PRESSIONE. AGENTE ESTINGUENTE: POLVERE ABC. PROPELLENTE: AZOTO. TEMPERATURA DI UTILIZZO: -30 °C / +60 °C.' }),
 et_co2: label({ bg: '#a5120f', tipo: '5 kg CO₂', classe: '113B', lancia: 'IMPUGNARE IL CONO DALL’IMPUGNATURA ISOLATA', cl: ['B'], cod: 'QZ-C5',
   avv: 'UTILIZZABILE SU APPARECCHIATURE ELETTRICHE SOTTO TENSIONE. NON TOCCARE IL CONO: PERICOLO DI USTIONI DA FREDDO', info: 'DOPO L’UTILIZZO IN LOCALI CHIUSI AREARE: IL GAS RIDUCE L’OSSIGENO. RICARICARE DOPO L’USO ANCHE PARZIALE. VERIFICARE PERIODICAMENTE IL PESO. AGENTE ESTINGUENTE: ANIDRIDE CARBONICA. TEMPERATURA DI UTILIZZO: -20 °C / +60 °C.' }),
 et_schiuma: label({ bg: '#a5120f', tipo: '6 L SCHIUMA', classe: '27A 183B', lancia: 'IMPUGNARE LA LANCIA', cl: ['A', 'B'], cod: 'QZ-S6',
   avv: 'ATTENZIONE: NON UTILIZZARE SU APPARECCHIATURE ELETTRICHE SOTTO TENSIONE', info: 'RICARICARE DOPO L’USO ANCHE PARZIALE. VERIFICARE PERIODICAMENTE LA PRESSIONE. AGENTE ESTINGUENTE: ACQUA CON ADDITIVO SCHIUMOGENO AFFF 6%. PROPELLENTE: AZOTO. TEMPERATURA DI UTILIZZO: 0 °C / +60 °C.' }),
 manometro: { w: 100, h: 100, scale: 5, html: (() => { const arc = (a, b, c) => { const p = t => [50 + 36 * Math.sin(t * Math.PI / 180), 50 - 36 * Math.cos(t * Math.PI / 180)]; const [x, y] = p(a), [u, v] = p(b); return `<path d="M${x} ${y}A36 36 0 0 1 ${u} ${v}" stroke="${c}" stroke-width="15" fill="none"/>` }; return `<svg viewBox="0 0 100 100" width="100"><rect width="100" height="100" fill="#f4f4f0"/>${arc(-120, -42, '#c3150f')}${arc(-42, 42, '#1c8a3c')}${arc(42, 120, '#c3150f')}<g stroke="#111" stroke-width="1.5">${[-120, -80, -42, 0, 42, 80, 120].map(a => `<path d="M50 5v9" transform="rotate(${a} 50 50)"/>`).join('')}</g><text x="50" y="76" font-size="9" text-anchor="middle" font-family="Inter" font-weight="700">bar</text><text x="50" y="87" font-size="6" text-anchor="middle" font-family="Inter">EN 3-7</text></svg>` })() },
};
for (const [n, o] of Object.entries(require('./altre_grafiche.js')(iso))) E[n] = o;
(async () => {
  fs.mkdirSync(out, { recursive: true });
  const b = await chromium.launch(); const only = process.argv[4];
  for (const [n, o] of Object.entries(E)) {
    if (only && !n.match(only)) continue;
    const p = await b.newPage({ viewport: { width: o.w, height: o.h }, deviceScaleFactor: o.scale || 4 });
    await p.setContent(`<style>*{box-sizing:border-box}body{margin:0;overflow:hidden}svg{display:block}</style>${o.html}`);
    await p.evaluate(() => document.fonts.ready);
    const alto = await p.evaluate(() => Math.max(...[...document.querySelectorAll("div")].map(d => d.scrollHeight - d.clientHeight), 0)); if (alto > 2) console.log("ATTENZIONE testo tagliato:", n, alto);
    await p.screenshot({ path: path.join(out, n + '.png'), omitBackground: true }); await p.close();
  }
  await b.close();
})();
