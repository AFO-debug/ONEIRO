"""Ala roja: el patio de espinas (ira, Golpe pesado) y el cuarto oscuro (apego, Hilo)."""
from piezas import *
from zona_plaza import RUTAS, mano
RO = ('rojo', 'rojo', 'rosa')
C = Vector((-5, 45, 0)); RP = 16.0   # centro y radio del patio

def camino(z):
    k = z.sub('3a Paso entre rosas'); g = Malla(); isla(g, rect(-12.5, 10.6, 2.5, 27.5, 6, .3), 15, 'Campo de rosas', picos=3); g.cara([(-6.7, 10, .03), (-3.3, 10, .03), (-3.3, 28.4, .03), (-6.7, 28.4, .03)], 'Losas'); g.caja((-5, 10.2, -.12), (3.4, 1.6, .24), 'Piedra clara'); g.caja((-5, 28.2, -.12), (4.4, 2.4, .24), 'Piedra clara'); k.obj('Isla del campo de rosas', g)
    g = Malla()
    for _ in range(150):
        x = R(-12, 2); y = R(11.4, 27); 
        if abs(x+5) > 2.3: mata(g, TRS((x, y, 0), s=R(.6, 1.15)), RO, 3, det=0)
    for y in (13.5, 18, 22.5):   # costillas de espina que hacen de túnel
        for s in (-1, 1): zarza(g, [(-5+s*3.0, y, -.3), (-5+s*3.5, y+.3, 2.2), (-5+s*2.2, y-.2, 4.3), (-5+s*.2, y+.2, 5.1), (-5-s*1.2, y, 4.9)], .3, .05, 'Espina', 6, .8, 2.8)
        for i in range(8): a = pi*(i+.5)/8; g.poner(rosa('rojo', 1), TRS((-5+3.2*cos(a), y-.25, 4.9*sin(a)), (70, 0, 0), R(.4,.7)))
    petalos(g, 160, lambda: (R(-6.6, -3.4), R(10.5, 28), .05), ('rojo', 'rojo', 'rosa')); k.obj('Rosas y costillas de espina', g, None, False)
    k.camara('Paso entre rosas', (-4.2, 10.8, 1.9), (-5.4, 30, 3), 24)

