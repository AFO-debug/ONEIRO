"""Las Podadoras (cuerpo a cuerpo). Siguen el dibujo de Afo: las medidas están en píxeles de esa imagen (1254 x 1254)."""
from formas import *

ESCALA = .95 / 1228   # 95 cm de largo
GRIS, FILO = 'Metal', 'Filo'
def q(x, y, d=0): return V(x - 632, d, 632 - y)          # el tornillo es el origen; el frente es -y
def esp(p): return p * V(-1, 1, 1)                        # espejo a la otra mitad

ARO = [(612, 470), (590, 418), (548, 385), (490, 371), (430, 366), (378, 335), (342, 288), (324, 228), (328, 160), (358, 102), (408, 62), (466, 48), (524, 60), (566, 98), (590, 152), (594, 212), (583, 272), (562, 318), (527, 350), (478, 370)]

def mitad(lado, capa):
    """lado -1: aro izquierdo del dibujo. Las mitades se cruzan, así que lleva la hoja del otro lado. capa: -1 delante, 1 detrás."""
    p = Pieza(); m = (lambda v: v) if lado < 0 else esp; D = lambda x, y, d=0: m(V(x, d, -y)); d2 = capa * 6
    # aro: un tallo grueso con otros dos enroscados
    P = curva([m(q(x, y, d2 if i < 2 else 0)) for i, (x, y) in enumerate(ARO)], 90); k = np.linspace(0, 1, 90)
    p.tallo(P, lambda x: 17.5 - 4.5 * suavizar(.45, .75, x) - 5 * suavizar(.9, 1, x), GRIS, 16, 4, .13, 5)
    T, N, B = marcos(P)
    for f, r, vu, a, b in ((0, 7.5, 3.6, .03, .93), (2.4, 5.5, 5, .1, .99)):
        w = (k > a) & (k < b); an = f + vu * 2 * pi * k; O = P + (np.cos(an)[:, None] * N + np.sin(an)[:, None] * B) * (15 - 4 * suavizar(.45, .75, k))[:, None]; p.tallo(O[w], lambda x, r=r: r * min(1, .15 + 5 * min(x, 1 - x)), GRIS, 9)
    # brazo hasta el tornillo y hoja al otro lado
    p.tallo(curva([m(q(x, y, d2)) for x, y in ((590, 420), (606, 480), (618, 555), (632, 632), (640, 690), (642, 738))], 26), lambda x: 19 + 10 * x, GRIS, 14, aplastar=.32, ref=(0, 1, 0))
    p.torno([(1, -5), (31, -5), (33, 0), (31, 5), (1, 5)], GRIS, 28, base((0, 1, 0)), (0, d2, 0))
    # espinas y hojas: en el dibujo cada aro lleva las suyas
    for x, y, dx, dy, L, r, cx, cy in ((468, 36, .1, -1, 30, 7, .1, 0), (352, 92, -.6, -1, 34, 9, .5, -.2), (583, 190, -1, -.15, 34, 9, -.1, -.45), (430, 352, .05, -1, 34, 9, -.35, -.1), (450, 382, -.1, 1, 28, 7, -.25, 0), (548, 78, .7, -.8, 18, 6, .2, 0), (330, 262, 1, -.2, 24, 7, .2, -.4), (575, 300, -.9, .1, 20, 6, 0, -.4)):
        p.espina(m(q(x, y)), D(dx, dy), L, r, GRIS, D(cx, cy))
    for s in (-1, 1):   # las dos caras
        ar = V(0, s, 0)
        for x, y, dx, dy, L, W, cu in ((425, 58, -.9, -.45, 62, 24, .1), (395, 60, .95, -.35, 60, 22, .1), (350, 318, -.62, .8, 74, 36, .16), (398, 366, -.25, 1, 66, 38, .12), (348, 300, .75, -.95, 66, 30, .16), (330, 150, .7, -.7, 58, 30, .2), (325, 160, -.8, -.6, 40, 26, .22), (575, 340, .15, -1, 40, 22, .1)): p.hoja(m(q(x, y, s * 9)), D(dx, dy), ar, L, W, GRIS, cu)
        rx, ry, rr = (307, 226, 55) if lado < 0 else (1264 - 935, 171, 60); p.poner(rosa(GRIS, s < 0), base(ar, (1, 0, 0)), m(q(rx, ry, s * 13)), rr)
    # hoja: plana por dentro, con bisel de filo por fuera
    n = 30; t = np.linspace(0, 1, n); y = 690 + 550 * t; X = lambda xs: np.interp(y, [690, 740, 850, 1000, 1120, 1200, 1240], xs) - 632; W = lambda xs: np.maximum(1, X(xs))
    if lado > 0: fuera, dentro = X([588, 581, 587, 602, 619, 635, 645]), X([650, 650, 649, 649, 649, 648, 646])      # la de la izquierda del dibujo, delante
    else: fuera, dentro = X([680, 687, 684, 672, 659, 650, 646]), X([628, 628, 630, 634, 638, 642, 645])
    G = 12 * (1 - .75 * t**1.6); an = dentro - fuera; F = [(0, 0, 1), (0, .1, 1), (.2, .72, .5), (.23, .8, .1), (.5, 1, 0), (.8, .95, .1), (.83, .88, .5), (1, .1, 1), (1, 0, 1), (.95, 0, 0), (.08, 0, 0)]
    Q = np.stack([np.stack([fuera + an * a, capa * (.4 + G * b), 632 - y], 1) for a, b, _ in F], 1)
    p.red(Q, FILO, borde=np.array([f[2] for f in F])[None]); return p

