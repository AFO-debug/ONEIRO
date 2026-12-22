"""Plaza del ojo y casa de las rosas. Mide lo mismo que la plaza que ya existe en Unity:
la fuente en (4, 1), el marco en (10.5, -2), el arco en (-5, 9.5) y el recorrido de saltos."""
from piezas import *
RUTAS = {}   # nombre: (habilidad, [(x, y, z, ancho_x, ancho_y), ...]) para comprobar los saltos

def cielo(z, ojo_p, mira, s, exp=None, ruinas=(), nubes_n=16, centro=(0, 0, 0), r=420, claro=.62):
    k = z.sub(z.col.name.split(' ')[0] + ' Cielo'); g = Malla(); cupula(g, r); k.obj('Cúpula del cielo', g, Matrix.Translation(centro), False)
    p, d = Vector(ojo_p), (Vector(mira) - Vector(ojo_p)).normalized(); M = Matrix.Translation(p) @ d.to_track_quat('-Y', 'Z').to_matrix().to_4x4(); g = Malla(); g.poner(ojo(.92), TRS(s=s)); k.obj('Ojo del cielo', g, M, False)['sin_niebla'] = claro
    g = Malla()
    for i in range(30):
        a = 2*pi*i/30; q = M @ Vector((cos(a) * s * R(1.35, 1.95), R(-.1, .5) * s, sin(a) * s * R(.75, 1.25))); dd = Vector(mira) - q; t = s * R(.3, .62); g.plano(2*t, 2*t, 'Nube', TRS(q - Vector((0, 0, t)), (0, 0, math.degrees(math.atan2(dd.y, dd.x)) + 90)), doble=True)
    k.obj('Nubes del ojo', g, None, False); g = Malla(); c = Vector(centro)
    for i in range(nubes_n):
        a = 2*pi*(i + R(-.3, .3))/nubes_n; q = c + Vector((cos(a), sin(a), 0)) * R(150, 210) + Vector((0, 0, R(-16, 34))); t = R(20, 42); g.plano(2*t, 2*t, 'Nube', TRS(q - Vector((0, 0, t)), (0, 0, math.degrees(a) - 90)), doble=True)
    k.obj('Nubes lejanas', g, None, False)
    if exp:
        q, t = Vector(exp[0]), exp[1]; dd = Vector(mira) - q; g = Malla(); g.plano(4*t, t, 'Nube exp', TRS(q, (0, 0, math.degrees(math.atan2(dd.y, dd.x)) + 90))); k.obj('Nube exp 1.3.q', g, None, False)
    for i, q in enumerate(ruinas):
        g = Malla(); ruina(g, (0, 0, 0), 1); k.obj(f'Ruina flotante {i+1}', g, TRS(q, (0, 0, R(0, 360)), R(1, 1.7)), False)
    return k

def niebla_baja(z, x0, y0, x1, y1, alto=-7, n=40, nombre='Mar de niebla', m='Nube'):
    """Nubes tumbadas bajo las islas."""
    g = Malla()
    for _ in range(n):
        t = R(9, 20); g.plano(2*t, 2*t, m, Matrix.Translation((R(x0, x1), R(y0, y1), alto + R(-4, 2))) @ TRS((0, -t, 0), (-90, 0, 0)))
    z.obj(nombre, g, None, False)

