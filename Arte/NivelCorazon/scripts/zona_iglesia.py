"""La iglesia por dentro: enorme, con cuartos que no deberían estar ahí, la arena del Remanente y el sapo."""
from piezas import *
from zona_plaza import RUTAS, mano, niebla_baja
MI, MO = 'Madera de la iglesia', 'Madera oscura'
AN, AL, LA = 15.0, 34.0, 112.0   # medio ancho de la nave, altura y largo
SALAS = {(-1, 2): 0, (1, 3): 0, (-1, 5): 2.5, (1, 6): 4.5}   # (lado, tramo): altura del suelo de cada cuarto

def nervio(g, y, r=.55, m=MO, s0=(-1, 1), hasta=1):
    for s in s0:
        c = [(s*AN, y, 17), (s*(AN-1.2), y, 23), (s*(AN*.62), y, 29.5), (s*AN*.25, y, 33.2), (0, y, 34.6)]; g.tubo(suave(c, 3)[:int(13*hasta)], r, 6, m)

def pilar(g, x, y, z0=-1, rosa_c='rosa'):
    """Pilar que a media altura se vuelve árbol."""
    g.torno([(1.9, z0), (1.9, z0+1), (1.5, z0+1.5), (1.35, z0+3), (1.1, 11), (1.25, 16), (1.6, 17.4), (1.6, 18)], 8, MI, TRS((x, y, 0)), pi/8)
    for i in range(8): a = 2*pi*i/8; g.tubo([(x+1.1*cos(a), y+1.1*sin(a), z0+1.5), (x+.95*cos(a), y+.95*sin(a), 10), (x+1.2*cos(a), y+1.2*sin(a), 17)], .2, 4, MO)

def banco_iglesia(g, p, l=5.6, ang=0, m=MI):
    M = g.T; g.T = M @ TRS(p, (0, 0, ang)); g.caja((0, 0, .48), (l, .5, .08), m); g.caja((0, -.28, .85), (l, .07, .8), m, (8, 0, 0)); g.caja((0, .1, .24), (l-.4, .06, .4), m)
    for x in (-l/2, l/2): g.extruir([(-.32, 0), (.34, 0), (.34, .5), (.1, .62), (-.16, 1.36), (-.34, 1.36)], .1, MO, TRS((x, 0, 0), (0, 0, 90)))
    g.T = M; return g

def sapo(g, T):
    """El sapo del corazón: chico, redondo y tierno."""
    M = g.T; g.T = M @ T; m = 'Piel de sapo'; b = lambda c, k, m=m, n=9, r=(0,0,0): g.torno([(0,-1),(.6,-.82),(.95,-.35),(1,.05),(.8,.55),(.45,.88),(0,1)], n, m, TRS(c, r, k), tapa=False)
    b((0, .06, .34), (.42, .44, .34)); b((0, -.2, .52), (.35, .3, .24)); b((0, -.14, .27), (.33, .34, .25), 'Tela')
    for s in (-1, 1):
        b((s*.2, -.22, .74), (.115, .115, .125)); b((s*.21, -.31, .76), (.066, .045, .078), 'Vacio', 7); g.caja((s*.21-.02, -.353, .79), (.022, .01, .026), 'Luz blanca')
        b((s*.36, .18, .2), (.17, .28, .2)); b((s*.38, -.06, .06), (.13, .22, .05)); b((s*.22, -.36, .13), (.07, .08, .16)); 
        for d in (-1, 0, 1): b((s*.22+d*.055, -.46, .03), (.03, .06, .025), m, 5); b((s*.4+d*.06, -.28, .03), (.035, .07, .03), m, 5)
        b((s*.25, -.43, .55), (.05, .02, .035), 'Petalo rosa', 6)
    g.tubo([(-.22, -.44, .54), (-.1, -.505, .50), (.1, -.505, .50), (.22, -.44, .54)], .011, 3, 'Vacio'); g.torno([(.15, 0), (.17, .06)], 9, 'Dorado', TRS((0, -.06, .77)), tapa=False)
    for i in range(7): a = 2*pi*i/7; g.cono(3, .035, .12, 'Dorado', TRS((.165*cos(a), -.06+.165*sin(a), .82)))
    g.T = M; return g

