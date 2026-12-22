"""La Regadera (a distancia). Una regadera esmaltada del invernadero que termina en la rosa azul y dispara pétalos.
Medidas en milímetros. Apunta hacia -y y el puño queda en el origen."""
from formas import *

def q(x, a, z): return V(x, -a, z)     # a: distancia hacia delante
DEL = base((0, -1, 0)); PUNO = q(0, -172, 8); FLOR = q(0, 372, 66)

def cuerpo():
    p = Pieza()
    p.torno([(5, -88), (84, -88), (88, -80), (70, 62), (64, 72), (30, 90), (5, 94)], 'Azul', 28)
    for r, z in ((87, -76), (71, 60)): p.torno([(r - 6, z - 9), (r + 5, z - 7), (r + 5, z + 7), (r - 6, z + 9)], 'Hueso', 28, cerrado=True)
    p.torno([(4, 88), (12, 92), (9, 100), (16, 110), (12, 120), (1, 124)], 'Oro', 12)
    # pico y su rosa
    P = curva([q(0, a, z) for a, z in ((56, -44), (130, -26), (205, 34), (285, 62), (366, 66))], 18); p.tallo(P, lambda x: 32 - 15*x, 'Azul', 14); T, _, _ = marcos(P)
    for i in (5, 11): p.torno([(16, -7), (36.5 - i*.88, -6), (36.5 - i*.88, 6), (16, 7)], 'Hueso', 14, base(T[i]), P[i])
    p.torno([(8, -26), (22, -22), (34, -6), (40, 6), (20, 14), (5, 16)], 'Hoja', 14, DEL, FLOR)
    for i in range(5): a = 2*pi*i/5 + .3; d = V(cos(a), sin(a), 0); p.hoja(FLOR + DEL @ (d*26 - V(0, 0, 6)), DEL @ (d + V(0, 0, -.2)), DEL @ (V(0, 0, 1) + d*.2), 74, 40, 'Hoja', -.15)
    # asa trasera (el agarre) y asa de arriba
    p.tallo(curva([q(0, a, z) for a, z in ((-58, 56), (-120, 78), (-166, 56), (-176, 6), (-150, -42), (-76, -58))], 22), lambda x: 13 + 3*sin(x*pi), 'Hueso', 10)
    p.tallo(curva([q(0, a, z) for a, z in ((62, 60), (66, 118), (20, 152), (-40, 146), (-76, 100), (-64, 60))], 20), 9, 'Hueso', 8)
    # mirilla con el agua que queda
    for s in (-1, 1): X = base((s, 0, .12)); p.torno([(26, -10), (37, -8), (39, 2), (33, 9), (26, 5)], 'Oro', 20, X, (s*80, 0, -8), cerrado=True); p.torno([(1, -10), (28, -10), (28, 0), (16, 7), (1, 9)], 'Agua', 20, X, (s*80, 0, -8))
    return p

def flor():
    p = Pieza().poner(rosa('Azul', 'Azul claro', 9, 7), DEL, FLOR, 112); return p.bola(FLOR + DEL @ V(0, 0, 62), (15, 15, 24), 'Agua', 10, DEL)

def partes():
    r = {'Regadera': (cuerpo(), PUNO, None), 'Regadera_Rosa': (flor(), FLOR, 'Regadera')}
    for n, (p, o, pa) in list(r.items()): p.v = [(v - PUNO) / 1000 for v in p.v]; r[n] = (p, (o - PUNO) / 1000, pa)
    return r
