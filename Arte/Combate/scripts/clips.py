"""Todos los movimientos. Los tiempos van en cuadros (30 por segundo).
Los golpes comparten poses: cada uno termina donde empieza el siguiente, sin importar en qué orden se combinen.

  IZQ     arma a la izquierda, abajo      (termina Tijera1)       -> de ahí sube el martillo (Elevar)
  DER     arma a la derecha, arriba       (termina Tijera2)       -> de ahí gira el martillo (Molino)
  FRENTE  tijeras clavadas adelante       (termina Tijera3)       -> de ahí el salto con el martillo (Caida)
  M_IZQ, M_DER, M_ARRIBA                  lo mismo con el martillo"""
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
def con(p, **k): return {**p, **k}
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
        k = dict(rx=.075, ry=ry, rz=rz, rt=rt, ryaw=6, lx=-.075, ly=ly, lz=lz, lt=lt, lyaw=-6, pz=-.075+.035*sin(2*t-.9), pyaw=-9*s, tyaw=9*s+6, tpit=17, prol=2.5*sin(t), hpit=2, laz=-58-22*s, lrad=.34+.02*s, lh=1.06-.09*s)
        if arma == 'tijeras': k.update(gaz=104+8*s, grad=.44, gh=.95+.03*sin(2*t), waz=158+5*s, wel=-6+4*sin(2*t), wrol=0)
        elif arma == 'capilla': k.update(G_C, **{x: k[x] for x in ('rx', 'ry', 'rz', 'rt', 'ryaw', 'lx', 'ly', 'lz', 'lt', 'lyaw', 'pz', 'pyaw', 'laz', 'lrad', 'lh')}); k.update(tyaw=6*s+8, tpit=15, gh=1.20+.018*sin(2*t-1.3), wel=33+3*sin(2*t-1.3))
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

T['Tijera1'] = Clip([(0, 'io', fin(G_T)), (5, 'io', dict(tyaw=50, pyaw=24, tpit=2, gaz=84, grad=.42, gh=1.40, waz=128, wel=48, wrol=90, laz=-15, lrad=.42, lh=1.12, px=.03, py=-.04)),
    (9, 'golpe', dict(PASO_I, py=.10, pz=-.13, tyaw=-30, pyaw=-14, tpit=14, gaz=-22, grad=.50, gh=1.00, waz=-62, wel=-14, laz=-80, lh=1.0)), (13, 'out', con(IZQ, tyaw=-48, waz=-128, px=0)), (20, 'io', IZQ), (30, 'io', fin(G_T))])
T['Tijera2'] = Clip([(0, 'io', fin(IZQ)), (4, 'io', dict(tyaw=-54, waz=-142, gh=.88, pz=-.15)), (8, 'golpe', dict(PASO_D, tyaw=30, pyaw=12, tpit=8, gaz=52, grad=.52, gh=1.18, waz=58, wel=6, laz=-40)), (12, 'out', con(DER, tyaw=52, waz=136)), (19, 'io', DER), (29, 'io', fin(G_T))])
T['Tijera3'] = Clip([(0, 'io', fin(DER)), (6, 'io', dict(PIES, py=-.04, pz=-.14, tyaw=16, pyaw=8, tpit=2, gaz=14, grad=.26, gh=1.14, waz=0, wel=0, wrol=0, dos=1, ldist=-.06, llado=-.13, abre=34)),
    (10, 'golpe', con(FRENTE, abre=36)), (12, 'in', dict(abre=0, tpit=22)), (15, 'out', dict(abre=0, grad=.50)), (22, 'io', FRENTE), (32, 'io', fin(G_T))])
T['Tijera4'] = Clip([(0, 'io', fin(FRENTE)), (5, 'io', dict(PIES, py=0, pz=-.20, tyaw=-52, pyaw=-22, tpit=14, gaz=-40, grad=.36, gh=1.02, waz=-140, wel=-4, wrol=90, dos=0, laz=-80, lrad=.40, giro=-25)),
    (9, 'in', dict(giro=95, tyaw=20, pyaw=8, gaz=66, grad=.52, waz=72, wel=0, gh=1.10, pz=-.16, rt=40, lt=20)), (15, 'golpe', dict(giro=345, tyaw=34, waz=96, gh=1.22, wel=8, pz=-.12)), (20, 'out', dict(PASO_D, giro=360, tyaw=48, gaz=86, waz=128, wel=26, gh=1.36, rt=0, lt=30, laz=-30)), (27, 'io', dict(waz=124)), (38, 'io', fin(G_T, giro=360))])
def estocada(f, gh, ty, wel): return [(f-2, 'io', dict(grad=.24, tyaw=ty*-.6+10, gh=gh, wel=wel)), (f, 'golpe', dict(grad=.54, tyaw=-ty, wel=wel))]
T['Estocadas'] = Clip([(0, 'io', fin(IZQ, wrol=0)), (5, 'io', dict(PIES, pz=-.16, py=0, tyaw=36, pyaw=16, tpit=8, gaz=26, grad=.22, gh=1.18, waz=2, wel=0, laz=-30, lrad=.42, lh=1.1)), (8, 'golpe', dict(PASO_I, grad=.54, gaz=10, tyaw=-26, pyaw=-8, py=.10, tpit=14, laz=-90)),
    *estocada(12, 1.02, 26, -6), *estocada(16, 1.32, 30, 6), (20, 'out', dict(grad=.52)), (23, 'io', {}), (34, 'io', fin(G_T))])
