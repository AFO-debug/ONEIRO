"""Las piezas que se repiten por todo el nivel."""
from kit import *

_cache = {}
def una_vez(f):
    def g(*a, **k):
        c = (f.__name__, a, tuple(sorted(k.items())))
        if c not in _cache: _cache[c] = f(*a, **k)
        return _cache[c]
    return g

COLORES = {'rojo': 'Petalo rojo', 'rosa': 'Petalo rosa', 'lila': 'Petalo lila', 'azul': 'Petalo azul', 'negro': 'Petalo negro'}

# ---------- rosas y espinas ----------
@una_vez
def rosa(color, detalle=1, v=0):
    """Una rosa abierta de ~1 m de diámetro, con la base en el origen. detalle 0 = para campos, 1 = normal, 2 = gigante."""
    g = Malla(); m = COLORES[color]; q = random.Random(v * 7 + detalle)
    if detalle == 0:
        g.torno([(.12, 0), (.36, .2), (.5, .42)], 6, m, tapa=False); g.torno([(.5, .42), (.3, .34), (0, .52)], 6, m, tapa=False); return g
    capas = [(6, .52, .30, 62), (5, .40, .40, 40), (4, .27, .46, 22), (3, .15, .48, 8)] if detalle == 2 else [(5, .5, .32, 58), (4, .32, .42, 30), (3, .15, .46, 8)]
    for k, (n, r, h, abre) in enumerate(capas):
        for i in range(n):
            a = 2 * pi * (i + k * .5) / n + q.uniform(-.12, .12); an = 2 * pi / n * .72; esc = q.uniform(.92, 1.1); filas = []
            niv = 4 if detalle == 2 else 3; col = 4 if detalle == 2 else 2
            for j in range(niv + 1):
                t = j / niv; rr = (.07 + (r - .07) * sin(t * pi / 2)) * esc + (max(0, t - .7) * abre / 100 * .8); zz = h * esc * (t ** 1.25) * 1.15 - max(0, t - .75) * abre / 300; f = []
                for c in range(col + 1):
                    s = c / col * 2 - 1; ancho = an * (.55 + .5 * sin(min(1, t * 1.15) * pi * .62)); cur = zz - (s * s) * t * .07 * (1.6 if t == 1 else 1)
                    f.append((rr * cos(a + s * ancho), rr * sin(a + s * ancho), cur))
                filas.append(f)
            for j in range(niv):
                for c in range(col):
                    u0, u1 = c / col, (c + 1) / col; v0, v1 = j / niv, (j + 1) / niv; p = [filas[j][c], filas[j][c+1], filas[j+1][c+1], filas[j+1][c]]; uv = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
                    g.cara(p, m, uv); g.cara(p[::-1], m, uv[::-1])
    if detalle == 2:
        for i in range(5):  # sépalos
            a = 2 * pi * i / 5; p = [(.06*cos(a-.7), .06*sin(a-.7), 0), (.06*cos(a+.7), .06*sin(a+.7), 0), (.34*cos(a+.16), .34*sin(a+.16), .05), (.52*cos(a), .52*sin(a), -.1), (.34*cos(a-.16), .34*sin(a-.16), .05)]
            g.cara(p, 'Tallo'); g.cara(p[::-1], 'Tallo')
    return g

@una_vez
def hoja():
    g = Malla(); p = [(0,0,0), (.16,.25,.05), (.13,.5,.03), (0,.75,-.08), (-.13,.5,.03), (-.16,.25,.05)]
    for q in ([p[0],p[1],p[2],p[3]], [p[0],p[3],p[4],p[5]]): g.cara(q, 'Seto'); g.cara(q[::-1], 'Seto')
    return g

def zarza(g, pts, r0, r1=None, m='Espina', lados=5, cada=.55, larga=2.6, por=5, espinas=True):
    """Tallo espinoso a lo largo de una curva."""
    c = suave(pts, por); r1 = r0 * .35 if r1 is None else r1; k = len(c) - 1; rs = [r0 + (r1 - r0) * (i / k) for i in range(k + 1)]; g.tubo(c, rs, lados, m)
    if not espinas: return g
    largo = sum((c[i+1] - c[i]).length for i in range(k)); paso = max(cada, .05); s = paso * R(.3, 1); acum = 0
    for i in range(k):
        L = (c[i+1] - c[i]).length
        while acum + L > s:
            t = (s - acum) / L; p = c[i].lerp(c[i+1], t); r = rs[i] + (rs[i+1] - rs[i]) * t; d = (c[i+1] - c[i]).normalized(); o = d.orthogonal(); o.rotate(Quaternion(d, R(0, 6.28)))
            g.cono(3, r * .62, r * larga, m, mirar(p + o * r * .7, o + d * .45)); s += paso * R(.7, 1.4)
        acum += L
    return g

