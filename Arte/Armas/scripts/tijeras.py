"""Las Podadoras (cuerpo a cuerpo). Siguen el dibujo de Afo: las medidas están en píxeles de esa imagen (1254 x 1254)."""
from formas import *

ESCALA = .95 / 1228   # 95 cm de largo
GRIS, FILO = 'Lavanda', 'Filo'
def q(x, y, d=0): return V(x - 632, d, 632 - y)          # el tornillo es el origen; el frente es -y
def esp(p): return p * V(-1, 1, 1)                        # espejo a la otra mitad

ARO = [(612, 470), (590, 418), (548, 385), (490, 371), (430, 366), (378, 335), (342, 288), (324, 228), (328, 160), (358, 102), (408, 62), (466, 48), (524, 60), (566, 98), (590, 152), (594, 212), (583, 272), (562, 318), (527, 350), (478, 370)]

def mitad(lado, capa):
    """lado -1: aro izquierdo del dibujo. Las mitades se cruzan, así que lleva la hoja del otro lado. capa: -1 delante, 1 detrás."""
    p = Pieza(); m = (lambda v: v) if lado < 0 else esp; D = lambda x, y, d=0: m(V(x, d, -y)); d2 = capa * 6
    P = curva([m(q(x, y, d2 if i < 2 else 0)) for i, (x, y) in enumerate(ARO)], 44); k = np.linspace(0, 1, 44)
    p.tallo(P, lambda x: 18 - 4 * suavizar(.45, .75, x) - 4 * suavizar(.9, 1, x), GRIS, 10)
    T, N, B = marcos(P); w = (k > .03) & (k < .72); an = 2 * 2 * pi * k; O = P + (np.cos(an)[:, None] * N + np.sin(an)[:, None] * B) * 14; p.tallo(O[w], lambda x: 8 * min(1, .15 + 5 * min(x, 1 - x)), GRIS, 7)
    p.tallo(curva([m(q(x, y, d2)) for x, y in ((590, 420), (606, 480), (618, 555), (632, 632), (640, 690), (642, 738))], 12), lambda x: 19 + 10 * x, GRIS, 10, aplastar=.32, ref=(0, 1, 0))
    p.torno([(1, -5), (31, -5), (33, 0), (31, 5), (1, 5)], GRIS, 16, base((0, 1, 0)), (0, d2, 0))
    for x, y, dx, dy, L, r, cx, cy in ((468, 36, .1, -1, 32, 10, .1, 0), (583, 190, -1, -.15, 34, 10, -.1, -.45), (430, 352, .05, -1, 34, 10, -.35, -.1)): p.espina(m(q(x, y)), D(dx, dy), L, r, GRIS, D(cx, cy), 6)
    for x, y, dx, dy, L, W, cu in ((352, 318, -.7, .75, 84, 46, .1), (405, 366, -.2, 1, 74, 42, .1)): p.hoja(m(q(x, y)), D(dx, dy), V(0, -1, 0), L, W, GRIS, cu, g=6)
    rx, ry, rr = (307, 226, 56) if lado < 0 else (1264 - 935, 171, 60)
    for s in (-1, 1): p.poner(rosa(GRIS), base((0, s, 0), (1, 0, 0)), m(q(rx, ry, s * 11)), rr)
    # hoja: plana por dentro, con bisel de filo por fuera
    n = 14; t = np.linspace(0, 1, n); y = 690 + 550 * t; X = lambda xs: np.interp(y, [690, 740, 850, 1000, 1120, 1200, 1240], xs) - 632; W = lambda xs: np.maximum(1, X(xs))
    if lado > 0: fuera, dentro = X([588, 581, 587, 602, 619, 635, 645]), X([650, 650, 649, 649, 649, 648, 646])      # la de la izquierda del dibujo, delante
    else: fuera, dentro = X([680, 687, 684, 672, 659, 650, 646]), X([628, 628, 630, 634, 638, 642, 645])
    G = 12 * (1 - .75 * t**1.6); an = dentro - fuera; F = [(0, 0, 1), (0, .1, 1), (.2, .72, .5), (.23, .8, .1), (.5, 1, 0), (.8, .95, .1), (.83, .88, .5), (1, .1, 1), (1, 0, 1), (.95, 0, 0), (.08, 0, 0)]
    Q = np.stack([np.stack([fuera + an * a, capa * (.4 + G * b), 632 - y], 1) for a, b, _ in F], 1)
    p.red(Q, FILO, borde=np.array([f[2] for f in F])[None]); return p

def centro():
    """Placa del corazón, tornillo y adornos. Se queda quieta cuando las hojas se abren."""
    p = Pieza(); y = np.array([424, 436, 455, 480, 505, 530, 555, 580, 610, 640, 670, 700, 725, 742, 750]); w = np.array([40, 62, 76, 80, 77, 68, 57, 51, 49, 47, 44, 42, 46, 45, 28.])
    a = np.linspace(0, 2*pi, 16, endpoint=False); e = lambda c, k: np.sign(c) * np.abs(c)**k; g = 17 * np.interp(y, [424, 440, 735, 750], [.5, 1, .95, .6])
    p.red(np.stack([w[:, None] * e(np.cos(a), .7)[None], g[:, None] * e(np.sin(a), .45)[None], (632 - y)[:, None] + 0*a[None]], 2), GRIS)
    for s in (-1, 1):
        ar = V(0, s, 0); f = lambda x, yy, d=17: q(x, yy, s * d)
        for l in (1, -1):
            m = (lambda v: v) if l > 0 else esp
            p.tallo(curva([m(f(*c)) for c in ((622, 432, 15), (590, 428, 17), (560, 446, 17), (553, 490, 17), (566, 528, 17), (592, 556, 18), (602, 586, 18), (590, 618, 17), (589, 648, 17), (606, 676, 17), (626, 704, 18), (631, 744, 15))], 28), lambda x: 9 * min(1, .3 + 6*x) * (1 - .3 * x), GRIS, 8)
        p.poner(rosa(GRIS), base(ar, (1, 0, 0)), f(632, 480, 13), 52); p.torno([(30, -5), (30, 3), (24, 11), (12, 16), (.1, 17)], FILO, 16, base(ar), f(632, 632, 15))
    for l in (1, -1):
        m = (lambda v: v) if l > 0 else esp; p.rizo(m(q(590, 602)), m(V(-1, 0, .1)), m(V(0, 0, 1)), 62, 11, GRIS, 1.0, 14); p.hoja(m(q(566, 446)), m(V(-1, 0, .12)), V(0, -1, 0), 66, 46, GRIS, .08, g=6)
    return p

def partes():
    """{nombre: (pieza, origen, padre)} en metros, con la punta hacia +z y el puño en el origen."""
    M = np.diag([-1., 1, -1]) ; t = V(0, 0, 232) ; o = t * ESCALA; r = {}
    a, b = mitad(1, -1), mitad(-1, 1)
    for n, x, pa in (('Tijeras', centro(), None), ('Tijeras_Hoja_A', a, 'Tijeras'), ('Tijeras_Hoja_B', b, 'Tijeras')): r[n] = (Pieza().poner(x, M, t / 1.0, 1).poner(Pieza()), o if pa else V(0, 0, 0), pa)
    for x, _, _ in r.values(): x.v = [v * ESCALA for v in x.v]
    return r
