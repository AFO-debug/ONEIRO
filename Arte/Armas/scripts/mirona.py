"""La Mirona (a distancia). Una rosa con dientes y un ojo en la garganta, sobre un costillar que guarda un corazón de cristal.
Medidas en milímetros. Apunta hacia -y y el puño queda en el origen."""
from formas import *

G, H = 'Metal', 'Porcelana'
def q(x, a, z): return V(x, -a, z)     # a: distancia hacia delante
DEL, ATR = base((0, -1, 0)), base((0, 1, 0))
HUESO = V(.93, .86, .84)
PUNO = q(0, -142, -120)                 # centro del agarre
OJO, FLOR, EJE = 470, 418, q(62, -62, 0)

def ojo():
    def color(D):
        z, an = np.arccos(np.clip(D[..., 2], -1, 1)), np.arctan2(D[..., 1], D[..., 0]); g = lambda a, b: suavizar(a, b, z)[..., None]
        ray = (.72 + .28 * np.cos(an * 17 + 2 * np.cos(an * 5)))[..., None]; iris = V(.62, .015, .05) * ray * (1 - g(.42, .62)) + V(.16, 0, .02) * g(.42, .62) + V(.7, .3, .1) * (1 - g(.2, .34)) * .5
        vena = np.exp(-(np.sin(an * 4.5 + 1.6 * np.sin(z * 7)) / .1)**2)[..., None] * g(.75, 1.2); blanco = V(.86, .8, .82) * (1 - vena * V(.15, .75, .7)); c = iris * (1 - g(.6, .64)) + blanco * g(.6, .64); return c * g(.2, .23)
    f = lambda D: D * (1 + .06 * suavizar(.8, 1, D[..., 2:]))
    return Pieza().bola(q(0, OJO, 0), 50, 'Ojo', 56, DEL, color, f)

def garganta():
    """Cáliz, encías, colmillos y los pétalos de dentro."""
    p = Pieza(); t = q(0, FLOR, 0)
    p.torno([(20, -40), (34, -34), (40, -20), (52, -8), (64, 14), (66, 40), (60, 46), (54, 30), (20, 10)], G, 36, DEL, t)
    p.torno([(66 + 9*cos(a), 50 + 9*sin(a)) for a in np.linspace(0, 2*pi, 10, endpoint=False)], 'Encia', 56, DEL, t, lambda a, z: 1 + .05*np.cos(14*a), cerrado=True)
    for i in range(14):
        a = 2*pi*i/14; r = V(cos(a), sin(a), 0); M = DEL @ base((-.22*r[0], -.22*r[1], 1), -r); p.poner(colmillo(H, 3.4 + .7*(i % 2)), M, t + DEL @ (r * 66 + V(0, 0, 50)), 8.2)
    for k, (n, r1, h, W, f) in enumerate(((5, 104, 104, .72, .3), (6, 142, 100, .6, .9))):
        for i in range(n): p.poner(petalo(lambda x: 58 + (r1-58)*x**1.25, lambda x: h*np.sin(x*pi*.5) - 20*x**6, W, 4, G, f + 2*pi*i/n, 12, 5, 8, 11, 9, i, .26, .62), DEL, t)
    for i in range(5):
        a = 2*pi*i/5 + .4; d = V(cos(a), sin(a), -.35); p.hoja(t + DEL @ V(44*cos(a), 44*sin(a), 2), DEL @ d, DEL @ V(cos(a)*.35, sin(a)*.35, 1), 108, 46, G, -.18, 13, 7)
    return p

def petalo_ext(i):
    """Pétalo grande con dientes por dentro; gira sobre su base para abrir y cerrar la flor."""
    a = 2*pi*i/6; R = lambda x: 60 + 138*x**1.05; Z = lambda x: 12 + 108*np.sin(x*pi*.56) - 26*x**7; p = petalo(R, Z, .62, 5, G, a, 20, 9, 10, 15, 13, i, .3, .55); Q = Pieza().poner(p, DEL, q(0, FLOR, 0))
    for s in (-1, 1):
        for x, e in ((.4, 6.6), (.55, 8.2), (.7, 7.4), (.84, 5.6)):
            f = a + s * .62 * (.55 + .45 * suavizar(0, .6, x)) * (.66 - .1*x); d = V(-.75*cos(f), -.75*sin(f), 1); Q.poner(colmillo(H, 3), DEL @ base(d, (-cos(f), -sin(f), 0)), q(0, FLOR, 0) + DEL @ V(R(x)*cos(f), R(x)*sin(f), float(Z(x)) - 1), e)
    return Q, q(0, FLOR, 0) + DEL @ V(60*cos(a), 60*sin(a), 12)

