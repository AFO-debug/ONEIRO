"""Todos los movimientos. Los tiempos van en cuadros (30 por segundo).
Los combos son un solo movimiento: cada golpe arranca con la pose y la velocidad que traía el anterior (desde=),
y el arma sigue girando para el mismo lado en vez de frenar y volver.

  Tijera1    termina a la izquierda    ->  Tijera2 (revés que vuelve por arriba), Elevar (el martillo sube desde abajo)
  Tijera2    termina a la derecha      ->  Tijera3 (estocada), Molino (sigue girando a la derecha)
  Tijera3    termina al frente         ->  Tijera4 (vuelta en el aire), Caida (salto)
  Martillo1  termina a la izquierda    ->  Martillo2 (sigue girando a la izquierda), Estocadas
  Martillo2  termina a la izquierda    ->  Martillo3 (sube por encima del hombro), Zarpazo"""
from math import sin, cos, pi
from animar import Clip, Funcion

# ---------- poses ----------
PIES = dict(lx=-.12, ly=.20, lz=0, lyaw=-5, lt=0, rx=.13, ry=-.20, rz=0, ryaw=42, rt=8)
PASO_I = dict(lx=-.12, ly=.42, lz=0, lyaw=-4, lt=0, rx=.13, ry=-.30, rz=0, ryaw=35, rt=32)
PASO_D = dict(rx=.12, ry=.40, rz=0, ryaw=6, rt=0, lx=-.13, ly=-.28, lz=0, lyaw=-30, lt=30)
SUELTA = dict(dos=0, laz=-42, lrad=.36, lh=1.02)
G_T = dict(**PIES, pz=-.08, pyaw=12, tyaw=22, tpit=7, gaz=46, grad=.42, gh=.98, waz=8, wel=14, wrol=0, **SUELTA)
G_C = dict(**PIES, pz=-.07, pyaw=10, tyaw=14, tpit=3, gaz=34, grad=.30, gh=1.20, waz=168, wel=36, wrol=180, dos=0, laz=-50, lrad=.33, lh=.98, cr=12)
G_R = dict(**PIES, pz=-.08, pyaw=16, tyaw=26, tpit=6, gaz=36, grad=.33, gh=1.10, waz=0, wel=0, wrol=0, dos=1, ldist=.28, llado=0)
GUARDIA = {'tijeras': G_T, 'capilla': G_C, 'regadera': G_R}

IZQ = dict(PASO_I, py=.10, pz=-.13, pyaw=-18, tyaw=-42, tpit=14, trol=0, gaz=-42, grad=.42, gh=.90, waz=-118, wel=-18, wrol=90, dos=0, laz=-95, lrad=.40, lh=1.0, abre=0)
DER = dict(PASO_D, py=.10, pz=-.11, pyaw=20, tyaw=46, tpit=6, gaz=82, grad=.48, gh=1.32, waz=125, wel=20, wrol=90, dos=0, laz=-28, lrad=.40, lh=1.05, abre=0)
FRENTE = dict(PASO_I, py=.16, pz=-.17, pyaw=0, tyaw=-4, tpit=20, gaz=6, grad=.52, gh=1.12, waz=0, wel=-4, wrol=0, dos=1, ldist=-.06, llado=-.13, abre=0)
CON2 = dict(dos=1, ldist=-.24, llado=0)
M_IZQ = dict(PASO_I, **CON2, py=.10, pz=-.13, pyaw=-22, tyaw=-58, tpit=10, trol=0, gaz=-52, grad=.40, gh=1.02, waz=-128, wel=6, wrol=90)
M_DER = dict(PASO_D, **CON2, py=.08, pz=-.12, pyaw=26, tyaw=58, tpit=8, trol=0, gaz=62, grad=.40, gh=1.05, waz=130, wel=12, wrol=90)
M_ARRIBA = dict(PASO_I, **CON2, py=.06, pz=-.02, pyaw=4, tyaw=10, tpit=-12, trol=0, gaz=12, grad=.24, gh=1.66, waz=8, wel=118, wrol=0)
M_SUELO = dict(PASO_I, **CON2, py=.16, pz=-.24, pyaw=0, tyaw=-4, tpit=36, trol=0, hpit=10, gaz=2, grad=.50, gh=.76, waz=0, wel=-26, wrol=0)
# La misma pose dicha por el otro lado (pasando por arriba), para que el martillo vuelva por el camino corto
def arriba(p): return {**p, 'waz': p['waz']-180, 'wel': 180-p['wel'], 'wrol': p['wrol']-180}
def con(p, *otras, **k):
    r = dict(p)
    for o in otras: r.update(o)
    return {**r, **k}