def nave(z):
    k = z.sub('5a Nave'); g = Malla(); v = Malla(); d = Malla(); n = 14; p = LA/n
    # muros con ventanales: por fuera la iglesia medía diez veces menos
    salas = SALAS
    for s in (-1, 1):
        for i in range(n):
            y = i*p + p/2
            if (s, i) in salas:   # el hueco empieza a la altura del cuarto
                z0 = SALAS[(s, i)]; g.caja((s*(AN+.4), y, (z0-13)/2), (.8, p, z0+13), MI); muro_arco(g, p, 18-z0, .8, 6, 4.5, MI, TRS((s*(AN+.4), y, z0), (0, 0, 90*s)), n=10)
            else: g.caja((s*(AN+.4), y, 2.5), (.8, p, 31), MI)
            muro_arco(g, p, 12, .8, 3.4, 9.6, MI, TRS((s*(AN+.4), y, 18), (0, 0, 90*s)), True); v.cara([(s*(AN+.3), y+x*1 , 18+q) for x, q in contorno_arco(3.4, 9.6, .1, 8, True)[0]][::s], 'Vitral azul' if (i // 2) % 2 else 'Vitral rosa', [(x/3, q/3) for x, q in contorno_arco(3.4, 9.6, .1, 8, True)[0]][::s])
            if (s, i) not in salas and i < 12: arco(d, 3.6, 8.6, .35, .5, MO, TRS((s*(AN-.1), y, 2), (0, 0, 90*s)), 8, True); v.cara([(s*(AN-.06), y+x, 2+q) for x, q in contorno_arco(3.6, 8.6, .1, 8, True)[0]][::s], 'Vitral azul' if i % 2 else 'Vitral rosa', [(x/3, q/3) for x, q in contorno_arco(3.6, 8.6, .1, 8, True)[0]][::s])
            g.caja((s*(AN-.2), y, 17.4), (.9, p, .7), MO)
        for i in range(n+1):
            if not any((s, j) in salas and abs(i - j - .5) < .4 for j in range(n)): pilar(g, s*(AN-1.1), i*p, -10)
    for i in range(n+1): nervio(d, i*p)
    for s in (-1, 1):   # bóveda
        C_ = suave([(s*AN, 0, 29.8), (s*(AN*.72), 0, 31.5), (s*AN*.3, 0, 34.6), (0, 0, 35.6)], 2)
        for i in range(n):
            for a, b in zip(C_, C_[1:]): q = [(a.x, i*p, a.z), (a.x, (i+1)*p, a.z), (b.x, (i+1)*p, b.z), (b.x, i*p, b.z)]; g.cara(q[::s], MO)
    g.caja((0, LA+.4, 14), (2*AN+2, .8, 46), MI); muro_arco(g, 2*AN+2, 39, .8, 3, 4.6, MI, TRS((0, -.4, -3)), True)
    k.obj('Muros de la nave', g); k.obj('Vitrales de la nave', v, None, False); k.obj('Nervios y arcos', d, None, False)
    # rosetón gigante del fondo y rosas que bajan de la bóveda
    d = Malla(); Y = LA-.25; d.cara([(7.4*cos(2*pi*i/24), Y, 20.5+7.4*sin(2*pi*i/24)) for i in range(24)][::1], 'Roseton', [(.5+.5*cos(2*pi*i/24), .5+.5*sin(2*pi*i/24)) for i in range(24)]); d.torno([(7.3, 0), (7.3, .6), (8.4, .6), (8.4, 0)], 24, 'Dorado', TRS((0, Y+.1, 20.5), (90, 0, 0)), tapa=False)
    for i in range(8): a = 2*pi*i/8; d.tubo([(1.5*cos(a), Y-.2, 20.5+1.5*sin(a)), (7.5*cos(a), Y-.2, 20.5+7.5*sin(a))], .14, 4, MO)
    for s in (-1, 1): zarza(d, [(s*13, LA-1, 0), (s*10, LA-1.4, 8), (s*11.5, LA-1, 16), (s*8.5, LA-1.2, 24), (s*3, LA-1, 30)], .6, .15, 'Espina', 6, 1.6, 2.6, 6)
    for _ in range(46): a = R(0, 6.28); q = R(8.2, 10.6); d.poner(rosa(rnd.choice(['rosa', 'rojo', 'rosa', 'azul']), 1), TRS((q*cos(a), LA-.9, 20.5+q*sin(a)), (R(70,100), 0, R(-20,20)), R(1.0, 2.2)))
    k.obj('Rosetón y rosas', d, None, False)
    # el pórtico: aquí todavía parece una iglesia normal
    g = Malla(); g.caja((0, 15, -.25), (2*AN, 30, .5), MO); g.caja((0, 15, .015), (3.2, 30, .03), 'Terciopelo'); g.caja((0, 30, -1.2), (2*AN, .5, 2.4), MI); k.obj('Suelo del pórtico', g); g = Malla()
    for i in (0, 1, 2, 3, 4, 6, 7, 8):   # sin la fila que tapaba el paso a la cocina
        for s in (-1, 1): banco_iglesia(g, (s*5.6, 6 + i*2.5, 0), 6.4, 180 + R(-2, 2)*(i > 5)*4)
    k.obj('Bancos', g); g = Malla()   # los mismos bancos siguen bajando hasta perderse en la niebla
    for i in range(20):
        for s in (-1, 1):
            for x in (4.6, 10.8): banco_iglesia(g, (s*x + R(-.3,.3), 32.5 + i*3.6, -9 - i*.25 + R(-.5,.5)), 5.6, 180 + R(-14, 14))
    k.obj('Bancos hundidos', g, None, False); niebla_baja(k, -14, 34, 14, 108, -10.5, 26, 'Niebla de la nave', 'Nube de la nave')
    g = Malla(); marco_espejo(g, TRS((12.2, 12, 0), (0, 0, -90))); k.obj('Espejo del laboratorio', g); k.vacio('ESPEJO (muestra el laboratorio 2 segundos)', (11, 12, 1.6), forma='CUBE', t=1)
    g = Malla()
    for x in (-2.4, 2.4):
        for y in (4, 10, 16, 22): g.torno([(.3,0),(.3,.08),(.05,.2),(.05,1.5),(.16,1.6)], 6, 'Dorado', TRS((x, y, 0))); velas(g, (x, y, 1.6), 3, .09)
    for y in (9, 23, 41, 57): lampara(g, (0, y, 13 if y < 30 else 16))
    k.obj('Candelabros y lámparas', g, None, False)
    for y in (9, 23, 41, 57): k.luz(f'Lámpara de la nave {y}', (0, y, 12 if y < 30 else 15), (1, .68, .42), 900, .8)
    for i, y in enumerate((20, 48, 76, 100)): k.luz(f'Luz de los vitrales {i+1}', (0, y, 25), ((.62, .7, 1), (1, .62, .8))[i % 2], 3400, 4)
    k.vacio('INICIO jugador (iglesia)', (0, 2, 0), forma='SINGLE_ARROW', t=1.8)

def lampara(g, p, r=2.2):
    x, y, z = p; cadena(g, (x, y, z+.6), (x, y, 34), .6, r=.12); g.torno([(r-.16,-.1),(r+.08,-.1),(r+.08,.12),(r-.16,.12)], 12, 'Hierro', TRS(p), tapa=False)
    for i in range(12):
        a = 2*pi*i/12; q = Vector((x+r*cos(a), y+r*sin(a), z+.1)); g.prisma(5, .07, .06, .36, 'Tela', TRS(q)); g.cono(4, .045, .2, 'Luz calida', TRS(q+Vector((0,0,.36)))); i % 3 == 0 and g.tubo([q, (x, y, z+1.6)], .04, 4, 'Hierro'); g.cono(3, .07, .5, 'Hierro', TRS(q - Vector((0,0,.1)), (180, 0, 0)))

def marco_espejo(g, T):
    """Un espejo viejo cuyo reflejo no es la iglesia: tubos, azulejos y una camilla."""
    M = g.T; g.T = M @ T; marco_dorado(g, w=2.4, h=3.4); g.plano(2.4, 3.4, 'Azulejo', TRS((0, 1.6, .1))); g.cara([(-1.2, 1.6, .1), (-1.2, 0, .1), (1.2, 0, .1), (1.2, 1.6, .1)][::-1], 'Suelo de hospital')
    for s in (-1, 1): q = [(s*1.2, 0, .1), (s*1.2, 1.6, .1), (s*1.2, 1.6, 3.5), (s*1.2, 0, 3.5)]; g.cara(q if s < 0 else q[::-1], 'Azulejo')
    for x in (-.75, .75): g.torno([(.32,0),(.32,.16),(.27,.2)], 8, 'Hierro', TRS((x, 1.1, .1)), tapa=False); g.prisma(8, .26, .26, 1.9, 'Vidrio', TRS((x, 1.1, .3))); g.torno([(.27,0),(.32,.05),(.32,.2),(.1,.34)], 8, 'Hierro', TRS((x, 1.1, 2.2))); g.tubo([(x, 1.1, 2.5), (x*.8, 1.3, 3), (x*.3, 1.3, 3.45)], .06, 5, 'Hierro'); g.tubo([(x, 1.1, .7), (x, 1.1, 1.5), (x, 1.1, 1.75)], [.12, .15, .02], 6, 'Jugador'); g.torno([(0,0),(.09,.08),(.09,.18),(0,.27)], 6, 'Jugador', TRS((x, 1.1, 1.68)))
    g.cara([(-1.2, 1.6, 3.6), (1.2, 1.6, 3.6), (1.2, 0, 3.6), (-1.2, 0, 3.6)], 'Azulejo'); g.caja((0, 1.68, 1.85), (2.5, .04, 3.6), 'Azulejo'); g.caja((0, .8, 3.46), (.9, .3, .05), 'Luz blanca'); g.T = M

def salas(z):
    """Cocina, hospital, aula y un cuarto de niño: cada una enseña una mezcla de habilidades."""
    k = z.sub('5b Cuartos que no deberían estar'); p = LA/14
    def cuarto(nombre, s, i, z0, suelo, pared, hondo=9, alto=5.2, ancho=7.4):
        y = i*p + p/2; g = Malla(); g.T = TRS((s*(AN+.8), y, z0), (0, 0, -90 if s > 0 else 90)); a = ancho/2
        g.cara([(-a, 0, 0), (a, 0, 0), (a, hondo, 0), (-a, hondo, 0)], suelo); g.cara([(-a, hondo, alto), (a, hondo, alto), (a, 0, alto), (-a, 0, alto)], 'Tela'); g.cara([(-a, hondo, 0), (a, hondo, 0), (a, hondo, alto), (-a, hondo, alto)], pared)
        g.cara([(-a, 0, 0), (-a, hondo, 0), (-a, hondo, alto), (-a, 0, alto)], pared); g.cara([(a, hondo, 0), (a, 0, 0), (a, 0, alto), (a, hondo, alto)], pared); g.caja((0, -1.2, -.15), (6, 2.6, .3), MO); g.caja((0, -.2, -2), (6, .8, 3.8), MI)
        return g, y
    # cocina encendida
    g, y = cuarto('Cocina', -1, 2, 0, 'Suelo de hospital', 'Papel tapiz'); mesa(g, (0, 4, 0), 2.6, 1.4, .78, 6)
    for x, yy, a in ((0, 2.8, 180), (-1.7, 4, 90), (1.8, 4.1, -90), (0, 5.3, 8)): silla(g, (x, yy, 0), a + R(-9, 9))
    for i in range(4): x = -2.8 + i*1.25; g.caja((x, 8.4, .45), (1.2, .9, .9), 'Puerta blanca', uv1=True); g.caja((x, 8.35, .93), (1.24, 1, .07), 'Piedra clara'); g.caja((x, 8.65, 2.4), (1.2, .5, 1.1), 'Puerta rosa')
    g.caja((2.7, 8.4, .5), (1.3, 1, 1), 'Hierro'); [g.torno([(.2,0),(.2,.03)], 8, 'Vacio', TRS((2.7+a*.3, 8.4+b*.24, 1.0))) for a in (-1, 1) for b in (-1, 1)]; g.torno([(.2,0),(.26,.3)], 8, 'Dorado', TRS((2.4, 8.2, 1.03)), m_tapa='Vacio')
    for i in range(5): g.torno([(.05,0),(.17,.03)], 8, 'Ceramica', TRS((R(-1, 1), 4+R(-.5,.5), .78))); 
    g.torno([(.7, 0), (.12, .45)], 10, 'Terciopelo', TRS((0, 4, 2.9)), tapa=False); g.tubo([(0, 4, 3.3), (0, 4, 5.2)], .03, 4, 'Hierro'); g.torno([(0,-.1),(.13,0),(0,.12)], 6, 'Luz calida', TRS((0, 4, 3.0)), tapa=False); peluche(g, (0, 5.25, .47), 0, .8); w = g.T @ Vector((0, 4, 2.6)); k.obj('Cocina', g); k.luz('Luz de la cocina', w, (1, .72, .42), 260, .2)
    # pasillo blanco de hospital, demasiado hondo
    g, y = cuarto('Hospital', 1, 3, 0, 'Suelo de hospital', 'Azulejo', 26)
    for i in range(6): g.caja((0, 2.5+i*4.2, 5.1), (1.9, .5, .08), 'Luz blanca' if i % 3 != 1 else 'Porcelana')
    for i in range(4): cama(g, (-2.7, 4+i*5.4, 0), 90, 'Tela'); cama(g, (2.7, 6.5+i*5.4, 0), -90, 'Tela'); g.tubo([(-1.5, 5.2+i*5.4, 0), (-1.5, 5.2+i*5.4, 2.1), (-1.8, 5.2+i*5.4, 2.1)], .03, 4, 'Hierro'); g.caja((-1.85, 5.2+i*5.4, 1.85), (.16, .06, .34), 'Vidrio')
    g.caja((0, 25.9, 1.5), (1.7, .12, 3), 'Vacio'); arco(g, 1.8, 3.1, .2, .3, 'Hierro', TRS((0, 25.85, 0))); [g.tubo([(s*3.4, 0, 4.5), (s*3.4, 26, 4.5)], .13, 6, 'Hierro') for s in (-1, 1)]; g.tubo([(3.1, 0, 4.8), (3.1, 26, 4.8)], .08, 5, 'Dorado'); w = [g.T @ Vector((0, q, 4.6)) for q in (3, 12, 21)]; k.obj('Pasillo de hospital', g); [k.luz(f'Luz del hospital {i+1}', q, (.85, .94, 1), 240, .4) for i, q in enumerate(w)]
    # aula vacía
    g, y = cuarto('Aula', -1, 5, 2.5, 'Madera', 'Papel tapiz', 11, 5.4)
    for i in range(3):
        for j in range(3): x, yy = -2.1 + i*2.1, 3 + j*2.2; mesa(g, (x, yy, 0), 1.1, .6, .72, R(-4,4)); silla(g, (x, yy-.7, 0), 180 + R(-15, 15))
    g.caja((0, 10.9, 2.2), (4.6, .1, 2.3), 'Dorado'); g.plano(4.3, 2.0, 'Pizarra', TRS((0, 10.83, 1.2))); mesa(g, (0, 9.6, 0), 1.9, .8, .8); g.poner(rosa('rojo', 1), TRS((.5, 9.6, .82), s=.4)); peluche(g, (-2.1, 6.7, .47), 180, .7); w = g.T @ Vector((0, 5, 4.6)); k.obj('Aula', g); k.luz('Luz del aula', w, (.8, .86, 1), 260, .5)
    # cuarto con luz de luna: una cama y nada más
    g, y = cuarto('Dormitorio', 1, 6, 4.5, 'Madera', 'Papel tapiz', 8, 4.6); cama(g, (-2.2, 5.6, 0), 0, 'Estandarte azul', w=1.4); g.plano(1.5, 1.9, 'Luz blanca', TRS((1.4, 7.95, 1.4))); g.caja((1.4, 7.9, 2.35), (.07, .1, 1.9), 'Madera'); g.caja((1.4, 7.9, 2.35), (1.5, .1, .07), 'Madera'); [g.caja((1.4+s*1.0, 7.8, 2.3), (.5, .14, 2.4), 'Tela') for s in (-1, 1)]; mesa(g, (2.7, 5.6, 0), .7, .7, .65); g.torno([(.2,.7),(.1,1.0)], 7, 'Luz calida', TRS((2.7, 5.6, 0)), tapa=False); peluche(g, (.4, 5, 0), 200, 1); w = g.T @ Vector((1.2, 6, 2.6)); k.obj('Dormitorio', g); k.luz('Luz de luna', w, (.75, .84, 1), 220, .4)

def travesia(z):
    """El suelo se cayó: bancos, lámparas y escaleras que flotan mezclan las cuatro habilidades."""
    k = z.sub('5c Travesía'); m = MI; F = []
    def isla_m(i, x, y, h, sx, sy, estilo):
        g = Malla(); g.caja((0, 0, -.15), (sx, sy, .3), MO); g.caja((0, 0, -.4), (sx*.86, sy*.86, .24), MI); g.torno([(0, -3.2), (min(sx, sy)*.2, -2), (min(sx, sy)*.42, -.5)], 6, MO, None, .4, tapa=False)
        if estilo == 'banco': banco_iglesia(g, (0, sy*.32, 0), sx*.8, 180)
        if estilo == 'columna': columna(g, (sx*.32, sy*.3, 0), 3.4, .3, MO, rota=True); velas(g, (-sx*.34, sy*.34, 0), 6, .25)
        if estilo == 'espinas': [zarza(g, [(sx*.45*s, sy*.3, -.3), (sx*.5*s, sy*.42, 1.2), (sx*.2*s, sy*.44, 2.3)], .11, .02, 'Espina') for s in (-1, 1)]
        for _ in range(5): mata(g, TRS((R(-.45,.45)*sx, rnd.choice((-1, 1))*sy*.46, -.1), s=.4), ('rosa', 'rojo', 'azul'), 3, det=0)
        k.obj(f'Tarima flotante {i}', g, TRS((x, y, h))); q = (x, y, h, sx, sy); F.append(q); return q
    a = isla_m(1, -3.4, 33.6, .8, 4, 3.4, 'banco'); b = isla_m(2, -7.8, 38.2, 2.0, 4, 4, 'columna'); c = isla_m(3, -10.4, 44, 2.5, 4.4, 4.4, ''); d = isla_m(4, 1.4, 44.8, 2.8, 4, 4, 'espinas'); e = isla_m(5, 9.8, 48.8, 4.2, 4.6, 4.4, 'columna'); f = isla_m(6, 4.4, 60.6, 3.0, 4.4, 4.2, 'banco'); h = isla_m(7, -4.6, 65.2, 4.0, 4.2, 4.2, 'espinas')
    RUTAS['Iglesia: subida'] = ('salto', [(-3.4, 29, 0, 5, 2), a, b, c]); RUTAS['Iglesia: Parpadeo'] = ('parpadeo', [c, d]); RUTAS['Iglesia: Hilo'] = ('hilo', [d, e]); RUTAS['Iglesia: planeo'] = ('planeo', [e, f]); RUTAS['Iglesia: Parpadeo 2'] = ('parpadeo', [f, h]); RUTAS['Iglesia: a la arena'] = ('salto', [h, (-3.4, 71.3, 4, 5, 3)])
    g = Malla(); g.poner(corazon(), TRS(s=.9)); k.obj('Latido para el Hilo (iglesia)', g, TRS((5.6, 46.4, 10)), False); g = Malla(); g.tubo([(5.6, 46.4, 10.2), (5.8, 46.5, 20), (5.6, 46.4, 34)], .06, 4, 'Hilo rojo'); k.obj('Hilo del latido (iglesia)', g, None, False); k.luz('Luz del latido (iglesia)', (5.6, 46.2, 9.8), (1, .22, .32), 420, .3); k.vacio('GANCHO iglesia', (5.6, 46.4, 10), forma='SPHERE', t=.7); k.vacio('VIENTO iglesia', (8, 54, 0), (0, 0, 0), 'SINGLE_ARROW', 4)
    g = Malla()   # escaleras que cuelgan de la nada y trozos del suelo cayendo
    for x, y, zz, a, n in ((-11.6, 56, 9, 30, 9), (11.6, 38, 11, -20, 8), (3, 53, 15, 200, 10), (-6, 73, 15, 70, 8)): escalera(g, (x, y, zz), a, n, 1.8, .36, .26, MO, False); T = TRS((x, y, zz), (0, 0, a)); [g.tubo([T @ Vector((s*.9, i*.36, i*.26+.2)), (x + R(-1, 1), y + R(-1, 1), 33)], .03, 3, 'Hierro', puntas=False) for s in (-1, 1) for i in (1, n-1)]
    for i in range(34): x, y, zz = R(-13, 13), R(32, 68), R(-7, -1.5); g.caja((x, y, zz), (R(.5, 2), R(.4, 1.4), .2), rnd.choice([MO, MI, 'Terciopelo']), (R(-50, 50), R(-50, 50), R(0, 90)))
    k.obj('Escaleras colgadas y escombros', g, None, False)

def arena_y_altar(z):
    k = z.sub('5d Arena y altar del sapo'); h = 4.0; yc = 82.0; r = 12.4; g = Malla(); T = TRS((0, yc, 0)); n = 24
    g.torno([(0, -8), (r*.3, -5), (r*.75, 0), (r, h-1.2), (r+.3, h-.5), (r+.3, h)], n, MO, T, tapa=False); g.torno([(r+.3, h), (9, h), (8.6, h+.02), (4.2, h+.02), (3.9, h), (0, h)], n, 'Losas', T, tapa=False)
    for r0, r1, mm in ((8.6, 9.0, 'Dorado'), (3.9, 4.2, 'Dorado'), (0, 1.2, 'Piedra rosa')): g.torno([(r1, h+.03), (r0, h+.03)], n, mm, T, tapa=False)
    for i in range(8): a = 2*pi*i/8; g.caja((6.4*cos(a), yc+6.4*sin(a), h+.02), (4.4, .3, .03), 'Dorado', (0, 0, math.degrees(a)))
    g.caja((-3.4, 71.0, h-.2), (5, 3.4, .4), MO); g.caja((0, 98, h-.2), (18, 9, .4), MO); k.obj('Arena del Remanente', g); g = Malla()
    for i in range(n):
        a = 2*pi*(i+.5)/n; q = (12.1*cos(a), yc+12.1*sin(a))
        if abs(q[0]) < 6.4 and i > 12 or (i in (4, 5, 6, 7)): continue
        if i % 2: g.torno([(.26,h),(.26,h+.1),(.06,h+.25),(.06,h+1.9),(.2,h+2.0)], 6, 'Dorado', TRS((*q, 0))); velas(g, (*q, h+2.0), 5, .13)
        else: zarza(g, [(*q, h-1), (q[0]*1.06, yc+(q[1]-yc)*1.06, h+2.2), (q[0]*.95, yc+(q[1]-yc)*.95, h+4.4), (q[0]*1.03, yc+(q[1]-yc)*1.03, h+R(5.5, 7.5))], .3, .04, 'Espina', 6, .7, 2.8); g.poner(rosa('negro', 1), TRS((*q, h+R(.4, 2)), (R(-40, 40), R(-40, 40), 0), 1))
    k.obj('Velas y espinas de la arena', g, None, False)
    k.vacio('JEFE El Remanente', (0, yc+4, h), forma='CONE', t=1.4); k.bola('PELEA arena final', (0, yc, h+1), 9)
    # el altar del sapo
    g = Malla()
    for i in range(6): g.caja((0, 96.2 + i*.55 + 3.4, h + .11 + i*.22), (12 - i*1.0, 6.8, .22), 'Piedra clara' if i % 2 else 'Piedra rosa')
    top = h + 6*.22; g.caja((0, 103.2, top+.65), (4.6, 1.6, 1.3), 'Piedra lisa'); g.caja((0, 103.2, top+1.38), (5.1, 2.0, .18), 'Piedra clara'); g.plano(2.2, 1.1, 'Estandarte rosa', TRS((0, 102.38, top+.1)))
    k.obj('Altar', g); g = Malla(); s = top + 1.47; g.torno([(.55,0),(.72,.12),(.66,.26),(.5,.3)], 9, 'Terciopelo', TRS((0, 103.1, s))); [g.torno([(0,-.07),(.07,0),(0,.07)], 5, 'Dorado', TRS((.7*cos(2*pi*i/4+.8), 103.1+.7*sin(2*pi*i/4+.8), s+.13)), tapa=False) for i in range(4)]
    for x in (-2.0, 2.0): velas(g, (x, 103.1, s), 9, .32)
    for i in range(20): a = R(0, 6.28); g.poner(rosa(rnd.choice(['rojo', 'rosa', 'azul']), 1), TRS((R(-2.4, 2.4), 102.35, top + R(.9, 1.45)), (R(60, 95), 0, R(-25, 25)), R(.3, .55)))
    k.obj('Cojín, velas y rosas del altar', g, None, False); g = Malla(); sapo(g, TRS(s=1.25)); k.obj('El sapo', g, TRS((0, 103.0, s+.28)), False)
    g = Malla(); g.poner(corazon(), TRS(s=.62)); k.obj('El corazón', g, TRS((0, 102.2, s+1.85)), False); k.vacio('EL CORAZÓN lo da el sapo', (0, 102.0, s+1), forma='SPHERE', t=.6)
    g = Malla()   # un halo de espinas doradas, como el del traje de las láminas
    H = Vector((0, 104.6, s+2.0)); g.tubo([H + Vector((3.1*cos(2*pi*i/28), 0, 3.1*sin(2*pi*i/28))) for i in range(29)], .13, 6, 'Dorado', puntas=False); g.tubo([H + Vector((2.55*cos(2*pi*i/28), 0, 2.55*sin(2*pi*i/28))) for i in range(29)], .05, 5, 'Dorado', puntas=False)
    for i in range(16): a = 2*pi*i/16; d = Vector((cos(a), 0, sin(a))); g.cono(4, .13, 1.1 if i % 2 else .6, 'Dorado', mirar(H + d*3.15, d))
    for x in (-1, 1):
        g.poner(pedestal(1.0, 1.0), TRS((x*5.4, 101.4, h))); g.poner(estatua('vacias' if x < 0 else 'reza', True), TRS((x*5.4, 101.4, h+1), (0, 0, x*-14), 1.35)); rosa_gigante(g, (x*8.6, 104.5, h), 7.5, 'azul' if x < 0 else 'rojo', 3.6, 1.0, inclina=.3); estandarte(g, (x*9.4, LA-.7, 17), 2.6, 9, 'Estandarte azul' if x < 0 else 'Estandarte rojo')
    k.obj('Halo, estatuas y rosas gigantes', g, None, False)
    g = Malla(); petalos(g, 300, lambda: (lambda a, q: (q*cos(a), yc+q*sin(a), h+.06))(R(0, 6.28), 11.6*rnd.random()**.5), ('rojo', 'rosa', 'negro', 'azul')); petalos(g, 160, lambda: (R(-6, 6), R(2, 29.5), .05)); k.obj('Pétalos de la iglesia', g, None, False)
    k.luz('Luz sagrada del sapo', (0, 100.6, s+5.5), (1, .86, .72), 900, .5); k.luz('Brillo del corazón', (0, 101.6, s+2), (1, .3, .42), 60, .3); k.luz('Luz del rosetón (dentro)', (0, 106, 20), (1, .66, .84), 3800, 4)
    for i, a in enumerate((0, 90, 180, 270)): k.luz(f'Velas de la arena {i+1}', (10.6*cos(rad(a+20)), yc+10.6*sin(rad(a+20)), h+3), (1, .58, .34), 260, .4)

def construir(s):
    z = Zona('5 Iglesia por dentro', s); nave(z); salas(z); travesia(z); arena_y_altar(z); c = z.sub('5e Cámaras')
    c.camara('Interior - la nave', (0, 1.4, 3.2), (0, 60, 12.5), 17); c.camara('Interior - cuartos', (6.5, 13.5, 4.4), (-16, 21.5, 2.2), 20); c.camara('Interior - travesía', (-7, 31, 8.4), (2.5, 56, 3.4), 18); c.camara('Interior - arena', (3.2, 68.6, 7.4), (-.6, 100, 9.6), 20); c.camara('Interior - el sapo', (1.3, 98.6, 7.7), (-.1, 103.4, 8.0), 34); c.camara('Interior - el espejo', (7.6, 9.8, 1.9), (12.6, 12.3, 1.9), 24)
    return z
