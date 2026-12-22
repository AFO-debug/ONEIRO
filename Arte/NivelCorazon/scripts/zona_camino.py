"""Camino de rosas, laberinto e iglesia por fuera. Mismas medidas que CaminoAlLaberinto en Unity:
marco (y -2), camino (y 4 a 115), laberinto (y 115 a 143) e iglesia (y 165), con el pivote en su puerta."""
from piezas import *
from zona_plaza import cielo, mano
from zona_azul import bloque_seto, topiario
CELDA, N, Y0 = 4.0, 7, 115.0; X0 = -N*CELDA/2; Y1 = Y0 + N*CELDA; YI = 165.0
FL = ('rojo', 'rojo', 'rosa', 'rosa', 'rojo', 'rosa', 'lila', 'azul')

def suelo(z):
    k = z.sub('4a Camino de rosas'); g = Malla()
    for i in range(22):
        for j in range(17): x, y = -302.5 + i*27.5, -150 + j*30; g.cara([(x, y, 0), (x+27.5, y, 0), (x+27.5, y+30, 0), (x, y+30, 0)], 'Campo de rosas')
    k.obj('Campo', g); g = Malla(); y = 4.0
    while y < Y0:   # losas sueltas, cada vez más rotas
        q = (y-4)/(Y0-4); w = 3.2 - q*.5; g.caja((R(-.06, .06), y+.98, .03 - R(0, .03)), (w, 1.92, .1), 'Losas', (R(-1, 1)*q*2, R(-1, 1)*q*2, R(-1.5, 1.5)*(1+q)))
        for s in (-1, 1):
            if prob(.95 - q*.5): g.caja((s*(w/2+.16), y+.98, .09), (.26, 1.8, .2), 'Piedra clara', (0, 0, R(-2, 2)))
        y += 1.96
    for i in range(12): g.caja((R(-.05,.05), Y1 + 1 + i*1.75, .03), (3.2, 1.7, .1), 'Losas', (0, 0, R(-1, 1)))
    k.obj('Losas del camino', g)
    # la llegada: un trozo de la plaza que se vino contigo
    g = Malla(); g.torno([(5, -.3), (5, .05), (4.9, .07)], 9, 'Piedra clara', TRS((0, -.5, 0)), .2, m_tapa='Damero'); marco_dorado(g, TRS((0, -2, .1), (0, 0, 180)), vista='Damero')
    for i in range(16): a = R(0, 6.28); q = R(5, 6.6); (abs(q*cos(a)) > 2 or sin(a) < 0) and g.caja((q*cos(a), -.5+q*sin(a), R(0, .3)), (R(.5,1.2), R(.5,1.2), .24), 'Damero', (R(-20,20), R(-20,20), R(0,90)))
    k.obj('Llegada y marco dorado', g); k.vacio('PORTAL a la plaza', (0, -2, 1.7), (0, 0, 180), 'CUBE', 1.1); k.vacio('INICIO jugador (camino)', (0, .5, 0), forma='SINGLE_ARROW', t=1.8); k.luz('Brillo del marco (camino)', (0, -1.2, 2), (1, .85, .6), 60, .4)
    g = Malla()   # arcos cada vez más rotos
    for i, y in enumerate((25, 50, 75, 100)):
        T = TRS((0, y, 0)); r = i/3
        for s in (-1, 1): columna(g, (s*2.5, y, 0), 3.4 if not (i == 3 and s > 0) else 3.2, .42, rota=(i == 3 and s > 0)); g.poner(pedestal(.7, .35), TRS((s*2.5, y, 0)))
        if i < 3: arco(g, 4.4, 2.75, .5, .8, 'Piedra clara', T @ TRS((0, 0, 3.35), (0, 0, 0)), 10, True, None if i == 0 else (.78, .5)[i-1]); i == 0 and g.poner(corazon('Piedra lisa'), T @ TRS((0, -.5, 6.7), s=1.1))
        for _ in range(i*5): g.caja((rnd.choice((-1, 1))*R(1.9, 4.6), y + R(-2.5, 1), R(.1, .3)), (R(.4, .9), R(.4, .8), R(.3, .6)), 'Piedra clara', (R(-30, 30), R(-30, 30), R(0, 90)))
        if i < 3: estandarte(g, (-2.5, y-.75, 3.2), .8, 2.4, ('Estandarte azul', 'Estandarte rosa', 'Estandarte rojo')[i])
        for s in (-1, 1):
            if i < 3 or s < 0: zarza(g, [(s*3, y-.4, 0), (s*2.2, y-.6, 1.3), (s*2.9, y-.4, 2.5), (s*2.3, y-.5, 3.9)], .08, .03, 'Tallo'); [g.poner(rosa(rnd.choice(FL), 1), TRS((s*2.5+R(-.5,.5), y-.55, R(.6, 4)), (R(60,95), 0, R(-30,30)), R(.3,.5))) for _ in range(8)]
    k.obj('Arcos cada vez más rotos', g)
    for i, (x, y) in enumerate(((3.9, 16), (-3.9, 38), (3.9, 62), (-3.9, 87), (3.9, 108))):
        g = Malla(); g.poner(pedestal(.9, .55)); g.poner(estatua(('rosa', 'reza', 'vacias', 'tapada', 'rosa')[i], False, 1 if i == 4 else 0), TRS((0, 0, .55), s=.95)); k.obj(f'Estatua del camino {i+1} (te sigue con la mirada)', g, TRS((x, y, 0), (0, 0, -90 if x > 0 else 90)))
    g = Malla()
    for i, (x, y) in enumerate(((2.6, 9), (-2.6, 31), (2.6, 45), (-2.6, 57), (2.6, 70), (-2.6, 82), (2.6, 94))):
        p = farol(g, (x, y, 0), 3.3, 180 if x > 0 else 0)
        if i < 4: k.luz(f'Luz del camino {i+1}', p, (1, .7, .42), 90 - i*18, .15)   # se van apagando
    k.obj('Faroles que se van apagando', g)