def patio(z):
    k = z.sub('3b Patio de espinas'); m = 'Piedra rosa'; n = 16; T0 = Matrix.Translation(C); f = pi/n
    g = Malla(); isla(g, [(C.x + (RP+5.2)*cos(2*pi*i/24)*R(.98,1.03), C.y + (RP+5.2)*sin(2*pi*i/24)*R(.98,1.03)) for i in range(24)], 26, 'Losas', picos=6); tubos(g, (C.x, C.y, -9), 8, 15, dis=8)
    for r0, r1, mm in ((0, 2.9, 'Piedra lisa'), (7.4, 8.3, 'Piedra rosa'), (13.2, 13.8, 'Piedra rosa')): g.torno([(r1, .03), (r0, .03)], 32, mm, T0, tapa=False)
    for i in range(8): a = 2*pi*i/8; p = C + Vector((5.2*cos(a), 5.2*sin(a), .035)); g.cara([p + Vector((cos(a+q)*l, sin(a+q)*l, 0)) for q, l in ((0, 2.1), (pi/2, .42), (pi, 2.1), (-pi/2, .42))], 'Piedra rosa')
    k.obj('Suelo del patio', g)
    # dos pisos de arcos en círculo, con torres y guirnaldas: los "jardines internos" de las láminas
    L = 2 * RP * math.tan(pi/n) + .5; g = Malla(); ad = Malla(); vid = Malla()
    for i in range(n):
        a = 2*pi*i/n - pi/2; T = T0 @ TRS((RP*cos(a), RP*sin(a), 0), (0, 0, math.degrees(a) - 90)); g.T = ad.T = vid.T = T; rota = i in (3, 11, 12)
        muro_arco(g, L, 6.4, 1.1, 3.6, 5.2, m, None, True, m_int='Piedra clara'); arco(ad, 3.5, 5.15, .3, 1.35, 'Piedra clara', None, 8, True); g.caja((0, -.1, 6.5), (L+.05, 1.6, .24), 'Piedra clara')
        columna(ad, (-L/2, -.75, 0), 6.4, .34); columna(ad, (-L/2, .75, 0), 6.4, .28)
        if not rota:
            muro_arco(g, L, 4.6, .8, 2.0, 3.4, m, TRS((0, .1, 6.6)), True); g.caja((0, 0, 11.3), (L+.1, 1.3, .24), 'Piedra clara'); arco(ad, 1.95, 3.35, .2, 1.0, 'Piedra clara', TRS((0, .1, 6.6)), 8, True)
            vid.cara([(x, .3, 6.6 + q) for x, q in contorno_arco(1.95, 3.35, .1, 6, True)[0]], 'Vitral rosa'); balaustrada(ad, (-L/2+.35, -.62, 6.6), (L/2-.35, -.62, 6.6))
            for j in range(5): ad.caja((-L/2 + (j+.5)*L/5, 0, 11.75), (.62, .8, .66), m)
            if i % 2: torre(ad, (-L/2, .1, 11.2), .75, 3.2, 'Piedra clara', .15, ventanas=False)
        else:
            for j in range(6): g.caja((-L/2 + (j+.5)*L/6, .1, 6.6 + R(.2, 1.6)), (L/6+.05, .8, R(.8, 3.4)), m, (0, R(-6, 6), 0))
        if i in (1, 5, 7, 9, 13, 15): estandarte(ad, (-L/2, -1.15, 5.6), 1.1, 3.6, rnd.choice(['Estandarte rojo', 'Estandarte rojo', 'Estandarte rosa']))
        for j in range(6):   # guirnalda sobre cada arco
            t = j/5; q = Vector((-L/2 + L*t, -1.0, 6.15 - sin(pi*t)*.55)); ad.poner(rosa(rnd.choice(RO), prob(.6)*1), TRS(q, (R(50, 90), 0, R(-30, 30)), R(.42, .66)))
            ad.poner(hoja(), TRS(q + Vector((0, .08, -.1)), (R(100, 160), 0, R(-60, 60)), .6))
        if i not in (0, 8):   # fondo de los arcos: zarzas o rejas
            if i % 3 == 0: vid.cara([(x, .45, q) for x, q in contorno_arco(3.5, 5.15, .1, 8, True)[0]], 'Seto con rosas')
            else: [zarza(ad, [(x, .3, -.2), (x + R(-.6, .6), .4, 1.8), (x*.4 + R(-.8, .8), .2, 3.4), (-x*.5, .3, 5)], .16, .05, 'Espina', 5, .5, 3) for x in (-1.4, -.3, .8, 1.5)]
    g.T = ad.T = vid.T = Matrix(); k.obj('Arcos del patio', g); k.obj('Columnas, torres y guirnaldas', ad, None, False); k.obj('Vitrales y setos del patio', vid, None, False)
    g = Malla(); torre(g, C + Vector((13.5, 14.5, -2)), 3, 22, m, 1.6); torre(g, C + Vector((-15, 13, -2)), 2.6, 18, 'Piedra lavanda', -1.8); torre(g, C + Vector((-17.5, -9, -3)), 2.2, 17, m, 1.4, rota=True); torre(g, C + Vector((17.5, -8, -3)), 2.5, 21, 'Piedra lavanda', 1.5); k.obj('Torres torcidas', g, None, False)
    # el nudo: un corazón de piedra partido que las espinas no dejan salir
    g = Malla(); g.torno([(2.7,0),(2.7,.3),(2.2,.3),(2.2,.6),(1.6,.75),(1.4,1.3)], 8, 'Piedra lisa', T0, pi/8); k.obj('Nudo - pedestal', g); h = Malla(); h.poner(corazon('Piedra lisa'), TRS(s=(3.4, 4.4, 3.4))); h.poner(corazon('Luz rosa'), TRS((0, 0, .1), s=(1.4, 5.3, 1.6))); k.obj('Nudo - corazón de piedra', h, T0 @ TRS((0, 0, 3.5), (6, 9, 0)), False); g = Malla()
    for i in range(11): a = 2*pi*i/11 + R(-.2,.2); q = R(1.7, 2.3); zarza(g, [C+Vector((3.0*cos(a), 3.0*sin(a), -.3)), C+Vector((q*cos(a+.5), q*sin(a+.5), 1.7)), C+Vector((1.75*cos(a+1.2), 1.4*sin(a+1.2), 3.4)), C+Vector((1.5*cos(a+2), 1.3*sin(a+2), 5)), C+Vector((2.4*cos(a+2.4), 2.4*sin(a+2.4), R(5.8, 7.4)))], .24, .03, 'Espina', 6, .5, 3)
    for i in range(16): a = R(0, 6.28); g.poner(rosa(rnd.choice(['negro', 'rojo']), 1), mirar(C + Vector((2*cos(a), 2*sin(a), R(.8, 5))), (cos(a), sin(a), .5)) @ TRS(s=R(.5, .9)))
    k.obj('Nudo - espinas y rosas negras', g)
    # espinas gigantes que rompen el suelo, junto a los muros para dejar libre la pelea
    g = Malla()
    for a, h_, r in ((25, 9, .6), (62, 6, .45), (118, 7.5, .5), (155, 10, .65), (205, 7, .5), (236, 5, .4), (250, 5.5, .4), (172, 8, .5)):
        d = Vector((cos(rad(a)), sin(rad(a)), 0)); b = C + d*13.4; s = d.cross(Vector((0,0,1))); zarza(g, [b+Vector((0,0,-1)), b - d*1.2 + s*.6 + Vector((0,0,h_*.45)), b - d*.4 - s*1.3 + Vector((0,0,h_*.8)), b + d*1.6 - s*.6 + Vector((0,0,h_))], r, .06, 'Espina', 7, .9, 2.6)
        for _ in range(9): q = b + Vector((R(-1.5, 1.5), R(-1.5, 1.5), R(-.05, .2))); g.caja(q, (R(.4, 1.1), R(.4, 1), .25), 'Losas', (R(-28, 28), R(-28, 28), R(0, 90)))
        for _ in range(3): g.poner(rosa('negro', 1), TRS(b + Vector((R(-.8,.8), R(-.8,.8), R(.2, .7))), (R(-40,40), R(-40,40), 0), R(.5,.9)))
    k.obj('Espinas gigantes', g)
    for i, (a, q, p, rot) in enumerate(((48, 11.6, 'rosa', 1), (133, 11.8, 'tapada', 2), (190, 12, 'vacias', 1), (322, 11.7, 'reza', 2))):
        g = Malla(); g.poner(pedestal(.95, .8, 'Piedra lisa')); g.poner(estatua(p, False, rot), TRS((0, 0, .8), (R(-5, 5), R(-5, 5), 0))); T = TRS(C + Vector((q*cos(rad(a)), q*sin(rad(a)), 0)), (0, 0, a - 90)); k.obj(f'Estatua rota {i+1}', g, T)
    # cornisas para saltar hasta el segundo piso
    ang = lambda a, q, z_: (C.x + q*cos(rad(a)), C.y + q*sin(rad(a)), z_); P = [ang(-52, 12.4, 1.4), ang(-36, 12.3, 2.9), ang(-18, 12.4, 4.4), ang(0, 12.5, 5.8)]
    for i, (x, y, h_) in enumerate(P): g = Malla(); plataforma(g, (0, 0, 0), 2, 2, m); k.obj(f'Cornisa {i+1}', g, TRS((x, y, h_), (0, 0, (-52, -36, -18, 0)[i])))
    g = Malla(); g.torno([(14.35, 6.35), (14.35, 6.6), (15.7, 6.6), (15.7, 6.35), (14.35, 6.35)], 10, 'Piedra clara', T0, rad(-12), tapa=False, arco=(0, .2)); k.obj('Pasarela del segundo piso', g)
    RUTAS['Patio: subida al segundo piso'] = ('salto', [ang(-62, 10.4, 0) + (2, 2)] + [p + (2, 2) for p in P] + [ang(6, 14.9, 6.6) + (1.5, 3)])
    # la salida: un muro de espinas que solo abre el Golpe pesado
    g = Malla(); y = C.y + RP - .4
    for i in range(15): x0, x1 = R(-1.9, 1.9), R(-1.9, 1.9); zarza(g, [(C.x+x0, y+R(-.3,.3), -.2), (C.x+(x0+x1)/2+R(-.5,.5), y-.35, 1.7), (C.x+x1, y+R(-.3,.3), 3.4), (C.x+x1*.5, y, 4.9)], .2, .07, 'Espina', 5, .4, 3)
    for i in range(14): g.poner(rosa('negro', 1), TRS((C.x+R(-1.5,1.5), y-.45, R(.4, 4.2)), (R(60,100), 0, R(-30,30)), R(.5,.9)))
    k.obj('Muro de espinas (se rompe con Golpe pesado)', g); g = Malla()
    for _ in range(46): a = R(0, 6.28); q = R(12.6, 14.4); (abs(cos(a)) > .24) and mata(g, TRS(C + Vector((q*cos(a), q*sin(a), 0)), s=R(.7, 1.3)), ('rojo', 'rosa', 'negro', 'rojo'), 5)
    petalos(g, 380, lambda: (lambda a, q: (C.x + q*cos(a), C.y + q*sin(a), .06))(R(0, 6.28), 14*rnd.random()**.5), ('rojo', 'rojo', 'rosa')); k.obj('Rosales y pétalos del patio', g, None, False)
    g = Malla(); rosa_gigante(g, C + Vector((-20.5, 2, -8)), 27, 'rojo', 8, 2.6, inclina=.6); rosa_gigante(g, C + Vector((21, 5, -8)), 23, 'rojo', 7, 2.4, inclina=.6); rosa_gigante(g, C + Vector((23, 19, -9)), 27, 'rosa', 6, 2.4); k.obj('Rosas rojas gigantes', g, None, False)
    k.luz('Latido del nudo', C + Vector((0, -2.4, 3.4)), (1, .25, .35), 260, .5)
    for i, a in enumerate((40, 140, 220, 320)): k.luz(f'Brasa {i+1}', ang(a, 12.5, 2.4), (1, .45, .4), 90, .4)
    k.bola('PELEA patio (La espinada)', C + Vector((0, 0, 1)), 12); [k.vacio(f'ENEMIGO patio {i+1}', ang(a, 8, .1), forma='CONE') for i, a in enumerate((90, 200, 340))]; k.vacio('LATIDO de la ira (Golpe pesado)', C + Vector((0, -3.6, 1.2)), forma='SPHERE', t=.4)
    c = k.sub('3b Cámaras'); c.camara('Patio - entrada', (-6.4, 31.6, 3.0), (-4.2, 48, 5.6), 20); c.camara('Patio - desde el segundo piso', ang(8, 14.4, 9), ang(190, 8, 2.2), 21)