def mata(g, T, colores=('rosa', 'rojo'), rosas=5, r=.55, alto=.8, det=1):
    """Rosal: un bulto de hojas irregular con rosas encima."""
    M = g.T; g.T = M @ T; a = R(0, 6); n = 7
    prof = [(r * .75, 0), (r * 1.1, alto * .4), (r * .85, alto * .8), (0, alto)]; b = Malla(); b.torno(prof, n, 'Seto', fase=a); g.poner(b, TRS(s=(R(.85, 1.15), R(.85, 1.15), 1)))
    for i in range(rosas):
        x = R(0, 6.28); q = R(.1, 1) ** .6; p = Vector((r * q * cos(x), r * q * sin(x), alto * (1.02 - q * q * .5))); s = R(.32, .52) * (r / .55) ** .5
        g.poner(rosa(rnd.choice(colores), det, rnd.randrange(3) if det else 0), mirar(p, (cos(x) * q, sin(x) * q, 1.1)) @ TRS(s=s))
    for i in range(3 if det else 0):
        x = R(0, 6.28); g.poner(hoja(), TRS((r * .9 * cos(x), r * .9 * sin(x), alto * R(.3, .7)), (R(0, 40), 0, math.degrees(x) - 90), R(.5, .8)))
    g.T = M; return g

def rosa_gigante(g, base, alto, color, s, curva=1.5, r=None, inclina=.5, m='Tallo'):
    """Rosa del tamaño de una casa. Devuelve el centro de la flor."""
    b = Vector(base); a = R(0, 6.28); d = Vector((cos(a), sin(a), 0)); r = r or s * .07
    pts = [b, b + d * curva * .8 + Vector((0, 0, alto * .3)), b - d * curva * .5 + Vector((0, 0, alto * .66)), b + d * curva * .6 + Vector((0, 0, alto))]; zarza(g, pts, r * 1.3, r * .8, m, 6, r * 5, 2.4)
    g.poner(rosa(color, 2, rnd.randrange(3)), mirar(pts[-1], d * inclina + Vector((0, 0, 1))) @ TRS(s=s))
    for t in (1, 2):
        g.poner(hoja(), TRS(pts[t], (R(-10, 30), 0, R(0, 360)), s * .9))
    return pts[-1]

@una_vez
def petalo_suelto(color):
    g = Malla(); m = COLORES[color]; p = [(-.05, 0, .01), (.05, 0, .01), (.08, .1, .03), (0, .17, .015), (-.08, .1, .03)]; g.cara(p, m, [(.4,0),(.6,0),(1,.6),(.5,1),(0,.6)]); return g

def petalos(g, n, donde, colores=('rosa', 'rosa', 'rojo'), s=(1, 1.8)):
    for _ in range(n):
        p = donde()
        if p: g.poner(petalo_suelto(rnd.choice(colores)), TRS(p, (R(-14, 14), R(-14, 14), R(0, 360)), R(*s)))
    return g

# ---------- estatuas ----------
@una_vez
def estatua(pose='rosa', corona=False, rota=0):
    """Figura encapuchada sin rostro, de ~3 m. Mira hacia -y. pose: rosa, vacias, tapada (se cubre la cara), reza."""
    g = Malla(); m = 'Piedra lisa'; q = random.Random(5 + rota)
    n = 12; perf = [(.86, 0), (.80, .25), (.62, 1.0), (.50, 1.7), (.52, 2.1), (.40, 2.42), (.22, 2.55)]
    if rota == 2: perf = [(.86, 0), (.80, .25), (.62, 1.0), (.52, 1.5)]
    # túnica con pliegues: el radio ondula alrededor del cuerpo
    def an(r, z, amp): return [((r + (amp if i % 2 else -amp)) * cos(2*pi*i/n) * (1 if z < 2 else 1.18), (r + (amp if i % 2 else -amp)) * sin(2*pi*i/n) * .82, z + (q.uniform(-.16, .16) if rota == 2 and z == 1.5 else 0)) for i in range(n)]
    A = [an(r, z, max(.0, .085 * (1 - z / 2.6))) for r, z in perf]; s = 0
    for j in range(len(A) - 1):
        for i in range(n):
            k = (i + 1) % n; g.cara([A[j][i], A[j][k], A[j+1][k], A[j+1][i]], m, [(i/n*2, perf[j][1]/2.2), ((i+1)/n*2, perf[j][1]/2.2), ((i+1)/n*2, perf[j+1][1]/2.2), (i/n*2, perf[j+1][1]/2.2)])
    g.cara(A[-1], m)
    if rota == 2: return g
    if rota != 1:   # capucha: un arco puntiagudo con el hueco del rostro
        cap = lambda k, y: [(x * k, y, 2.38 + z * k) for x, z in ((-.30,0),(-.36,.30),(-.27,.62),(0,.86),(.27,.62),(.36,.30),(.30,0))]
        F, B, C = cap(1, -.34), cap(1.04, .06), cap(.62, .36)
        for P, Q in ((F, B), (B, C)):
            for i in range(6): g.cara([P[i], P[i+1], Q[i+1], Q[i]], m)
        g.cara(C, m); I = cap(.74, -.32); H = cap(.62, -.12)
        for i in range(6): g.cara([I[i], I[i+1], F[i+1], F[i]], m); g.cara([H[i], H[i+1], I[i+1], I[i]], 'Vacio')
        g.cara(H[::-1], 'Vacio'); g.cara([F[0], I[0], I[6], F[6]], m)
        if corona:
            g.torno([(.27, 0), (.31, .1)], 9, 'Dorado', TRS((0, .02, 3.12)), tapa=False)
            for i in range(9): a = 2*pi*i/9; g.cono(3, .06, .24, 'Dorado', TRS((.3*cos(a), .02 + .3*sin(a), 3.2)))
    else: g.prisma(6, .2, .13, .16, m, TRS((0, 0, 2.5), (12, 8, 0)))
    brazo = {'rosa': ((.12, -.52, 1.98), (.52, -.34, 1.72)), 'vacias': ((.34, -1.0, 1.95), (.6, -.42, 1.72)), 'tapada': ((.13, -.42, 2.72), (.62, -.5, 2.02)), 'reza': ((.05, -.62, 2.22), (.5, -.42, 1.8))}[pose]
    for l in (-1, 1):
        ma, co = (Vector((p[0] * l, p[1], p[2])) for p in brazo); h = Vector((.44 * l, -.02, 2.2)); g.tubo([h, co, ma], [.17, .2, .13], 6, m)
        d = (ma - co).normalized(); g.tubo([co.lerp(ma, .55), co.lerp(ma, .75) + Vector((0, 0, -.42))], [.17, .02], 5, m)   # manga que cae
        if pose == 'vacias':
            g.caja(ma + d * .12, (.17, .3, .05), m, (8, 0, 0))
            for f in range(4): g.caja(ma + d * .34 + Vector((-.06 + f * .04, 0, .03)), (.03, .18, .035), m, (22, 0, 0))
        elif pose == 'tapada':
            for f in range(4): g.caja(ma + Vector((l * (-.10 + f * .055), -.02, .1)), (.045, .06, .3), m, (6, 0, l * 4))
        else: g.caja(ma + Vector((-.03 * l, 0, .02)), (.12, .16, .2), m, (20, 0, 0))
    if pose == 'rosa':
        g.poner(rosa('rojo', 1), TRS((0, -.66, 2.02), (38, 0, 0), .46)); g.tubo([(0, -.62, 2.05), (.02, -.62, 1.6)], .025, 4, 'Tallo')
    return g