QUIETO = dict(hpit=0, hyaw=0, trol=0, px=0, py=0, cr=0, cl=0, prol=0, ppit=0, abre=0)
def fin(p, **k): return {**QUIETO, **p, **k}

# ---------- moverse ----------
def respira(p, a=1.0):
    return lambda t: {**p, 'pz': p['pz']+.010*a*sin(t), 'gh': p['gh']+.014*a*sin(t-.5), 'tpit': p['tpit']+1.6*a*sin(t-.3), 'lh': p.get('lh', 1)+.012*a*sin(t-.7), 'wel': p['wel']+2.5*a*sin(t-.9), 'hyaw': 3*sin(t+1), 'px': .014*a*sin(t+.4), 'prol': 1.6*a*sin(t+.4), 'trol': -1.4*a*sin(t), 'tyaw': p['tyaw']+1.8*a*sin(t+.8)}
def pisada(f, ad, at, alto, talon, apoyo=.42):
    """Recorrido de un pie en una vuelta (f de 0 a 1): sitio adelante, altura y talón."""
    f %= 1
    if f < apoyo: u = f/apoyo; return ad-(ad+at)*u, 0, talon*max(0, u-.45)/.55
    u = (f-apoyo)/(1-apoyo); s = u*u*(3-2*u); return -at+(ad+at)*s, alto*sin(pi*u)**.8*(1.15-.4*u), talon*(1-u)**1.2*(1+1.1*u)-8*u*u
def correr(arma):
    def f(t):
        q = t/(2*pi); ry, rz, rt = pisada(q, .36, .56, .27, 50, .28); ly, lz, lt = pisada(q+.5, .36, .56, .27, 50, .28); s = cos(t)   # s=1: pie derecho adelante
        k = dict(rx=.075, ry=ry, rz=rz, rt=rt, ryaw=6, lx=-.075, ly=ly, lz=lz, lt=lt, lyaw=-6, pz=-.085+.050*sin(2*t-.9), pyaw=-15*s, tyaw=16*s+6, tpit=24+2*sin(2*t), prol=4*sin(t), trol=-3*sin(t), hpit=4, laz=-62-34*s, lrad=.36+.03*s, lh=1.08-.15*s)
        if arma == 'tijeras': k.update(gaz=108+12*s, grad=.46, gh=.95+.04*sin(2*t-.6), waz=160+9*s, wel=-4+7*sin(2*t-1), wrol=0)
        elif arma == 'capilla': k.update(G_C, **{x: k[x] for x in ('rx', 'ry', 'rz', 'rt', 'ryaw', 'lx', 'ly', 'lz', 'lt', 'lyaw', 'pz', 'pyaw', 'laz', 'lrad', 'lh')}); k.update(tyaw=10*s+8, tpit=22, gh=1.20+.035*sin(2*t-1.3), wel=33+6*sin(2*t-1.3))
        return k
    return f
def apuntar(dx, dy):
    """Caminar apuntando: el pecho mira adelante y los pies van hacia (dx, dy)."""
    def f(t):
        q = t/(2*pi); a, rz, rt = pisada(q, .30, .33, .11, 26, .5); b, lz, lt = pisada(q+.5, .30, .33, .11, 26, .5); r = .85 if dx else 1
        return dict(G_R, rx=.13+dx*a*r, ry=-.08+dy*a, rz=rz, rt=max(0, rt), lx=-.13+dx*b*r, ly=.06+dy*b, lz=lz, lt=max(0, lt), pz=-.10+.014*sin(2*t-.9), gh=1.10+.008*sin(2*t-1.5), prol=2*dx, tpit=6+3*dy)
    return f

# ---------- golpes ----------
T = {}
T['Quieto_T'] = Funcion(64, respira({**G_T}))
T['Quieto_M'] = Funcion(64, respira({**G_C}), arma='capilla')
T['Correr_T'] = Funcion(18, correr('tijeras'), vel=5.5)
T['Correr_M'] = Funcion(18, correr('capilla'), vel=5.5, arma='capilla')
T['Esquivar'] = Clip([(0, 'io', fin(G_T)), (3, 'out', dict(pz=-.24, py=.05, tpit=34, tyaw=30, gaz=80, waz=140, wel=-10, giro=40, grad=.34, laz=-70, lrad=.28, ry=-.34, rt=45, ly=.30, lx=-.10)),
    (10, 'lin', dict(giro=330, pz=-.20, tpit=26, ly=-.10, lt=25, ry=.25, rt=0)), (16, 'out', fin(G_T, giro=360))])
