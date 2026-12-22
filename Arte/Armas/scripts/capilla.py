"""La Capilla (pesada). Un martillo que es la iglesia del nivel: se golpea con el rosetón.
Medidas en milímetros. El mango sube por +z, golpea hacia -y y el puño queda en el origen."""
from formas import *

ALTO, L = 850, 330      # altura de la cabeza y largo de la nave
C = V(0, 0, ALTO)
def tono(i): return V(1, 1, 1) * (.86 + .2 * ((i * 7) % 5) / 4)
def medio(z): return 94 if z < 62 else 94 * (138 - z) / 76      # medio ancho de la fachada

def ventana(ancho, alto, vidrio):
    """Ventana en arco, en el plano xz, mirando a -y y con la base en el origen."""
    p = Pieza(); h = alto - ancho/2; arco = [(ancho/2*cos(a), h + ancho/2*sin(a)) for a in np.linspace(0, pi, 7)]; p.poner(prisma([(-ancho/2, 0), (ancho/2, 0)] + arco, 8, vidrio))
    p.tallo([(x, -3, z) for x, z in [(ancho/2, 0)] + arco + [(-ancho/2, 0)]], 4.5, 'Oro', 6); p.poner(caja((ancho + 18, 14, 9), 'Oro'), t=(0, -3, -3)); return p.poner(caja((3.5, 12, alto - 4), 'Oro'), t=(0, 0, alto/2))

def roseton(R):
    """Vitral redondo como el de la iglesia, mirando a -y."""
    p = Pieza(); M = base((0, -1, 0)); p.torno([(R - 4, -8), (R + 9, -6), (R + 11, 4), (R + 3, 11), (R - 4, 6)], 'Oro', 28, M, cerrado=True); p.torno([(1, -6), (R, -6), (R, 0), (1, 0)], 'Madera', 24, M)
    p.torno([(1, 0), (R*.2, 0), (R*.17, 9), (1, 11)], 'Vitral claro', 10, M)
    for r0, r1, n, v in ((.27, .58, 8, 'Vitral rosa'), (.64, .95, 12, 'Vitral lila')):
        for i in range(n):
            a = np.linspace(2*pi*i/n + .045/r1, 2*pi*(i + 1)/n - .045/r1, 4); S = np.stack([np.stack([r*R*np.cos(a), 0*a + 4, r*R*np.sin(a)], 1) for r in (r0, r1)]) * V(1, -1, 1); p.lamina(S, 6, v if v == 'Vitral rosa' or i % 2 else 'Vitral claro')
    return p

