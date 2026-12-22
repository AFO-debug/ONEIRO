"""Ala azul: el jardín de estatuas (miedo, Parpadeo) y el invernadero con viento (tristeza, Caída lenta)."""
from piezas import *
from zona_plaza import RUTAS, mano, niebla_baja
AZ = ('azul', 'azul', 'lila')

def bloque_seto(g, x0, y0, x1, y1, h=2.6, flores=AZ, d=.55):
    """Seto recortado, con cornisa irregular y rosas."""
    cx, cy, sx, sy = (x0+x1)/2, (y0+y1)/2, abs(x1-x0), abs(y1-y0); g.caja((cx, cy, h/2), (sx, sy, h), 'Seto', sin_base=True); g.caja((cx, cy, .14), (sx+.16, sy+.16, .28), 'Piedra azul')
    L = max(sx, sy); n = max(1, int(L / .8))
    for i in range(n):
        t = (i+.5)/n - .5; p = (cx + (t*sx if sx >= sy else 0), cy + (t*sy if sy > sx else 0), h - .12); g.torno([(.5, 0), (.52, .22), (.28, .46), (0, .5)], 6, 'Seto', TRS(p, (0, 0, R(0, 60)), (R(.9, 1.2), R(.8, 1.1), R(.8, 1.3))), tapa=False)
    for _ in range(int((sx*sy + (sx+sy)*h) * d)):
        l = rnd.randrange(3); c = rosa(rnd.choice(flores), prob(.35) * 1); s = R(.28, .5)
        if l == 0: g.poner(c, TRS((R(x0, x1), R(y0, y1), h + .2), (R(-20, 20), R(-20, 20), 0), s))
        elif l == 1: k = rnd.choice((-1, 1)); g.poner(c, mirar((R(x0, x1), cy + k*sy/2, R(.5, h-.2)), (0, k, .4)) @ TRS(s=s))
        else: k = rnd.choice((-1, 1)); g.poner(c, mirar((cx + k*sx/2, R(y0, y1), R(.5, h-.2)), (k, 0, .4)) @ TRS(s=s))

def topiario(g, p, h=3.2, tipo=0):
    """Setos recortados con formas que casi son caras o manos."""
    p = Vector(p); g.poner(pedestal(.75, .5, 'Piedra azul'), TRS(p)); q = p + Vector((0, 0, .5))
    if tipo == 0:
        for k, r in enumerate((.85, .62, .4)): z = h * (k + .5) / 3.2; g.torno([(0,-r),(r*.75,-r*.7),(r,0),(r*.75,r*.7),(0,r)], 8, 'Seto', TRS(q + Vector((0,0,z+.3))), tapa=False)
        g.tubo([q, q + Vector((0,0,h))], .08, 5, 'Corteza')
    elif tipo == 1: g.tubo([q + Vector((.75*sin(i*.75)*(1-i/14), .75*cos(i*.75)*(1-i/14), i*h/13)) for i in range(14)], [.42*(1-i/18) for i in range(14)], 6, 'Seto')
    else:
        g.torno([(.3,0),(.8,h*.3),(.95,h*.6),(.7,h*.85),(0,h)], 9, 'Seto', TRS(q), tapa=False)
        for x in (-.32, .32): g.torno([(.17,0),(.0,.02)], 7, 'Vacio', mirar(q + Vector((x, -.86, h*.62)), (x*.4, -1, .15)))
    for _ in range(5): a = R(0, 6.28); g.poner(rosa('azul', 1), mirar(q + Vector((cos(a)*.75, sin(a)*.75, R(.6, h*.8))), (cos(a), sin(a), .5)) @ TRS(s=R(.28, .42)))

def reja(g, a, b, h=3, puntas=True, paso=.24):
    """Reja de hierro: solo se cruza con Parpadeo."""
    a, b = Vector(a), Vector(b); d = b - a; n = int(d.length / paso); ang = math.degrees(math.atan2(d.y, d.x))
    for z in (.25, h*.55, h-.3): g.caja((a+b)/2 + Vector((0, 0, z)), (d.length, .07, .07), 'Hierro', (0, 0, ang))
    for i in range(n+1): p = a + d*i/n; g.tubo([p, p + Vector((0, 0, h))], .024, 4, 'Hierro', puntas=False); puntas and g.cono(4, .055, .26, 'Dorado', TRS(p + Vector((0, 0, h))))
    m = (a+b)/2 + Vector((0, 0, h*.72)); T = TRS(m, (90, 0, ang)); g.tubo([(.42*cos(2*pi*i/14), .42*sin(2*pi*i/14), 0) for i in range(15)], .04, 4, 'Dorado', T, puntas=False); g.tubo([(0,-.72,0),(0,.62,0)], .035, 4, 'Dorado', T); g.tubo([(-.6,0,0),(.6,0,0)], .035, 4, 'Dorado', T)