@una_vez
def pedestal(r=.9, h=.6, m='Piedra clara', lados=8):
    g = Malla(); g.torno([(r*1.15, 0), (r*1.15, h*.18), (r*1.02, h*.26), (r*.92, h*.36), (r*.92, h*.76), (r*1.05, h*.86), (r*1.05, h)], lados, m, fase=pi/lados); return g

# ---------- arquitectura ----------
def contorno_arco(ancho, alto, grosor, n=8, ojival=False):
    """Marco de arco como lista de cuadriláteros (x, z)."""
    r = ancho / 2; zc = alto - r * (1.35 if ojival else 1); ex = r + grosor; pi_, pe = [], []
    for i in range(n + 1):
        a = pi * i / n
        if ojival:
            t = abs(i / n * 2 - 1); x = -cos(a); z = (1 - t ** 1.7) * 1.35; pi_.append((r * x, zc + r * z)); pe.append((ex * x, zc + ex * z * .98))
        else: pi_.append((-r * cos(a), zc + r * sin(a))); pe.append((-ex * cos(a), zc + ex * sin(a)))
    return [(-r, 0)] + pi_ + [(r, 0)], [(-ex, 0)] + pe + [(ex, 0)]

def arco(g, ancho, alto, grosor, prof, m, T=None, n=8, ojival=False, hasta=None):
    """Arco de piedra. 'hasta' (0..1) deja solo una parte, para las ruinas."""
    I, E = contorno_arco(ancho, alto, grosor, n, ojival); k = len(I) - 1; k2 = k if hasta is None else max(1, int(k * hasta)); y = prof / 2; e = escala_uv(m)
    for i in range(k2):
        a, b, c, d = I[i], I[i+1], E[i+1], E[i]
        g.cara([(a[0],-y,a[1]), (b[0],-y,b[1]), (c[0],-y,c[1]), (d[0],-y,d[1])], m, None, T); g.cara([(d[0],y,d[1]), (c[0],y,c[1]), (b[0],y,b[1]), (a[0],y,a[1])], m, None, T)
        s = math.dist(c, d) / e; g.cara([(d[0],-y,d[1]), (c[0],-y,c[1]), (c[0],y,c[1]), (d[0],y,d[1])], m, [(0,0),(s,0),(s,prof/e),(0,prof/e)], T); g.cara([(b[0],-y,b[1]), (a[0],-y,a[1]), (a[0],y,a[1]), (b[0],y,b[1])], m, [(0,0),(s,0),(s,prof/e),(0,prof/e)], T)
    if hasta is not None: b, c = I[k2], E[k2]; g.cara([(b[0],-y,b[1]), (b[0],y,b[1]), (c[0],y,c[1]), (c[0],-y,c[1])], m, None, T)
    return g

def muro_arco(g, ancho, alto, prof, hueco, alto_hueco, m, T=None, ojival=False, n=8, m_int=None, base=0):
    """Tramo de muro con un hueco en arco, de base centrada en el origen."""
    I, _ = contorno_arco(hueco, alto_hueco, .1, n, ojival); y = prof / 2; x = ancho / 2; mi = m_int or m; P = I
    for s in (-1, 1):
        def c(ps, m=m): g.cara([(a, s * y, b) for a, b in (ps if s < 0 else ps[::-1])], m, None, T)
        c([(-x, 0), P[0], P[1], (-x, P[1][1])]); c([P[-1], (x, 0), (x, P[-2][1]), P[-2]]); k = len(P) - 2
        z1 = P[1][1]; c([(-x, z1), P[1], (-hueco/2, alto), (-x, alto)]); c([P[-2], (x, z1), (x, alto), (hueco/2, alto)])
        for i in range(1, k): a, b = P[i], P[i+1]; c([a, b, (b[0], alto), (a[0], alto)])
    for a, b in zip(P, P[1:]): g.cara([(b[0],-y,b[1]), (a[0],-y,a[1]), (a[0],y,a[1]), (b[0],y,b[1])], mi, None, T)
    g.cara([(-x,-y,alto),(x,-y,alto),(x,y,alto),(-x,y,alto)], m, None, T)
    for s in (-1, 1): p = [(s*x,-y,0),(s*x,y,0),(s*x,y,alto),(s*x,-y,alto)]; g.cara(p if s > 0 else p[::-1], m, None, T)
    return g