def casa(z):
    m, c = 'Piedra lavanda', 'Piedra clara'; g = Malla(); H = 9
    # fachada en x=-10, por tramos, con el hueco de la puerta en y=-8
    F = TRS((-10.3, 0, 0), (0, 0, 90))   # x local = y del mundo; -y local mira a la plaza (+x)
    def tramo(y0, y1, z0, z1, m=m): g.caja((-10.3, (y0+y1)/2, (z0+z1)/2), (.6, y1-y0, z1-z0), m)
    tramo(-12, -8.85, 0, H); tramo(-7.15, 6, 0, 4.75); tramo(-7.15, 6, 4.75, H); tramo(-8.85, -7.15, 2.85, H)
    g.caja((-13.8, -12, H/2), (6.4, .6, H), m); g.caja((-13.8, 6, H/2), (6.4, .6, H), m)
    for y0, y1, z0, z1 in ((-12, -9.35, 0, H), (-6.65, 6, 0, H), (-9.35, -6.65, 3.5, H)): g.caja((-17, (y0+y1)/2, (z0+z1)/2), (.6, y1-y0, z1-z0), m)
    # zócalo, cornisas y esquinas
    g.caja((-9.95, -10.45, .35), (.2, 3.1, .7), c); g.caja((-9.95, -.6, .35), (.2, 13.1, .7), c)
    for h, e in ((4.35, .16), (H-.15, .3)): g.caja((-9.95, -3, h), (e+.12, 18.4, .22), c)
    for i in range(23): g.caja((-9.86, -11.7 + i*.8, H-.42), (.22, .3, .3), c)
    for y in (-12.05, 6.05):
        for k in range(11): g.caja((-10.05, y, .4 + k*.82), (.74 if k % 2 else .5, .74 if k % 2 == 0 else .5, .76), c)
    # puerta rosa abierta, con arco y rosa en el picaporte
    arco(g, 1.7, 2.95, .3, .34, c, TRS((-9.98, -8, 0), (0, 0, 90)), 8)
    g.caja((-9.6, -8.0, .06), (.9, 2.3, .12), c)
    z.obj('Casa - muros', g); d = Malla(); d.caja((.8, 0, 1.4), (1.6, .11, 2.8), 'Puerta rosa')
    for zz in (.35, 1.4, 2.45): d.caja((.8, -.07, zz), (1.5, .05, .12), 'Hierro')
    for zz in (.88, 1.92): d.caja((.8, -.07, zz), (1.0, .04, .72), 'Puerta rosa')
    d.torno([(0,-.07),(.07,0),(0,.07)], 6, 'Dorado', TRS((1.42, -.14, 1.3)), tapa=False); d.poner(rosa('rojo', 1), TRS((1.42, -.2, 1.32), (80, 0, 0), .34)); d.tubo([(1.42,-.2,1.3),(1.45,-.16,.85)], .018, 4, 'Tallo')
    z.obj('Puerta rosa', d, TRS((-9.95, -7.14, .03), (0, 0, 14)))
    # segundo piso, ventanas, contraventanas, cuadro y farol
    g = Malla()
    def ventana(y, h, luz=False, t=1.5, abierta=30):
        T = TRS((-9.99, y, h), (0, 0, 90)); g.poner(ventana_ojival(luz), T @ TRS(s=t))
        for s in (-1, 1): g.caja((-9.8, y + s*(.55*t + .2), h + .6*t), (.07, .5*t, 1.2*t), 'Puerta rosa', (0, 0, s*abierta))
        g.caja((-9.78, y, h - .32), (.4, 1.3*t*.75, .26), 'Madera')
        for i in range(5): g.poner(rosa(rnd.choice(['rosa','lila','rojo']), 0), TRS((-9.72, y - .5 + i*.25, h - .2 + R(0,.1)), (0, R(0, 25), 0), R(.26,.36)))
    ventana(-10, 5.6); ventana(-6, 5.6, True); ventana(-2.4, 5.6); ventana(-10.6, 1.5, t=1.1)
    d = Malla(); d.caja((0, 0, .75), (2, .1, 1.5), 'Dorado'); d.plano(1.62, 1.12, 'Cuadro cielo', TRS((0, -.06, .19)))
    for x in (-1, 1):
        for h in (0, 1.5): d.poner(rosa('rosa', 0), TRS((x, -.05, h), (90, 0, 0), .24))
    z.obj('Cuadro del cielo', d, TRS((-9.93, -5.2, 2.5), (0, -3, 90)), False)
    g.caja((-9.8, -6.5, 2.95), (.6, .07, .07), 'Dorado'); g.torno([(.12,0),(.19,.4)], 6, 'Luz calida', TRS((-9.6, -6.5, 2.4)), tapa=False); g.torno([(.24,.4),(.1,.56),(0,.64)], 6, 'Hierro', TRS((-9.6, -6.5, 2.4)), tapa=False, base=True)
    # puerta del balcón y tejado torcido
    arco(g, 1.3, 2.7, .22, .3, c, TRS((-9.95, 4, 4.75), (0, 0, 90))); g.caja((-9.97, 4, 6.0), (.1, 1.3, 2.4), 'Puerta blanca', uv1=True)
    z.obj('Casa - ventanas y adornos', g, None, False); g = Malla()
    hip = [(-9.4, H), (-17.7, H)]; cum = (-13.0, 14.6)
    for i in range(6):
        y0, y1 = -12.7 + i*3.24, -12.7 + (i+1)*3.24; f = lambda y: sin(y*.33) * .55; g0, g1 = f(y0), f(y1)
        A, B = [(-9.35, y0, H-.1), (-11.2, y0, H+2.2+g0*.4), (cum[0]+g0, y0, cum[1]+g0), (-15.4, y0, H+2.2+g0*.4), (-17.7, y0, H-.1)], [(-9.35, y1, H-.1), (-11.2, y1, H+2.2+g1*.4), (cum[0]+g1, y1, cum[1]+g1), (-15.4, y1, H+2.2+g1*.4), (-17.7, y1, H-.1)]
        s = [0, 1, 2.2, 3.3, 4.2]
        for j in range(4): g.cara([A[j], B[j], B[j+1], A[j+1]], 'Tejas', [(y0/3, s[j]), (y1/3, s[j]), (y1/3, s[j+1]), (y0/3, s[j+1])])
        if i == 0: g.cara(A, m)
        if i == 5: g.cara(B[::-1], m)
        g.tubo([(cum[0]+g0, y0, cum[1]+g0+.05), (cum[0]+g1, y1, cum[1]+g1+.05)], .12, 5, 'Hierro')
        g.cono(4, .1, 1.1, 'Dorado', TRS((cum[0]+g0, y0, cum[1]+g0)))
    for y, luz in ((-8.5, True), (-1, False)):   # buhardillas
        g.caja((-10.5, y, H+1.2), (1.6, 1.5, 2.2), m); g.poner(ventana_ojival(luz), TRS((-9.69, y, H+.5), (0, 0, 90), 1.05))
        for s in (-1, 1): g.caja((-10.4, y + s*.52, H+2.75), (2.1, 1.5, .12), 'Tejas', (s*-42, 0, 0))
    for x, y, h in ((-14.8, -9, 5.4), (-12, 3.4, 5.8)):  # chimeneas torcidas
        g.tubo([(x, y, H+1), (x+.25, y, H+3.5), (x-.2, y+.3, H+h+1), (x+.3, y+.2, H+h+2)], [.7, .6, .55, .62], 4, 'Piedra rosa'); g.caja((x+.3, y+.2, H+h+2.05), (1.3, 1.3, .2), c)
        for k in (-1, 1): g.prisma(6, .16, .12, .6, 'Barro', TRS((x+.3+k*.28, y+.2, H+h+2.1)))
    torre(g, (-15.8, 5.2, 0), 1.9, 15, m, .8); z.obj('Casa - tejado y torre', g, None, False)
    # escalera y balcón, donde ya estaban
    g = Malla(); escalera(g, (-8.4, -3.27, 0), 0, 18, 1.4, .275, .25, m); g.caja((-8.8, 3.85, 4.62), (2.4, 4.3, .26), c)
    for y in (2.4, 5.4): g.extruir([(-1.1, 0), (0, -1.3), (.2, -1.3), (.2, 0)][::1], .3, c, TRS((-9.9, y, 4.5), (0, 0, 180)))
    for i in range(9): h = .25 + i*.5; g.poner(balaustre(), TRS((-7.76, -3.13 + i*.55, h))); 
    g.tubo([(-7.76, -3.2, 1.08), (-7.76, 1.5, 5.4)], .08, 6, c); columna(g, (-7.9, 5.6, 0), 4.5, .22); columna(g, (-7.9, 2.0, 0), 4.5, .22)
    balaustrada(g, (-7.72, 1.9, 4.75), (-7.72, 5.9, 4.75)); z.obj('Escalera y balcón', g)
    g = Malla(); banco(g, (-9.35, -4.3, 0), 90); z.obj('Banco', g)
    z.luz('Luz del farol', (-9.1, -6.5, 2.6), (1, .66, .36), 90, .2)