T['Zarpazo'] = Clip([(0, 'io', fin(DER)), (6, 'io', dict(PIES, pz=-.27, py=-.06, tyaw=62, pyaw=30, tpit=24, gaz=100, grad=.44, gh=.98, waz=172, wel=-8, wrol=90, laz=-10, lrad=.42, lh=.95, abre=0)),
    (10, 'golpe', dict(PASO_I, ly=.50, ry=-.40, py=.18, pz=-.26, tyaw=-34, pyaw=-16, tpit=24, gaz=-10, grad=.52, gh=.98, waz=-40, wel=4, laz=-85)), (14, 'out', con(IZQ, pz=-.22, ly=.50, ry=-.40, py=.18, tyaw=-52, waz=-135, wel=8, gh=1.0)), (23, 'io', IZQ), (34, 'io', fin(G_T))])

M = dict(arma='capilla')
T['Martillo1'] = Clip([(0, 'io', fin(G_C)), (8, 'io', con(M_DER, **{**PIES, 'px': .05, 'py': -.06, 'waz': 146, 'wel': 18, 'tyaw': 64})), (13, 'in', dict(PASO_I, px=0, py=.10, pz=-.14, tyaw=-14, pyaw=-6, tpit=12, gaz=4, grad=.48, gh=.98, waz=-12, wel=-6)),
    (18, 'golpe', con(M_IZQ, tyaw=-62, waz=-136)), (26, 'io', M_IZQ), (33, 'io', con(G_C, waz=-165, wel=74, gaz=-4, gh=1.24, grad=.36, wrol=140, dos=.5, tyaw=-18, pyaw=-6)), (42, 'io', fin(G_C, waz=-192))], **M)
T['Martillo2'] = Clip([(0, 'io', fin(M_IZQ)), (5, 'io', dict(PIES, tyaw=-64, waz=-146, pz=-.18, py=0, giro=-12)), (10, 'in', dict(giro=120, tyaw=0, pyaw=0, gaz=0, grad=.46, waz=-10, wel=-2, rt=35, lt=20)), (16, 'golpe', dict(giro=350, tyaw=34, pyaw=14, gaz=36, waz=72, wel=4, pz=-.13, rt=10, lt=30)),
    (21, 'out', con(M_DER, giro=360, waz=138)), (29, 'io', dict(waz=130)), (42, 'io', fin(G_C, giro=360))], **M)
T['Martillo3'] = Clip([(0, 'io', fin(arriba(M_DER))), (9, 'io', con(M_ARRIBA, **PIES)), (12, 'out', dict(wel=134, tpit=-17, gh=1.70)), (17, 'choque', M_SUELO), (20, 'out', dict(wel=-22, gh=.80)), (23, 'in', dict(wel=-26, gh=.76)), (33, 'io', dict(tpit=33)), (49, 'io', fin(arriba(G_C)))], **M)
T['Elevar'] = Clip([(0, 'io', con(fin(M_IZQ), gh=.90, wel=-16)), (6, 'io', dict(PIES, pz=-.27, py=-.03, tyaw=-56, pyaw=-26, tpit=26, gaz=-46, gh=.84, waz=-140, wel=-24, wrol=-60)), (11, 'in', dict(PASO_I, pz=-.12, py=.10, tyaw=-4, pyaw=0, tpit=8, gaz=0, grad=.50, gh=1.06, waz=0, wel=8, wrol=0)),
    (16, 'golpe', con(M_ARRIBA, wel=124)), (24, 'io', M_ARRIBA), (38, 'io', fin(arriba(G_C)))], **M)
T['Molino'] = Clip([(0, 'io', fin(M_DER)), (6, 'io', dict(PIES, py=0, pz=-.20, tyaw=66, waz=150, wel=8, giro=14)), (10, 'in', dict(giro=-100, tyaw=14, pyaw=6, gaz=22, grad=.48, waz=42, wel=-4, gh=1.0, rt=20, lt=35)), (22, 'lin', dict(giro=-520, tyaw=-4, gaz=6, waz=8, wel=0, gh=1.04)),
    (30, 'out', con(M_IZQ, giro=-720, waz=-122)), (35, 'io', {}), (42, 'io', con(G_C, waz=-165, wel=74, gaz=-4, gh=1.24, grad=.36, wrol=140, dos=.5, tyaw=-18, pyaw=-6)), (52, 'io', fin(G_C, waz=-192, giro=-720))], **M)
AIRE = dict(rx=.10, ry=-.22, rz=.62, rt=50, ryaw=10, lx=-.10, ly=.16, lz=.72, lt=20, lyaw=-5)
T['Caida'] = Clip([(0, 'io', con(fin(arriba(M_DER)), **PASO_I)), (6, 'io', dict(PIES, pz=-.32, py=0, tpit=30, tyaw=36, gaz=50, gh=.86, waz=-30, wel=194)), (15, 'golpe', dict(AIRE, pz=.58, py=.10, tpit=-20, tyaw=6, pyaw=0, gaz=10, grad=.22, gh=2.30, waz=4, wel=136, wrol=0, hpit=6)), (17, 'out', dict(wel=144)),
    (21, 'choque', con(M_SUELO, pz=-.26, tpit=38, gh=.73, wel=-22)), (24, 'out', dict(pz=-.35, tpit=46, gh=.67, wel=-20)), (29, 'io', dict(pz=-.31, tpit=42, gh=.70, wel=-22)), (39, 'io', dict(pz=-.29, tpit=40)), (54, 'io', fin(arriba(G_C)))], **M)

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