T['Herido'] = Clip([(0, 'io', fin(G_T)), (3, 'out', dict(tpit=-20, tyaw=-18, py=-.12, hpit=-22, pz=-.14, gaz=70, gh=1.15, grad=.46, wel=35, laz=-75, lrad=.46, lh=1.2, ry=-.36, rt=0)), (9, 'io', dict(tpit=14, py=-.10, hpit=12, gh=.95)), (18, 'io', fin(G_T))])
T['Morir'] = Clip([(0, 'io', fin(G_T)), (5, 'out', dict(tpit=-18, hpit=-20, py=-.08, gaz=75, grad=.44, laz=-80, lrad=.44)), (18, 'io', dict(tpit=20, hpit=30, pz=-.44, py=.0, gh=.62, lh=.6, ry=-.34, rt=70, ly=-.22, lt=70, gaz=55, wel=-20, grad=.40)),
    (32, 'choque', dict(ppit=66, tpit=88, hpit=80, pz=-.74, py=.12, gh=.12, grad=.52, lh=.12, lrad=.45, wel=0, ry=-.52, ly=-.46, waz=20)), (45, 'out', dict(tpit=90))])

# Pisadas amplias
ANCHO_I = dict(lx=-.14, ly=.52, lz=0, lyaw=-4, lt=0, rx=.14, ry=-.42, rz=0, ryaw=35, rt=42)
ANCHO_D = dict(rx=.14, ry=.50, rz=0, ryaw=6, rt=0, lx=-.15, ly=-.40, lz=0, lyaw=-30, lt=42)
JUNTOS = dict(lx=-.13, ly=.14, lz=0, lyaw=-10, lt=0, rx=.14, ry=-.16, rz=0, ryaw=30, rt=20)
AIRE = dict(rx=.10, ry=-.26, rz=.50, rt=60, ryaw=10, lx=-.10, ly=.20, lz=.62, lt=25, lyaw=-5)

T['Tijera1'] = Clip([(0, 'io', fin(G_T)),
    (4, 'io', dict(JUNTOS, pz=-.18, px=.06, py=-.10, pyaw=36, tyaw=72, trol=12, tpit=-4, hyaw=12, gaz=98, grad=.48, gh=1.46, waz=152, wel=46, wrol=90, laz=8, lrad=.46, lh=1.16)),
    (8, 'in', dict(ANCHO_I, pz=-.22, px=0, py=.18, pyaw=-8, tyaw=-16, trol=-6, tpit=18, hyaw=0, gaz=-6, grad=.56, gh=1.04, waz=-24, wel=-8, laz=-70, lh=1.10)),
    (12, 'io', dict(pyaw=-34, tyaw=-74, trol=-14, tpit=18, gaz=-64, grad=.47, gh=.90, waz=-160, wel=-8, laz=-112, lrad=.46, lh=1.20, hyaw=-8)),
    (16, 'io', dict(tyaw=-80, waz=-182, wel=10, gaz=-70, gh=.94, pz=-.20)), (21, 'io', dict(tyaw=-70, waz=-172, wel=4)), (33, 'io', fin(G_T, waz=8))])
T['Tijera2'] = Clip([(0, 'io', {}),
    (3, 'io', dict(JUNTOS, tyaw=-78, pyaw=-34, trol=-12, pz=-.27, py=.06, gaz=-70, grad=.44, gh=1.10, waz=-176, wel=26, laz=-100)),
    (7, 'in', dict(ANCHO_D, pz=-.19, py=.20, tyaw=8, pyaw=6, trol=5, tpit=12, gaz=8, grad=.57, gh=1.12, waz=-10, wel=4, laz=-45, lh=1.05, hyaw=0)),
    (11, 'io', dict(tyaw=74, pyaw=34, trol=15, tpit=4, gaz=92, grad=.50, gh=1.46, waz=146, wel=26, laz=-12, lrad=.46, lh=1.18, hyaw=8)),
    (15, 'io', dict(tyaw=82, waz=172, wel=46, gaz=100, gh=1.52)), (20, 'io', dict(tyaw=70, waz=160, wel=38)), (32, 'io', fin(G_T))], desde=(T['Tijera1'], 12))
T['Tijera3'] = Clip([(0, 'io', {}),
    (6, 'io', dict(JUNTOS, pz=-.30, px=.04, py=-.14, tyaw=40, pyaw=26, trol=6, tpit=24, gaz=44, grad=.24, gh=1.10, waz=6, wel=2, wrol=0, dos=.3, ldist=-.06, llado=-.13, laz=-30, lrad=.42, abre=42, hyaw=0)),
    (10, 'in', dict(ANCHO_I, dos=1, ly=.66, ry=-.54, py=.32, px=0, pz=-.33, tyaw=-8, pyaw=-8, trol=0, tpit=34, gaz=4, grad=.58, gh=1.06, waz=0, wel=-3, abre=44)),
    (12, 'choque', dict(abre=0, py=.36, tpit=36)), (15, 'io', dict(grad=.54, tpit=33, gh=1.08)), (20, 'io', dict(grad=.52, pz=-.30)), (33, 'io', fin(G_T))], desde=(T['Tijera2'], 11))
