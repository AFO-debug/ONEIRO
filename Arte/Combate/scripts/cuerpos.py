"""Los cuerpos: el protagonista (El Sujeto) y el enemigo genérico (la estatua de la plaza)."""
from escultura import *
import huesos
R = formas.rosa
def rosa_en(c, d, e, m1, m2=None): return pieza('Rosa', R('a', 'b'), {'a': m1, 'b': m2 or m1}, formas.base(d), c, e)
HUESO = lambda: mat('Hueso', 'e6ddd0', 'c4b8b0', tela=.2)
ORO = lambda: mat('Oro', 'd9a441', 'a8752c', rug=.35, metal=.6)
AZUL = lambda: mat('Azul palido', '8fb0d8', '7596c4', tela=.2)

def sujeto():
    """Las láminas de Afo, simplificadas."""
    _, P = cuerpo(huesos.POSE, puno=(True, True), bajo=.9); h, az, oro = HUESO(), AZUL(), ORO(); th = aro(.16, 120)
    pico = lambda t: .05*np.sin(7*t)*np.sign(np.sin(23*t))*.7+.035*np.sin(19*t+1)
    S = vuelta([(1.475, .062, .064, .008), (1.440, .085, .078, .008), (1.405, .165, .092, .008), (1.34, .172, .108, .0), (1.20, .142, .108, 0), (1.05, .122, .098, .0), (.92, .150, .125, .0), (.72, .198, .165, .005), (.52, .245, .205, .01)], th, .07, 8, 1, pico); tela('Bata', S, h)
    C = vuelta([(1.515, .062, .068, .004), (1.47, .060, .064, .006), (1.445, .075, .072, .008)], aro(.3, 60), filas=8); tela('Cuello', C, h, .008)
    for s in 'RL': M = manga('Manga', P, s, [.062, .058, .050, .052, .058], h, .03, .93); m = M[25:29].mean(0); tela('Banda', M[21:26]*1.0+(M[21:26]-M[21:26].mean(1, keepdims=True))*.10, az, .006, True)
    # estola azul por delante
    z = np.linspace(1.10, .46, 26)[:, None]; u = np.linspace(-1, 1, 11)[None]; yy = np.interp(z[:, 0][::-1], [.46, .52, .72, .92, 1.05, 1.2], [-.225, -.215, -.18, -.142, -.115, -.118])[::-1][:, None]
    tela('Estola', np.stack([u*(.05+.02*(1.1-z)), yy-.006+.012*u**2+.006*np.sin(9*z+3*u), z-.05*(1-np.abs(u))*paso(.6, .46, z)], 2), az, .006)
    c = vuelta([(1.075, .130, .108, 0), (1.03, .130, .108, 0)], aro(), filas=5); tela('Cinto', c, az, .012, True)
    # relicario
    t = np.linspace(0, 2*pi, 40, endpoint=False); y0 = -.122; ov = lambda a, b, y: np.stack([a*np.cos(t), 0*t+y, 1.275+b*np.sin(t)], 1)
    tubo('Marco', np.vstack([ov(.062, .078, y0), ov(.062, .078, y0)[:2]]), .008, oro, 10); d = np.linspace(0, 1, 6)[:, None]; tela('Fondo marco', np.stack([.06*d*np.cos(t), y0+.01+0*d*t, 1.275+.076*d*np.sin(t)], 2), mat('Noche', '241f33', rug=.3), .004, True)
    corazon((0, y0-.008, 1.272), .034)
    for l in (-1, 1): tubo('Correa', [(l*.055, y0+.004, 1.325), (l*.095, -.100, 1.385), (l*.105, -.03, 1.437), (l*.10, .06, 1.430), (l*.075, .112, 1.35), (l*.05, .118, 1.20), (l*.045, .110, 1.06)], .013, az, 10, .35)
    # venda y halo roto
    V = vuelta([(1.655, .113, .130, -.002), (1.605, .114, .131, -.004), (1.570, .108, .128, -.008)], aro(), filas=7); V[..., 2] += .018*np.sin(np.linspace(-pi, pi, 120))[None]; tela('Venda', V, h, .008, True)
    for k, (x, L) in enumerate(((.075, .15), (.10, .10), (-.09, .12))): tela('Hilacha', np.stack([x+(np.linspace(-1, 1, 4)[None]*.012)*np.ones((9, 1)), -.012-.130*np.sqrt(1-(x/.116)**2)+0*np.ones((9, 4))+.035*np.linspace(0, 1, 9)[:, None]**1.5, 1.575-L*np.linspace(0, 1, 9)[:, None]+0*np.ones((1, 4))], 2), az if k < 2 else h, .004)
    c0, Rr = A(0, .075, 1.68), .20; a = np.radians(np.linspace(-38, 178, 50)); H = c0+np.stack([Rr*np.cos(a), 0*a, Rr*np.sin(a)], 1); tubo('Halo', H, .0085, oro, 10)
    for g in np.linspace(-30, 170, 9): q = np.radians(g); r = A(np.cos(q), 0, np.sin(q)); tubo('Rayo', c0+np.outer(np.linspace(Rr-.012, Rr+.05, 30), r), [.007, .006, .003], oro, 8); bola('Cuenta', c0+r*(Rr+.055), .011, oro, 12)
    for l in (1,): tubo('Soporte', [(l*.03, .11, 1.42), (l*.09, .12, 1.50), (l*.155, .078, 1.56)], .007, oro)
    # pelo corto
    rs = np.random.RandomState(4)
    for i in range(46):
        a, b = rs.uniform(-pi, pi), rs.uniform(.25, 1.35); n = A(np.cos(b)*np.sin(a), np.cos(b)*np.cos(a), np.sin(b)); 
        if n[1] < -.55 and n[2] < .75: continue
        o = A(0, .007, 1.628)+n*A(.10, .114, .114); d = n*.05+A(rs.uniform(-.02, .02), -.02, -.012); tubo('Pelo', [o-n*.02, o+d*.6, o+d+A(0, -.012, -.022)], [.024, .018, .002], NEGRO(), 8, puntas=12)
    for s in 'RL':
        for z in (.30, .24): k = P['to'+s]+(P['ro'+s]-P['to'+s])*((z-.085)/.41); tela('Venda pierna', vuelta([(z+.018, .054, .058, 0), (z-.018, .050, .054, 0)], aro(0, 32), filas=4)+A(k[0], k[1]+.008, 0), h, .006, True)