def cuerpo():
    p = Pieza()
    # cañón de vértebras
    p.tallo([q(0, a, 0) for a in np.linspace(130, 400, 6)], 19, G, 14)
    for i in range(6):
        a = 196 + i*36; e = 1 - .055*i; c = q(0, a, 0); p.torno([(12, -15), (31, -15), (34, -11), (27, -3), (26, 3), (33, 11), (30, 15), (12, 15)], H, 20, DEL * e, c, lambda f, z: 1 + .07*np.cos(2*f), HUESO, borde=0)
        for d, L in ((V(0, .55, 1), 48), (V(1, .4, -.35), 34), (V(-1, .4, -.35), 34)):
            d = unidad(d); o = c + d * V(1, 0, 1) * 24 * e; p.tallo([o + d*L*e*x + V(0, 9*x*x, 0) for x in np.linspace(0, 1, 7)], lambda x: e*(10 - 5*x + 3.5*suavizar(.7, 1, x)), H, 10, aplastar=.6, ref=(1, 0, 0) if d[0] == 0 else (0, 1, 0), col=HUESO, borde=0)
    # columna y costillas
    p.tallo(curva([q(0, a, z) for a, z in ((-40, 62), (0, 80), (60, 90), (120, 82), (172, 52))], 26), 11, H, 12, col=HUESO, borde=0)
    for i in range(6):
        a = -8 + i*31; e = (.84, .97, 1.03, 1.0, .9, .74)[i]; p.torno([(6, -9), (15, -9), (17, 0), (15, 9), (6, 9)], H, 14, DEL, q(0, a, 90*e - 4), col=HUESO); p.espina(q(0, a, 92*e), (0, .6, 1), 34, 8, G, (0, .4, 0))
        for s in (-1, 1): p.tallo(curva([q(s*x*e, a + b, z*e) for x, b, z in ((4, 0, 88), (42, -5, 88), (78, -6, 50), (90, 0, -2), (76, 10, -52), (42, 19, -80), (8, 24, -84))], 30), lambda x: 8.5 - 2.4*x + 1.5*suavizar(.85, 1, x), H, 10, aplastar=.62, ref=(0, 1, 0), col=HUESO, borde=0)
    p.tallo(curva([q(0, a, z) for a, z in ((-44, -58), (10, -78), (90, -88), (150, -74), (182, -44))], 30), lambda x: 12 + 3*cos(x*5*2*pi), G, 14, aplastar=.75)
    # tapas del costillar
    p.torno([(10, 148), (40, 150), (62, 158), (66, 166), (58, 172), (52, 178), (56, 184), (46, 192), (30, 200), (10, 202)], G, 36, DEL, borde=0); p.torno([(8, -20), (58, -22), (66, -30), (68, -40), (62, -46), (64, -84), (70, -90), (66, -100), (50, -110), (30, -116), (8, -118)], G, 36, DEL)
    for i in range(10): a = 2*pi*i/10; p.poner(Pieza().bola((0, 0, 0), 6, 'Filo', 10), t=q(67*cos(a), -65, 67*sin(a)))
    p.poner(rosa(G), ATR, q(0, -108, 0), 56)
    # arterias de metal hacia el corazón
    for pts, r in ((((0, 30, 46), (0, 14, 66), (20, -10, 52), (24, -26, 34)), 9), (((0, 62, 44), (4, 74, 70), (0, 112, 58), (0, 152, 26)), 10), (((14, 44, 40), (34, 60, 52), (34, 110, 30), (24, 152, 10)), 6), (((-14, 44, 40), (-34, 30, 52), (-36, 0, 30), (-26, -24, 6)), 6), (((0, 40, -50), (6, 60, -62), (-8, 110, -40), (0, 152, -20)), 5)): p.tallo(curva([q(*c) for c in pts], 20), r, G, 10, 3, .1, 1)
    # empuñadura
    P = curva([q(0, -84, -40), q(0, -112, -72), q(0, -142, -120), q(0, -160, -178), q(0, -156, -222)], 40); p.tallo(P, lambda x: 25 - 8*suavizar(0, .35, x) + 4*sin(x*pi*2.2)**2 + 3*x, G, 16, aplastar=.82, ref=(1, 0, 0)); T, N, B = marcos(P, (1, 0, 0)); k = np.linspace(0, 1, 40)
    k2 = np.linspace(.24, .86, 150); an = k2 * 2*pi*13; C = np.stack([np.interp(k2, k, P[:, j]) for j in range(3)], 1); nn = np.stack([np.interp(k2, k, N[:, j]) for j in range(3)], 1); bb = np.stack([np.interp(k2, k, B[:, j]) for j in range(3)], 1); p.tallo(C + (np.cos(an)[:, None]*nn*.82 + np.sin(an)[:, None]*bb) * 19.5, 4.6, 'Cinta', 6)
    p.torno([(5, -8), (22, -6), (26, 0), (22, 8), (12, 14), (5, 15)], G, 20, base(T[-1]), P[-1]); p.espina(P[-1] + T[-1]*10, T[-1], 46, 10, G, (0, -.4, 0))
    # guardamonte de tallo y gatillo de espina
    p.tallo(curva([q(0, -10, -74), q(0, 6, -104), q(0, -20, -146), q(0, -74, -160), q(0, -128, -146)], 34), lambda x: 7.5 - 2*x, G, 10, 3, .12, 3); p.espina(q(0, 4, -122), (0, -1, -.2), 26, 6, G, (0, 0, .5)); p.espina(q(0, -44, -156), (0, -.3, -1), 24, 6, G, (0, .4, 0)); p.hoja(q(0, -8, -84), (.2, -.8, -.5), (1, 0, 0), 60, 30, G, .2)
    p.espina(q(0, -46, -66), (0, -.12, -1), 58, 9, 'Filo', (0, -.45, 0))
    # tallos que trepan hasta la flor
    for j in range(3):
        k = np.linspace(0, 1, 60); an = j*2*pi/3 + k*2*pi*1.35; r = 68 - 28*suavizar(0, .35, k) + 8*suavizar(.8, 1, k); a = -30 + 456*k
        w = a > 150; O = np.stack([r*np.cos(an), -a, r*np.sin(an)], 1)[w]; p.tallo(O, lambda x: 7*min(1, .35 + 4*x)*(1 - .2*x), G, 10, 3, .12, 3); T2, _, _ = marcos(O)
        for i in range(5, len(O) - 3, 7): f = unidad(O[i]*V(1, 0, 1)); p.espina(O[i] + f*3, f, 19, 5, G, T2[i]*.5)
        for i in (9, 22): f = unidad(O[i]*V(1, 0, 1)); p.hoja(O[i] + f*4, T2[i]*.5 + f, T2[i]*-1 + f*.5, 52, 28, G, .22)
    return p

