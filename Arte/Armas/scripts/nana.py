"""La Nana (pesada). Un martillo hecho con una campana que muerde: el badajo es un corazón y lleva dos caras, una dormida y otra que grita.
Medidas en milímetros. El mango sube por +z, golpea hacia -y y el puño queda en el origen."""
from formas import *

G, H, B = 'Metal', 'Porcelana', 'Bronce'
ALTO = 960
def q(x, a, z): return V(x, -a, ALTO + z)
DEL, ATR = base((0, -1, 0)), base((0, 1, 0))
NUDO = q(0, 96, 0)      # de dónde cuelga el badajo

def cara(despierta):
    """Máscara de porcelana: x a la derecha, y arriba, z hacia fuera. Medio alto 1."""
    a, b = 76, 62; v, u = np.linspace(-1, 1, a)[:, None], np.linspace(-1, 1, b)[None]; x, y = u*np.sqrt(1 - v**2/2), v*np.sqrt(1 - u**2/2); r2 = np.clip(x*x + y*y, 0, 1); X = x*.74*(1 - .13*suavizar(-.1, -1, y)); ax = np.abs(X); g = lambda cx, cy, sx, sy, qx=None: np.exp(-(((ax if qx is None else qx) - cx)/sx)**2 - ((y - cy)/sy)**2)
    z = .5*(1 - r2**1.5)**.55; ex, ey = .28, .1
    z = z - .1*g(ex, ey + .02, .17, .12) + .05*g(.34, -.2, .17, .16) + .05*g(0, -.74, .15, .12) + .035*g(.25, .3, .2, .06)
    z = z + (.06 + .11*suavizar(.25, -.14, y)) * np.exp(-(X/(.05 + .035*suavizar(.1, -.14, y)))**2) * suavizar(.36, .1, y) * suavizar(-.21, -.14, y) + .035*g(.075, -.14, .035, .035)
    C = np.ones((a, b, 3)) * V(1, .98, .97); tinta = lambda m, c: C * (1 - m[..., None]) + np.array(c) * m[..., None]; C = tinta(.42*g(.36, -.2, .15, .13), (.95, .42, .48)); ce = np.exp(-((y - (.33 - 1.4*(ax - .27)**2))/.017)**2) * suavizar(.13, .17, ax) * suavizar(.46, .4, ax); C = tinta(.75*ce, (.16, .06, .14)); dx = (ax - ex)/.155
    if despierta:
        h = suavizar(1.12, .8, np.sqrt(dx**2 + ((y - ey)/.115)**2)); z = z - .2*h; C = tinta(h, (.012, .006, .016)); mo = np.sqrt((X/.125)**2 + ((y + .46)/.17)**2); lab = np.exp(-((mo - 1.12)/.17)**2); z = z + .05*lab; C = tinta(lab*.85, (.55, .05, .12)); h2 = suavizar(1.06, .8, mo); z = z - .24*h2; C = tinta(h2, (.03, .004, .012))
    else:
        z = z + .085*np.clip(1 - dx**2 - ((y - ey)/.115)**2, 0, 1)**.6; li = ey - .02 - .06*(1 - dx**2); pes = np.exp(-((y - li)/.018)**2) * suavizar(1.1, .9, np.abs(dx)); z = z - .02*pes; C = tinta(pes, (.05, .02, .05)); C = tinta(.3*suavizar(1, .7, np.sqrt(dx**2 + ((y - ey)/.115)**2)), (.6, .4, .62))
        w = np.clip(1 - (ax/.155)**2, 0, 1); lab = np.exp(-((y + .405 - .012*np.cos(ax*40))/.03)**2) + np.exp(-((y + .475)/.036)**2); z = z + .05*lab*w**.6; C = tinta(np.clip(lab, 0, 1)*suavizar(0, .3, w), (.5, .035, .1)); ra = np.exp(-((y + .438)/.011)**2)*suavizar(0, .15, w); z = z - .025*ra; C = tinta(ra*.9, (.12, 0, .03))
    # lágrimas y grietas
    la = np.exp(-((ax - ex - .015*np.sin(y*9))/.019)**2) * suavizar(-.72, -.6, y) * suavizar(.06, .0, y) + g(ex, -.62, .028, .045); C = tinta(np.clip(la, 0, 1)*.92, (.36, .008, .045))
    for gr in ([(-.5, .75), (-.36, .58), (-.4, .46), (-.22, .36), (-.24, .22)], [(-.36, .58), (-.2, .62), (-.12, .5)], [(.62, -.3), (.46, -.36), (.44, -.5), (.3, -.56)]):
        d = np.full(X.shape, 9.)
        for (x0, y0), (x1, y1) in zip(gr, gr[1:]): t = np.clip(((X - x0)*(x1 - x0) + (y - y0)*(y1 - y0)) / ((x1-x0)**2 + (y1-y0)**2), 0, 1); d = np.minimum(d, np.hypot(X - x0 - t*(x1-x0), y - y0 - t*(y1-y0)))
        m = np.exp(-(d/.013)**2); z = z - .02*m; C = tinta(m*.9, (.1, .03, .08))
    return Pieza().lamina(np.stack([X, y, z], 2), .05, H, C)

