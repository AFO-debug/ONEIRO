"""Pinta las texturas del nivel del corazón: pequeñas (128 px), con pocos colores y
tramado, como las de PlayStation 1. Uso: python texturas.py <carpeta>"""
import os, sys, zlib
import numpy as np
from PIL import Image, ImageDraw

N = 128
HUESO, AZUL_PALIDO, CIELO, ACIANO = (233,228,218), (185,203,224), (157,184,219), (91,111,166)
ROSA, LAVANDA, ROJO = (231,183,198), (201,163,196), (178,28,48)
BAYER = np.array([[0,8,2,10],[12,4,14,6],[3,11,1,9],[15,7,13,5]]) / 16 - 0.47

def rng(nombre): return np.random.default_rng(zlib.crc32(nombre.encode()))

def ruido(r, celdas, w=N, h=N, octavas=3):
    """Ruido de valor que se repite sin costura, en 0..1."""
    total, peso = np.zeros((h, w)), 0
    for o in range(octavas):
        c = celdas * 2 ** o
        g = r.random((c, c))
        ys, xs = np.arange(h) / h * c, np.arange(w) / w * c
        y0, x0 = ys.astype(int), xs.astype(int)
        fy, fx = (ys - y0)[:, None], (xs - x0)[None, :]
        fy, fx = fy * fy * (3 - 2 * fy), fx * fx * (3 - 2 * fx)
        a, b = g[y0 % c][:, x0 % c], g[y0 % c][:, (x0 + 1) % c]
        d, e = g[(y0 + 1) % c][:, x0 % c], g[(y0 + 1) % c][:, (x0 + 1) % c]
        total += ((a * (1 - fx) + b * fx) * (1 - fy) + (d * (1 - fx) + e * fx) * fy) / 2 ** o
        peso += 1 / 2 ** o
    return total / peso

def lienzo(color, w=N, h=N): return np.ones((h, w, 3)) * np.array(color, float)
def variar(img, n, fuerza): img *= (1 + (n - 0.5) * fuerza)[..., None]
def mezclar(img, m, color): img[:] = img * (1 - m[..., None]) + np.array(color, float) * m[..., None]

def grietas(img, r, cuantas, color, largo=50):
    h, w = img.shape[:2]
    for _ in range(cuantas):
        x, y, a = r.random() * w, r.random() * h, r.random() * 6.3
        for _ in range(int(largo * (0.4 + r.random()))):
            a += r.normal(0, 0.45); x += np.cos(a); y += np.sin(a)
            i, j = int(y) % h, int(x) % w
            img[i, j] = img[i, j] * 0.35 + np.array(color) * 0.65
            k = (i + 1) % h
            img[k, j] = np.minimum(img[k, j] * 1.12, 255)