def cuarto(z):
    """Una casa de madera sin luz: escaleras que cuelgan y todo atado con hilo rojo."""
    k = z.sub('3c Cuarto oscuro'); m = 'Madera oscura'; y0, y1, x0, x1, H = 68, 104, -16, 6, 25; xc = -5; yc = (y0+y1)/2
    g = Malla(); g.caja((xc, 64.7, -.15), (4, 7.4, .3), 'Madera oscura'); [g.tubo([(xc+s*1.7, y, -.3), (xc+s*2.1, y+.4, -4), (xc+s*1.5, y, -9)], [.2,.15,.04], 5, m) for s in (-1, 1) for y in (62.5, 66)]
    for s in (-1, 1):
        for i in range(6): g.tubo([(xc+s*1.85, 61.6+i*1.2, 0), (xc+s*1.85, 61.6+i*1.2, 1.1)], .05, 4, m)
        g.tubo([(xc+s*1.85, 61.6+i*1.2, 1.1 - .12*sin(i*1.7)) for i in range(6)], .035, 4, 'Hilo rojo')
    k.obj('Puente hacia la casa', g); g = Malla(); e = .4
    isla(g, rect(x0-1, y0-1, x1+1, y0+9, 5, .2), 18, 'Madera oscura', picos=3)
    for s, x in ((-1, x0), (1, x1)): g.caja((x, yc, H/2 - 1), (e, y1-y0, H+2), m)
    g.caja((xc, y1, H/2 - 1), (x1-x0, e, H+2), m); g.caja((x0+4.6, y0, H/2), (9.2+.4, e, H), m); g.caja((x1-4.6, y0, H/2), (9.2+.4, e, H), m); g.caja((xc, y0, H/2+2), (3.7, e, H-4), m); k.obj('Casa del apego - paredes', g)
    D_ = Malla()   # forro interior y abismo: aquí la niebla blanca no entra
    for s, x in ((1, x0+.21), (-1, x1-.21)): D_.caja((x, yc, H/2 - 6), (.03, y1-y0, H+13), m)
    D_.caja((xc, y1-.21, H/2 - 6), (x1-x0, .03, H+13), m); D_.caja((x0+4.6, y0+.21, H/2), (9.2, .03, H), m); D_.caja((x1-4.6, y0+.21, H/2), (9.2, .03, H), m); D_.caja((xc, y0+.21, H/2+2), (3.7, .03, H-4), m)
    D_.caja((xc, y0+4.6, -.02), (x1-x0-.4, 9.0, .1), m); D_.caja((xc, y0+9.1, -6.5), (x1-x0, .1, 13), 'Roca'); D_.caja((xc, yc, -9.4), (x1-x0, y1-y0, .1), 'Vacio'); D_.caja((xc, yc, H+.1), (x1-x0, y1-y0, .1), m)
    k.sin_niebla = 1; k.obj('Casa del apego - forro interior y abismo', D_); k.sin_niebla = 0
    # por fuera: tejado torcido, contrafuertes, ventanas encendidas
    g = Malla(); arco(g, 3.4, 4.0, .4, .8, 'Piedra rosa', TRS((xc, y0-.1, 0)), 8, True); f = lambda i: sin(i*1.3) * .8
    for i in range(6):
        a, b = y0-1 + i*6.35, y0-1 + (i+1)*6.35; A = [(x0-1.2, a, H-.6), (x0+4, a, H+4+f(i)*.5), (xc+f(i), a, H+11.5+f(i)), (x1-4, a, H+4+f(i)*.5), (x1+1.2, a, H-.6)]; B = [(x0-1.2, b, H-.6), (x0+4, b, H+4+f(i+1)*.5), (xc+f(i+1), b, H+11.5+f(i+1)), (x1-4, b, H+4+f(i+1)*.5), (x1+1.2, b, H-.6)]; s = [0, 2.2, 5, 7.8, 10]
        for j in range(4): q = [A[j], B[j], B[j+1], A[j+1]]; uv = [(a/3, s[j]), (b/3, s[j]), (b/3, s[j+1]), (a/3, s[j+1])]; g.cara(q[::-1], 'Tejas', uv[::-1]); g.cara(q, m, uv)
        if i == 0: g.cara(A[::-1], m)
        if i == 5: g.cara(B, m)
        g.cono(4, .14, 1.8, 'Dorado', TRS((xc+f(i), a, H+11.4+f(i))))
    for x, zz, s in ((-12, 6, 2.4), (2, 7, 2.4), (-10, 14, 2.0), (0.4, 13, 2.6), (-5, 20, 3.4)): g.poner(ventana_ojival(True), TRS((x, y0-.2, zz), (0, 0, 0), s))
    for y in (74, 82, 90, 98):
        for s, x in ((-1, x0), (1, x1)): g.poner(ventana_ojival(prob(.5)), TRS((x+s*.2, y, R(7, 15)), (0, 0, s*90), 2.4)); g.tubo([(x+s*2.4, y+3, -5), (x+s*1.6, y+3, 6), (x+s*.2, y+3, 15)], [.5,.4,.3], 5, m)
    torre(g, (x1+1.2, y0+1, -2), 1.7, 28, m, .9); k.obj('Casa del apego - por fuera', g, None, False)
    k.sin_niebla = 1
    # la escalera ascendente de las láminas, rota en tramos: los huecos piden el Hilo
    g = Malla(); D = []
    def tramo(y, z_, n, w=3.4, x=xc):
        q = escalera(g, (x, y, z_), 0, n, w, .42, .26, m, False)
        for s in (-1, 1):
            g.tubo([(x+s*w/2, y, z_-.2), (x+s*w/2, q.y, q.z-.25)], .14, 4, m); g.tubo([(x+s*w/2, y, z_+1.05), (x+s*w/2, q.y, q.z+1.05)], .06, 5, 'Dorado')
            for i in range(0, n+1, 2): p = Vector((x+s*w/2, y+i*.42, z_+i*.26)); g.tubo([p, p+Vector((0,0,1.05))], .035, 4, m)
        return q
    def rellano(cx, cy, sx, sy, z_, cuelga=True, lados=()):
        g.caja((cx, cy, z_-.12), (sx, sy, .24), m); D.append((cx, cy, z_, sx, sy)); [g.caja((cx, cy+t*sy/2.4, z_-.34), (sx, .18, .24), m) for t in (-1, 1)]
        if cuelga: [g.tubo([(cx+a*sx*.45, cy+b*sy*.45, z_), (cx+a*sx*.3, cy+b*sy*.3, H+3)], .028, 3, 'Hilo rojo', puntas=False) for a in (-1, 1) for b in (-1, 1)]
        for l in lados: balaus_m(l, cx, cy, sx, sy, z_)
    def balaus_m(l, cx, cy, sx, sy, z_):
        a, b = {'o': ((cx-sx/2, cy-sy/2), (cx-sx/2, cy+sy/2)), 'e': ((cx+sx/2, cy-sy/2), (cx+sx/2, cy+sy/2)), 'n': ((cx-sx/2, cy+sy/2), (cx+sx/2, cy+sy/2)), 's': ((cx-sx/2, cy-sy/2), (cx+sx/2, cy-sy/2))}[l]; a, b = Vector((*a, z_)), Vector((*b, z_)); n = max(2, int((b-a).length/.6))
        for i in range(n+1): p = a.lerp(b, i/n); g.tubo([p, p+Vector((0,0,1.0))], .035, 4, m)
        g.tubo([a+Vector((0,0,1)), b+Vector((0,0,1))], .06, 5, 'Dorado')
    q = tramo(71.5, 0, 12); rellano(xc, q.y+1.4, 4.4, 2.8, q.z, lados='o'); z1 = q.z                          # 1
    rellano(1.6, 79.8, 5, 4, z1+1.2, lados='e'); rellano(2.4, 86.6, 4, 3.4, z1+2.4, lados='e')                # 2, 3 (saltos)
    rellano(-6.4, 88.6, 4.6, 3.6, z1+3.2, lados='n')                                                         # 4 (Hilo)
    rellano(-13, 82.65, 4.2, 4.8, z1+4.4, lados='o'); q2z = z1+4.4                                            # 5 (Hilo)
    q = tramo(85.0, q2z, 14, 2.6, -13.2); rellano(-13.2, q.y+1.6, 4.4, 3.2, q.z, lados='on'); z6 = q.z       # 6
    rellano(-5, 99.4, 8.5, 7.6, z6+.6, lados='n'); zf = z6+.6                                                # 7: final
    k.obj('Escaleras y rellanos', g); RUTAS['Cuarto: saltos'] = ('salto', [D[0], D[1], D[2]]); RUTAS['Cuarto: Hilo'] = ('hilo', [D[2], D[3], D[4]]); RUTAS['Cuarto: final'] = ('salto', [D[5], D[6]])
    # latidos de los que engancharse
    for i, p in enumerate(((-2, 87.6, z1+8), (-9.8, 85.6, z1+9.2))): g = Malla(); g.poner(corazon(), TRS(s=.7)); k.obj(f'Latido para el Hilo {i+1}', g, TRS(p, (0, 0, 40)), False); g = Malla(); g.tubo([p, Vector(p)+Vector((.2,.1,3)), (p[0], p[1], H+3)], .05, 4, 'Hilo rojo'); k.obj(f'Hilo del latido {i+1}', g, None, False); k.luz(f'Luz del latido {i+1}', p, (1, .22, .32), 230, .3); k.vacio(f'GANCHO {i+1}', p, forma='SPHERE', t=.6)
    # vigas y hilos por todas partes
    g = Malla()
    for y in range(72, 104, 5):
        g.caja((xc, y, H-.6), (x1-x0, .4, .5), m)
        for s in (-1, 1): g.caja((xc+s*8, y, H-3.4), (.3, .3, 8.4), m, (0, s*-44, 0)); g.caja((xc+s*10.7, y, H/2-2), (.35, .5, H+3), m)
    for _ in range(120):
        a, b = Vector((rnd.choice((x0+.3, x1-.3)), R(70, 103), R(-1, 23))), Vector((rnd.choice((x0+.3, x1-.3, R(x0, x1))), R(70, 103), R(2, 25))); c = a.lerp(b, .5) + Vector((0, 0, -R(.2, 1.6)))
        if any(min((a.lerp(b, t/12) - Vector((q[0], q[1], q[2]+1.8))).length for t in range(13)) < 3.6 for q in D + [(xc, 74, 2), (xc, 70, 0), (-13.2, 88, q2z+2)]): continue   # deja libre el paso
        g.tubo([a, a.lerp(c, .5)+Vector((0,0,-.2)), c, c.lerp(b, .5)+Vector((0,0,-.2)), b], .013, 3, 'Hilo rojo', puntas=False)
    k.obj('Vigas e hilos', g, None, False); g = Malla(); lz = []
    # muebles que no se sueltan: colgados, atados y en las paredes
    def ata(p, n=4):
        for _ in range(n): g.tubo([p, Vector(p)+Vector((R(-1.5,1.5), R(-1.5,1.5), R(3,5))), (p[0]+R(-3,3), p[1]+R(-3,3), H)], .02, 3, 'Hilo rojo', puntas=False)
    for x, y, zz, a in ((-11.5, 74.5, 6.5, 30), (.8, 95, 7.4, -40), (-1.5, 76, 13.5, 160), (-9, 95, 5, 80)): cama(g, (x, y, zz), a, rnd.choice(['Terciopelo', 'Tela']), w=1.2); ata((x, y, zz+.5), 5); peluche(g, (x, y-.2, zz+.66), a, .9)
    for x, y, zz in ((-9.5, 78.5, 3.4), (3.4, 73.5, 5), (-2, 82.5, 9.6), (-12.6, 90.5, 13), (2.6, 99, 14), (-7, 73, 11), (-1, 91, 15)): silla(g, (x, y, zz), R(0, 360), m, R(-40, 40)); ata((x, y, zz+.5), 2)
    for y, zz, s, r in ((76, 2.2, 1, 0), (85, 9, 1, 25), (94, 4, 1, -12), (78, 11, -1, 180), (93, 17, -1, 14), (100, 6, -1, 90)):   # puertas en lugares imposibles
        X = (x1-.24) if s > 0 else (x0+.24); T = TRS((X, y, zz), (0, 0, 0)) @ TRS(r=(r, 0, 0)); g.caja((0, 0, 0), (.1, 1.1, 2.3), 'Puerta blanca' if prob(.6) else 'Puerta rosa'); g.T = Matrix(); M = g.T; g.T = T; g.caja((0, 0, 0), (.12, 1.1, 2.3), 'Puerta rosa'); [g.caja((0, t*.62, 0), (.2, .14, 2.5), 'Dorado') for t in (-1, 1)]; [g.caja((0, 0, t*1.2), (.2, 1.38, .14), 'Dorado') for t in (-1, 1)]; g.T = M
    for x, y, zz, t in ((x0+.25, 73, 8, 90), (x0+.25, 88, 14, 90), (x1-.25, 81, 5.4, -90), (x1-.25, 90, 13, -90)): T = TRS((x, y, zz), (0, 0, t)); g.caja((0,0,0), (.01,.01,.01), m); M = g.T; g.T = T; g.caja((0, 0, .9), (1.5, .1, 1.9), 'Dorado'); g.plano(1.2, 1.6, 'Cuadro cielo', TRS((0, -.06, .1))); g.T = M
    # la entrada: un cuarto de infancia
    for x, a in ((-13.6, 90), (3.4, -90)): g.caja((x, 71.5, 1.5), (.5, 2.8, 3), m); g.plano(2.6, 2.8, 'Libros', TRS((x + (.27 if a > 0 else -.27), 71.5, .1), (0, 0, a)))
    mesa(g, (-10.6, 74.4, 0), 1.8, 1.0, .7, 12); velas(g, (-10.6, 74.4, .7), 7, .4); silla(g, (-10.6, 73.3, 0), 190); peluche(g, (-10.6, 73.3, .47), 180, .8); lz.append((-10.6, 74.4, 1.6)); [g.caja((R(-14, 4), R(69, 76), .17), (.34, .34, .34), rnd.choice(['Petalo rosa', 'Petalo azul', 'Petalo lila', 'Terciopelo']), (0, 0, R(0, 90))) for _ in range(14)]
    [peluche(g, (R(-14.5, 3.6), R(69.4, 76.4), 0), R(0, 360), R(.6, 1.1), rnd.choice((0, 0, 90))) for _ in range(9)]
    # el final: dos sillas cara a cara, atadas, y la rosa roja entre las dos
    silla(g, (-7.4, 99.6, zf), 90, 'Dorado'); silla(g, (-2.6, 99.6, zf), -90, 'Dorado'); mesa(g, (-5, 99.6, zf), 1.3, 1.3, .8, 0, m); g.poner(pedestal(.3, .25, 'Dorado'), TRS((-5, 99.6, zf+.8)))
    for i in range(16): a, b = Vector((-7.4+R(-.2,.2), 99.6+R(-.2,.2), zf+R(.4,1))), Vector((-2.6+R(-.2,.2), 99.6+R(-.2,.2), zf+R(.4,1))); g.tubo([a, a.lerp(b, .5)+Vector((0, R(-.5,.5), R(.2,.7))), b], .009, 3, 'Hilo rojo', puntas=False)
    velas(g, (-8.4, 102, zf), 9, .5); velas(g, (-1.6, 102, zf), 9, .5); lz += [(-8.4, 101.6, zf+1), (-1.6, 101.6, zf+1)]
    for x in (-8.6, -1.4): estandarte(g, (x, y1-.35, zf+7.4), 1.6, 5.4, 'Estandarte rojo')
    k.obj('Muebles atados', g, None, False); g = Malla(); g.poner(rosa('rojo', 2), TRS(s=1.1)); k.obj('Rosa roja sobre la mesa', g, TRS((-5, 99.6, zf+1.1)), False); k.vacio('ROSA ROJA', (-5, 99.6, zf+1.5), forma='SPHERE', t=.5); k.vacio('LATIDO del apego (Hilo)', (1.6, 79.8, z1+2.6), forma='SPHERE', t=.4); g = Malla(); g.poner(corazon(), TRS(s=.42)); k.obj('Latido del apego', g, TRS((1.6, 79.8, z1+2.6)), False)
    g = Malla(); marco_dorado(g, TRS((-5, y1-.5, zf), (0, 0, 0)), vista='Damero'); k.obj('Marco de vuelta a la plaza (ala roja)', g); k.vacio('PORTAL ala roja a la plaza', (-5, y1-.6, zf+1.7), forma='CUBE', t=1.1)
    for i, p in enumerate(lz): k.luz(f'Velas {i+1}', p, (1, .6, .32), 110, .2)
    k.luz('Luz de la rosa roja', (-5, 99, zf+3), (1, .3, .35), 260, .4); k.luz('Rendija del techo', (xc, 86, H-2), (.5, .55, .9), 1100, 2.5); k.luz('Luz del latido del apego', (1.6, 79.8, z1+3.2), (1, .3, .4), 120, .3); k.luz('Luz azul de la entrada', (xc, 72, 6), (.55, .6, .95), 220, 1)
    c = k.sub('3c Cámaras'); c.camara('Cuarto oscuro - por fuera', (27, 63, 9), (-1, 78, 12.5), 19); c.camara('Cuarto oscuro - entrada', (-7.5, 69, 3.0), (-3.6, 82, 6.2), 16); c.camara('Cuarto oscuro - arriba', (3, 86.6, z1+5), (-9, 91, z1+4.6), 17); c.camara('Cuarto oscuro - final', (-8.4, 96.2, zf+2.3), (-4.4, 100.4, zf+1.5), 20)

def construir(s):
    z = Zona('3 Ala roja (ira y apego)', s); camino(z); patio(z); cuarto(z)