def campana():
    p = Pieza(); t = q(0, 0, 0)
    # campana hueca
    p.torno([(30, 40), (84, 42), (104, 54), (114, 76), (117, 100), (124, 103), (124, 111), (118, 114), (122, 160), (130, 210), (144, 256), (152, 262), (153, 272), (150, 276), (168, 306), (190, 330), (200, 344), (198, 356), (186, 358), (168, 334), (142, 290), (124, 240), (110, 180), (102, 120), (80, 100), (30, 96)], B, 64, DEL, t, cerrado=True)
    p.torno([(1, 97), (90, 100), (92, 106), (1, 107)], 'Vacio', 32, DEL, t)
    for i in range(20): a = 2*pi*i/20; p.bola(q(158*cos(a), 291, 158*sin(a)), 6.5, B, 8)
    # encías y muelas
    p.torno([(183 + 19*cos(a), 352 + 13*sin(a)) for a in np.linspace(0, 2*pi, 12, endpoint=False)], 'Encia', 84, DEL, t, lambda a, z: 1 + .025*np.cos(14*a), cerrado=True)
    for i in range(14): a = 2*pi*(i + .5)/14; e = (1, .93, 1.04, .97)[i % 4]; p.poner(muela(H), DEL @ base((cos(a)*.08, sin(a)*.08, 1), (cos(a), sin(a), 0)), t + DEL @ V(183*cos(a), 183*sin(a), 372), 33*e)
    # caras a los lados
    for s in (-1, 1):   # inclinadas como la campana
        ar, fu = V(0, 0, 1), unidad(V(s, .23, 0)); M = np.stack([np.cross(ar, fu), ar, fu], 1); c = q(s*112, 186, 0); p.poner(cara(s > 0), M, c, 104)
        k = np.linspace(0, 2*pi, 60); an = np.stack([.79*np.cos(k)*(1 - .1*suavizar(.1, -1, np.sin(k))), 1.03*np.sin(k), .17 + 0*k], 1) * 104; O = an @ M.T + c; p.tallo(O, 8, G, 10, 3, .13, 7)
        for f, L in ((.6, 58), (1.25, 66), (1.9, 66), (2.55, 58), (3.5, 46), (4.2, 50), (5.2, 50), (5.9, 46)): d = V(cos(f), sin(f), 0); p.hoja((V(.8*cos(f), 1.03*sin(f), .17)*104) @ M.T + c, M @ (d + V(.35*(-1)**int(f*3), 0, .1)), M @ V(0, 0, 1), L, L*.52, G, -.12)
        p.poner(rosa(G, False), M @ base((0, .25, 1)), M @ V(0, 108, 16) + c, 30)
    return p