T['Tijera4'] = Clip([(0, 'io', {}),
    (4, 'io', dict(JUNTOS, pz=-.36, py=.05, tyaw=-60, pyaw=-26, trol=-8, tpit=22, gaz=-48, grad=.38, gh=1.02, waz=-120, wel=-6, wrol=90, dos=0, laz=-95, lrad=.40, lh=1.05, giro=-30)),
    (9, 'in', dict(AIRE, giro=200, pz=.12, py=0, tyaw=24, pyaw=8, trol=0, tpit=6, gaz=70, grad=.57, gh=1.16, waz=76, wel=0, laz=-80, lrad=.50, lh=1.25)),
    (15, 'lin', dict(giro=560, pz=.10, tyaw=30, waz=88, gh=1.22, wel=4)),
    (20, 'io', dict(ANCHO_D, giro=720, pz=-.33, py=.10, tyaw=66, pyaw=30, trol=12, tpit=16, gaz=94, grad=.52, gh=1.20, waz=140, wel=14, laz=-18, lrad=.46, lh=1.05)),
    (24, 'io', dict(tyaw=78, waz=166, wel=30, pz=-.27, gh=1.34)), (29, 'io', dict(tyaw=68, waz=158)), (42, 'io', fin(G_T, giro=720))], desde=(T['Tijera3'], 15))

M = dict(arma='capilla')
T['Martillo1'] = Clip([(0, 'io', fin(G_C)),
    (8, 'io', con(M_DER, {**JUNTOS, 'px': .08, 'py': -.12, 'pz': -.25, 'waz': 158, 'wel': 20, 'tyaw': 80, 'pyaw': 38, 'trol': 14, 'tpit': 6, 'gaz': 74, 'hyaw': 12})),
    (13, 'in', dict(ANCHO_I, px=0, py=.18, pz=-.24, tyaw=-10, pyaw=-4, trol=-8, tpit=8, gaz=2, grad=.52, gh=1.00, waz=-14, wel=-6, hyaw=0)),
    (18, 'io', con(M_IZQ, ANCHO_I, tyaw=-76, pyaw=-34, trol=-16, tpit=6, pz=-.22, waz=-146, wel=2, gaz=-58)), (23, 'io', dict(tyaw=-80, waz=-152, wel=10, grad=.37)), (28, 'io', dict(tyaw=-70, waz=-146)),
    (35, 'io', con(G_C, waz=-172, wel=74, gaz=-4, gh=1.24, grad=.36, wrol=140, dos=.5, tyaw=-18, pyaw=-6)), (45, 'io', fin(G_C, waz=-192))], **M)
T['Martillo2'] = Clip([(0, 'io', {}),   # el peso del martillo lo sigue arrastrando: vuelta entera
    (4, 'in', dict(JUNTOS, giro=-70, pz=-.28, py=.04, tyaw=-60, trol=-18, waz=-138, wel=2, gaz=-50, grad=.44)),
    (10, 'lin', dict(giro=-215, tyaw=-34, pyaw=-14, trol=-12, waz=-84, wel=-2, gaz=-30, grad=.52, gh=1.02, pz=-.22, lt=20, rt=30)),
    (15, 'in', dict(ANCHO_I, giro=-335, tyaw=-30, py=.16, waz=-70, gaz=-26, wel=0)),
    (20, 'io', con(M_IZQ, ANCHO_I, giro=-360, tyaw=-78, pyaw=-36, trol=-16, tpit=6, pz=-.25, waz=-150, wel=6, gaz=-60)), (25, 'io', dict(tyaw=-81, waz=-155, wel=13, grad=.37)), (30, 'io', dict(tyaw=-70, waz=-148)),
    (37, 'io', con(G_C, giro=-360, waz=-172, wel=74, gaz=-4, gh=1.24, grad=.36, wrol=140, dos=.5, tyaw=-18, pyaw=-6)), (47, 'io', fin(G_C, waz=-192, giro=-360))], desde=(T['Martillo1'], 18), **M)