def campo(z):
    k = z.sub('4b Rosales'); libres = [(3.9, 16), (-3.9, 38), (3.9, 62), (-3.9, 87), (3.9, 108)] + [(s*2.5, y) for s in (-1, 1) for y in (25, 50, 75, 100)]
    for t in range(6):   # por tramos, para que Unity no dibuje lo que no se ve
        a, b = 4 + t*18.5, 4 + (t+1)*18.5; g = Malla(); y = a
        while y < b:
            for s in (-1, 1):
                x = 2.75
                while x < 19:
                    p = (s*(x + R(-.35, .35)), y + R(-.45, .45)); cerca = x < 4.6
                    if all(math.dist(p, l) > 1.35 for l in libres):
                        if cerca: mata(g, TRS((*p, 0), s=R(.8, 1.25)), FL, 4, det=1 if x < 3.4 else 0)
                        else: q = R(.9, 1.7); g.torno([(.55*q, 0), (.62*q, .4*q), (.3*q, .75*q), (0, .8*q)], 5, 'Seto', TRS((*p, 0), (0, 0, R(0, 70))), tapa=False); [g.poner(rosa(rnd.choice(FL), 0), TRS((p[0]+R(-.45,.45)*q, p[1]+R(-.45,.45)*q, R(.55, .8)*q), (R(-25,25), R(-25,25), 0), R(.42,.7))) for _ in range(2)]
                    x += 1.3 if x < 6 else 1.9
            y += 1.5
        k.obj(f'Rosales tramo {t+1}', g, None, False)
    g = Malla(); petalos(g, 520, lambda: (R(-1.6, 1.6), R(4, 114), .1), ('rosa', 'rosa', 'rojo')); petalos(g, 90, lambda: (R(-2, 2), R(144, 163), .1)); k.obj('Pétalos del camino', g, None, False)
    g = Malla()   # espinas y raíces que cruzan el suelo, como en la lámina del camino a la iglesia
    for i in range(26): y = 20 + i*3.7 + R(-1, 1); s = rnd.choice((-1, 1)); zarza(g, [(s*3, y, -.05), (s*1.1, y+R(-.6,.6), .1), (-s*.9, y+R(-.8,.8), .08), (-s*3, y+R(-1,1), -.05)], .05 + i*.0022, .02, 'Espina', 4, .5, 2)
    k.obj('Espinas sobre el camino', g, None, False)
    g = Malla()
    for i, (x, y, h) in enumerate(((-7.5, 13, 9), (8.5, 28, 10), (-9, 47, 11), (7.6, 55, 9), (9.4, 76, 12), (-7.2, 72, 10), (-8.6, 98, 12), (7.4, 99, 11), (-10, 28, 8), (11, 112, 12))): arbol(g, (x, y, 0), h, .34, 5, ('rosa', 'rosa', 'rojo'), 40+i)
    k.obj('Árboles torcidos', g); g = Malla()
    for x, y, h, c, s in ((-13, 21, 13, 'rosa', 5), (14, 41, 16, 'rojo', 6), (-14.5, 60, 18, 'rojo', 6.5), (15, 66, 13, 'lila', 5), (-13.6, 84, 15, 'azul', 5.5), (14, 90, 19, 'rojo', 7), (-15.5, 108, 20, 'rosa', 6.5), (21, 20, 14, 'rosa', 5), (-22, 40, 20, 'rosa', 6)): rosa_gigante(g, (x, y, -.3), h, c, s, 2.2, inclina=.55)
    k.obj('Rosas gigantes del camino', g, None, False); g = Malla()   # costillas de espina gigantes sobre el tramo final
    for y, e in ((66, 1), (80.5, 1.15), (92, 1.3), (106, 1.45)):
        for s in (-1, 1): zarza(g, [(s*6*e, y, -.5), (s*6.8*e, y+.6, 4*e), (s*4.4*e, y-.3, 7.6*e), (s*.8, y+.4, 9*e), (-s*2.6, y, 8.4*e)], .5*e, .06, 'Espina', 7, 1.3, 2.6)
    k.obj('Costillas de espina', g, None, False)