def columna(g, p, h, r=.35, m='Piedra clara', T=None, lados=8, rota=False):
    M = TRS(p) if T is None else T @ TRS(p); f = pi / lados
    g.torno([(r*1.5, 0), (r*1.5, .18), (r*1.2, .3), (r*1.25, .42), (r, .55)], lados, m, M, f, tapa=False)
    if rota: g.torno([(r, .55), (r*.95, h*.5), (r*.7, h*.62), (0, h*.55)], lados, m, M, f, tapa=False)
    else: g.torno([(r, .55), (r*.86, h-.6), (r*.98, h-.52), (r*.98, h-.44), (r*1.45, h-.18), (r*1.6, h-.14), (r*1.6, h)], lados, m, M, f)
    return g

@una_vez
def balaustre():
    g = Malla(); g.torno([(.09,0),(.09,.07),(.05,.12),(.10,.3),(.05,.55),(.09,.66),(.09,.74)], 6, 'Piedra clara', tapa=False); return g

def balaustrada(g, a, b, paso=.42, rota=0.0, m='Piedra clara'):
    a, b = Vector(a), Vector(b); d = b - a; L = d.length; ang = math.degrees(math.atan2(d.y, d.x)); T = TRS(a, (0, -math.degrees(math.asin(d.z / L)), ang))
    M = g.T; g.T = M @ T; g.caja((L/2, 0, .05), (L, .28, .1), m); n = max(2, int(L / paso)); hueco = (R(.2, .8) * L, rota * L / 2)
    for i in range(n):
        x = (i + .5) * L / n
        if rota and abs(x - hueco[0]) < hueco[1]: continue
        g.poner(balaustre(), TRS((x, 0, .1)))
    tramos = [(0, hueco[0] - hueco[1]), (hueco[0] + hueco[1], L)] if rota else [(0, L)]
    for t0, t1 in tramos:
        if t1 - t0 > .15: g.caja(((t0+t1)/2, 0, .9), (t1-t0, .3, .13), m)
    for x in (0, L): g.caja((x, 0, .5), (.36, .36, 1.02), m); g.cono(4, .26, .22, m, TRS((x, 0, 1.01)), pi/4)
    g.T = M; return g

def escalera(g, p, ang, n, ancho, huella=.38, contra=.25, m='Piedra clara', maciza=True):
    """Sube hacia +y local desde p. Devuelve el punto de arriba."""
    M = g.T; g.T = M @ TRS(p, (0, 0, ang))
    for i in range(n):
        z = (i + 1) * contra; g.caja((0, (i + .5) * huella, z/2 if maciza else z - .12), (ancho, huella + .02, z if maciza else .24), m)
    g.T = M; return TRS(p, (0, 0, ang)) @ Vector((0, n * huella, n * contra))

def isla(g, contorno, hondo, m_suelo, m_roca='Roca', grosor=.5, picos=3, z=0):
    """Isla flotante: suelo plano con la forma dada (xy antihorario) y roca que se afina hacia abajo."""
    n = len(contorno); c = Vector((sum(p[0] for p in contorno) / n, sum(p[1] for p in contorno) / n, 0)); g.cara([(x, y, z) for x, y in contorno], m_suelo); an = [[Vector((x, y, z)) for x, y in contorno]]
    niveles = [(1.01, grosor), (.97, grosor + .1), (.86, hondo * .28), (.6, hondo * .55), (.3, hondo * .82)]
    for k, h in niveles: an.append([c + (Vector((x, y, 0)) - c) * (k * (R(.88, 1.1) if h > grosor + .2 else 1)) + Vector((0, 0, z - h * (R(.85, 1.15) if h > grosor + .2 else 1))) for x, y in contorno])
    for j in range(len(an) - 1):
        for i in range(n): k = (i + 1) % n; g.cara([an[j+1][i], an[j+1][k], an[j][k], an[j][i]], 'Piedra clara' if j == 0 else m_roca)
    ap = c + Vector((R(-1, 1), R(-1, 1), z - hondo))
    for i in range(n): g.cara([ap, an[-1][(i+1) % n], an[-1][i]], m_roca)
    R0 = min((Vector((x, y, 0)) - c).length for x, y in contorno)
    for _ in range(picos):
        a, q = R(0, 6.28), R(.25, .7) * R0; g.torno([(0, -hondo * R(.75, 1.15)), (R0 * R(.12, .2), -hondo * .3)], 6, m_roca, TRS((c.x + q * cos(a), c.y + q * sin(a), z)), tapa=False)
    return g