ALTO = dict(waz=-178, wrol=180)   # martillo en alto, contado para que baje pasando por encima de la cabeza
T['Martillo3'] = Clip([(0, 'io', {}),
    (9, 'io', con(M_ARRIBA, {**ANCHO_I, 'ly': .30}, ALTO, wel=52, pz=.02, py=-.10, tpit=-22, tyaw=-6, pyaw=-4, gh=1.74, gaz=0, rt=50)), (12, 'io', dict(wel=42, tpit=-28, pz=.05, gh=1.78, rt=60)),
    (17, 'choque', con(M_SUELO, {**ANCHO_I, 'ly': .60}, ALTO, wel=206, py=.26, pz=-.33, tpit=46, gh=.70)), (20, 'io', dict(pz=-.42, tpit=54, wel=204, gh=.66)), (25, 'io', dict(pz=-.37, tpit=49, wel=206, gh=.69)), (33, 'io', dict(pz=-.33, tpit=44)), (49, 'io', fin(G_C, waz=-192, wel=36))], desde=(T['Martillo2'], 20), **M)
T['Elevar'] = Clip([(0, 'io', dict(wrol=0, dos=1, ldist=-.24, llado=0)),
    (5, 'io', dict(JUNTOS, pz=-.38, py=-.06, tyaw=-64, pyaw=-30, trol=-10, tpit=36, gaz=-50, grad=.44, gh=.80, waz=-146, wel=-26, wrol=-60, hyaw=0)),
    (11, 'in', dict(ANCHO_I, pz=-.12, py=.20, tyaw=-4, pyaw=0, trol=0, tpit=6, gaz=0, grad=.54, gh=1.16, waz=0, wel=26, wrol=0)),
    (16, 'io', con(M_ARRIBA, {**ANCHO_I, 'ly': .34, 'rt': 55}, wel=128, pz=.05, py=.02, tpit=-26, gh=1.78)), (21, 'io', dict(wel=136, tpit=-22, pz=.02)), (26, 'io', dict(wel=128, tpit=-16, pz=-.04, rt=35)), (40, 'io', fin(arriba(G_C)))], desde=(T['Tijera1'], 12), **M)
T['Molino'] = Clip([(0, 'io', dict(CON2)),   # dos vueltas hacia el mismo lado que venía la tijera
    (4, 'in', dict(JUNTOS, giro=60, pz=-.30, tyaw=60, pyaw=26, trol=16, tpit=8, waz=134, wel=4, gaz=60, grad=.46, gh=1.04, wrol=90)),
    (12, 'lin', dict(giro=330, tyaw=30, pyaw=12, trol=12, waz=78, wel=-4, gaz=30, grad=.53, gh=1.02, pz=-.24, lt=30, rt=20)),
    (24, 'in', dict(giro=672, tyaw=28, waz=70, wel=6, gh=1.12, pz=-.20)),
    (29, 'io', con(M_DER, ANCHO_D, giro=720, tyaw=78, pyaw=36, trol=16, waz=150, wel=14, pz=-.24, gaz=74)), (34, 'io', dict(tyaw=84, waz=166, wel=22)), (39, 'io', dict(tyaw=70, waz=158, wel=20)), (52, 'io', fin(G_C, giro=720))], desde=(T['Tijera2'], 11), **M)
T['Caida'] = Clip([(0, 'io', dict(CON2)),   # salto con vuelta entera y todo el peso al caer
    (6, 'io', dict(JUNTOS, pz=-.42, py=.04, tpit=36, tyaw=44, pyaw=20, trol=8, gaz=48, grad=.42, gh=.86, waz=138, wel=-10, wrol=90, giro=20)),
    (15, 'io', dict(AIRE, rz=.72, lz=.86, pz=.72, py=.10, tpit=-24, tyaw=6, pyaw=0, trol=0, giro=-300, gaz=6, grad=.22, gh=2.46, waz=182, wel=50, wrol=180, hpit=6)), (18, 'io', dict(wel=40, tpit=-30, giro=-360, pz=.70)),
    (21, 'choque', con(M_SUELO, {**ANCHO_I, 'ly': .56}, waz=182, wrol=180, wel=203, giro=-360, pz=-.28, py=.24, tpit=40, gh=.72)), (24, 'io', dict(pz=-.44, tpit=54, gh=.62, wel=200)), (29, 'io', dict(pz=-.38, tpit=48, gh=.67, wel=203)), (38, 'io', dict(pz=-.34, tpit=44)), (54, 'io', fin(G_C, waz=168, giro=-360))], desde=(T['Tijera3'], 15), **M)

