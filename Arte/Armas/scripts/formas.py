"""Formas para esculpir las armas por código: tallos, espinas, hojas, pétalos, rosas, dientes y corazones.
Todas las piezas son mallas cerradas. Cada vértice guarda un color, que multiplica al del material,
y un valor de borde (0 a 1) que dice cuánto se aclara, como los cantos gastados del dibujo."""
import math
import numpy as np
from math import pi, sin, cos

V = lambda *a: np.array(a, float)
def unidad(v): return v / (np.linalg.norm(v) + 1e-12)
def suavizar(a, b, x): t = np.clip((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t)

def curva(pts, n=48, cerrada=False):
    """Catmull-Rom por los puntos, repartida en n puntos a distancias iguales."""
    P = np.array(pts, float)
    P = np.vstack([P[-1], P, P[0], P[1]]) if cerrada else np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i-1:i+3]; t = np.linspace(0, 1, 24, endpoint=False)[:, None]
        out.append(.5 * (2*b + (c-a)*t + (2*a-5*b+4*c-d)*t**2 + (3*b-a-3*c+d)*t**3))
    q = np.vstack(out + [P[-2][None]]); s = np.r_[0, np.cumsum(np.linalg.norm(np.diff(q, axis=0), axis=1))]; x = np.linspace(0, s[-1], n)
    return np.stack([np.interp(x, s, q[:, k]) for k in range(3)], 1)

def marcos(P, ref=None):
    """Tangente, normal y binormal en cada punto, sin torsión."""
    T = np.gradient(P, axis=0); T /= np.linalg.norm(T, axis=1)[:, None] + 1e-12
    r = V(0, 1, 0) if ref is None else np.array(ref, float)
    if abs(r @ T[0]) > .95: r = V(1, 0, 0) if abs(T[0][0]) < .9 else V(0, 0, 1)
    N = []
    for t in T: r = unidad(r - t * (r @ t)); N.append(r)
    N = np.array(N); return T, N, np.cross(T, N)

def base(eje, ref=(0, 0, 1)):
    """Giro 3x3 cuyo eje z apunta a 'eje' y cuyo eje x queda cerca de 'ref'."""
    z = unidad(np.array(eje, float)); r = np.array(ref, float)
    if abs(unidad(r) @ z) > .98: r = V(1, 0, 0) if abs(z[0]) < .9 else V(0, 1, 0)
    x = unidad(r - z * (r @ z)); return np.stack([x, np.cross(z, x), z], 1)