def laberinto(z):
    k = z.sub('4c Laberinto'); este = {(x, y): True for x in range(N) for y in range(N)}; norte = dict(este); vis = {(N//2, 0)}; pila = [(N//2, 0)]
    while pila:
        c = pila[-1]; op = [(c[0]+dx, c[1]+dy) for dx, dy in ((1,0),(-1,0),(0,1),(0,-1)) if 0 <= c[0]+dx < N and 0 <= c[1]+dy < N and (c[0]+dx, c[1]+dy) not in vis]
        if not op: pila.pop(); continue
        n = rnd.choice(op); vis.add(n); pila.append(n)
        if n[0] != c[0]: este[(min(n[0], c[0]), c[1])] = False
        else: norte[(c[0], min(n[1], c[1]))] = False
    lazos = 0   # unos atajos en círculo, para poder escapar de lo que te persigue
    while lazos < 5:
        d, c = rnd.choice((este, norte)), (rnd.randrange(N-1), rnd.randrange(N-1))
        if d[c]: d[c] = False; lazos += 1
    H = 3.4; w = .45; puerta = N//2; V = lambda x, y0: (X0+x*CELDA, y0)
    def h(x, j): return (j in (0, N) and x != puerta) or (0 < j < N and norte[(x, j-1)])
    def v(i, y): return i in (0, N) or este[(i-1, y)]
    for t in range(2):
        g = Malla(); rango = range(0, 4) if t == 0 else range(4, N+1)
        for j in rango:
            for x in range(N):
                if h(x, j): a = X0+x*CELDA; bloque_seto(g, a-w*R(.9,1), Y0+j*CELDA-w*R(.93,1), a+CELDA+w*R(.9,1), Y0+j*CELDA+w*R(.93,1), H + R(-.2, .2), FL, .42)
            for i in range(N+1):
                if j < N and v(i, j): bloque_seto(g, X0+i*CELDA-w*R(.93,1), Y0+j*CELDA+w*.8, X0+i*CELDA+w*R(.93,1), Y0+(j+1)*CELDA-w*.8, H + R(-.2, .2), FL, .42)
        k.obj(f'Setos del laberinto {t+1}', g)
    g = Malla(); g.cara([(X0-1, Y0, .02), (X0+N*CELDA+1, Y0, .02), (X0+N*CELDA+1, Y1, .02), (X0-1, Y1, .02)], 'Tierra'); k.obj('Suelo del laberinto', g)
    g = Malla()
    for y, l in ((Y0, -1), (Y1, 1)):
        muro_arco(g, 5, 5.2, 1.3, 2.7, 4.0, 'Piedra lavanda', TRS((0, y, 0)), True, m_int='Piedra clara'); arco(g, 2.6, 3.95, .32, 1.6, 'Piedra clara', TRS((0, y, 0)), 8, True); g.extruir([(-2.7, 0), (2.7, 0), (0, 1.9)], 1.4, 'Piedra lavanda', TRS((0, y, 5.2))); g.caja((0, y, 5.2), (5.4, 1.6, .22), 'Piedra clara'); g.poner(corazon('Piedra lisa'), TRS((0, y+l*.78, 5.95), s=(1.1, .8, 1.1)))
        for s in (-1, 1): torre(g, (s*2.9, y, 0), .75, 6, 'Piedra lavanda', .15, ventanas=False)
    k.obj('Puertas del laberinto', g)
    for i, (x, y, a, p) in enumerate(((0, N-1, 45, 'tapada'), (N-1, 2, -60, 'vacias'), (1, 2, 120, 'reza'), (5, 5, 200, 'rosa'))): g = Malla(); g.poner(pedestal(.6, .3)); g.poner(estatua(p), TRS((0, 0, .3), s=.8)); k.obj(f'Estatua del laberinto {i+1}', g, TRS((X0+(x+.5)*CELDA + .9*(1 if x > 3 else -1), Y0+(y+.5)*CELDA + .9, 0), (0, 0, a)))
    # la mecedora, el espejo tapado y otras cosas que no deberían estar en un jardín
    g = Malla(); cel = lambda x, y: Vector((X0+(x+.5)*CELDA, Y0+(y+.5)*CELDA, 0)); silla(g, cel(6, 6) + Vector((.6, .7, 0)), 220); peluche(g, cel(6, 6) + Vector((.6, .7, .47)), 220, .8); banco(g, cel(0, 3) + Vector((-.9, 0, 0)), 90); mano(g, TRS(cel(3, 3) + Vector((.9, .9, -.2)), (0, 0, 30)), 1.2, s=2); p = farol(g, cel(3, 5) + Vector((-1.2, 1.2, 0)), 3, -40); farol(g, cel(5, 1) + Vector((1.2, -1.2, 0)), 3, 130); k.obj('Objetos perdidos', g); k.luz('Último farol encendido', p, (1, .66, .4), 70, .15)
    g = Malla(); petalos(g, 200, lambda: (R(X0, -X0), R(Y0, Y1), .05), ('rojo', 'rosa', 'negro')); k.obj('Pétalos del laberinto', g, None, False)
    k.vacio('PERSEGUIDOR El Remanente aparece aquí', (0, 60, 0), forma='CONE', t=1)

def iglesia_fuera(z):
    """Se modela gigante y con el origen en su puerta: en Unity encoge cuando te acercas (ShrinkOnApproach)."""
    k = z.sub('4d Iglesia por fuera'); m, o, c = 'Madera de la iglesia', 'Madera oscura', 'Piedra lavanda'; T = TRS((0, YI, 0)); g = Malla(); d = Malla(); an, la, al = 12.0, 42.0, 21.0
    g.caja((0, la/2+1, .7), (2*an+2.4, la+3, 1.4), c)
    for s in (-1, 1):
        g.caja((s*an, la/2+1, al/2+.7), (.6, la-.2, al), m); g.caja((s*(an+4.4), la/2+3, 4.6), (.6, la-8, 9.2), m); g.caja((s*(an+2.2), 5.2, 4.6), (4.6, .6, 9.2), m)   # nave y naves laterales
        q = [(s*(an+5.2), 4.4, 8.8), (s*(an+5.2), la-.2, 8.8), (s*(an-.1), la-.2, 13), (s*(an-.1), 4.4, 13)]; g.cara(q if s > 0 else q[::-1], 'Tejas', [(0,0),(12,0),(12,2.2),(0,2.2)])
        for i in range(6):
            y = 8 + i*6; d.poner(ventana_ojival(False), T0 := TRS((s*(an+.32), y+3, 14), (0, 0, s*90), 3.4)); d.cara([(s*(an+.62), y+3+x*3.3*s, 14+q_*3.3) for x, q_ in contorno_arco(.7, 1.5, .1, 6, True)[0]], 'Vitral rosa' if i % 2 else 'Vitral azul')
            g.tubo([(s*(an+7.2), y, 0), (s*(an+6.2), y, 7.5), (s*(an+3.4), y, 14.5), (s*(an+.2), y, 18.5)], [.9, .75, .55, .4], 5, o); d.cono(4, .55, 3.4, 'Tejas', TRS((s*(an+6.2), y, 7.5)))
    g.caja((0, la+1, al/2+.7), (2*an, .6, al), m)
    # fachada con portal en arco
    muro_arco(g, 2*an, al, .8, 5.2, 9.6, m, TRS((0, 0, 0)), True, 10); g.extruir([(-an, al), (an, al), (0, al+15)], .8, m)
    for i, (e, y) in enumerate(((0, -.6), (.6, -1.1), (1.3, -1.6))): arco(g, 5.1+e*2, 9.55+e*1.2, .5, .7, o if i % 2 else 'Dorado', TRS((0, y, 0)), 10, True)
    P = contorno_arco(5.2, 9.6, .1, 10, True)[0]; d.cara([(x, .1, q) for x, q in P], 'Puerta encendida')
    for s in (-1, 1): d.caja((s*2.35, -.7, 4.2), (2.5, .22, 8.2), 'Puerta rosa', (0, 0, s*-62)); [d.caja((s*2.35, -.8, q), (2.2, .3, .25), 'Hierro', (0, 0, s*-62)) for q in (1.4, 4.2, 6.6)]
    d.torno([(3.7, 0), (3.7, .5), (3.1, .7)], 20, 'Dorado', TRS((0, -.35, 18.4), (90, 0, 0)), tapa=False); d.cara([(3.2*cos(2*pi*i/20), -.95, 18.4+3.2*sin(2*pi*i/20)) for i in range(20)], 'Roseton', [(.5+.5*cos(2*pi*i/20), .5+.5*sin(2*pi*i/20)) for i in range(20)])
    for x in (-8.2, 8.2): d.poner(ventana_ojival(False), TRS((x, -.42, 9), s=4.6)); d.cara([(x + a*4.4, -.8, 9 + q*4.4) for a, q in contorno_arco(.7, 1.5, .1, 6, True)[0]], 'Vitral rosa')
    # tejado combado con costillas
    for i in range(8):
        a, b = -1.2 + i*(la+3)/8, -1.2 + (i+1)*(la+3)/8; f = lambda y: sin(y*.16) * 1.1
        A, B = ([(-an-1.4, y, al-.8), (-an*.5, y, al+7.2+f(y)*.4), (f(y), y, al+16.4+f(y)), (an*.5, y, al+7.2+f(y)*.4), (an+1.4, y, al-.8)] for y in (a, b)); s = [0, 4, 8, 12, 16]
        for j in range(4): q = [A[j], A[j+1], B[j+1], B[j]]; g.cara(q[::-1], 'Tejas', [(b/3, s[j]/3), (b/3, s[j+1]/3), (a/3, s[j+1]/3), (a/3, s[j]/3)])
        d.cono(4, .22, 2.6, 'Dorado', TRS((f(a), a, al+16.2+f(a)))); d.tubo([A[0], A[1], A[2], A[3], A[4]], .22, 4, o)
    # la torre altísima y un poco torcida, con reloj sin agujas y campanario abierto
    niv = [Vector((sin(i/6*2.6)*1.3, 6.5, al-2 + i*7)) for i in range(5)]; g.tubo(niv, [4.6, 4.4, 4.2, 4.1, 4.0], 8, m); t = niv[-1]; g.torno([(4.0, 0), (5.2, .8), (5.2, 1.5)], 8, o, TRS(t))
    for i in range(8): a = 2*pi*(i+.5)/8; columna(g, t + Vector((4.1*cos(a), 4.1*sin(a), 1.5)), 7, .45, o)
    d.torno([(0, 4.4), (.7, 4.2), (1.0, 3.0), (1.3, 1.6), (1.9, 1.0), (1.8, .9)][::-1], 10, 'Dorado', TRS(t + Vector((0, 0, 2.2))), tapa=False); g.torno([(5.2, 0), (5.2, .8)], 8, o, TRS(t + Vector((0, 0, 8.5))), base=True)
    b = t + Vector((0, 0, 9.3)); g.tubo([b, b+Vector((.3, 0, 6)), b+Vector((1.1, 0, 15)), b+Vector((1.5, 0, 25))], [5.3, 3.1, 1.2, .1], 8, 'Tejas'); q = b + Vector((1.5, 0, 24.5)); d.tubo([q, q+Vector((0,0,7))], .22, 4, 'Dorado'); d.caja(q+Vector((0,0,4.8)), (3.2, .4, .4), 'Dorado'); d.torno([(1.3,-.14),(1.5,-.14),(1.5,.14),(1.3,.14)], 14, 'Dorado', TRS(q+Vector((0,0,4.8)), (90,0,0)), tapa=False)
    for i in range(4): a = pi/2*i; T0 = Matrix.Translation(b) @ Matrix.Rotation(a, 4, 'Z'); torre(d, T0 @ Vector((4.4, 0, -.6)), .9, 4.6, o, .2, ventanas=False)
    d.torno([(2.0, 0), (2.0, .3)], 16, 'Porcelana', TRS(niv[2] + Vector((0, -4.1, 0)), (90, 0, 0))); d.torno([(2.0, .2), (2.35, .2), (2.35, .5), (2.0, .5)], 16, 'Dorado', TRS(niv[2] + Vector((0, -4.1, 0)), (90, 0, 0)), tapa=False)
    for i in range(12): a = 2*pi*i/12; d.caja(niv[2] + Vector((1.65*cos(a), -4.45, 1.65*sin(a))), (.12, .1, .36), 'Vacio', (0, 90-math.degrees(a), 0))
    for s, h, tw in ((-1, 25, -1.6), (1, 21, 1.4)): torre(g, (s*(an+.6), .6, 0), 2.7, h, m, tw)
    torre(g, (-7, 34, al+4), 1.8, 15, m, -1.2); torre(g, (7.5, 27, al+4), 1.5, 12, m, 1.1)
    k.obj('Iglesia - estructura', g, T); k.obj('Iglesia - vitrales, puerta y dorados', d, T, False); g = Malla()   # las rosas se la están comiendo
    for s, pts in ((-1, [(-11, -1, 0), (-12.6, -1.6, 6), (-9, -.9, 11), (-10.6, -1, 17), (-6, -1, 23)]), (1, [(12, -1.5, 0), (9.6, -1, 5), (11.5, -1.2, 12), (7, -1, 16.5), (8, -.9, 22), (3.6, -.9, 26)]), (1, [(6, -1, 0), (4.6, -2.3, 5), (3.8, -2.5, 10), (0, -2.5, 12.6), (-4, -2.4, 9.6), (-5.2, -2, 4)])):
        zarza(g, pts, .5, .16, 'Espina', 6, 1.6, 2.4, 6)
        for p in suave(pts, 7): prob(.62) and g.poner(rosa(rnd.choice(['rojo', 'rosa', 'rosa']), 1), TRS(p + Vector((R(-.6,.6), -.4, R(-.5,.5))), (R(65,100), 0, R(-25,25)), R(1.0, 2.1)))
    k.obj('Iglesia - zarzas y rosas', g, T, False); k.vacio('PIVOTE iglesia (encoge al acercarte)', (0, YI, 0), forma='ARROWS', t=3); k.vacio('PORTAL puerta de la iglesia', (0, YI-1.5, 1.2), forma='CUBE', t=1.1)
    k.luz('Luz de la puerta', (0, YI-4, 5), (1, .5, .64), 1300, 1.5); k.luz('Luz del rosetón', (0, YI-5, 18), (1, .55, .7), 1500, 2)
    g = Malla()   # rosales y cipreses del último tramo
    for y in range(146, 163, 2):
        for s in (-1, 1): mata(g, TRS((s*R(2.6, 3.4), y, 0), s=R(.8, 1.2)), FL, 5); [mata(g, TRS((s*R(4.4, 14), y+R(-1, 1), 0), s=R(.9, 1.5)), FL, 3, det=0) for _ in range(5)]
    for s in (-1, 1): topiario(g, (s*5.2, 160, 0), 4.4, 1); topiario(g, (s*7.8, 151, 0), 3.8, 2)
    k.obj('Rosales de la iglesia', g, None, False)

def construir(s):
    z = Zona('4 Camino, laberinto e iglesia', s); suelo(z); campo(z); laberinto(z); iglesia_fuera(z)
    cielo(z, (52, 292, 128), (0, 20, 2), 46, ((-62, 270, 118), 26), [(sg*R(30, 48), 18 + i*17, R(9, 22)) for i, sg in enumerate((1, -1, 1, -1, 1, -1, 1, -1))], 18, (0, 80, 0), 560, .72)
    c = z.sub('4e Cámaras'); c.camara('Camino - la llegada', (2.6, -.4, 2.3), (-.6, 30, 7.4), 22); c.camara('Camino - teleobjetivo', (1.1, 66, 1.7), (0, 120, 13.5), 34); c.camara('Camino - de lado', (11, 40, 6.5), (-4, 58, 2.4), 22); c.camara('Laberinto - desde arriba', (15.5, 106, 17), (-1, 131, 0), 21); c.camara('Laberinto - puerta', (.9, 105.5, 2.0), (-.2, 118, 5.4), 20); c.camara('Iglesia - al salir del laberinto', (2.4, 145.6, 1.5), (-.4, 165, 15.5), 16)
    v = c.camara('Vista desde el marco', (0, 1.2, 2.4), (0, 60, 7.2), 30); return z