def estocada(f, gh, ty, wel, pies): return [(f-2, 'io', dict(grad=.22, tyaw=34, pyaw=14, gh=gh, wel=wel, py=.04)), (f, 'io', dict(pies, grad=.60, tyaw=-ty, pyaw=-ty*.4, wel=wel, py=.24))]
T['Estocadas'] = Clip([(0, 'io', dict(wrol=0, dos=0)),
    (5, 'io', dict(JUNTOS, pz=-.24, py=-.08, tyaw=56, pyaw=26, trol=6, tpit=12, gaz=32, grad=.20, gh=1.20, waz=-2, wel=0, laz=-10, lrad=.48, lh=1.15)),
    (8, 'io', dict(ANCHO_I, grad=.60, gaz=8, tyaw=-34, pyaw=-14, py=.20, tpit=20, trol=-4, laz=-105)),
    *estocada(12, 1.00, 38, -8, ANCHO_I), *estocada(16, 1.34, 46, 8, {**ANCHO_I, 'ly': .66, 'ry': -.54}), (19, 'io', dict(grad=.58, pz=-.30)), (23, 'io', dict(grad=.52)), (35, 'io', fin(G_T))], desde=(T['Martillo1'], 18))
T['Zarpazo'] = Clip([(0, 'io', dict(dos=0)),   # se desliza agachado y corta de abajo hacia arriba
    (5, 'io', dict(ANCHO_D, ry=.40, pz=-.42, py=0, tyaw=-76, pyaw=-34, trol=-10, tpit=34, gaz=-64, grad=.46, gh=.78, waz=-158, wel=-12, wrol=90, laz=-100, lrad=.44, lh=1.0)),
    (9, 'in', dict(ry=.62, ly=-.50, pz=-.36, py=.24, tyaw=6, pyaw=4, trol=6, tpit=20, gaz=6, grad=.57, gh=1.02, waz=-6, wel=6, laz=-40)),
    (14, 'io', dict(pz=-.18, py=.18, tyaw=76, pyaw=34, trol=16, tpit=-4, gaz=90, grad=.50, gh=1.56, waz=146, wel=44, laz=-12, lh=1.1)), (18, 'io', dict(tyaw=84, waz=168, wel=54)), (23, 'io', dict(tyaw=70, waz=158, wel=44)), (36, 'io', fin(G_T))], desde=(T['Martillo2'], 20))

# ---------- disparo ----------
D = dict(arma='regadera')
T['Apuntar'] = Funcion(64, respira(G_R, .6), **D)
for n, dx, dy in (('ApuntarAdelante', 0, 1), ('ApuntarAtras', 0, -1), ('ApuntarDerecha', 1, 0), ('ApuntarIzquierda', -1, 0)): T[n] = Funcion(15, apuntar(dx, dy), vel=2.6*dy, **D)
T['Disparo'] = Clip([(0, 'io', fin(G_R)), (2, 'golpe', dict(grad=.23, wel=13, tpit=0, tyaw=32, gira_rosa=36, gh=1.12)), (9, 'io', fin(G_R, gira_rosa=72))], **D)
T['DisparoFuerte'] = Clip([(0, 'io', fin(G_R)), (10, 'io', dict(grad=.25, tyaw=36, tpit=10, pz=-.15, gh=1.05, wel=-3, gira_rosa=260)), (12, 'golpe', dict(grad=.40, tyaw=20, gira_rosa=330, wel=0)), (15, 'golpe', dict(grad=.22, tyaw=42, tpit=-14, wel=30, py=-.10, gh=1.20, gira_rosa=400)), (28, 'io', fin(G_R, gira_rosa=432))], **D)

# ---------- remate ----------
ACECHO = dict(PASO_I, py=.04, pz=-.17, pyaw=8, tyaw=18, tpit=14, gaz=28, grad=.40, gh=1.10, waz=-4, wel=4, wrol=0, dos=1, ldist=-.06, llado=-.13, abre=10)
T['RemateEspera'] = Funcion(26, respira(ACECHO, 1.6))
T['RemateTijera'] = Clip([(0, 'io', fin(ACECHO, abre=10)), (4, 'io', dict(tyaw=48, gaz=80, gh=1.38, waz=125, wel=40, wrol=90, dos=0, abre=0, laz=-20, lrad=.42, lh=1.1)), (7, 'golpe', con(IZQ, py=.08)), (9, 'io', dict(waz=-136)), (12, 'golpe', con(DER, **PASO_I)), (17, 'io', dict(PIES, py=-.05, pz=-.18, tyaw=16, tpit=4, gaz=14, grad=.25, gh=1.12, waz=0, wel=2, wrol=0, dos=1, abre=36)),
    (20, 'golpe', con(FRENTE, abre=36, gh=1.2)), (22, 'in', dict(abre=0, tpit=24)), (28, 'out', dict(abre=0)), (38, 'io', fin(ACECHO, abre=10))])