def bloques(img, r, filas, cols, junta, traba=True, variacion=0.16, bisel=1.15):
    """Sillares con junta oscura, borde iluminado arriba y sombra abajo."""
    h, w = img.shape[:2]; fh = h // filas; cw = w // cols
    for f in range(filas):
        off = (cw // 2 if traba and f % 2 else 0) + int(r.integers(-3, 4))
        for c in range(cols):
            xs = (np.arange(c * cw, (c + 1) * cw) + off) % w
            ys = np.arange(f * fh, (f + 1) * fh)
            img[np.ix_(ys, xs)] *= 1 + (r.random() - 0.5) * 2 * variacion
            img[np.ix_(ys[1:2], xs)] *= bisel; img[np.ix_(ys[-1:], xs)] *= 0.82
            img[np.ix_(ys, xs[1:2])] *= 1.07
            img[np.ix_(ys[:1], xs)] = junta; img[np.ix_(ys, xs[:1])] = junta

def goteo(img, r, n, color, fuerza=0.35):
    h, w = img.shape[:2]
    for _ in range(n):
        x, y, l = int(r.integers(w)), int(r.integers(h)), int(r.integers(10, 50))
        for k in range(l):
            i = (y + k) % h
            img[i, x] = img[i, x] * (1 - fuerza * (1 - k / l)) + np.array(color) * fuerza * (1 - k / l)

def manchas_flor(img, r, n, colores, radio=(2, 4)):
    h, w = img.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    for _ in range(n):
        cx, cy, ra = r.random() * w, r.random() * h, r.uniform(*radio)
        dx = (xx - cx + w / 2) % w - w / 2; dy = (yy - cy + h / 2) % h - h / 2
        d = np.hypot(dx, dy); an = np.arctan2(dy, dx)
        c = np.array(colores[int(r.integers(len(colores)))], float)
        m = d < ra; img[m] = c * (0.72 + 0.4 * ((an[m] * 1.6 + d[m] * 1.7) % 1.3) / 1.3)[:, None]
        borde = (d >= ra) & (d < ra + 0.8); img[borde] *= 0.6

def hojas(img, r, n, colores, largo=(4, 8)):
    im = Image.fromarray(np.clip(img, 0, 255).astype('uint8')); d = ImageDraw.Draw(im); h, w = img.shape[:2]
    for _ in range(n):
        x, y, a, l = r.random() * w, r.random() * h, r.random() * 6.3, r.uniform(*largo)
        c = np.array(colores[int(r.integers(len(colores)))]) * r.uniform(0.7, 1.25)
        c = tuple(int(v) for v in np.clip(c, 0, 255))
        for ox in (-w, 0, w):
            for oy in (-h, 0, h):
                p = [(x + ox + np.cos(a + da) * l * q, y + oy + np.sin(a + da) * l * q) for da, q in ((0, 0), (.5, .55), (0, 1), (-.5, .55))]
                d.polygon(p, fill=c)
                d.line([p[0], p[2]], fill=tuple(int(v * 0.65) for v in c))
    img[:] = np.asarray(im, float)

def simbolo(d, cx, cy, R, color, g=2):
    """El sello de las láminas: círculo con cruz de puntas y un signo dentro."""
    d.ellipse([cx - R * .68, cy - R * .68, cx + R * .68, cy + R * .68], outline=color, width=g)
    d.line([cx, cy - R, cx, cy + R * 1.25], fill=color, width=g); d.line([cx - R, cy, cx + R, cy], fill=color, width=g)
    for dx, dy in ((0, -1), (0, 1.25), (1, 0), (-1, 0)):
        x, y = cx + dx * R, cy + dy * R; q = R * .11
        d.polygon([(x, y - q * 1.6), (x + q, y), (x, y + q * 1.6), (x - q, y)], fill=color)
    d.line([cx - R * .3, cy - R * .32, cx + R * .3, cy - R * .32], fill=color, width=g)
    d.line([cx - R * .22, cy + R * .3, cx + R * .22, cy - R * .02], fill=color, width=g)

T = {}
def textura(f): T[f.__name__] = f; return f

@textura
def damero(r):
    img = lienzo(HUESO); cs = [(188,164,204), (226,190,204), (229,223,212), (171,150,190)]
    for f in range(4):
        for c in range(4):
            col = np.array(cs[2] if (f + c) % 2 else cs[(f // 2 + c // 2) % 2 * 1 if r.random() > .15 else 3], float)
            s = img[f*32:f*32+32, c*32:c*32+32]; s[:] = col * r.uniform(.9, 1.08)
            s[0] = s[:, 0] = (120,106,134); s[1, 1:] *= 1.09; s[1:, 1] *= 1.06; s[-1] *= .86; s[:, -1] *= .9
            if r.random() < .3:
                k = int(r.integers(4, 11)); yy, xx = np.mgrid[0:32, 0:32]
                s[(xx + yy) < k] = (134,120,146)
    variar(img, ruido(r, 4), .22); variar(img, r.random((N, N)), .07); grietas(img, r, 7, (110,96,124)); return img
def _piedra(r, base, junta, filas, cols, musgo=None):
    img = lienzo(base); bloques(img, r, filas, cols, junta); variar(img, ruido(r, 5), .38); variar(img, r.random((N, N)), .1)
    grietas(img, r, 6, junta); goteo(img, r, 26, np.array(junta) * .9)
    if musgo: mezclar(img, np.clip((ruido(r, 4) - .6) * 3.2, 0, .55), musgo)
    return img
@textura
def piedra_lavanda(r): return _piedra(r, (164,150,180), (98,86,114), 8, 4, (120,128,150))
@textura
def piedra_clara(r): return _piedra(r, (214,208,216), (140,132,152), 6, 3, (178,164,190))
@textura
def piedra_azul(r): return _piedra(r, (150,168,202), (78,90,130), 8, 4, (108,122,160))
@textura
def piedra_rosa(r): return _piedra(r, (196,150,164), (112,72,90), 8, 4, (140,84,104))
@textura
def piedra_lisa(r):
    img = lienzo((216,211,219)); variar(img, ruido(r, 4, octavas=4), .34); variar(img, r.random((N, N)), .08)
    grietas(img, r, 7, (138,130,152)); goteo(img, r, 34, (150,142,168)); return img
@textura
def roca(r):
    img = lienzo((132,122,150)); n = ruido(r, 5, octavas=4); variar(img, n, .9); q = np.floor(n * 7) / 7; variar(img, q, .5)
    grietas(img, r, 14, (74,66,90), 70); return img
@textura
def losas(r):
    img = lienzo((196,188,204)); pts = r.random((22, 2)) * N; yy, xx = np.mgrid[0:N, 0:N]; ds = []
    for p in pts: ds.append(np.hypot((xx - p[0] + 64) % N - 64, (yy - p[1] + 64) % N - 64))
    ds = np.array(ds); o = np.sort(ds, 0); quien = ds.argmin(0); tono = r.uniform(.82, 1.12, 22)
    img *= tono[quien][..., None]; m = (o[1] - o[0]) < 2.4; img[m] = (112,100,124); img[(o[1] - o[0] < 4) & ~m] *= 1.07
    variar(img, ruido(r, 5), .3); grietas(img, r, 5, (112,100,124)); manchas_flor(img, r, 9, [(204,104,128), (178,40,60)], (1, 2)); return img
def _tablas(r, base, oscuro, n, vertical=True, clavos=True):
    img = lienzo(base); a = N // n
    for k in range(n):
        s = img[:, k*a:(k+1)*a]; s *= r.uniform(.8, 1.12); v = r.random((1, a)) * .5 + ruido(r, 4)[:, :a] * .5
        ondas = np.sin(np.arange(a)[None] * 1.9 + np.sin(np.arange(N)[:, None] / N * 6.283 * int(r.integers(1, 3)) + r.random() * 6) * 1.6)
        s *= (1 + (v - .5) * .4 + ondas * .06)[..., None]; s[:, 0] = oscuro; s[:, 1] *= 1.12; s[:, -1] *= .8
        c = int(r.integers(N)); s[c] = oscuro; s[(c + 1) % N] *= 1.1
        if clavos: s[(c + 4) % N, a // 2] = s[(c - 4) % N, a // 2] = np.array(oscuro) * .7
    variar(img, r.random((N, N)), .08); goteo(img, r, 18, oscuro)
    return img if vertical else np.rot90(img).copy()
@textura
def madera(r): return _tablas(r, (186,158,146), (92,68,72), 8)
@textura
def madera_oscura(r): return _tablas(r, (104,84,98), (44,32,46), 8)
@textura
def madera_iglesia(r): return _tablas(r, (122,98,106), (52,36,50), 10, False)
@textura
def tejas(r):
    img = lienzo((92,88,124)); yy, xx = np.mgrid[0:N, 0:N]
    for f in range(8):
        for c in range(8):
            cx = (c * 16 + (f % 2) * 8 + 8) % N; dx = (xx - cx + 64) % N - 64; dy = yy - f * 16
            m = (np.abs(dx) < 8) & (dy >= 0) & (dy < 16); s = r.uniform(.72, 1.2)
            img[m] = np.array((98,92,130)) * s * (1.1 - dy[m] / 34)[:, None]
            img[m & ((np.abs(dx) > 6.5) | (dy > 13 - (dx / 8) ** 2 * -2))] = (46,42,66)
    variar(img, ruido(r, 4), .3); return img
@textura
def dorado(r):
    img = lienzo((198,160,92)); variar(img, ruido(r, 6, octavas=4), .8); mezclar(img, np.clip((ruido(r, 5) - .58) * 4, 0, .7), (104,76,64))
    mezclar(img, np.clip((ruido(r, 9) - .68) * 5, 0, .8), (250,224,160)); return img
@textura
def hierro(r):
    img = lienzo((104,118,150)); variar(img, ruido(r, 6, octavas=4), .7); mezclar(img, np.clip((ruido(r, 4) - .52) * 4, 0, .8), (142,92,82))
    goteo(img, r, 40, (122,76,68), .5); return img
@textura
def seto(r):
    img = lienzo((26,42,42)); hojas(img, r, 620, [(46,78,66), (62,98,78), (38,66,70), (84,116,96)]); variar(img, ruido(r, 4), .5); return img
@textura
def seto_rosas(r):
    img = seto(r); manchas_flor(img, r, 26, [(214,120,148), (196,52,76), (180,130,196)], (3, 6)); return img
@textura
def campo_rosas(r):
    img = lienzo((34,46,50)); hojas(img, r, 420, [(50,78,68), (40,62,66)]); manchas_flor(img, r, 120, [(196,44,66), (214,104,132), (170,28,48)], (2, 5)); return img
@textura
def hierba(r):
    img = lienzo((92,112,120)); hojas(img, r, 700, [(98,122,122), (120,140,140), (78,100,114)], (3, 6))
    manchas_flor(img, r, 26, [(226,180,196), (206,120,146)], (1, 1.8)); variar(img, ruido(r, 3), .35); return img
@textura
def tierra(r):
    img = lienzo((88,72,88)); variar(img, ruido(r, 6, octavas=4), .8); variar(img, r.random((N, N)), .25); return img
def _petalo(r, base, punta):
    y = np.linspace(1, 0, N)[:, None] * np.ones((1, N)); x = np.linspace(-1, 1, N)[None] * np.ones((N, 1))
    img = np.array(base, float) * (1 - y[..., None]) + np.array(punta, float) * y[..., None]
    venas = np.sin((x / (.35 + y * .8)) * 15 + ruido(r, 3) * 3); img *= (1 + venas * .055)[..., None]; variar(img, ruido(r, 5), .3)
    img[:5] *= 1.14; img[N-14:] *= .72; return img
@textura
def petalo_rojo(r): return _petalo(r, (98,8,26), (206,40,60))
@textura
def petalo_rosa(r): return _petalo(r, (170,72,104), (240,176,194))
@textura
def petalo_lila(r): return _petalo(r, (108,72,140), (206,170,222))
@textura
def petalo_azul(r): return _petalo(r, (38,52,120), (128,158,228))
@textura
def petalo_negro(r): return _petalo(r, (12,8,18), (62,44,72))
@textura
def tallo(r):
    img = lienzo((72,94,84)); variar(img, ruido(r, 5), .6); img *= (1 + np.sin(np.arange(N) * .8) * .12)[None, :, None]; mezclar(img, np.clip((ruido(r, 4) - .6) * 3, 0, .6), (120,66,78)); return img
@textura
def espina(r):
    img = lienzo((56,44,62)); variar(img, ruido(r, 5, octavas=4), .8); img *= (1 + np.sin(np.arange(N) * .8) * .16)[None, :, None]; mezclar(img, np.clip((ruido(r, 4) - .62) * 3, 0, .7), (132,40,58)); return img
@textura
def corteza(r):
    img = lienzo((112,98,116)); n = ruido(r, 6); img *= (1 + np.sin(np.arange(N)[None] * .75 + n * 7) * .28)[..., None]; variar(img, n, .5); return img
@textura
def tela(r):
    img = lienzo((226,222,222)); x = np.arange(N)[None] * np.ones((N, 1)); img *= (1 + np.sin(x * .3 + ruido(r, 3) * 5) * .1)[..., None]; variar(img, ruido(r, 4), .2); return img
@textura
def terciopelo(r):
    img = lienzo((140,34,54)); x = np.arange(N)[None] * np.ones((N, 1)); img *= (1 + np.sin(x * .39) * .26)[..., None]; variar(img, ruido(r, 4), .3); return img
def _estandarte(r, base, franja, marca):
    img = lienzo(base); x = np.arange(N)[None] * np.ones((N, 1)); img *= (1 + np.sin(x * .2) * .08)[..., None]; variar(img, ruido(r, 4), .25)
    img[:, 5:9] = img[:, -9:-5] = franja; im = Image.fromarray(np.clip(img, 0, 255).astype('uint8')); simbolo(ImageDraw.Draw(im), 64, 56, 38, marca, 3); return np.asarray(im, float).copy()
@textura
def estandarte_azul(r): return _estandarte(r, (110,140,190), (214,190,130), (232,232,238))
@textura
def estandarte_rosa(r): return _estandarte(r, (206,140,166), (232,222,214), (120,44,72))
@textura
def estandarte_rojo(r): return _estandarte(r, (146,36,56), (206,168,104), (232,208,204))
@textura
def papel_tapiz(r):
    img = lienzo((164,186,212)); img[:, ::16] *= .9; img[:, 1::16] *= 1.07; yy, xx = np.mgrid[0:N, 0:N]
    for f in range(4):
        for c in range(4):
            cx, cy = c * 32 + 16 * (f % 2) + 8, f * 32 + 16
            for dx, dy in ((4,6),(-3,9),(5,-5),(-5,-3),(0,11)):
                d = np.hypot((xx-cx-dx+64) % N-64, (yy-cy-dy+64) % N-64); img[d < 2] = (112,140,150)
            d = np.hypot((xx-cx+64) % N-64, (yy-cy+64) % N-64); a = np.arctan2(yy-cy, xx-cx)
            m = d < 5 + np.cos(a * 5); img[m] = np.array((222,160,180)) * (.8 + .3 * ((d[m] * .55 + a[m] * .6) % 1))[:, None]
    variar(img, ruido(r, 3), .25); goteo(img, r, 30, (118,122,140)); mezclar(img, np.clip((ruido(r, 3) - .66) * 4, 0, .6), (206,200,196)); return img
@textura
def puerta_rosa(r): return _tablas(r, (222,164,182), (134,78,100), 6)
@textura
def puerta_blanca(r):
    img = lienzo((220,216,214)); variar(img, ruido(r, 4), .2)
    for y, h in ((10, 48), (68, 50)):
        for x in (14, 70):
            img[y:y+h, x:x+44] *= .93; img[y, x:x+44] = img[y:y+h, x] = (150,144,154); img[y+h-1, x:x+44] = 245
    return img
@textura
def azulejo(r):
    img = lienzo((206,218,224)); bloques(img, r, 8, 8, (140,154,168), False, .06); variar(img, ruido(r, 4), .22); goteo(img, r, 26, (142,120,112), .5); return img
@textura
def suelo_hospital(r):
    img = lienzo((184,196,206)); bloques(img, r, 4, 4, (124,136,152), False, .09); variar(img, ruido(r, 4), .3); grietas(img, r, 5, (110,120,138)); return img
@textura
def ceramica(r):
    img = lienzo((206,212,226)); img[20:26] = img[96:102] = ACIANO; img[56:60] = (208,128,152); variar(img, ruido(r, 4), .2); grietas(img, r, 4, (120,126,150)); return img
@textura
def barro(r):
    img = lienzo((178,126,124)); variar(img, ruido(r, 5), .4); goteo(img, r, 20, (214,196,196)); return img
@textura
def pizarra(r):
    img = lienzo((54,70,82)); variar(img, ruido(r, 3), .5); im = Image.fromarray(img.astype('uint8')); d = ImageDraw.Draw(im)
    for k in range(6): d.line([(10, 18 + k * 10), (10 + int(r.integers(30, 60)), 18 + k * 10 + int(r.integers(-1, 2)))], fill=(170,180,186))
    simbolo(d, 96, 58, 22, (206,212,216), 1); return np.asarray(im, float).copy()
@textura
def libros(r):
    img = lienzo((50,38,50)); 
    for f in range(4):
        x = 0
        while x < N:
            w = int(r.integers(4, 9)); h = int(r.integers(20, 28)); c = [ACIANO, ROSA, LAVANDA, HUESO, (140,40,60), (74,92,110)][int(r.integers(6))]
            img[f*32+30-h:f*32+30, x:x+w-1] = np.array(c) * r.uniform(.6, 1); img[f*32+30-h+4, x:x+w-1] *= 1.3; x += w
        img[f*32+30:f*32+32] = (110,84,84)
    return img
@textura
def cuadro_cielo(r):
    y = np.linspace(0, 1, N)[:, None, None]; img = np.array((110,150,214.)) * (1 - y) + np.array((214,220,238.)) * y; img = img * np.ones((N, N, 1))
    mezclar(img, np.clip((ruido(r, 3, octavas=4) - .5) * 5, 0, .95), (246,242,246)); return img
@textura
def vidrio(r):
    img = lienzo((206,220,236)); variar(img, ruido(r, 3), .25); goteo(img, r, 40, (160,176,204), .5)
    a = np.clip(.30 + (ruido(r, 4) - .5) * .5, .14, .6); return np.dstack([img, a * 255])
@textura
def agua(r):
    img = lienzo((104,132,186)); n = ruido(r, 4, octavas=3); variar(img, n, .5); m = np.abs(ruido(r, 6, octavas=2) - .5) < .022; img[m] = (196,212,238)
    manchas_flor(img, r, 14, [(222,130,154), (190,50,72)], (1, 2.4)); return img
def _vitral(r, cs):
    pts = r.random((46, 2)) * N; yy, xx = np.mgrid[0:N, 0:N]; ds = np.array([np.hypot((xx-p[0]+64) % N-64, (yy-p[1]+64) % N-64) for p in pts]); o = np.sort(ds, 0)
    pal = np.array([np.array(cs[int(r.integers(len(cs)))]) * r.uniform(.75, 1.15) for _ in pts]); img = pal[ds.argmin(0)].astype(float); img[(o[1] - o[0]) < 2] = (34,28,48); return img
@textura
def vitral_azul(r): return _vitral(r, [(122,160,232), (176,204,244), (84,108,196), (206,190,236), (232,236,246)])
@textura
def vitral_rosa(r): return _vitral(r, [(246,160,188), (250,204,214), (222,92,128), (222,178,232), (250,236,232)])
@textura
def roseton(r):
    yy, xx = np.mgrid[0:N, 0:N] - 63.5; d = np.hypot(xx, yy); a = np.arctan2(yy, xx); img = lienzo((32,24,42))
    for k, (r0, r1, n, c) in enumerate(((0,11,1,(255,226,214)),(13,29,8,(246,130,164)),(31,47,16,(176,150,236)),(49,62,16,(250,170,192)))):
        s = ((a / 6.283 * n + (.5 if k % 2 else 0)) % 1); m = (d >= r0) & (d < r1) & ((n == 1) | ((s > .09) & (s < .91))); img[m] = np.array(c) * (.8 + .3 * np.sin(s[m] * 3.14))[:, None]
    return img
@textura
def ventana(r):
    img = lienzo((58,66,96)); y = np.linspace(1.5, .7, N)[:, None, None]; img = img * y; variar(img, ruido(r, 3), .4)
    for k in (0, 1, 63, 64, 126, 127): img[k] = img[:, k] = (142,130,156)
    return img
@textura
def ventana_luz(r):
    img = lienzo((255,214,160)); variar(img, ruido(r, 3), .3)
    for k in (0, 1, 63, 64, 126, 127): img[k] = img[:, k] = (92,66,72)
    return img
@textura
def esclera(r):
    img = lienzo((238,228,230)); mezclar(img, np.clip((ruido(r, 3) - .55) * 2, 0, .4), (226,176,190)); grietas(img, r, 26, (190,60,80), 46); return img
@textura
def iris(r):
    yy, xx = np.mgrid[0:N, 0:N] - 63.5; d = np.hypot(xx, yy) / 64; a = np.arctan2(yy, xx); img = lienzo((150,16,34))
    img *= (.75 + .45 * np.abs(np.sin(a * 17 + ruido(r, 6) * 4)) * (1 - d))[..., None]; mezclar(img, np.clip(1 - np.abs(d - .5) * 6, 0, .7), (240,96,84))
    img[d > .9] = (58,6,20); img[d < .4] = (8,4,10); img[np.hypot(xx + 14, yy + 16) < 6] = (252,236,236); return img
@textura
def piel_sapo(r):
    img = lienzo((132,164,134)); variar(img, ruido(r, 5), .4); yy, xx = np.mgrid[0:N, 0:N]
    for _ in range(46):
        d = np.hypot((xx-r.random()*N+64) % N-64, (yy-r.random()*N+64) % N-64); q = r.uniform(2, 5); img[d < q] = (104,136,122); img[d < q * .5] = (174,196,158)
    return img
@textura
def peluche(r):
    img = lienzo((190,150,128)); variar(img, r.random((N, N)), .3); variar(img, ruido(r, 6), .3); return img
@textura
def nube(r):
    w, h = N, N; yy, xx = np.mgrid[0:h, 0:w]; a = np.zeros((h, w)); luz = np.zeros((h, w))
    for _ in range(34):
        cx = 64 + r.normal(0, 21); cy = 76 - max(0, 24 - abs(cx - 64) * .6) * r.random(); q = r.uniform(8, 21) * (1 - abs(cx - 64) / 90)
        m = np.clip(1.25 - np.hypot(xx - cx, (yy - cy) * 1.25) / max(q, 3), 0, 1); a = np.maximum(a, m); luz = np.maximum(luz, m * (1 - (yy - cy + q) / (2.6 * q)))
    a = np.clip(a * 1.5 + (ruido(r, 8) - .5) * .5, 0, 1) * np.clip(np.minimum(xx, w - 1 - xx) / 8, 0, 1) * np.clip(np.minimum(yy, h - 1 - yy) / 8, 0, 1)
    img = np.array((196,178,212.)) * (1 - luz[..., None]) + np.array((252,240,244.)) * luz[..., None]; return np.dstack([img, np.floor(a * 6) / 6 * 255])
@textura
def exp_nube(r):
    im = Image.new('L', (256, 64), 0); d = ImageDraw.Draw(im)
    from PIL import ImageFont
    d.text((128, 32), 'exp 1.3.q', fill=255, anchor='mm', font=ImageFont.load_default(46))
    m = np.asarray(im, float) / 255; n = ruido(r, 8, 256, 64, 3); m = (m + np.roll(m, 2, 0) + np.roll(m, 2, 1) + np.roll(m, -2, 1)) / 4
    a = np.clip(m * (.55 + n * .9), 0, 1); return np.dstack([lienzo((255,248,250), 256, 64), np.floor(a * 6) / 6 * 255])
@textura
def cielo(r):
    """Panorama del cielo: abajo del todo es el color exacto de la niebla del juego."""
    w, h = 512, 256; y = np.linspace(1, 0, h)[:, None]; n = ruido(r, 4, w, h, 5)
    niebla, medio, alto = np.array((204,201,222.)), np.array((166,178,222.)), np.array((104,118,186.))
    t = np.clip((y - .5) * 2, 0, 1) * np.ones((1, w)); s = np.clip(t / .45, 0, 1)[..., None]; q = np.clip((t - .45) / .55, 0, 1)[..., None]
    img = (niebla * (1 - s) + medio * s) * (1 - q) + alto * q
    for u, c, f in ((.52, (236,206,222), .8), (.6, (250,238,244), .85), (.7, (255,250,252), .5)):
        mezclar(img, np.clip((n - u) * 7, 0, 1) * np.clip(t * 6, 0, 1) * np.clip(1.5 - t, 0, 1) * f, c)
    return img

def reducir(img, fuerza=9):
    """Color de 15 bits con tramado ordenado, como en PS1."""
    h, w = img.shape[:2]; b = np.tile(BAYER, (h // 4 + 1, w // 4 + 1))[:h, :w, None]
    img = img.copy(); img[..., :3] = np.round((img[..., :3] + b * fuerza) / 255 * 31) / 31 * 255 if fuerza else img[..., :3]; return np.clip(img, 0, 255).astype('uint8')

if __name__ == '__main__':
    carpeta = sys.argv[1]; os.makedirs(carpeta, exist_ok=True)
    for nombre, f in T.items(): Image.fromarray(reducir(f(rng(nombre)), 0 if nombre == 'cielo' else 9)).save(os.path.join(carpeta, nombre + '.png'))
    print(len(T), 'texturas')