def cabeza():
    p = Pieza(); W = [(-94, -88), (94, -88), (94, 62), (0, 138), (-94, 62)]; p.poner(prisma(W, L - 8, 'Madera', .7))
    zs = np.linspace(-88, 62, 6)
    for i, (a, b) in enumerate(zip(zs, zs[1:])):   # tablas de los costados
        for s in (-1, 1): p.poner(caja((8, L, b - a - 3), 'Madera', tono(i + (s > 0))), t=(s*95, 0, (a + b)/2))
    zs = np.r_[zs, 86, 110, 134]
    for i, (a, b) in enumerate(zip(zs, zs[1:])):   # y de las dos fachadas
        for s in (-1, 1): p.poner(prisma([(-medio(a), a + 1.5), (medio(a), a + 1.5), (medio(b), b - 1.5), (-medio(b), b - 1.5)], 10, 'Madera', tono(i*2 + (s > 0))), t=(0, s*L/2, 0))
    for s in (-1, 1):
        M = np.diag([1., -s, 1]) if s > 0 else np.eye(3); R = np.array([[-1., 0, 0], [0, -1, 0], [0, 0, 1]]) if s > 0 else np.eye(3)
        p.poner(roseton(62), R, (0, s*(L/2 + 8), 6))
        for x in (-1, 1): p.poner(caja((24, 30, 166), 'Oro'), t=(x*93, s*(L/2 - 2), -17))      # esquinas y zócalo
        p.poner(caja((190, 22, 16), 'Oro'), t=(0, s*(L/2 - 2), -87))
        for a in (-78, 78): p.poner(ventana(48, 96, 'Vitral rosa'), np.array([[0., -s, 0], [s, 0, 0], [0, 0, 1]]), (s*101, a, -52))
        # tejado a dos aguas, en hileras
        d = unidad(V(s*94, 0, -76)); n = unidad(V(s*76, 0, 94)); G = np.stack([d, V(0, 1, 0), np.cross(d, V(0, 1, 0))], 1); G[:, 2] *= np.sign(G[:, 2] @ n)
        for i in range(4):
            for j in range(5): b = (L + 44)/5; p.poner(caja((42, b - 3, 11), 'Teja', tono(i*3 + j*2 + (s > 0))), G @ np.array([[cos(.12), 0, sin(.12)], [0, 1, 0], [-sin(.12), 0, cos(.12)]]), V(0, 0, 142) + d*(20 + 35*i) + n*7 + V(0, (j - 2)*b, 0))
    p.tallo([(0, y, 156) for y in (-L/2 - 26, 0, L/2 + 26)], 9, 'Oro', 8)
    # campanario
    p.poner(caja((66, 66, 76), 'Madera'), t=(0, 0, 176)); p.poner(caja((78, 78, 10), 'Oro'), t=(0, 0, 216)); G = np.array([[cos(pi/4), -sin(pi/4), 0], [sin(pi/4), cos(pi/4), 0], [0, 0, 1]]); p.torno([(1, 0), (60, 0), (30, 44), (1, 128)], 'Teja', 4, G, (0, 0, 220)); p.bola((0, 0, 350), 11, 'Oro', 10); p.espina((0, 0, 354), (0, 0, 1), 34, 6, 'Oro', n=6)
    for i in range(4): a = i*pi/2; p.poner(ventana(24, 38, 'Vitral claro'), np.array([[cos(a), -sin(a), 0], [sin(a), cos(a), 0], [0, 0, 1]]), (33*sin(a), -33*cos(a), 168))
    return p

def mango():
    p = Pieza(); p.torno([(3, -290), (19, -290), (20, 0), (22, 400), (25, 780), (25, ALTO - 105)], 'Madera', 14)
    for z, r in ((-284, 27), (120, 28), (480, 30)): p.torno([(16, z - 13), (r, z - 10), (r + 4, z), (r, z + 10), (16, z + 13)], 'Oro', 16)
    k = np.linspace(0, 1, 150); a = k*2*pi*14; p.tallo(np.stack([19*np.cos(a), 19*np.sin(a), -262 + 368*k], 1), 13, 'Rosa', 6)
    p.torno([(20, ALTO - 184), (34, ALTO - 180), (36, ALTO - 168), (28, ALTO - 158), (56, ALTO - 124), (20, ALTO - 118)], 'Oro', 16)
    p.v = [v * V(1.3, 1.3, 1) for v in p.v]; p.bola((0, 0, -320), 36, 'Oro', 14)
    # un rosal corto que sube hasta la iglesia
    k = np.linspace(0, 1, 26); a = .6 + k*2*pi*1.25; P = np.stack([42*np.cos(a), 42*np.sin(a), 500 + 150*k], 1); p.tallo(P, lambda x: 7*(1 - .4*x), 'Hoja', 7)
    for i, m, r in ((25, 'Teja', 46), (14, 'Rosa', 38), (5, 'Teja', 32)): d = unidad(P[i]*V(1, 1, 0)); p.poner(rosa(m), base(d + V(0, 0, .25)), P[i] + d*4, r)
    for i in (9, 19): d = unidad(P[i]*V(1, 1, 0)); p.hoja(P[i], d + V(0, 0, .5), d*-.4 + V(0, 0, 1), 62, 36, 'Hoja', -.15)
    return p

def partes():
    x = mango().poner(cabeza(), t=C, e=1.38); x.v = [v / 1000 for v in x.v]; return {'Capilla': (x, V(0, 0, 0), None)}