def pasillo(z):
    """El pasillo de la puerta rosa: por fuera cabe en la casa, por dentro es demasiado largo."""
    g = Malla(); x0, x1 = -10.6, -28; a, h = 1.3, 3.4; y = -8; L = x0 - x1; n = 9; p = L/n
    g.cara([(x1, y-a, .02), (x0, y-a, .02), (x0, y+a, .02), (x1, y+a, .02)], 'Madera'); g.cara([(x1, y+a, h), (x0, y+a, h), (x0, y-a, h), (x1, y-a, h)], 'Tela')
    for s in (-1, 1):
        Y = y + s*a
        for i in range(n):
            u, w = x0 - i*p, x0 - (i+1)*p; vent = s < 0 and i >= 4 and i % 2 == 0; q = [(w, Y, 0), (u, Y, 0), (u, Y, h), (w, Y, h)]
            if vent:
                c, d = (u+w)/2 + .45, (u+w)/2 - .45
                for b in ([(w,Y,0),(u,Y,0),(u,Y,.9),(w,Y,.9)], [(w,Y,2.7),(u,Y,2.7),(u,Y,h),(w,Y,h)], [(w,Y,.9),(d,Y,.9),(d,Y,2.7),(w,Y,2.7)], [(c,Y,.9),(u,Y,.9),(u,Y,2.7),(c,Y,2.7)]): g.cara(b[::-1] if s < 0 else b, 'Papel tapiz')
                g.caja(((c+d)/2, Y-.08, 1.8), (.9, .02, 1.8), 'Luz blanca'); g.caja(((c+d)/2, Y, 1.8), (.05, .1, 1.8), 'Madera'); g.caja(((c+d)/2, Y, 1.9), (.9, .1, .05), 'Madera')
                for k in (-1, 1): g.caja(((c+d)/2 + k*.56, Y+.08, 1.75), (.26, .1, 2.1), 'Tela')
            else: g.cara(q[::-1] if s < 0 else q, 'Papel tapiz')
            if not vent and i % 2 == (0 if s > 0 else 1):   # puertas idénticas, todas cerradas
                c = (u+w)/2; g.caja((c, Y - s*.04, 1.1), (.95, .08, 2.2), 'Puerta blanca', uv1=True); g.caja((c, Y - s*.05, 2.27), (1.2, .12, .13), 'Madera')
                for k in (-1, 1): g.caja((c + k*.54, Y - s*.05, 1.1), (.12, .12, 2.2), 'Madera')
                g.torno([(0,-.045),(.045,0),(0,.045)], 6, 'Dorado', TRS((c+.36, Y - s*.12, 1.05)), tapa=False)
        g.caja(((x0+x1)/2, Y - s*.02, .12), (L, .05, .24), 'Madera'); g.caja(((x0+x1)/2, Y - s*.02, 1.0 if s > 0 else 3.25), (L, .05, .07), 'Madera')
    for i in range(n+1): g.caja((x0 - i*p, y, h-.1), (.16, 2*a, .2), 'Madera oscura')
    z.obj('Pasillo - interior', g); g = Malla(); f = 11   # por fuera: una galería de madera colgada sobre el vacío
    g.caja(((x1-17.3)/2, y, -.16), (-17.3-x1, 3.1, .3), 'Madera oscura'); g.caja(((x1-17.3)/2, y, h+.12), (-17.3-x1, 3.1, .2), 'Madera oscura')
    for s in (-1, 1): 
        Y = y + s*(a+.13); vs = [x0 - (i+.5)*p for i in range(4, n, 2)] if s < 0 else []; ant = -17.3
        for v in vs + [None]:
            fin = v + .47 if v else x1
            if fin < ant: g.caja(((ant+fin)/2, Y, h/2), (ant-fin, .1, h), 'Madera oscura')
            if v:
                for zc, hh in ((.45, .9), (3.05, .7)): g.caja((v, Y, zc), (.94, .1, hh), 'Madera oscura')
                ant = v - .47
        g.caja(((x1-17.3)/2, y + s*1.0, h+1.02), (-17.2-x1, 2.7, .14), 'Tejas', (s*-40, 0, 0))
    g.caja((x1+.08, y+1.3+.3, 1.7), (.2, .7, 3.6), 'Piedra lavanda'); g.caja((x1+.08, y-1.3-.3, 1.7), (.2, .7, 3.6), 'Piedra lavanda'); arco(g, 2.5, 3.3, .35, .5, 'Piedra clara', TRS((x1-.1, y, 0), (0, 0, 90)))
    for x in (-19, -22, -25): g.tubo([(x, y-1.2, -.3), (x-.6, y-.4, -3), (x+.3, y, -8)], [.2, .16, .05], 5, 'Madera oscura'); g.tubo([(x, y+1.2, -.3), (x+.6, y+.4, -4)], [.2, .1], 5, 'Madera oscura')
    tubos(g, (-22, y, -.3), 3, 9, dis=1.2); z.obj('Pasillo - galería por fuera', g, None, False)
    g = Malla(); peluche(g, (-21.5, y+.72, .02), 180, .95); z.obj('Osito que mira la pared', g, None, False)
    g = Malla(); 
    for i, x in enumerate((-13.5, -17.5, -21.5, -25.5)):
        g.tubo([(x, y, h), (x, y, h-.45)], .02, 4, 'Hierro'); g.torno([(.24, -.2), (.07, .06)], 8, 'Tela', TRS((x, y, h-.5)), tapa=False); g.torno([(0,-.12),(.08,-.04),(0,.05)], 6, 'Luz calida' if i < 2 else 'Porcelana', TRS((x, y, h-.56)), tapa=False)
        if i < 2: z.luz(f'Lámpara del pasillo {i+1}', (x, y, h-.85), (1, .72, .46), 38, .1)
    z.luz('Ventanas del pasillo', (-23, y-.6, 1.9), (.86, .9, 1), 45, .5); z.obj('Lámparas del pasillo', g, None, False)