T['RemateMartillo'] = Clip([(0, 'io', con(fin(M_DER), **PASO_I)), (8, 'io', dict(PIES, py=-.05, pz=-.22, waz=156, wel=4, tyaw=66, tpit=14)), (13, 'in', dict(PASO_I, py=.10, pz=-.13, tyaw=-10, pyaw=-4, gaz=4, grad=.48, gh=1.08, waz=-8, wel=6)), (20, 'golpe', dict(giro=-200, tyaw=-20, gaz=-10, waz=-50, wel=10, rt=30, lt=30)),
    (27, 'out', con(M_IZQ, giro=-360)), (38, 'io', con(M_IZQ, tyaw=-40, waz=-110))], **M)
T['RemateDisparo'] = Clip([(0, 'io', fin(G_R)), (8, 'io', {**G_R, **PASO_I, 'py': .12, 'pz': -.18, 'tyaw': 14, 'tpit': 16, 'grad': .42, 'gaz': 18, 'gh': 1.14, 'ldist': .18}), (14, 'io', dict(grad=.41, gira_rosa=140)), (24, 'in', dict(grad=.37, gira_rosa=900, pz=-.21, tpit=18)), (26, 'golpe', dict(grad=.44, gira_rosa=960)), (30, 'golpe', dict(PIES, ry=-.38, grad=.24, gaz=40, wel=48, gh=1.30, tyaw=44, tpit=-20, py=-.16, hpit=-8, gira_rosa=1040, pz=-.14)),
    (42, 'io', dict(wel=66, tpit=-6, gh=1.26, tyaw=34)), (60, 'io', fin(G_R, gira_rosa=1080))], **D)