def jardin(z):
    k = z.sub('2a Jardín de estatuas'); m = 'Piedra azul'
    # primera isla: x de -42 a -27.6
    g = Malla(); isla(g, rect(-42, -21, -27.4, 6, 7, .3), 17, 'Hierba', picos=4); tubos(g, (-35, -8, -6), 5, 13, dis=5)
    g.cara([(-42, -9.6, .025), (-28, -9.6, .025), (-28, -6.4, .025), (-42, -6.4, .025)], 'Losas'); g.torno([(5.6, .03), (0, .03)], 16, 'Losas', TRS((-35, -8, 0)), tapa=False); k.obj('Isla del santuario', g)
    g = Malla(); g.torno([(2.5,0),(2.5,.25),(2.0,.25),(2.0,.5),(1.5,.5),(1.5,.75)], 12, m, TRS((-35, -8, 0))); g.poner(pedestal(.6, 1.0), TRS((-35, -8, .75)))
    for i in range(8): a = 2*pi*(i+.5)/8; columna(g, (-35 + 4.7*cos(a), -8 + 4.7*sin(a), 0), 4.6, .28, m, rota=i in (2, 5))
    for i in range(8):
        if i in (1, 2, 4, 5): continue
        a, b = 2*pi*(i+.5)/8, 2*pi*(i+1.5)/8; p, q = Vector((-35+4.7*cos(a), -8+4.7*sin(a), 4.78)), Vector((-35+4.7*cos(b), -8+4.7*sin(b), 4.78)); g.caja((p+q)/2, ((q-p).length+.5, .6, .36), 'Piedra clara', (0, 0, math.degrees(math.atan2((q-p).y, (q-p).x))))
    k.obj('Santuario del miedo', g)
    for i in range(8):   # se tapan la cara, todas hacia el centro
        a = 2*pi*i/8
        if i in (0, 4): continue
        p = (-35 + 6.6*cos(a), -8 + 6.6*sin(a), 0); g = Malla(); g.poner(pedestal(.85, .4, m)); g.poner(estatua('tapada'), TRS((0, 0, .4))); k.obj(f'Estatua que se tapa la cara {i}', g, TRS(p, (0, 0, math.degrees(a) - 90 + 0)))
    g = Malla(); bloque_seto(g, -41.6, 4.4, -28, 5.6, 3.2); bloque_seto(g, -41.6, -20.6, -28, -19.4, 3.2); bloque_seto(g, -28.9, -19.2, -27.8, -11.4, 3.2); bloque_seto(g, -28.9, -4.6, -27.8, 4.2, 3.2); bloque_seto(g, -41.6, 1.2, -37, 2.2, 1.5); bloque_seto(g, -41.6, -18.0, -37, -17.0, 1.5); k.obj('Setos del santuario', g)
    g = Malla(); topiario(g, (-30.6, 2.3, 0), 3.4, 2); topiario(g, (-30.6, -17.6, 0), 3.4, 1); topiario(g, (-39.6, 3.2, 0), 2.8, 0); topiario(g, (-33.5, 3, 0), 3, 1); topiario(g, (-33.8, -18, 0), 3, 2); k.obj('Setos recortados', g)
    g = Malla(); banco(g, (-30, -2.3, 0), 90); banco(g, (-30, -13.6, 0), 90); arbol(g, (-39.2, -14, 0), 7.5, .3, 5, ('azul', 'lila'), 11); arbol(g, (-38.6, -1.6, 0), 6.5, .26, 4, ('azul',), 23); k.obj('Bancos y árboles', g)
    # el precipicio: por el medio se cruza con Parpadeo; por arriba, saltando columnas rotas
    P = [(-43.4, -2, .9, 1.9, 1.9), (-46.2, -1.1, 1.8, 1.8, 1.8), (-49.2, -1.6, 1.1, 1.8, 1.8)]
    for i, (x, y, h, a, b) in enumerate(P): g = Malla(); plataforma(g, (0, 0, 0), a, b, m); g.torno([(.6, -5), (.75, -1.4), (.8, -.4)], 8, m, None); k.obj(f'Columna rota para saltar {i+1}', g, TRS((x, y, h)))
    RUTAS['Jardín: camino alto'] = ('salto', [(-41, -2, 0, 2, 3)] + P + [(-51.6, -1.8, 0, 2, 3)]); RUTAS['Jardín: precipicio'] = ('parpadeo', [(-42.35, -8, 0, 2, 3), (-50.25, -8, 0, 2, 3)])
    g = Malla()
    for x, l in ((-41.6, 1), (-50.8, -1)):
        for i in range(9): g.caja((x - l*R(.1, .7), -8 + R(-1.6, 1.6), R(-.5, -.05)), (R(.5, 1.1), R(.5, 1), .3), 'Losas', (R(-22, 22), R(-22, 22), R(0, 90)))
    for i in range(7): g.caja((R(-49.5, -43), -8 + R(-2, 2), R(-4, -1.6)), (R(.6, 1.3), R(.6, 1.2), .3), 'Losas', (R(-40, 40), R(-40, 40), R(0, 90)))
    k.obj('Puente roto', g, None, False); g = Malla()
    for x in (-42.5, -50.1): g.caja((x, -8, -.16), (1.7, 3, .32), 'Piedra azul'); g.caja((x, -8, .02), (1.66, 2.8, .05), 'Losas')
    k.obj('Arranques del puente', g)
    g = Malla(); mano(g, TRS((-46.2, -14.6, -13), (6, 0, 60)), 11, 'Piedra lisa', 6); mano(g, TRS((-46.6, 3.4, -16), (-6, 8, -40)), 12, 'Piedra lisa', 6); k.obj('Manos gigantes', g, None, False)
    # segunda isla: el jardín donde solo te mueves cuando no te miran
    g = Malla(); isla(g, rect(-68.5, -22, -50.6, 6, 7, .3), 19, 'Hierba', picos=5); tubos(g, (-59, -8, -7), 6, 14, dis=6); g.cara([(-68.5, -9.6, .025), (-51, -9.6, .025), (-51, -6.4, .025), (-68.5, -6.4, .025)], 'Losas')
    for y in (-16.5, .5): g.cara([(-66, y-1.4, .022), (-53, y-1.4, .022), (-53, y+1.4, .022), (-66, y+1.4, .022)], 'Losas')
    k.obj('Isla de las estatuas', g); g = Malla()
    bloque_seto(g, -68, 4.6, -51.2, 5.7, 3.4); bloque_seto(g, -68, -21.7, -51.2, -20.6, 3.4); bloque_seto(g, -68.2, -20.4, -67.1, -11, 3.4); bloque_seto(g, -68.2, -5, -67.1, 4.4, 3.4)
    for a in ((-64.8, -4.8, -59, -3.8), (-56.4, -4.8, -52.6, -3.8), (-64.8, -12.2, -61.4, -11.2), (-58.6, -12.2, -52.6, -11.2)): bloque_seto(g, *a, 2.5)
    k.obj('Setos de las estatuas', g); g = Malla(); reja(g, (-59, -9.8, 0), (-59, -6.2, 0), 3.2)
    for y in (-10.2, -5.8): columna(g, (-59, y, 0), 3.6, .3, m); g.torno([(0,-.3),(.3,0),(0,.3)], 7, 'Dorado', TRS((-59, y, 3.95)), tapa=False)
    bloque_seto(g, -59.4, -11.2, -58.6, -10.6, 2.5); bloque_seto(g, -59.4, -5.4, -58.6, -4.8, 2.5); k.obj('Reja del Parpadeo', g)
    n = 0
    for x, y, a, p, r in ((-54, -10.4, 90, 'reza', 0), (-54, -5.6, 90, 'vacias', 0), (-62, -10.4, 90, 'rosa', 0), (-62, -5.6, 90, 'reza', 1), (-64.3, -10.2, 90, 'vacias', 0), (-64.3, -5.8, 90, 'rosa', 0), (-55, -14, 0, 'vacias', 0), (-60, -14, 10, 'reza', 0), (-65, -18.8, 150, 'rosa', 1), (-57.5, -19, 180, 'tapada', 0), (-55, -2, 180, 'reza', 0), (-61, -2, 170, 'vacias', 2), (-64, 2.8, 20, 'rosa', 0), (-57, 3, 0, 'vacias', 0)):
        n += 1; g = Malla(); g.poner(pedestal(.85, .35, m)); g.poner(estatua(p, False, r), TRS((0, 0, .35))); k.obj(f'Estatua que mira {n}', g, TRS((x, y, 0), (0, 0, a)))
    g = Malla()   # una fuente seca con espejo de agua y trozos de estatua
    for y in (-18.4, 2.4):
        g.torno([(1.9,0),(1.9,.55),(1.6,.55),(1.6,.3)], 10, m, TRS((-59.5, y, 0)), tapa=False); g.torno([(1.62,.42),(0,.42)], 10, 'Agua', TRS((-59.5, y, 0)), tapa=False); mano(g, TRS((-59.5, y, .2), (0, 0, 40)), 1.5, s=2.2)
    topiario(g, (-52.4, 2.6, 0), 3.2, 2); topiario(g, (-52.4, -18.6, 0), 3.2, 2); topiario(g, (-66, -19.2, 0), 2.6, 0); topiario(g, (-66.1, 3.2, 0), 2.6, 0); k.obj('Estanques y setos recortados', g)
    g = Malla(); rosa_gigante(g, (-42.4, 7.6, -8), 17, 'azul', 5.6, 2.4, inclina=.5); rosa_gigante(g, (-50, -23.5, -8), 15, 'azul', 5, 2, inclina=.6); rosa_gigante(g, (-27, -23, -9), 14, 'lila', 4, 2); rosa_gigante(g, (-69, 7.5, -8), 13, 'azul', 4.2, 2); rosa_gigante(g, (-60, 8, -9), 19, 'lila', 4.6, 2.2); k.obj('Rosas azules gigantes', g, None, False)
    g = Malla()
    for x0, x1 in ((-41, -29.5), (-67, -51.5)):
        for _ in range(26): y = rnd.choice((R(-20, -12.8), R(-3.4, 4))); mata(g, TRS((R(x0, x1), y, 0), s=R(.5, .95)), AZ, 4, det=prob(.5) * 1)
    petalos(g, 240, lambda: (R(-68, -28), -8 + rnd.gauss(0, 2.6), .04), ('azul', 'azul', 'lila')); k.obj('Rosales azules', g, None, False)
    g = Malla(); ls = [farol(g, p, 3.2, a) for p, a in (((-29.6, -10.2, 0), 60), ((-41, -5.6, 0), 200), ((-51.8, -10.4, 0), 90), ((-66.6, -4.2, 0), 270))]; k.obj('Faroles del jardín', g)
    for i, p in enumerate(ls): k.luz(f'Luz del jardín {i+1}', p, (.62, .74, 1), 80, .15)
    k.vacio('LATIDO del miedo (Parpadeo)', (-35, -8, 2.7), forma='SPHERE', t=.4); g = Malla(); g.poner(corazon('Luz azul'), TRS(s=.42)); k.obj('Latido del miedo', g, TRS((-35, -8, 2.5)), False); k.luz('Luz del latido del miedo', (-35, -8, 3.1), (.45, .6, 1), 120, .3)
    c = k.sub('2a Cámaras'); c.camara('Jardín - santuario', (-30.6, -8.8, 2.7), (-42, -7.2, 2.9), 18); c.camara('Jardín - precipicio', (-40.2, -12.6, 3.4), (-56, -4.4, 1.6), 21); c.camara('Jardín - estatuas', (-51.6, -8.6, 2.1), (-64, -7.6, 1.9), 22)

