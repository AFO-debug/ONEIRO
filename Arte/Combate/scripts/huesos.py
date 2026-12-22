"""El esqueleto que comparten el protagonista y los enemigos.
Coordenadas de Blender: mira hacia -Y, la derecha del personaje es -X, metros."""
import numpy as np
A = lambda *a: np.array(a, float)

# Brazos separados del cuerpo (pose de reposo para animar)
POSE = dict(hoR=A(-.150, .005, 1.385), coR=A(-.350, .020, 1.220), muR=A(-.530, -.012, 1.069), hoL=A(.150, .005, 1.385), coL=A(.350, .020, 1.220), muL=A(.530, -.012, 1.069),
            caR=A(-.082, 0, .90), roR=A(-.100, -.020, .495), toR=A(-.112, .02, .085), piR=A(-.125, -.120, .035), caL=A(.082, 0, .90), roL=A(.100, -.020, .495), toL=A(.112, .02, .085), piL=A(.125, -.120, .035))

FALDA = {'delR': -28, 'delL': 28, 'ladoR': -90, 'ladoL': 90, 'atrR': -150, 'atrL': 150}   # ángulo desde el frente; + hacia la izquierda del personaje (+X)
def borde(ang, z):
    """Punto de la bata en ese ángulo y altura."""
    a = np.radians(ang); rx = np.interp(z, [.50, .72, .92, 1.05], [.247, .198, .150, .122]); ry = np.interp(z, [.50, .72, .92, 1.05], [.207, .165, .125, .098])
    return A(rx*np.sin(a), -ry*np.cos(a), z)

def esqueleto():
    """{nombre: (cabeza, cola, padre)} en orden, padres primero."""
    P = POSE; H = {'raiz': (A(0, 0, 0), A(0, 0, .2), None), 'cadera': (A(0, .005, .94), A(0, .005, 1.04), 'raiz'), 'columna': (A(0, .005, 1.04), A(0, .005, 1.20), 'cadera'),
        'pecho': (A(0, .005, 1.20), A(0, .008, 1.42), 'columna'), 'cuello': (A(0, .008, 1.42), A(0, 0, 1.52), 'pecho'), 'cabeza': (A(0, 0, 1.52), A(0, 0, 1.74), 'cuello')}
    for s, l in (('R', -1), ('L', 1)):
        d = P['mu'+s]-P['co'+s]; d /= np.linalg.norm(d)
        H['clavicula.'+s] = (A(l*.03, .005, 1.39), P['ho'+s], 'pecho'); H['brazo.'+s] = (P['ho'+s], P['co'+s], 'clavicula.'+s); H['antebrazo.'+s] = (P['co'+s], P['mu'+s], 'brazo.'+s); H['mano.'+s] = (P['mu'+s], P['mu'+s]+d*.11, 'antebrazo.'+s)
        H['muslo.'+s] = (P['ca'+s], P['ro'+s], 'cadera'); H['pierna.'+s] = (P['ro'+s], P['to'+s], 'muslo.'+s); H['pie.'+s] = (P['to'+s], P['pi'+s], 'pierna.'+s)
    for n, g in FALDA.items(): a, b, c = borde(g, 1.0), borde(g, .76), borde(g, .50); H['falda1.'+n] = (a, b, 'cadera'); H['falda2.'+n] = (b, c, 'falda1.'+n)
    e = [A(0, -.13, 1.06), A(0, -.165, .86), A(0, -.195, .66), A(0, -.235, .45)]
    for i in range(3): H[f'estola{i+1}'] = (e[i], e[i+1], f'estola{i}' if i else 'cadera')
    return H

# Las armas nacen en el origen, con su orientación original: el hueso las mueve desde ahí.
def armas():
    z = A(0, 0, .15); o = A(0, 0, 0)
    return {'tijeras': (o, z, 'mano.R'), 'hoja_A': (A(0, 0, .1795), A(0, 0, .33), 'tijeras'), 'hoja_B': (A(0, 0, .1795), A(0, 0, .33), 'tijeras'),
            'capilla': (o, z, 'mano.R'), 'regadera': (o, z, 'mano.R'), 'rosa': (A(0, -.544, .058), A(0, -.544, .208), 'regadera')}