# ---------- la estatua ----------
E = {}
S0 = dict(rx=.10, ry=0, lx=-.10, ly=0, ryaw=5, rt=0, lt=0, pz=-.03, tpit=6)
def arr(t): s = sin(t); return dict(S0, pz=-.03+.012*sin(2*t), prol=4*s, trol=-3*s, tyaw=7*s, tpit=13+2*sin(2*t), gaz=24+4*s, grad=.46, gh=1.18+.03*s, laz=-24+4*s, lrad=.46, lh=1.18-.03*s, hpit=4, hyaw=-4*s, ry=.13*s, ly=-.13*s, rz=max(0, .04*cos(t)), lz=max(0, -.04*cos(t)))
N = dict(arma=None)
CAIDOS = dict(S0, gaz=62, grad=.34, gh=.88, laz=-62, lrad=.34, lh=.88)
E['Quieto'] = Funcion(70, lambda t: dict(CAIDOS, pz=-.03+.008*sin(t), tpit=7+2*sin(t), hyaw=5*sin(t), hpit=8), **N)
E['Andar'] = Funcion(34, arr, vel=2, **N)
E['Atacar'] = Clip([(0, 'io', fin(CAIDOS)), (14, 'io', dict(tpit=-16, py=-.08, gaz=20, grad=.22, gh=1.84, laz=-20, lrad=.22, lh=1.84, hpit=-6, ry=-.12, ly=.10, pz=-.02)), (21, 'out', dict(tpit=-22, gh=1.90, lh=1.90)), (25, 'choque', dict(tpit=42, py=.16, pz=-.16, gaz=12, grad=.56, gh=.80, laz=-12, lrad=.56, lh=.80, hpit=20, ly=.32, ry=-.16)), (34, 'out', dict(tpit=38, gh=.76, lh=.76)), (50, 'io', fin(CAIDOS))], **N)
def golpeado(l): return Clip([(0, 'io', fin(CAIDOS)), (2, 'golpe', dict(tyaw=-46*l, pyaw=-20*l, trol=-14*l, tpit=-8, hyaw=-60*l, hpit=-12, py=-.10, px=-.05*l, gaz=70, grad=.50, gh=1.18, laz=-70, lrad=.50, lh=1.18, ry=-.16)), (9, 'out', dict(tyaw=-30*l, tpit=12, hyaw=-24*l, gh=.95, lh=.95, hpit=10)), (18, 'io', fin(CAIDOS))], **N)
E['GolpeA'] = golpeado(1); E['GolpeB'] = golpeado(-1)
E['Aire'] = Funcion(24, lambda t: dict(S0, pz=.0, ppit=-38+5*sin(t), tpit=-62+6*sin(t+.6), hpit=-80, gaz=60+6*sin(t), grad=.52, gh=1.35, laz=-60-6*cos(t), lrad=.52, lh=1.35, ry=.30, ly=.22, rz=.12, lz=.20, rt=0, lt=0), **N)
TIRADO = dict(S0, ppit=-84, tpit=-88, hpit=-86, pz=-.72, py=-.20, gaz=88, grad=.50, gh=.20, laz=-88, lrad=.50, lh=.20, ry=.56, ly=.60, rz=.02, lz=.02, rx=.10, lx=-.10)
E['Tirado'] = Clip([(0, 'io', con(TIRADO, pz=-.60, tpit=-70)), (4, 'choque', TIRADO), (8, 'out', dict(pz=-.66, gh=.30, lh=.30)), (12, 'in', dict(pz=-.72, gh=.20, lh=.20)), (24, 'io', {}), (38, 'io', dict(ppit=-20, tpit=24, hpit=30, pz=-.42, py=-.12, gaz=60, grad=.40, gh=.55, laz=-60, lrad=.40, lh=.55, ry=.16, ly=.22)), (54, 'io', fin(CAIDOS, rz=0, lz=0))], **N)
GROGUI = dict(S0, pz=-.36, ppit=8, tpit=26, hpit=34, gaz=40, grad=.34, gh=.62, laz=-52, lrad=.32, lh=.60, ry=-.22, rt=55, ly=.16)
def mareo(t): return dict(GROGUI, trol=7*sin(t), px=.03*sin(t), tyaw=6*cos(t), hyaw=12*sin(t-.8), hpit=32+6*cos(2*t), gaz=40+5*sin(t), laz=-52+5*sin(t))
E['Aturdida'] = Funcion(48, mareo, **N)
AT = mareo(0)
E['RemateTijera'] = Clip([(0, 'io', fin(AT)), (6, 'io', {}), (8, 'golpe', dict(tyaw=-40, hyaw=-50, tpit=4, hpit=0, gaz=75, grad=.5, gh=1.05)), (11, 'io', dict(tyaw=-30)), (13, 'golpe', dict(tyaw=42, hyaw=55, tpit=0, laz=-75, lrad=.5, lh=1.1)), (19, 'io', dict(tyaw=10, hyaw=0, tpit=14, hpit=20)), (22, 'golpe', dict(tyaw=0, tpit=-26, hpit=-38, pz=-.18, py=-.14, gaz=80, laz=-80, gh=1.25, lh=1.25)), (28, 'io', dict(tpit=-18)), (38, 'io', fin(AT))], **N)
E['RemateMartillo'] = Clip([(0, 'io', fin(AT)), (12, 'io', {}), (14, 'golpe', dict(tyaw=-60, hyaw=-80, trol=-20, pz=-.10, tpit=-6, hpit=-10, gaz=85, grad=.55, gh=1.25, laz=-85, lrad=.55, lh=1.25, giro=-40, rt=0, ry=-.05)), (28, 'out', dict(giro=-360, tyaw=-20, hyaw=-20, pz=-.16)), (38, 'io', fin(AT, giro=-360))], **N)
E['RemateDisparo'] = Clip([(0, 'io', fin(AT)), (8, 'io', dict(tpit=4, hpit=-10, pz=-.24)), (14, 'io', dict(tpit=-6, hpit=-24, pz=-.10, rt=20, gaz=70, laz=-70, gh=.95, lh=.95)), *[(16+2*i, 'lin', dict(tyaw=5*(-1)**i, trol=4*(-1)**i, gh=.95+.03*i, lh=.95+.03*i)) for i in range(5)], (26, 'lin', dict(tyaw=0, trol=0)),
    (29, 'golpe', dict(ppit=-30, tpit=-60, hpit=-80, pz=.15, py=-.35, gaz=60, grad=.55, gh=1.55, laz=-60, lrad=.55, lh=1.55, rz=.35, lz=.42, ry=.20, ly=.25)), (40, 'out', dict(ppit=-50, tpit=-80, pz=.25, py=-.6, rz=.5, lz=.6))], **N)
E['Morir'] = Clip([(0, 'io', fin(CAIDOS)), (4, 'golpe', dict(tpit=-24, hpit=-34, gaz=80, grad=.5, gh=1.3, laz=-80, lrad=.5, lh=1.3, py=-.08)), (14, 'io', dict(tpit=20, hpit=36, pz=-.40, gh=.60, lh=.60, ry=-.24, rt=60, ly=-.16, lt=60, gaz=50, laz=-50, grad=.36, lrad=.36)), (26, 'choque', dict(ppit=62, tpit=84, hpit=80, pz=-.72, py=.10, gh=.12, lh=.12, grad=.50, lrad=.50, ry=-.5, ly=-.45)), (34, 'out', dict(tpit=86))], **N)
CLIPS = {'Sujeto': T, 'Estatua': E}