Z = 2.0   # altura del invernadero
def invernadero(z):
    k = z.sub('2b Invernadero'); m = 'Piedra azul'; x0, x1, y0, y1 = -101, -72, -18, 2; yc = -8; H, C = 7.5, 14
    g = Malla(); isla(g, rect(-76.4, -19.5, -70.6, 3.5, 5, .2), 15, 'Suelo de hospital', picos=3, z=Z); escalera(g, (-68.3, yc, 0), 90, 8, 4, .3, .25, m); g.caja((-70.6, yc, Z-.2), (.7, 4, .4), m); k.obj('Isla de entrada del invernadero', g)
    g = Malla(); isla(g, rect(-102.5, -19.5, -92.4, 3.5, 6, .2), 17, 'Suelo de hospital', picos=4, z=Z); tubos(g, (-97, yc, -4), 7, 14, dis=5); k.obj('Isla del altar', g)
    # el esqueleto de hierro y cristal
    h = Malla(); v = Malla(); xs = [x0 + i*(x1-x0)/8 for i in range(9)]
    perfil = [(y0, 0), (y0, H), (y0+3.2, H+3.4), (yc, C-1), (y1-3.2, H+3.4), (y1, H), (y1, 0)]; fino = suave([(p[0], p[1], 0) for p in perfil[1:-1]], 3); arc = [Vector((y0, 0, 0))] + fino + [Vector((y1, 0, 0))]
    for i, x in enumerate(xs):
        h.tubo([(x, p.x, Z + p.y) for p in arc], .15, 5, 'Hierro'); h.tubo([(x, y0+.2, Z+H-1.6), (x, y0+1.4, Z+H+.9)], .06, 4, 'Dorado'); h.tubo([(x, y1-.2, Z+H-1.6), (x, y1-1.4, Z+H+.9)], .06, 4, 'Dorado')
        h.torno([(.3,-.5),(.34,.3),(.2,.5)], 6, m, TRS((x, y0, Z))); h.torno([(.3,-.5),(.34,.3),(.2,.5)], 6, m, TRS((x, y1, Z))); h.cono(4, .12, 1.3, 'Dorado', TRS((x, yc, Z+C-1)))
        if i < 8:
            for j in range(0, len(arc)-1):
                a, b = arc[j], arc[j+1]; dv = max(1, round((b-a).length/2.4))
                for s in range(dv):
                    p, q = a.lerp(b, s/dv), a.lerp(b, (s+1)/dv); h.tubo([(x, p.x, Z+p.y), (xs[i+1], p.x, Z+p.y)], .05, 4, 'Hierro', puntas=False)
                    for t in range(2):
                        u0, u1 = x + (xs[i+1]-x)*t/2, x + (xs[i+1]-x)*(t+1)/2
                        if prob(.17): # cristal roto: queda un pico
                            v.cara([(u0, p.x, Z+p.y), (u1, p.x, Z+p.y), (u0*.6+u1*.4, (p.x*.4+q.x*.6), Z+p.y*.4+q.y*.6)], 'Vidrio'); continue
                        v.cara([(u0, p.x, Z+p.y), (u1, p.x, Z+p.y), (u1, q.x, Z+q.y), (u0, q.x, Z+q.y)], 'Vidrio')
            u = (x + xs[i+1])/2; h.tubo([(u, p.x, Z + p.y) for p in arc], .035, 4, 'Hierro', puntas=False)
    for x, puerta in ((x1, True), (x0, False)):   # los dos frentes
        for y in [y0 + 2.5*i for i in range(9)]:
            top = np.interp(y, [p.x for p in fino], [p.y for p in fino]); b = 4.6 if puerta and abs(y-yc) < 2.4 else 0
            h.tubo([(x, y, Z+b), (x, y, Z+top)], .06, 4, 'Hierro', puntas=False)
            if y < y1 - .1:
                t2 = np.interp(y+2.5, [p.x for p in fino], [p.y for p in fino]); 
                for a, b2 in ((0, 2.3), (2.3, 4.6), (4.6, 7)):
                    if puerta and abs(y+1.25-yc) < 2.6 and b2 <= 4.6: continue
                    if prob(.14): continue
                    v.cara([(x, y, Z+a), (x, y+2.5, Z+a), (x, y+2.5, Z+b2), (x, y, Z+b2)], 'Vidrio')
                v.cara([(x, y, Z+7), (x, y+2.5, Z+7), (x, y+2.5, Z+t2), (x, y, Z+top)], 'Vidrio')
        for zz in (2.3, 4.6, 7):
            for a, b in (((y0, yc-2.5), (yc+2.5, y1)) if puerta and zz < 4 else ((y0, y1),)): h.tubo([(x, a, Z+zz), (x, b, Z+zz)], .06, 4, 'Hierro')
        a = [(2.1*cos(2*pi*i/16), 2.1*sin(2*pi*i/16)) for i in range(17)]; h.tubo([(x, yc+p, Z+9.6+q) for p, q in a], .09, 5, 'Dorado', puntas=False); h.tubo([(x, yc, Z+7), (x, yc, Z+12.4)], .07, 4, 'Dorado'); h.tubo([(x, yc-2.7, Z+9.6), (x, yc+2.7, Z+9.6)], .07, 4, 'Dorado')
    arco(h, 4.4, 4.8, .4, .7, m, TRS((x1, yc, Z), (0, 0, 90)), 8, True); k.obj('Invernadero - hierros', h); k.obj('Invernadero - cristales', v, None, False)
    g = Malla()   # el zócalo solo existe donde hay suelo
    for a, b in ((-76.2, x1), (x0, -92.6)):
        for y in (y0, y1): g.caja(((a+b)/2, y, Z+.45), (b-a, .5, .9), m)
    g.caja((x0, yc, Z+.45), (.5, 20, .9), m); k.obj('Invernadero - zócalo', g)
    # jardineras flotantes: la primera parte se salta, el resto pide planear con el viento
    P = [(-78.6, -8, 2.3, 3, 3), (-82.4, -4.6, 3.6, 2.6, 2.6), (-82.6, -11.8, 4.6, 2.4, 2.4), (-89.6, -7.4, 4.4, 2.6, 2.6)]
    for i, (x, y, h_, a, b) in enumerate(P):
        g = Malla(); r = a/2; g.torno([(0,-2.6),(r*.35,-1.9),(r*.75,-.9),(r*1.04,-.35),(r*1.08,-.02),(r*1.08,0)], 8, 'Ceramica' if i % 2 else m, None, pi/8, m_tapa='Hierba')
        # las cadenas se giran para no tapar el salto de llegada ni el de salida
        vec = [math.atan2(b_[1]-y, b_[0]-x) for b_ in [((-75, -8) if i == 0 else P[i-1]), ((-94, -8) if i == 3 else P[i+1])]]; giro = max((t*2*pi/90 for t in range(30)), key=lambda q: min(abs((q + 2*pi*j/3 - w + pi) % (2*pi) - pi) for j in range(3) for w in vec))
        for j in range(3): q = 2*pi*j/3 + giro; cadena(g, (r*cos(q), r*sin(q), 0), (r*.12*cos(q), r*.12*sin(q), Z+C-h_-2.2), .4, r=.05)
        for j in range(7): q = R(0, 6.28); mata(g, TRS((r*.88*cos(q), r*.88*sin(q), -.12), s=.36), ('azul', 'lila'), 3, det=0)
        zarza(g, [(r*.8, .3, 0), (r*1.2, .4, -1), (r*1.0, .1, -2.2), (r*1.25, .2, -3.4)], .05, .01, 'Tallo'); k.obj(f'Jardinera colgante {i+1}', g, TRS((x, y, h_)))
    RUTAS['Invernadero: subida'] = ('salto', [(-75.2, -8, Z, 2.4, 6), P[0], P[1]]); RUTAS['Invernadero: planeo'] = ('planeo', [P[1], P[2], P[3]]); RUTAS['Invernadero: hasta el altar'] = ('planeo', [P[3], (-94, -8, Z, 3, 8)])
    # ventiladores de laboratorio que hacen el viento
    for i, (x, y, a) in enumerate(((-79.5, y0+.9, 180), (-86, y1-.9, 0), (-90, y0+.9, 180))):
        g = Malla(); g.torno([(2.0,-.45),(2.2,-.45),(2.2,.45),(2.0,.45)], 14, 'Hierro', TRS(r=(90, 0, 0)), tapa=False); g.torno([(2.0,.45),(2.0,-.45)], 14, 'Hierro', TRS(r=(90, 0, 0)), tapa=False)
        for s in (-.4, .4):
            for q in range(4): g.tubo([(2.1*cos(pi*q/4), s, 2.1*sin(pi*q/4)), (-2.1*cos(pi*q/4), s, -2.1*sin(pi*q/4))], .035, 4, 'Hierro')
        g.tubo([(0, .2, -2), (0, .2, -7)], .22, 6, 'Hierro'); g.tubo([(1.4, .3, -1.7), (1.8, .4, -4), (1.2, .3, -8)], .12, 5, 'Hierro'); k.obj(f'Ventilador {i+1} - aro', g, TRS((x, y, Z+4.4), (0, 0, a)))
        g = Malla(); g.torno([(.3,-.2),(.3,.2)], 8, 'Dorado', TRS(r=(90,0,0)), base=True)
        for q in range(5): g.caja((0, 0, 1.05), (.62, .06, 1.6), 'Hierro', (0, 0, 28)); M = Matrix.Rotation(2*pi/5, 4, 'Y'); g.T = g.T @ M
        k.obj(f'Ventilador {i+1} - aspas (girar en Y)', g, TRS((x, y, Z+4.4), (0, 0, a)), False); d = rad(a); k.vacio(f'VIENTO {i+1}', (x + sin(d)*1.5, y - cos(d)*1.5, Z+4.4), (90, 0, a), 'SINGLE_ARROW', 4)
    # la entrada: mesas con macetas, regaderas, plantas mustias
    g = Malla()
    for y in (-15.5, -12.8, -3.2, -.5):
        mesa(g, (-74.2, y, Z), 1.1, 2.3, .9, 0, 'Hierro')
        for j in range(4): p = (-74.2 + R(-.3,.3), y - .85 + j*.55, Z+.9); maceta(g, p, R(.55,.8)); zarza(g, [Vector(p)+Vector((0,0,.2)), Vector(p)+Vector((R(-.1,.1),R(-.1,.1),.6)), Vector(p)+Vector((R(-.4,.4),R(-.3,.3),R(.45,.9)))], .025, .01, 'Tallo', 4, .3); prob(.5) and g.poner(rosa(rnd.choice(['azul','lila']), 1), TRS(Vector(p)+Vector((R(-.2,.2),R(-.2,.2),.75)), (R(-60,60),R(-60,60),0), .3))
    for i in range(14): maceta(g, (R(-76, -72.6), rnd.choice((R(-17.4,-11), R(-5,1.4))), Z + .1), R(.5, .9)) if i % 2 else g.caja((R(-76, -72.6), rnd.choice((R(-17,-11), R(-5,1))), Z+.06), (.3, .22, .05), 'Barro', (R(-20,20), R(-20,20), R(0,90)))
    k.obj('Mesas y macetas', g)
    # el altar del duelo, con las cinco macetas del prompt 6
    A = Vector((-98.6, yc, Z)); g = Malla(); g.torno([(4.4,0),(4.4,.25),(3.7,.25),(3.7,.5)], 12, m, TRS(A, s=(.8, 1.25, 1))); g.caja(A + Vector((-.6,0,1.05)), (1.4, 6.4, 1.1), 'Piedra lisa'); g.caja(A + Vector((-.6,0,1.68)), (1.8, 6.9, .18), 'Piedra clara'); g.plano(1.5, 1.0, 'Estandarte azul', TRS(A + Vector((.13,0,.6)), (0,0,90)))
    k.obj('Altar del duelo', g); g = Malla(); T = 1.77
    def pm(i): return A + Vector((-.6, -2.6 + i*1.3, T))
    for i in range(5): maceta(g, pm(i), 1.0, 'Ceramica')
    p = pm(0) + Vector((0,0,.4)); zarza(g, [p, p+Vector((.05,0,.5)), p+Vector((-.1,-.1,.9))], .035, .02, 'Tallo', 5, .3); g.poner(rosa('lila', 1), TRS(p+Vector((-.1,-.1,.9)), (0,-75,0), .5))         # da la espalda
    p = pm(1) + Vector((0,0,.4)); [zarza(g, [p, p+Vector((R(-.2,.2),R(-.2,.2),.4)), p+Vector((R(-.45,.45),R(-.45,.45),R(.7,1.2)))], .04, .015, 'Espina', 5, .16, 3.4) for _ in range(6)]; g.poner(rosa('negro', 1), TRS(p+Vector((0,0,.9)), s=.45))   # solo espinas
    p = pm(2) + Vector((0,0,.45)); g.poner(rosa('rosa', 1), TRS(p+Vector((0,0,.45)), s=.45)); g.tubo([p, p+Vector((0,0,.45))], .03, 4, 'Tallo')  # en una jaula
    for j in range(9): a = 2*pi*j/9; g.tubo([p+Vector((.36*cos(a),.36*sin(a),.0)), p+Vector((.36*cos(a),.36*sin(a),.8)), p+Vector((.2*cos(a),.2*sin(a),1.1)), p+Vector((0,0,1.22))], .016, 3, 'Dorado', puntas=False)
    p = pm(3) + Vector((0,0,.4)); zarza(g, [p, p+Vector((.1,0,.75)), p+Vector((.45,.1,.7)), p+Vector((.62,.12,.12))], .035, .018, 'Tallo', 5, .3); g.poner(rosa('azul', 1), TRS(p+Vector((.62,.12,.12)), (0,168,0), .5))   # doblada hasta la tierra
    p = pm(4) + Vector((0,0,.4)); g.tubo([p, p+Vector((0,0,.4))], .025, 4, 'Tallo'); g.poner(rosa('rosa', 1), TRS(p+Vector((0,0,.4)), s=.42))   # abierta a la luz
    velas(g, A + Vector((.05, -1.9, T)), 7, .25); velas(g, A + Vector((.05, 1.9, T)), 7, .25); k.obj('Las cinco macetas', g, None, False)
    g = Malla(); rosa_gigante(g, A + Vector((-1.6, 0, 0)), 5.6, 'azul', 3.6, .6, inclina=.0, r=.28)
    for i in range(8): a = 2*pi*i/8; zarza(g, [A+Vector((-1.7,0,.1)), A+Vector((-1.7+1.5*cos(a),2.6*sin(a),1.0)), A+Vector((-1.6+1.3*cos(a+.4),5*sin(a+.3),.5)), A+Vector((-1.4+1.6*cos(a+.7),7.5*sin(a+.5),R(0,2.4)))], .14, .03, 'Tallo', 5, .5)
    k.obj('Rosa azul del altar', g, None, False); k.vacio('ROSA AZUL', A + Vector((.4, 0, 2.4)), forma='SPHERE', t=.5); k.vacio('LATIDO de la tristeza (Caída lenta)', (-75, -8, Z+1.4), forma='SPHERE', t=.4); g = Malla(); g.poner(corazon('Luz azul'), TRS(s=.42)); k.obj('Latido de la tristeza', g, TRS((-75, -5.4, Z+1.5), (0, 0, 90)), False)
    g = Malla(); marco_dorado(g, TRS((-97.6, -16.2, Z+.1), (0, 0, 180)), vista='Damero'); k.obj('Marco de vuelta a la plaza (ala azul)', g); k.vacio('PORTAL ala azul a la plaza', (-97.6, -16.2, Z+1.7), forma='CUBE', t=1.1)
    g = Malla()   # plantas que crecieron de más, jaulas y enredaderas que cuelgan
    for i in range(20):
        x = xs[rnd.randrange(9)]; j = rnd.randrange(2, len(arc)-3); p = Vector((x, arc[j].x, Z+arc[j].y)); L = R(1.5, 5.5); zarza(g, [p, p+Vector((R(-.4,.4),R(-.4,.4),-L*.4)), p+Vector((R(-.6,.6),R(-.6,.6),-L*.75)), p+Vector((R(-.3,.3),R(-.3,.3),-L))], .05, .012, 'Tallo', 4, .6)
        for t in (.4, .75, 1): prob(.7) and g.poner(rosa(rnd.choice(AZ), 0), TRS(p+Vector((R(-.3,.3),R(-.3,.3),-L*t)), (180+R(-30,30),R(-30,30),0), R(.3,.55)))
    for x, y, zz in ((-80, -13, 9.5), (-86, -3.4, 10), (-91, -12.5, 9)):
        cadena(g, (x, y, Z+zz+3.4), (x, y, Z+zz+1.6), .3); g.torno([(.75,0),(.75,.08)], 9, 'Dorado', TRS((x,y,Z+zz-.2)), base=True)
        for j in range(9): a = 2*pi*j/9; g.tubo([(x+.7*cos(a), y+.7*sin(a), Z+zz-.2), (x+.7*cos(a), y+.7*sin(a), Z+zz+1), (x, y, Z+zz+1.7)], .025, 3, 'Dorado', puntas=False)
        g.poner(rosa('azul', 1), TRS((x, y, Z+zz-.1), s=1.0))
    for _ in range(26): mata(g, TRS((R(-102, -93), rnd.choice((R(-17.5, -17), R(1, 1.5))), Z), s=R(.6, 1.2)), AZ, 5)
    petalos(g, 90, lambda: (R(-102, -93), R(-17, 1), Z+.03), ('azul', 'lila')); k.obj('Enredaderas y jaulas', g, None, False)
    k.luz('Luz lechosa del altar', (-96, yc, Z+8), (.8, .88, 1), 420, 1.5); k.luz('Luz lechosa de la entrada', (-76, yc, Z+8), (.85, .9, 1), 260, 1.5)
    k.bola('PELEA altar (La marchita)', (-95, yc, Z+1), 3); c = k.sub('2b Cámaras'); c.camara('Invernadero - por fuera', (-62, -30, 9), (-85, -8, 7), 26); c.camara('Invernadero - por dentro', (-73.4, -10.6, 4.6), (-90, -7.2, 5.6), 18); c.camara('Invernadero - altar', (-92.8, -11.2, 4.1), (-99, -7.6, 4.2), 22)

def construir(s):
    z = Zona('2 Ala azul (miedo y tristeza)', s); jardin(z); invernadero(z)