def plaza(z):
    g = Malla(); borde = rect(-18, -12.6, 12.3, 10.4, 9, .22); isla(g, borde, 20, 'Damero', picos=5); tubos(g, (3, -3, -8), 7, 14, dis=7); z.obj('Plaza - suelo y roca', g)
    g = Malla()   # borde roto hacia el vacío
    for i in range(46):
        l = i % 3; p = (R(-9, 12), -12.5 + R(-.3, .3), R(-.35, .05)) if l == 0 else (12.2 + R(-.3, .3), R(-12, 10), R(-.35, .05)) if l == 1 else (R(-2, 12), 10.3 + R(-.2, .3), R(-.35, .05))
        g.caja(p, (R(.5, 1.4), R(.5, 1.3), R(.3, .7)), rnd.choice(['Piedra clara', 'Roca', 'Damero']), (R(-14, 14), R(-14, 14), R(0, 90)))
    for i in range(26):   # baldosas que ya se desprendieron y flotan
        a = R(-1.9, 1.3); q = R(15, 24); g.caja((1 + q*cos(a), -1 + q*sin(a)*.9, R(-5, 1.5)), (R(.6, 1.5), R(.6, 1.5), .22), 'Damero', (R(-35, 35), R(-35, 35), R(0, 90)))
    z.obj('Plaza - borde roto', g, None, False)
    g = Malla(); balaustrada(g, (-6.5, -12.1, 0), (-1.5, -12.1, 0)); balaustrada(g, (.2, -12.1, 0), (5.4, -12.1, 0), rota=.45); balaustrada(g, (7, -12.1, 0), (11.6, -12.1, 0)); balaustrada(g, (11.9, -11.4, 0), (11.9, -6.4, 0), rota=.3); balaustrada(g, (11.9, 3.4, 0), (11.9, 8.8, 0), rota=.4); z.obj('Balaustradas', g)
    # arquería en ruinas al norte, como los jardines de las láminas
    g = Malla()
    for i, x in enumerate((1.6, 4.8, 8.0, 11.2)):
        if i == 2: arco(g, 2.3, 4.0, .45, .8, 'Piedra lavanda', TRS((x, 10.1, 0)), 8, True, .62); columna(g, (x+1.6, 9.55, 0), 4.2, .22, rota=True); continue
        muro_arco(g, 3.2, 5.0, .8, 2.1, 4.0, 'Piedra lavanda', TRS((x, 10.1, 0)), True); g.caja((x, 10.1, 5.08), (3.36, 1.05, .18), 'Piedra clara'); arco(g, 2.02, 3.96, .2, .95, 'Piedra clara', TRS((x, 10.1, 0)), 8, True); columna(g, (x-1.6, 9.55, 0), 4.7, .2)
        if i != 1: torre(g, (x+1.55, 10.3, 4.9), .42, 2.4, 'Piedra clara', .1, ventanas=False)
        for k in range(6): g.caja((x-1.3+k*.52, 10.1, 5.4), (.26, .8, .46), 'Piedra lavanda')
    for i in range(16): g.caja((R(6.6, 10), 9.6 + R(-.9, .4), R(.05, .25)), (R(.3, .9), R(.3, .7), R(.25, .5)), 'Piedra lavanda', (R(-20, 20), R(-20, 20), R(0, 90)))
    z.obj('Arquería en ruinas', g)
    # el arco hacia el ala roja: se camina por encima a 5 m
    g = Malla(); muro_arco(g, 4.2, 4.8, 1.3, 2.4, 4.1, 'Piedra lavanda', TRS((-5, 9.5, 0)), True, m_int='Piedra clara'); arco(g, 2.3, 4.05, .32, 1.5, 'Piedra clara', TRS((-5, 9.5, 0)), 8, True); g.caja((-5, 9.5, 4.9), (4.6, 1.6, .2), 'Piedra clara')
    g.poner(rosa('rojo', 2), TRS((-5, 8.7, 4.25), (75, 0, 0), .9))
    for s in (-1, 1): g.poner(pedestal(.6, .7), TRS((-5 + s*2.7, 8.2, 0))); g.poner(estatua('reza'), TRS((-5 + s*2.7, 8.2, .7), (0, 0, s*8), .78))
    muro_arco(g, 2.4, 3.4, .7, 1, 2.2, 'Piedra lavanda', TRS((-1.6, 9.9, 0), (0, 4, 0))); z.obj('Arco del ala roja', g)
    g = Malla(); 
    for l in (-1, 1): zarza(g, [(-5+l*2.4, 8.7, 0), (-5+l*2.2, 8.5, 2), (-5+l*1.5, 8.6, 3.8), (-5+l*.4, 8.5, 4.4)], .1); zarza(g, [(-5+l*2.6, 10.3, 0), (-5+l*2.3, 8.8, 1.4), (-5+l*2.0, 8.6, 3.1), (-5+l*2.4, 8.7, 4.6)], .13)
    for i in range(30): s = rnd.choice((-1, 1)); h = R(.3, 4.7); g.poner(rosa(rnd.choice(['rojo','rojo','rosa']), 1), TRS((-5 + s*(2.2 - (h/4.7)**3 * R(0, 1.6)), 8.68, h), (R(50, 90), 0, R(-30, 30)), R(.25, .45)))
    z.obj('Zarzas del arco', g, None, False)
    marco = TRS((10.5, -2, .08), (0, 0, -57.5)); g = Malla(); marco_dorado(g, marco); g.torno([(1.9,0),(1.9,.1),(1.7,.1),(1.7,.14)], 8, 'Piedra clara', TRS((10.5, -2, -.02))); z.obj('Marco dorado', g)
    g = Malla(); g.plano(2.2, 3.3, 'Vista del marco', TRS((0, .03, .1))); z.obj('Marco - lo que se ve al otro lado', g, marco, False)
    z.luz('Brillo del marco', (9.4, -2.9, 1.8), (.8, .86, 1), 60, .6)