def nudo():
    """Collar central, rosa trasera y púas."""
    p = Pieza(); p.torno([(20, -84), (80, -82), (96, -72), (98, -60), (88, -52), (86, -30), (96, -22), (98, 0), (96, 22), (86, 30), (84, 44), (20, 48)], G, 40, DEL, q(0, 0, 0)); p.torno([(20, -118), (44, -116), (52, -100), (46, -84), (50, 0), (46, 84), (54, 98), (48, 112), (34, 122), (18, 128), (2, 130)], G, 30, t=(0, 0, ALTO))
    p.poner(rosa(G), ATR, q(0, -76, 0), 118); p.espina((0, 0, ALTO + 116), (0, 0, 1), 118, 24, G, (0, .16, 0), 12)
    for i in range(4): a = 2*pi*i/4 + .78; p.espina(V(26*cos(a), 26*sin(a), ALTO + 112), (cos(a), sin(a), .8), 52, 11, G, (0, 0, .5))
    for i in range(6):
        a = 2*pi*i/6 + pi/6; r = V(cos(a), 0, sin(a)); p.espina(q(0, -48, 0) + r*76, r*.85 + V(0, 1, 0), 236, 25, 'Filo', V(0, .28, 0) - r*.55, 14); p.torno([(20, -5), (30, -3), (32, 4), (26, 10), (20, 11)], G, 18, base(r*.85 + V(0, 1, 0)), q(0, -48, 0) + r*76 + (r*.85 + V(0, 1, 0))*12)
        p.hoja(q(0, -62, 0) + ATR @ V(80*cos(a + .5), 80*sin(a + .5), 0), ATR @ V(cos(a + .5), sin(a + .5), .15), ATR @ V(0, 0, 1), 92, 48, G, .1)
    return p

def mango():
    p = Pieza(); z0, z1 = -330, ALTO - 100; p.tallo([(0, 0, z) for z in np.linspace(z0, z1, 12)], 17, G, 14)
    n = 120; k = np.linspace(0, 1, n); z = z0 + (z1 - z0)*k; en = suavizar(120, 190, z)   # el agarre queda liso y más fino
    for j in range(3):
        a = j*2*pi/3 + k*2*pi*4.2; r = 11 + 7*en + 8*suavizar(z1 - 130, z1, z); O = np.stack([r*np.cos(a), r*np.sin(a), z], 1); p.tallo(O, lambda x: 12 + 4*float(np.interp(x, k, en)), G, 12, 4, .1, 6); T, _, _ = marcos(O)
        for i in range(48 + j*4, n - 8, 9): f = unidad(O[i]*V(1, 1, 0)); p.espina(O[i] + f*12, f, 34, 8.5, G, T[i]*.55 + V(0, 0, .15))
        for i in (56 + j*13, 88 + j*6): f = unidad(O[i]*V(1, 1, 0)); p.hoja(O[i] + f*10, T[i]*.6 + f*.8, f - T[i]*.7, 88, 46, G, .2)
    k = np.linspace(0, 1, 360); a = k*2*pi*22; p.tallo(np.stack([24.5*np.cos(a), 24.5*np.sin(a), -270 + 400*k], 1), 8.6, 'Cinta', 7, aplastar=1)
    for zz in (-282, 142): p.torno([(16, -14), (32, -12), (37, 0), (32, 12), (16, 14)], G, 24, t=(0, 0, zz))
    p.poner(rosa(G, False), base((0, 0, -1)), (0, 0, -318), 50); p.espina((0, 0, -340), (0, 0, -1), 70, 13, G); return p

def badajo():
    p = Pieza(); p.torno([(3, 0), (16, 2), (12, 12), (3, 14)], B, 16, DEL, NUDO); P = curva([NUDO, NUDO + V(0, -90, -6), NUDO + V(0, -170, -14)], 14); p.tallo(P, lambda x: 9 + 2*cos(x*30), B, 12)
    c = NUDO + V(0, -234, -20); p.poner(corazon('Cristal', hondo=.7), t=c, e=74)
    for x in (-1, 1): p.tallo(curva([c + V(x*30, 8, 30), c + V(x*26, 52, 40), P[-3]], 10), 7, B, 8)
    return p

def partes():
    r = {'Nana': (mango().poner(nudo()).poner(campana()), V(0, 0, 0), None), 'Nana_Badajo': (badajo(), NUDO, 'Nana')}
    for n, (p, o, pa) in list(r.items()): p.v = [v / 1000 for v in p.v]; r[n] = (p, o / 1000, pa)
    return r