def rect(x0, y0, x1, y1, n=5, j=.25):
    """Contorno rectangular con bordes un poco irregulares."""
    p = []
    for (ax, ay), (bx, by) in (((x0,y0),(x1,y0)), ((x1,y0),(x1,y1)), ((x1,y1),(x0,y1)), ((x0,y1),(x0,y0))):
        for i in range(n): t = i / n; p.append((ax + (bx-ax)*t + (R(-j, j) if i else 0), ay + (by-ay)*t + (R(-j, j) if i else 0)))
    return p
def ovalo(cx, cy, rx, ry, n=20, j=.04): return [(cx + rx * cos(2*pi*i/n) * R(1-j, 1+j), cy + ry * sin(2*pi*i/n) * R(1-j, 1+j)) for i in range(n)]

def tubos(g, desde, n=4, largo=9, m='Hierro', dis=2.5):
    """Tubos de laboratorio que cuelgan bajo las islas: nada de esto es del todo un sueño."""
    for _ in range(n):
        p = Vector(desde) + Vector((R(-dis, dis), R(-dis, dis), 0)); r = R(.12, .3); L = largo * R(.6, 1.2); d = Vector((R(-1, 1), R(-1, 1), 0)) * 1.6; c = [p, p + Vector((0, 0, -L*.4)), p + d + Vector((0, 0, -L*.6)), p + d + Vector((0, 0, -L))]
        g.tubo(c, r, 6, m)
        for q in (c[1], c[2]): g.torno([(r*1.45, -.12), (r*1.45, .12)], 6, 'Dorado', TRS(q), base=True)

def plataforma(g, p, sx, sy, m='Piedra clara', raiz=True, ang=0, hondo=1.7):
    """Losa flotante para saltar; p es el centro de la cara de arriba."""
    M = g.T; g.T = M @ TRS(p, (0, 0, ang)); g.caja((0, 0, -.09), (sx, sy, .18), m); g.caja((0, 0, -.3), (sx*.9, sy*.9, .26), 'Piedra lisa' if m == 'Piedra clara' else m)
    if raiz: g.torno([(0, -hondo), (min(sx, sy)*.22, -hondo*.6), (min(sx, sy)*.46, -.42)], 6, 'Roca', fase=R(0, 1), tapa=False)
    g.T = M; return g

# ---------- objetos ----------
def farol(g, p, h=3.2, ang=0):
    """Farola torcida, con la luz cálida. Devuelve dónde va la luz."""
    M = g.T; g.T = M @ TRS(p, (0, 0, ang)); g.torno([(.22,0),(.22,.12),(.1,.24),(.07,.5)], 6, 'Hierro', tapa=False)
    c = suave([(0,0,.4), (.08,0,h*.5), (-.06,0,h*.85), (.25,0,h), (.62,0,h*.97)], 4); g.tubo(c, [.07 - .02 * i / len(c) for i in range(len(c))], 5, 'Hierro')
    q = Vector((.62, 0, h*.97)); g.tubo([q, q + Vector((0,0,-.2))], .015, 4, 'Hierro'); T = TRS(q + Vector((0,0,-.78)))
    g.torno([(.1,0),(.19,.46)], 6, 'Luz calida', T, tapa=False); g.torno([(.24,.46),(.12,.6),(0,.68)], 6, 'Hierro', T, tapa=False, base=True); g.torno([(.05,-.08),(.12,0)], 6, 'Hierro', T, base=True)
    for i in range(6): a = 2*pi*i/6; g.tubo([(.105*cos(a), .105*sin(a), 0), (.2*cos(a), .2*sin(a), .47)], .014, 3, 'Hierro', T, puntas=False)
    r = g.T @ (q + Vector((0, 0, -.5))); g.T = M; return r

def estandarte(g, p, w, h, m, ang=0, roto=True):
    """Tela colgante con el borde deshilachado; p es el centro de arriba."""
    T = TRS(p, (0, 0, ang)); n = 6; nz = 4; g.tubo([(-w/2-.12, 0, .03), (w/2+.12, 0, .03)], .045, 5, 'Dorado', T)
    for x in (-w/2-.14, w/2+.14): g.cono(4, .08, .2, 'Dorado', T @ TRS((x, 0, .03), (0, 90 if x > 0 else -90, 0)))
    f = lambda i, j: (-w/2 + w*i/n, sin(i*1.4 + j*.7) * .07 * (j/nz) * w, -h*j/nz * (1 if j < nz or not roto else [1.08,.82,1.0,.74,.98,.8,1.05][i]))
    for i in range(n):
        for j in range(nz):
            q = [f(i,j+1), f(i+1,j+1), f(i+1,j), f(i,j)]; uv = [(i/n, 1-(j+1)/nz), ((i+1)/n, 1-(j+1)/nz), ((i+1)/n, 1-j/nz), (i/n, 1-j/nz)]; g.cara(q, m, uv, T); g.cara(q[::-1], m, [(1-a, b) for a, b in uv[::-1]], T)
    return g

