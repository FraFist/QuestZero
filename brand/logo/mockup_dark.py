import re
def inner(p, size=None):
    s = open(p, encoding="utf-8").read()
    vb = re.search(r'viewBox="0 0 ([\d.]+) ([\d.]+)"', s)
    body = re.search(r'</title>\n(.*)</svg>', s, re.S).group(1)
    return body, float(vb.group(1)), float(vb.group(2))
def place(p, x, y, h):
    b, w0, h0 = inner(p); s = h / h0
    return f'<g transform="translate({x} {y}) scale({s:.4f})">{b}</g>', w0 * s
lock, lw = place("kit/lockup/questzero-orizzontale-bianco.svg", 40, 26, 64)
sym, _ = place("kit/simbolo/questzero-simbolo-piccolo-luce.svg", 1150, 610, 72)
hudsym, _ = place("kit/simbolo/questzero-simbolo-luce.svg", 770, 200, 160)
F = 'font-family="Segoe UI, Arial, sans-serif"'
svg = f'''<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 1280 720" width="1280" height="720">
<title>QuestZero - mockup HUD e dashboard (sfondo scuro)</title>
<rect width="1280" height="720" fill="#0B1026"/>
<rect x="0" y="0" width="1280" height="116" fill="#111838"/>
{lock}
<text x="1240" y="68" text-anchor="end" {F} font-size="20" fill="#8FA2FF">Dashboard formatore · Sessione live</text>
<g {F}>
  <rect x="40" y="150" width="380" height="420" rx="18" fill="#111838"/>
  <text x="70" y="200" font-size="18" fill="#8FA2FF">SCENARIO</text>
  <text x="70" y="236" font-size="26" fill="#fff" font-weight="600">Incendio magazzino</text>
  <text x="70" y="300" font-size="18" fill="#8FA2FF">TEMPO</text>
  <text x="70" y="340" font-size="40" fill="#fff" font-weight="600">03:42</text>
  <text x="70" y="400" font-size="18" fill="#8FA2FF">ERRORI</text>
  <text x="70" y="440" font-size="40" fill="#fff" font-weight="600">1</text>
  <text x="70" y="500" font-size="18" fill="#8FA2FF">PUNTI</text>
  <text x="70" y="540" font-size="40" fill="#12C46B" font-weight="600">860</text>
  <rect x="460" y="150" width="780" height="420" rx="18" fill="#060914" stroke="#2B50FF" stroke-width="2"/>
  <text x="490" y="190" font-size="16" fill="#8FA2FF">VISTA VISORE (HUD)</text>
  {hudsym}
  <text x="850" y="420" text-anchor="middle" font-size="30" fill="#fff" font-weight="600">Missione 1 · Raggiungi l'uscita</text>
  <text x="850" y="460" text-anchor="middle" font-size="20" fill="#8FA2FF">Segui la via di fuga verso l'uscita di emergenza</text>
</g>
{sym}
<text x="40" y="660" {F} font-size="14" fill="#5D6A9E">Mockup: testi e interfaccia indicativi; il logo e' l'unico elemento definitivo.</text>
</svg>'''
open("mockup-hud-dashboard.svg", "w", encoding="utf-8").write(svg)