def mano():
    """Mano de muñeca que hace de pomo de la manivela. Los dedos van hacia +z."""
    p = Pieza(); p.torno([(3, -34), (13, -33), (15, -28), (11, -24), (10, -16), (9.5, -8), (3, -4)], G, 18); p.tallo([(0, 0, z) for z in (-20, -12, -4, 4)], [9, 8.5, 9.5, 11], H, 14, aplastar=.72, ref=(0, 1, 0), borde=0); p.bola((0, 0, 14), (15.5, 8.5, 18), H, 18)
    for i, (x, L) in enumerate(((-11, 25), (-3.8, 30), (3.8, 28), (11, 21))): p.tallo(curva([(x, 0, 24), (x*1.12, -1, 24 + L*.45), (x*1.15, -8, 24 + L*.8), (x*1.1, -17, 24 + L*.86)], 12), [4.6, 4.5, 4.2, 3.9, 3.5, 1.4], H, 10, borde=0)
    p.tallo(curva([(-12, 0, 6), (-21, -3, 15), (-23, -9, 25), (-20, -15, 32)], 10), [5.4, 5, 4.4, 3.8, 1.5], H, 10, borde=0); return p

def manivela():
    p = Pieza(); X = base((1, 0, 0)); p.torno([(4, -6), (22, -4), (24, 4), (16, 10), (12, 34), (18, 38), (18, 48), (10, 53), (2, 54)], G, 24, X, EJE)
    e = EJE + V(42, 0, 0); P = curva([e, e + V(4, -14, 34), e + V(6, 12, 70), e + V(8, 0, 106)], 26); p.tallo(P, lambda x: 10 - 3*sin(x*pi), G, 12, aplastar=.55, ref=(1, 0, 0)); p.torno([(3, -8), (13, -7), (15, 0), (13, 8), (3, 9)], G, 18, X, P[-1]); p.hoja(P[8], (0, -1, .8), (1, 0, 0), 44, 24, G, .15); p.espina(P[17], (0, 1, .2), 18, 5, G, (0, 0, .4))
    return p.poner(mano(), base((1, 0, .0), (0, 0, 1)), P[-1] + V(38, 0, 0), 1.25)

def partes():
    c = Pieza().poner(corazon('Cristal'), np.array([[0., -1, 0], [1, 0, 0], [0, 0, 1]]), q(0, 44, -4), 50); r = {'Mirona': (cuerpo().poner(garganta()), PUNO, None), 'Mirona_Corazon': (c, q(0, 44, -4), 'Mirona'), 'Mirona_Ojo': (ojo(), q(0, OJO, 0), 'Mirona'), 'Mirona_Manivela': (manivela(), EJE, 'Mirona')}
    for i in range(6): p, o = petalo_ext(i); r[f'Mirona_Petalo_{i+1}'] = (p, o, 'Mirona')
    for n, (p, o, pa) in list(r.items()): p.v = [(v - PUNO) / 1000 for v in p.v]; r[n] = (p, (o - PUNO) / 1000, pa)
    return r