def estatua():
    """Enemigo genérico: las estatuas encapuchadas de la plaza, bajadas del pedestal. Simple y oscura, para que El Sujeto resalte."""
    pi1, pi2 = mat('Piedra ciruela', '6d5a8c', '4a3b66', rug=.95, esc=6), mat('Piedra honda', '4c3d68', '352a4c', rug=.95, esc=6); vacio = mat('Vacio capucha', '08060e', rug=1); ro, ho, oro = mat('Rosa marchita', 'c22f4c', '8a1c38'), mat('Espina', '2c3d3a', '1c2a2a'), ORO(); P = huesos.POSE; q = []
    for s, l in (('R', -1), ('L', 1)): q += mano(P['mu'+s], P['mu'+s]-P['co'+s], l, True, 1.45)
    esculpir('Manos', q, pi1, .008)
    pico = lambda t: .035*np.sin(9*t)+.02*np.sin(17*t+1)
    S = vuelta([(1.47, .07, .07, .008), (1.43, .13, .095, .008), (1.39, .195, .115, .008), (1.30, .200, .130, 0), (1.12, .165, .125, 0), (.98, .175, .145, 0), (.70, .235, .200, 0), (.30, .310, .275, .01), (.04, .350, .315, .01)], aro(0, 72), .06, 9, 2, pico, filas=30); tela('Manto', S, pi1, .012, True)
    C = vuelta([(1.50, .10, .10, .01), (1.45, .17, .125, .01), (1.38, .225, .15, .01), (1.27, .235, .165, .0)], aro(0, 60), .05, 6, 1, pico, filas=10); tela('Esclavina', C, pi2, .014, True)
    for s in 'RL': manga('Manga', P, s, [.075, .078, .080, .100, .125], pi1, .05, .95)
    c = A(0, .0, CZ); cap = [(*elip(c+A(0, .02, .03), (.150, .160, .175)), .05), (*cono(c+A(0, .06, .14), c+A(0, .13, .20), .07, .03), .08), (*elip(c+A(0, .02, -.10), (.135, .13, .10)), .06)]
    esculpir('Capucha', cap, pi2, .009, menos=[(*elip(c+A(0, -.13, -.005), (.092, .12, .125)), .02)])
    bola('Hueco', c+A(0, -.045, -.005), .092, vacio, 16)
    for g in np.linspace(-60, 60, 5): r = A(np.sin(np.radians(g))*.155, .02, 1.70+.09*np.cos(np.radians(g))); tubo('Punta', [r, r+A(np.sin(np.radians(g))*.03, 0, .085)], [.016, .002], oro, 8, puntas=6)
    rosa_en((-.045, -.150, 1.30), (-.2, -1, .15), .075, ro); tubo('Tallo', [(-.05, -.15, 1.28), (.03, -.165, 1.18), (-.06, -.155, 1.05), (.05, -.165, .90), (-.02, -.20, .74)], [.010, .009, .004], ho, 8, puntas=30)
    for z, x in ((1.22, .02), (1.10, -.05), (.97, 0), (.84, .03)): tubo('Pincho', [(x, -.155, z), (x+.03*np.sign(x+.01), -.20, z+.02)], [.009, .001], ho, 6, puntas=5)