def arbol(g, p, h, r=.35, ramas=5, flores=None, semilla=0):
    """Árbol torcido y desnudo, con alguna flor."""
    q = random.Random(semilla); p = Vector(p)
    def rama(a, d, L, r, n):
        pts = [a]; dd = d.normalized()
        for _ in range(3): dd = (dd + Vector((q.uniform(-.45,.45), q.uniform(-.45,.45), q.uniform(-.1,.35)))).normalized(); pts.append(pts[-1] + dd * L / 3)
        g.tubo(pts, [r, r*.8, r*.6, r*.4], 5 if r > .1 else 3, 'Corteza', puntas=False)
        if n:
            for i in range(ramas if n == 3 else 3): b = pts[q.choice((1, 2, 3)) if n < 3 else q.choice((2, 3))]; rama(b, dd * .6 + Vector((q.uniform(-1,1), q.uniform(-1,1), q.uniform(.0,.7))), L * q.uniform(.45,.65), r*.45, n-1)
        elif flores:
            for b in pts[1:]:
                if q.random() < .55: g.poner(rosa(q.choice(flores), 0), mirar(b, (q.uniform(-1,1), q.uniform(-1,1), 1)) @ TRS(s=q.uniform(.28,.45)))
    rama(p, Vector((q.uniform(-.2,.2), q.uniform(-.2,.2), 1)), h*.6, r, 3)
    for i in range(5): a = 2*pi*i/5 + q.random(); g.tubo([p + Vector((0,0,r*1.6)), p + Vector((cos(a)*r*1.6, sin(a)*r*1.6, .12)), p + Vector((cos(a)*r*3.4, sin(a)*r*3.4, -.1))], [r*.55, r*.35, .02], 4, 'Corteza')
    return g

def torre(g, p, r, h, m='Piedra lavanda', tuerce=0, aguja=True, lados=8, ventanas=True, rota=False):
    """Torre torcida con agujas y ventanas: silueta de cuento enfermo."""
    p = Vector(p); k = 5; niv = [p + Vector((sin(i/k*2.2) * tuerce, sin(i/k*3.1) * tuerce * .4, h*i/k)) for i in range(k+1)]; g.tubo(niv, [r*(1.12 - .2*i/k) for i in range(k+1)], lados, m); top = niv[-1]; T = TRS(top)
    if rota:
        for i in range(lados): a = 2*pi*i/lados; g.caja(top + Vector((r*.78*cos(a), r*.78*sin(a), 0)), (r*.35, r*.6, r*R(.3, 1.5)), m, (0, 0, math.degrees(a)))
    else:
        g.torno([(r*.92, 0), (r*1.25, r*.3), (r*1.25, r*.5)], lados, 'Piedra clara', T)
        for i in range(lados): a = 2*pi*(i+.5)/lados; g.caja(top + Vector((r*1.12*cos(a), r*1.12*sin(a), r*.66)), (r*.24, r*.4, r*.34), 'Piedra clara', (0, 0, math.degrees(a)))
        if aguja:
            b = top + Vector((0, 0, r*.5)); g.tubo([b, b + Vector((tuerce*.12, 0, r*2)), b + Vector((tuerce*.4, 0, r*4.4))], [r*1.02, r*.5, .02], lados, 'Tejas'); g.tubo([b + Vector((tuerce*.4, 0, r*4.2)), b + Vector((tuerce*.4, 0, r*5.4))], .05*r, 4, 'Dorado')
    if ventanas:
        for i in range(1, k):
            a = i * 2.1; d = Vector((cos(a), sin(a), 0)); c = niv[i] + d * r * (1.12 - .2*i/k) * .94; g.poner(ventana_ojival(prob(.25)), Matrix.Translation(c) @ Matrix.Rotation(a + pi/2, 4, 'Z') @ TRS(s=r*.5))
    return g

@una_vez
def ventana_ojival(luz=False):
    g = Malla(); arco(g, .7, 1.5, .14, .22, 'Piedra clara', n=6, ojival=True); I, _ = contorno_arco(.7, 1.5, .1, 6, True); m = 'Ventana encendida' if luz else 'Ventana'
    g.cara([(x, -.06, z) for x, z in I], m, [(x/.7+.5, z/1.5) for x, z in I]); g.caja((0, -.08, -.05), (1.1, .34, .1), 'Piedra clara'); return g

def marco_dorado(g, T=None, w=2.2, h=3.3, vista=None):
    """Marco de cuadro del tamaño de una puerta, con molduras y rosas doradas."""
    M = g.T; g.T = M @ (T or Matrix()); b = .32
    for (c, t) in (((-(w+b)/2, 0, (h+b)/2), (b, .2, h+2*b)), (((w+b)/2, 0, (h+b)/2), (b, .2, h+2*b)), ((0, 0, h+b*1.0), (w, .2, b)), ((0, 0, .0), (w, .2, b*.6))): g.caja(c, t, 'Dorado')
    for x in (-(w/2+.05), w/2+.05): g.caja((x, -.12, (h+b)/2), (.09, .1, h+.1), 'Dorado'); g.caja((x*1.22, -.12, (h+b)/2), (.07, .08, h+b*1.6), 'Dorado')
    g.caja((0, -.12, h+.06), (w+.1, .1, .09), 'Dorado'); g.caja((0, -.12, h+b+.1), (w+b*1.7, .08, .07), 'Dorado')
    for x in (-1, 1):
        for z in (.15, h+b*.9): g.poner(rosa('rosa', 1), TRS((x*(w/2+b*.5), -.14, z), (90, 0, 0), .5)); 
        zarza(g, [(x*(w/2+b*.5), -.12, h+b), (x*(w/2+b*.2), -.16, h+b+.45), (x*w*.22, -.12, h+b+.36), (x*.12, -.1, h+b+.62)], .055, .025, 'Dorado', 4, .22, 2.2)
    g.poner(rosa('rojo', 2), TRS((0, -.1, h+b+.3), (62, 0, 0), .75))
    for x in (-1, 1): g.caja((x*(w/2+b*.5), 0, -.08), (.6, .8, .22), 'Dorado')
    if vista: g.plano(w, h, vista, TRS((0, .03, .05)), doble=True)
    g.T = M; return g

