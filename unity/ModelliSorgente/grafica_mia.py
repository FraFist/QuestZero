"""Scritte e fasce originali per camion e piazzale."""
import os
from PIL import Image, ImageDraw, ImageFont
G = os.environ.get("QZ_GRAFICA", "/home/user/lav/graf"); F = "/usr/share/fonts/truetype/liberation/LiberationSans-Bold.ttf"
def testo(nome, t, col, dim, larg=None):
    f = ImageFont.truetype(F, dim); b = f.getbbox(t); im = Image.new("RGBA", (b[2] - b[0] + 16, b[3] - b[1] + 16), col + (0,)); ImageDraw.Draw(im).text((8 - b[0], 8 - b[1]), t, fill=col + (255,), font=f); im.save(f"{G}/{nome}.png"); print(nome, im.size); return im
def tratteggio(nome, w, h, c1, c2, passo):
    im = Image.new("RGBA", (w, h), c1 + (255,)); d = ImageDraw.Draw(im)
    for k in range(-h, w + h, passo * 2):
        a = k if k < w / 2 else k; d.polygon([(a, h), (a + passo, h), (a + passo + h, 0), (a + h, 0)], fill=c2 + (255,))
    im.save(f"{G}/{nome}.png")
if __name__ == "__main__":
    testo("vvf_bianco", "VIGILI DEL FUOCO", (240, 240, 238), 150); testo("vvf_rosso", "VIGILI DEL FUOCO", (176, 18, 14), 150)
    tratteggio("fasce_retro", 1200, 130, (232, 200, 20), (190, 20, 16), 90)