def centro():
    """Placa del corazón, tornillo y adornos. Se queda quieta cuando las hojas se abren."""
    p = Pieza(); y = np.array([424, 436, 455, 480, 505, 530, 555, 580, 610, 640, 670, 700, 725, 742, 750]); w = np.array([40, 62, 76, 80, 77, 68, 57, 51, 49, 47, 44, 42, 46, 45, 28.])
    yy = np.linspace(424, 750, 34); ww = np.interp(yy, y, w); a = np.linspace(0, 2*pi, 28, endpoint=False); e = lambda c, k: np.sign(c) * np.abs(c)**k
    g = 17 * np.interp(yy, [424, 440, 735, 750], [.5, 1, .95, .6]); p.red(np.stack([ww[:, None] * e(np.cos(a), .7)[None], g[:, None] * e(np.sin(a), .45)[None], (632 - yy)[:, None] + 0*a[None]], 2), GRIS)
    for s in (-1, 1):
        ar = V(0, s, 0); f = lambda x, yy, d=17: q(x, yy, s * d)
        for l in (1, -1):
            m = (lambda v: v) if l > 0 else esp; D = lambda x, yy, d=0: m(V(x, d * s, -yy))
            p.tallo(curva([m(f(*c)) for c in ((622, 432, 15), (590, 428, 17), (560, 446, 17), (553, 490, 17), (566, 528, 17), (592, 556, 18), (602, 586, 18), (590, 618, 17), (589, 648, 17), (606, 676, 17), (626, 704, 18), (631, 744, 15), (634, 772, 12))], 70), lambda x: 8.5 * min(1, .3 + 6*x) * (1 - .35 * x), GRIS, 12)
            p.tallo(curva([m(f(*c)) for c in ((572, 540, 15), (580, 575, 15), (577, 620, 13), (582, 670, 13), (588, 712, 14), (580, 738, 12))], 34), lambda x: 5.5 * min(1, .2 + 5 * min(x, 1-x)), GRIS, 9)
            p.tallo(curva([m(f(*c)) for c in ((570, 452, 16), (566, 492, 17), (584, 532, 18), (612, 552, 19), (630, 580, 17))], 30), lambda x: 5 * min(1, .2 + 5 * min(x, 1-x)), GRIS, 9)
            p.hoja(m(f(566, 446, 10)), D(-1, -.12), ar, 62, 44, GRIS, .12); p.hoja(m(f(610, 440, 12)), D(-.1, -1), ar, 60, 34, GRIS, .15, giro=.1 * l * s)
            p.hoja(m(f(626, 735, 15)), D(-.95, -.35), ar, 50, 24, GRIS, .12); p.hoja(m(f(630, 560, 17)), D(-.25, 1), ar, 34, 13, GRIS, .02)
            p.espina(m(f(560, 505, 8)), D(-.8, .8), 20, 6, GRIS, D(0, .3))
        p.poner(rosa(GRIS, True), base(ar, (1, 0, 0)), f(632, 480, 13), 52)
        p.torno([(30, -4), (35, 0), (33, 6), (28, 7), (25, 3), (25, -4)], GRIS, 36, base(ar), f(632, 632, 15), cerrado=True); p.torno([(24, -5), (24, 2), (21, 9), (14, 14), (6, 16.5), (.1, 17)], FILO, 30, base(ar), f(632, 632, 15))
    for l in (1, -1):   # volutas de los costados
        m = (lambda v: v) if l > 0 else esp; p.rizo(m(q(590, 602)), m(V(-1, 0, .1)), m(V(0, 0, 1)), 62, 10, GRIS, 1.0); p.rizo(m(q(566, 530)), m(V(-1, 0, -.6)), m(V(0, 0, 1)), 26, 6, GRIS, .8)
        p.espina(m(q(590, 700)), m(V(-1, 0, -.4)), 16, 6, GRIS, m(V(0, 0, .5)))
    return p

def rama(capa):
    """Tallo con una hoja que baja sobre el filo; va pegado a esa hoja."""
    p = Pieza(); s = capa; m = (lambda v: v) if s < 0 else esp
    p.tallo(curva([m(q(x, y, s * d)) for x, y, d in ((634, 700, 12), (632, 760, 15), (629, 800, 14), (634, 850, 13), (617, 880, 13), (606, 868, 14))], 34), lambda x: 6.5 * (1 - .55 * x), GRIS, 10)
    p.hoja(m(q(634, 868, s * 13)), m(V(-.38, 0, 1)), V(0, s, 0), 112, 44, GRIS, .06, 17, 9, 2); return p

def partes():
    """{nombre: (pieza, origen, padre)} en metros, con la punta hacia +z y el puño en el origen."""
    M = np.diag([-1., 1, -1]) ; t = V(0, 0, 232) ; o = t * ESCALA; r = {}
    a, b = mitad(1, -1), mitad(-1, 1); a.poner(rama(-1)); b.poner(rama(1))
    for n, x, pa in (('Tijeras', centro(), None), ('Tijeras_Hoja_A', a, 'Tijeras'), ('Tijeras_Hoja_B', b, 'Tijeras')): r[n] = (Pieza().poner(x, M, t / 1.0, 1).poner(Pieza()), o if pa else V(0, 0, 0), pa)
    for x, _, _ in r.values(): x.v = [v * ESCALA for v in x.v]
    return r