def fuente(z):
    c = TRS((4, 1, 0)); f = pi/8; m = 'Piedra clara'; g = Malla(); g.T = c
    g.torno([(5.2,0),(5.2,.3),(4.6,.3),(4.6,.6)], 8, m, None, f); g.torno([(4.12,.6),(4.12,.78),(4.02,.84),(4.02,1.1),(4.2,1.18),(4.2,1.32),(3.55,1.32),(3.55,.62)], 8, m, None, f, tapa=False); g.torno([(3.6,.64),(0,.64)], 8, 'Piedra azul', None, f, tapa=False)
    for i in range(8):   # pilares y sellos en cada esquina del estanque
        a = 2*pi*i/8 + f; g.T = c @ TRS((3.95*cos(a), 3.95*sin(a), .6), (0, 0, math.degrees(a))); g.caja((0, 0, .45), (.55, .55, .9), m); g.cono(4, .4, .34, m, TRS((0, 0, .9)), pi/4)
        g.T = c @ TRS((3.86*cos(a+f), 3.86*sin(a+f), .84), (0, 0, math.degrees(a+f)+90)); g.torno([(.17,0),(.17,.05)], 8, 'Dorado', TRS((0, -.1, .13), (90, 0, 0)))
    g.T = c; g.torno([(1.5,.64),(1.35,1.1),(1.15,1.25),(1.05,2.0),(1.3,2.1),(1.3,2.3)], 8, m, None, f); z.obj('Fuente', g)
    a = Malla(); a.cara([(3.6*cos(2*pi*i/8+f), 3.6*sin(2*pi*i/8+f), 1.08) for i in range(8)], 'Agua'); z.obj('Agua de la fuente', a, c, False)
    s = Malla(); s.poner(estatua('vacias', True)); z.obj('Estatua coronada (recibe las dos rosas)', s, c @ TRS((0, 0, 2.3), (0, 0, -30), 1.3))
    g = Malla()
    for i in range(52): q = R(0, 6.28); r = R(1.0, 1.45); h = R(1.0, 2.35); g.poner(rosa(rnd.choice(['rosa','rosa','rojo']), 1, rnd.randrange(3)), mirar((r*cos(q), r*sin(q), h), (cos(q), sin(q), .7)) @ TRS(s=R(.32,.58)))
    for i in range(7): q = 2*pi*i/7; zarza(g, [(1.5*cos(q), 1.5*sin(q), .9), (1.45*cos(q+.5), 1.45*sin(q+.5), 1.7), (1.35*cos(q+1), 1.35*sin(q+1), 2.4), (.95*cos(q+1.5), .95*sin(q+1.5), 3.2)], .06, .02)
    z.obj('Rosas del pedestal', g, c, False)
    g = Malla()   # manos de piedra que salen del agua
    for ang, q, h in ((20, 2.5, .9), (75, 2.9, .6), (140, 2.4, 1.0), (215, 2.8, .75), (262, 2.35, 1.05), (318, 2.9, .65)):
        a = rad(ang); mano(g, TRS((q*cos(a), q*sin(a), .8), (R(-14, 14), R(-14, 14), R(0, 360))), h)
    z.obj('Manos en el agua', g, c, False)