@una_vez
def ojo(abierto=1.0):
    """Ojo gigante de radio ~1, que mira hacia -y, con párpados de carne de nube y pestañas de espina."""
    g = Malla(); n = 14
    def par(s, y): return [(-1.25 + 2.5*i/n, y, s * abierto * .62 * sin(pi*i/n) ** .8) for i in range(n+1)]
    # globo
    for j in range(8):
        for i in range(n):
            p = []
            for ii, jj in ((i, j), (i+1, j), (i+1, j+1), (i, j+1)):
                x = -1.25 + 2.5*ii/n; lim = abierto * .66 * sin(pi*ii/n) ** .8; z = -lim + 2*lim*jj/8; p.append((x, .2 - .45 * max(0, 1 - (x/1.3)**2 - (z/1.1)**2) ** .5, z))
            g.cara(p, 'Esclera', [(a[0]/2.6+.5, a[2]/1.6+.5) for a in p])
    k = 20; c = [(.47*cos(2*pi*i/k), .47*sin(2*pi*i/k)) for i in range(k)]; f = lambda x, z: (x, .15 - .45 * max(0, 1 - (x/1.3)**2 - (z/1.1)**2) ** .5 - .03, z)
    lim = lambda x: abierto * .64 * sin(pi * (x + 1.25) / 2.5) ** .8
    P = [(x, max(-lim(x), min(lim(x), z))) for x, z in c]; g.cara([f(x, z) for x, z in P], 'Iris', [(x/.94+.5, z/.94+.5) for x, z in P])
    for s in (-1, 1):   # párpados
        a, b, d = par(s, -.12), [(x*1.06, -.2, z + s*.13) for x, _, z in par(s, 0)], [(x*1.12, .12, z*1.1 + s*.34) for x, _, z in par(s, 0)]
        for P, Q in ((a, b), (b, d)):
            for i in range(n): q = [P[i], P[i+1], Q[i+1], Q[i]]; g.cara(q if s > 0 else q[::-1], 'Petalo rosa', [(i/n*4 % 1, .9), (i/n*4 % 1 + .28, .9), (i/n*4 % 1 + .28, .4), (i/n*4 % 1, .4)])
        for i in range(1, n): x, y, z = b[i]; h = .34 + .22 * sin(pi*i/n); g.tubo([(x, y, z), (x*1.08, y-.12, z + s*h*.6), (x*1.2, y-.1, z + s*h)], [.03, .02, .002], 4, 'Espina')
    return g

def nubes(g, centro, n, dis, s, mira=(0, 0, 0), aplasta=.35):
    c = Vector(centro)
    for _ in range(n):
        p = c + Vector((R(-dis, dis), R(-dis, dis), R(-dis, dis) * aplasta)); d = Vector(mira) - p; a = math.degrees(math.atan2(d.y, d.x)) + 90; k = R(*s); g.plano(k*2, k*2, 'Nube', TRS(p, (0, 0, a)))
    return g

def cupula(g, r=420, n=24):
    """Cielo pintado, visto desde dentro."""
    k = 9
    for j in range(k):
        for i in range(n):
            p, uv = [], []
            for ii, jj in ((i, j), (i, j+1), (i+1, j+1), (i+1, j)):
                e = -.35 + (pi/2 + .35) * jj/k; a = 2*pi*ii/n; p.append((r*cos(e)*cos(a), r*cos(e)*sin(a), r*sin(e))); uv.append((ii/n*3, min(.995, max(.02, .5 + .5 * e/(pi/2)))))
            g.cara(p, 'Cielo', uv)
    return g

def ruina(g, p, s=1, ang=0):
    """Trozo de catedral que flota en la niebla, con estandartes que cuelgan de la nada."""
    M = g.T; g.T = M @ TRS(p, (R(-7, 7), R(-7, 7), ang), s); isla(g, ovalo(0, 0, 3.6, 3, 9, .12), 7, 'Hierba', picos=2)
    torre(g, (-.8, .5, 0), 1.5, R(6, 11), rnd.choice(['Piedra lavanda', 'Piedra rosa', 'Piedra azul']), R(.4, 1.3), rota=prob(.4)); arco(g, 2, 3.8, .5, .7, 'Piedra clara', TRS((1.9, -.6, 0), (0, 0, 20)), 7, True, None if prob(.5) else .7)
    estandarte(g, (1.9, -1.1, 6.4), 1.1, 3, rnd.choice(['Estandarte rosa', 'Estandarte azul'])); mata(g, TRS((.6, -1.8, 0)), ('rosa', 'lila'), 4, det=0); g.T = M; return g