class Pieza:
    def __init__(s): s.v, s.c, s.b, s.f, s.m, s.p, s.n = [], [], [], [], [], [], 0
    def malla(s, v, f, mat, col=None, plano=False, borde=0):
        v = np.asarray(v, float).reshape(-1, 3); c = np.ones((len(v), 3)) if col is None else np.broadcast_to(np.asarray(col, float), (len(v), 3))
        s.v.append(v); s.c.append(np.array(c)); s.b.append(np.array(np.broadcast_to(np.asarray(borde, float), (len(v),)))); s.f += [tuple(int(i) + s.n for i in q) for q in f]; s.m += [mat] * len(f); s.p += [plano] * len(f); s.n += len(v); return s
    def poner(s, o, M=np.eye(3), t=(0, 0, 0), e=1.0):
        """Copia otra pieza girada, escalada y movida."""
        s.v += [(v * e) @ np.asarray(M).T + np.asarray(t, float) for v in o.v]; s.c += [c.copy() for c in o.c]; s.b += [b.copy() for b in o.b]; s.f += [tuple(i + s.n for i in q) for q in o.f]; s.m += o.m; s.p += o.p; s.n += o.n; return s
    def red(s, P, mat, col=None, cerrada=True, tapas=True, plano=False, borde=0):
        """Red [filas, columnas, 3]; las columnas dan la vuelta si es cerrada."""
        a, b = P.shape[:2]; v = P.reshape(-1, 3); w = np.broadcast_to(borde, (a, b)).ravel(); c = None if col is None else np.broadcast_to(col, P.shape).reshape(-1, 3)
        f = [(i*b+j, i*b+(j+1) % b, (i+1)*b+(j+1) % b, (i+1)*b+j) for i in range(a-1) for j in range(b if cerrada else b-1)]
        if tapas and cerrada:
            v = np.vstack([v, P[0].mean(0), P[-1].mean(0)]); k = a * b; w = np.r_[w, w[0], w[-1]]
            if c is not None: c = np.vstack([c, c[0], c[-1]])
            f += [(k, (j+1) % b, j) for j in range(b)] + [(k+1, (a-1)*b+j, (a-1)*b+(j+1) % b) for j in range(b)]
        return s.malla(v, f, mat, c, plano, w)
    def tallo(s, P, r, mat, n=12, estrias=0, hondo=.12, torcer=0, aplastar=1, ref=None, col=None, plano=False, borde=None):
        """Tubo por los puntos P; r es un número, una lista o una función de 0 a 1. aplastar encoge el eje normal."""
        P = np.asarray(P, float); k = np.linspace(0, 1, len(P)); R = np.array([r(x) for x in k]) if callable(r) else np.interp(k, np.linspace(0, 1, len(r)), r) if np.ndim(r) else np.full(len(P), float(r))
        T, N, B = marcos(P, ref); a = np.linspace(0, 2*pi, n, endpoint=False)[None]; m = 1 + (hondo * np.cos(estrias * a + torcer * 2 * pi * k[:, None]) if estrias else 0 * a)
        q = P[:, None] + (R[:, None] * m)[..., None] * (np.cos(a)[..., None] * N[:, None] * aplastar + np.sin(a)[..., None] * B[:, None])
        if borde is None: borde = .75 * np.clip(np.cos(estrias * a + torcer * 2 * pi * k[:, None]), 0, 1)**3 if estrias else .3 * np.clip(np.cos(2 * a), 0, 1)**2
        return s.red(q, mat, col, plano=plano, borde=borde)
    def espina(s, p, d, largo, r, mat, doblar=(0, 0, 0), n=8):
        """Espina que sale de p hacia d y se curva hacia 'doblar'."""
        d = unidad(np.array(d, float)); t = np.linspace(0, 1, 7)[:, None]
        P = np.array(p, float) - d * r * .5 + d * largo * t + np.array(doblar, float) * largo * t**2
        return s.tallo(P, lambda x: r * max(.03, (1 - x) ** .8) * (1 + .5 * max(0, .2 - x) / .2), mat, n, borde=.7 * t**2)
    def lamina(s, S, g, mat, col=None, borde=0):
        """Superficie abierta [a, b, 3] con grosor g: queda cerrada por el borde."""
        a, b = S.shape[:2]; N = np.cross(np.gradient(S, axis=0), np.gradient(S, axis=1)); N /= np.linalg.norm(N, axis=2)[..., None] + 1e-9
        g = np.broadcast_to(np.asarray(g, float), (a, b))[..., None] / 2; v = np.vstack([(S + N*g).reshape(-1, 3), (S - N*g).reshape(-1, 3)]); k = a*b
        f = [(i*b+j, i*b+j+1, (i+1)*b+j+1, (i+1)*b+j) for i in range(a-1) for j in range(b-1)]; f += [tuple(x + k for x in q[::-1]) for q in f]
        aro = [j for j in range(b)] + [i*b+b-1 for i in range(1, a)] + [(a-1)*b+j for j in range(b-2, -1, -1)] + [i*b for i in range(a-2, 0, -1)]
        f += [(aro[i], aro[i-1], aro[i-1]+k, aro[i]+k) for i in range(len(aro))]
        c = None if col is None else np.vstack([np.broadcast_to(col, (a, b, 3)).reshape(-1, 3)] * 2); return s.malla(v, f, mat, c, borde=np.tile(np.broadcast_to(borde, (a, b)).ravel(), 2))
    def hoja(s, p, d, arriba, L, W, mat, curva=.25, nv=17, nu=7, dientes=3, giro=0, g=None):
        """Hoja con nervio y borde de sierra."""
        d = unidad(np.array(d, float)); z = np.array(arriba, float); z = unidad(z - d * (z @ d)); x = np.cross(d, z); v = np.linspace(0, 1, nv)[:, None]; u = np.linspace(-1, 1, nu)[None]
        w = W * .5 * np.sin(pi * np.clip(v, .03, .985) ** .72) ** .85; w = w * (1 - .2 * ((v * dientes) % 1) * (v > .12) * (v < .92)); au = np.abs(u)
        h = curva * L * v**2 * 1.0 + W * (.17 * au**1.6 - .1 * np.exp(-(u/.16)**2) * -1 * (1 - v)) + W * .035 * np.cos((v * dientes - au * .7) * 2 * pi) * np.sin(pi * np.clip(au, 0, 1))
        lado = giro * L * v**2; S = np.array(p, float) + (L * (v - .1 * au * np.sin(pi*v)))[..., None] * d + (u * w + lado)[..., None] * x + h[..., None] * z
        return s.lamina(S, g or W * .09, mat, borde=np.maximum(.85 * au**8, .6 * np.exp(-(u/.14)**2) * (1 - v)))
    def rizo(s, p, d, lado, L, r, mat, vueltas=1.15, n=26):
        """Voluta que sale hacia d y se enrosca hacia 'lado'."""
        d = unidad(np.array(d, float)); l = np.array(lado, float); l = unidad(l - d * (l @ d)); t = np.linspace(0, 1, n); a = t * vueltas * 2 * pi; R = L * (1 - .72 * t)
        P = np.zeros((n, 3)); q = np.array(p, float)
        for i in range(n): P[i] = q; q = q + (d * cos(a[i]) + l * sin(a[i])) * R[i] * vueltas * 2 * pi / n * .55
        s.tallo(P, lambda x: r * (1 - .6 * x), mat, 10); return s.bola(P[-1], r * .75, mat, 8)
    def bola(s, c, r, mat, n=16, M=np.eye(3), col=None, forma=None, plano=False):
        r = V(r, r, r) if np.isscalar(r) else np.array(r, float); m = max(4, n // 2 + 1); a = np.linspace(0, 2*pi, n, endpoint=False)[None]; b = np.linspace(-pi/2, pi/2, m + 1)[1:-1, None]
        D = np.stack([np.cos(b)*np.cos(a), np.cos(b)*np.sin(a), np.sin(b) + 0*a], 2); D = np.concatenate([np.tile([0, 0, -1.], (1, n, 1)) * .9999 + D[:1] * 1e-3, D, np.tile([0, 0, 1.], (1, n, 1)) * .9999 + D[-1:] * 1e-3])
        Q = forma(D) if forma else D; return s.red((Q * r) @ np.asarray(M).T + np.array(c, float), mat, None if col is None else col(D), plano=plano)
    def torno(s, perfil, mat, n=32, M=np.eye(3), t=(0, 0, 0), onda=None, col=None, cerrado=False, borde=0):
        """Gira un perfil [(radio, altura)]. Si es cerrado, el perfil es un anillo (campanas, aros)."""
        p = np.array(perfil, float); p = np.vstack([p, p[:1]]) if cerrado else p; a = np.linspace(0, 2*pi, n, endpoint=False)[None]; r = np.maximum(p[:, :1], 1e-3) * (onda(a, p[:, 1:]) if onda else 1 + 0*a)
        Q = np.stack([r*np.cos(a), r*np.sin(a), p[:, 1:] + 0*a], 2) @ np.asarray(M).T + np.array(t, float)
        if cerrado:
            b = n; k = len(p) - 1; Q = Q[:-1]; f = [(i*b+j, i*b+(j+1) % b, ((i+1) % k)*b+(j+1) % b, ((i+1) % k)*b+j) for i in range(k) for j in range(b)]; return s.malla(Q, f, mat, col, borde=borde)
        return s.red(Q, mat, col, borde=borde)

def petalo(R, Z, W, g, mat, fase=0, labio=0, onda=0, ladeo=0, nu=9, nv=8, semilla=0, corte=.2, base_w=.5, tinte=None):
    """Pétalo que envuelve el eje z. R y Z dan radio y altura de 0 (base) a 1 (punta); W es medio ancho en radianes."""
    u = np.linspace(-1, 1, nu)[None]; v = np.linspace(0, 1, nv)[:, None]; h = v * (1 - corte * np.abs(u)**2.6) * (1 - .045 * np.exp(-(u/.2)**2) * v)
    f = fase + u * W * (base_w + (1 - base_w) * suavizar(0, .6, h)); r = R(h) + ladeo * u * h + labio * np.abs(u)**3 * h**2; z = Z(h) + onda * np.sin(u * 4.2 + semilla * 2.4) * h**3 - labio * .5 * np.abs(u)**3 * h**3
    c = None if tinte is None else np.array(tinte)[None, None] * suavizar(.55, 1, h)[..., None] + (1 - suavizar(.55, 1, h)[..., None]); p = Pieza()
    return p.lamina(np.stack([r*np.cos(f), r*np.sin(f), z], 2), g * (1 + .5 * v**4), mat, c, np.maximum(v**7, np.abs(u)**9 * v) * .9)

_CAPAS = [(2, .15, .74, 1.75, .02, .05), (3, .3, .72, 1.25, .05, .07), (4, .5, .62, .95, .08, .09), (5, .76, .42, .74, .13, .09), (5, 1.04, .14, .7, .16, .08)]
def rosa(mat, fina=True, capas=5):
    """Rosa de radio 1 que mira hacia +z, con la base en z = 0."""
    p = Pieza(); nu, nv = (11, 8) if fina else (7, 6)
    for k, (n, r1, h, W, labio, ladeo) in list(enumerate(_CAPAS))[:capas]:
        for i in range(n):
            caida = .03 + .05 * k
            p.poner(petalo(lambda x: .05 + (r1 - .05) * x**(.8 - .05*k) + .05 * k * x**6, lambda x: h * np.sin(np.clip(x, 0, 1) * pi / 2)**(1 + .15*k) - caida * x**7, W, .04, mat, 2*pi*i/n + k * 1.13, labio, .02 + .02*k, ladeo, nu, nv, i + k*3, .16 + .07*k))
    p.bola((0, 0, .32), (.07, .07, .33), mat, 6); p.torno([(.05, -.12), (.4, -.05), (.62, .02), (.4, .1), (.05, .12)], mat, 12); return p

def muela(mat):
    """Muela de medio ancho 1 con la corona hacia +z y la base en z = -1.4."""
    def forma(D):
        x, y, z = D[..., 0], D[..., 1], D[..., 2]; e = lambda q, k: np.sign(q) * np.abs(q)**k; X, Y, Z = e(x, .62) * .98, e(y, .62) * .9, e(z, .6)
        cusp = .2 * (np.abs(X * Y))**.5 * 2 - .22 * np.exp(-(X**2 + Y**2) / .12); Z = Z + suavizar(.3, .9, Z) * cusp; cuello = 1 - .22 * suavizar(.1, -1, Z); return np.stack([X * cuello, Y * cuello, Z * 1.25], -1)
    return Pieza().bola((0, 0, 0), 1, mat, 20, forma=forma, col=lambda D: 1 - suavizar(.2, -.8, D[..., 2:]) * V(.18, .3, .42))

def colmillo(mat, largo=3.2):
    P = np.stack([np.linspace(0, .55, 9)**2 * 1.3, np.zeros(9), np.linspace(0, largo, 9)], 1)
    return Pieza().tallo(P, lambda x: max(.05, (1 - x**1.7)**.7), mat, 10, aplastar=.8, col=(1 - suavizar(.35, 0, np.linspace(0, 1, 9))[:, None, None] * V(.2, .34, .45)))

def corazon(mat, n=15, m=6, hondo=.62):
    """Corazón tallado en facetas, de alto 2 aprox., en el plano xz con la punta hacia -z."""
    t = np.linspace(0, 2*pi, n, endpoint=False); X, Z = np.sin(t)**3, (13*np.cos(t) - 5*np.cos(2*t) - 2*np.cos(3*t) - np.cos(4*t)) / 16
    b = np.linspace(-pi/2, pi/2, m); k = np.cos(b)**.75; k[[0, -1]] = .02; Q = np.stack([X[None] * k[:, None], np.sin(b)[:, None] * hondo + 0*X[None], (Z[None] - .1) * k[:, None] + .1], 2)
    return Pieza().red(Q, mat, plano=True)