def mano(g, T, h=.9, m='Piedra lisa', s=1):
    M = g.T; g.T = M @ T; g.tubo([(0,0,0), (.03,0,h*.5), (0,0,h)], [.13*s,.1*s,.08*s], 6, m); b = Vector((0, 0, h)); g.caja(b + Vector((0,0,.13*s)), (.24*s,.09*s,.27*s), m)
    for i in range(4): x = (-.09 + i*.06)*s; q = b + Vector((x, 0, .25*s)); g.tubo([q, q + Vector((x*.4, -.03*s, .13*s)), q + Vector((x*.7, -.1*s, .23*s))], [.028*s,.025*s,.014*s], 4, m)
    g.tubo([b + Vector((.1*s,0,.05*s)), b + Vector((.2*s,-.03*s,.15*s)), b + Vector((.21*s,-.09*s,.25*s))], [.035*s,.03*s,.016*s], 4, m); g.T = M

def adornos(z):
    g = Malla()
    for i in range(22): mata(g, TRS((R(-9.4, -5), R(-12, -10), 0), s=R(.9, 1.4)), ('lila', 'rosa', 'lila'), 6)
    for x, y in ((-9.3, 7.6), (-8.2, 9.2), (-9.5, 9.4), (-1.6, 8.9), (11, 8.8), (10.2, 9.0), (11.2, -11.3), (10.2, -11.5), (9.1, -11.4), (-9.4, -1.4), (-9.45, -.3)): mata(g, TRS((x, y, 0), s=R(.8, 1.25)), ('rosa', 'rojo', 'lila'), 6)
    z.obj('Rosales de la plaza', g, None, False)
    g = Malla()   # hiedra con rosas que trepa por la casa
    for y0, pts in ((-11.4, [(0,0),(.5,2.4),(-.2,4.6),(.6,6.8),(.2,8.8)]), (-9.3, [(0,0),(-.3,1.8),(.2,3.4),(1.3,3.7),(2.4,3.3)]), (-3.6, [(0,3.4),(-.6,4.8),(.4,6.3),(-.1,8.4)]), (.2, [(0,4.6),(.8,6.2),(.3,7.6),(1.4,8.8)])):
        c = [(-9.88, y0+a, b) for a, b in pts]; zarza(g, c, .09, .03, 'Tallo', 5, .4, 2)
        for p in suave(c, 7):
            for _ in range(3): q = p + Vector((R(0, .1), R(-.45, .45), R(-.3, .3))); g.poner(hoja(), TRS(q, (R(40, 90), 0, 90 + R(-30, 30)), R(.35, .6)))
            if prob(.7): g.poner(rosa(rnd.choice(['rosa','rosa','rojo','lila']), 1), TRS(p + Vector((.06, R(-.3, .3), 0)), (0, R(60, 95), 0), R(.24, .42)))
    z.obj('Hiedra de la casa', g, None, False); g = Malla(); luces = []
    for p, a in (((-6.2, 7.4, 0), 200), ((11.2, -8.6, 0), 160), ((-3.2, -11.3, 0), 60)): luces.append(farol(g, p, 3.4, a))
    z.obj('Faroles', g)
    for i, p in enumerate(luces): z.luz(f'Luz de farol {i+1}', p, (1, .7, .42), 70, .15)
    g = Malla(); fc = Vector((4, 1)); petalos(g, 340, lambda: (lambda p: p if (Vector(p[:2]) - fc).length > 5.3 else None)((R(-9.4, 11.6), R(-11.8, 9.6), .015))); z.obj('Pétalos en el suelo', g, None, False)
    g = Malla(); rosa_gigante(g, (13.6, 7.6, -7), 15.5, 'rosa', 5.2, 2, inclina=.7); rosa_gigante(g, (-1.2, -16.6, -9), 9, 'rosa', 3.6, 1.6); rosa_gigante(g, (15.6, -10.2, -9), 13.5, 'lila', 4.4, 2, inclina=.6); z.obj('Rosas gigantes', g, None, False)
    g = Malla(); arbol(g, (9.6, -10.7, 0), 6, .22, 4, ('rosa', 'rosa', 'rojo'), 4); z.obj('Árbol torcido', g)