# ---------- muebles ----------
def banco(g, p, ang=0, l=1.9, m='Madera'):
    M = g.T; g.T = M @ TRS(p, (0, 0, ang))
    for y in (-.16, .04, .22): g.caja((0, y, .47), (l, .16, .06), m)
    for z in (.72, .92): g.caja((0, .34, z), (l, .05, .15), m, (-8, 0, 0))
    for x in (-l/2+.15, l/2-.15): g.caja((x, .02, .22), (.08, .5, .44), 'Hierro'); g.caja((x, .32, .7), (.07, .06, .62), 'Hierro', (-8, 0, 0)); g.caja((x, -.02, .66), (.07, .6, .05), 'Hierro')
    g.T = M; return g
def silla(g, p, ang=0, m='Madera', tilt=0):
    M = g.T; g.T = M @ TRS(p, (tilt, 0, ang)); g.caja((0, 0, .45), (.46, .46, .06), m)
    for x in (-.19, .19):
        g.caja((x, -.19, .21), (.05, .05, .42), m); g.caja((x, .2, .52), (.05, .05, 1.04), m)
    for z in (.7, .86, 1.0): g.caja((0, .2, z), (.4, .03, .08), m)
    g.T = M; return g
def mesa(g, p, sx, sy, h=.76, ang=0, m='Madera'):
    M = g.T; g.T = M @ TRS(p, (0, 0, ang)); g.caja((0, 0, h-.03), (sx, sy, .07), m)
    for x in (-1, 1):
        for y in (-1, 1): g.caja((x*(sx/2-.08), y*(sy/2-.08), (h-.06)/2), (.08, .08, h-.06), m)
    g.T = M; return g
def cama(g, p, ang=0, manta='Tela', m='Hierro', w=1.1):
    M = g.T; g.T = M @ TRS(p, (0, 0, ang)); g.caja((0, 0, .32), (w, 2, .1), m); g.caja((0, 0, .48), (w*.95, 1.95, .24), 'Tela'); g.caja((0, -.25, .55), (w*1.04, 1.45, .2), manta); g.caja((0, .74, .66), (w*.7, .38, .15), 'Tela', (12, 0, 0))
    for y, h in ((1, 1.25), (-1, .85)):
        for x in (-w/2, w/2): g.tubo([(x, y, 0), (x, y, h)], .035, 5, m); g.torno([(0,-.06),(.06,0),(0,.06)], 5, 'Dorado', TRS((x, y, h+.04)), tapa=False)
        for z in (.55, h-.05): g.tubo([(-w/2, y, z), (w/2, y, z)], .025, 4, m)
        for i in range(1, 5): x = -w/2 + w*i/5; g.tubo([(x, y, .4), (x, y, h-.05)], .014, 3, m)
    g.T = M; return g
def peluche(g, p, ang=0, s=1, tilt=0):
    M = g.T; g.T = M @ TRS(p, (tilt, 0, ang), s); b = lambda c, r, k=(1,1,1), m='Peluche': g.torno([(0,-r),(r*.7,-r*.7),(r,0),(r*.7,r*.7),(0,r)], 7, m, TRS(c, (0,0,0), k), tapa=False)
    b((0,0,.3), .24, (1,.9,1.1)); b((0,-.02,.72), .21); 
    for x in (-1, 1): b((x*.16,0,.9), .08); b((x*.25,-.06,.4), .09, (1,1,1.7)); b((x*.14,-.26,.1), .1, (1,1.7,1)); g.caja((x*.08,-.2,.76), (.045,.03,.045), 'Vacio')
    b((0,-.18,.67), .08, m='Tela'); g.poner(rosa('rojo', 0), TRS((0,-.24,.36), (90,0,0), .16)); g.T = M; return g
def maceta(g, p, s=1, m='Barro'): g.torno([(.2,0),(.3,.42),(.35,.42),(.35,.52),(.28,.52),(.26,.44)], 8, m, TRS(p, s=s), tapa=True, m_tapa='Tierra'); return g
def velas(g, p, n=5, r=.3):
    for i in range(n):
        a = R(0, 6.28); q = Vector(p) + Vector((cos(a), sin(a), 0)) * R(0, r); h = R(.1, .34); g.prisma(6, .05, .045, h, 'Tela', TRS(q)); g.cono(4, .022, .09, 'Luz calida', TRS(q + Vector((0, 0, h))))
    return g
def cadena(g, a, b, paso=.22, m='Hierro', r=.05):
    a, b = Vector(a), Vector(b); d = b - a; n = max(1, int(d.length / paso))
    for i in range(n): g.torno([(r, -paso*.62), (r, paso*.62)], 4, m, mirar(a + d*(i+.5)/n, d) @ TRS(r=(0, 0, 45*(i % 2)), s=(1, .4, 1)), base=True)
    return g
@una_vez
def corazon(m='Luz rosa'):
    """Corazón facetado de ~1 m."""
    g = Malla(); n = 14; P = []
    for i in range(n): t = 2*pi*i/n; P.append((.055*16*sin(t)**3*.6, .055*(13*cos(t) - 5*cos(2*t) - 2*cos(3*t) - cos(4*t))*.6))
    for s in (-1, 1):
        for i in range(n):
            a, b = P[i], P[(i+1) % n]; A, B = (a[0]*.6, s*.2, a[1]*.6+.02), (b[0]*.6, s*.2, b[1]*.6+.02); q = [(a[0],0,a[1]), (b[0],0,b[1]), B, A]; t = [A, B, (0, s*.24, .05)]
            g.cara(q if s > 0 else q[::-1], m); g.cara(t if s > 0 else t[::-1], m)
    return g