def saltos(z):
    z = z.sub('1f Recorrido de saltos'); P = [(-8.7, 8.4, 5, 1.8, 1.8), (-.2, 8.6, 5.3, 2, 1.8), (4.2, 8.4, 5.8, 2, 2), (10.4, 2.8, 5.6, 2.2, 2.2)]
    for i, (x, y, h, a, b) in enumerate(P): g = Malla(); plataforma(g, (0, 0, 0), a, b); z.obj(f'Piedra flotante {i+1}', g, TRS((x, y, h)))
    # el último hueco es de 6.5 m: pide Parpadeo en el aire, como en el prototipo
    RUTAS['Plaza: escalera, balcón y arco'] = ('salto', [(-8.8, 3.85, 4.75, 2.4, 4.3), P[0], (-5, 9.5, 5, 4.6, 1.6), P[1], P[2]]); RUTAS['Plaza: último hueco'] = ('parpadeo', [P[2], P[3]])
    g = Malla(); g.poner(corazon(), TRS(s=.5)); z.obj('Brillo del recorrido', g, TRS((10.4, 2.8, 6.7)), False)

def construir(s):
    z = Zona('1 Plaza del ojo', s); casa(z.sub('1a Casa de las rosas')); pasillo(z.sub('1b Pasillo de la puerta rosa')); plaza(z.sub('1c Plaza')); fuente(z.sub('1d Fuente')); adornos(z.sub('1e Rosales, faroles y pétalos')); saltos(z)
    cielo(z, (34, 128, 70), (1, -1, 2), 27, ((-24, 118, 84), 10), [(-40, 34, 12), (34, 28, 8), (42, 54, 16), (38, 8, 3), (40, -14, 11), (24, -38, 4), (-44, 68, 22)], centro=(-20, 10, 0))
    niebla_baja(z, -110, -40, 45, 110, -13, 90)
    j = z.sub('1g Puntos de juego'); j.vacio('INICIO jugador', (-2, -7, 0), (0, 0, -20), 'SINGLE_ARROW', 1.8); j.vacio('ROSA AZUL en la estatua', (3.2, .1, 5.0)); j.vacio('ROSA ROJA en la estatua', (4.0, -.3, 5.0)); j.vacio('PORTAL marco dorado', (10.5, -2, 1.7), (0, 0, -57.5), 'CUBE', 1.1); j.bola('PELEA plaza', (-2, -3, 1), 4.5)
    for i, p in enumerate(((-3, 3), (8, -8.5), (-6.5, -8))): j.vacio(f'ENEMIGO plaza {i+1}', (*p, .1), forma='CONE')
    c = z.sub('1h Cámaras'); c.camara('Vista general', (52, -78, 74), (-28, 26, 2), 26); c.camara('Plaza - entrada', (-7.8, -19, 8.2), (1.8, 2, 2.6), 24); c.camara('Plaza - a la altura del jugador', (-2.6, -10.8, 2.3), (1.2, 4, 3.6), 22); c.camara('Plaza - la casa', (3.5, -10.5, 4.2), (-11, -2.5, 4.8), 23); c.camara('Pasillo de la puerta rosa', (-11.2, -7.6, 2.3), (-24, -8.2, 1.2), 20); c.camara('Plaza - fuente', (-1.4, -5.8, 2.0), (5, 2, 3.4), 26)
    return z
