"""Comprueba con las medidas de ActionMovement que cada salto se puede hacer y que se puede caminar de punta a punta."""
import sys, os; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from construir import *
from mathutils.bvhtree import BVHTree
VEL, SALTO, G, CAIDA, PARP = 6.0, 1.9, 22.0, 1.5, 4.5      # iguales a los del prototipo
PLANEO, HILO = 1.5, 6.5                                    # supuestos: caída de 1.5 m/s al planear y alcance del hilo

def alcance(dz, planeo=False):
    if dz > SALTO: return -1
    sube = math.sqrt(2 * SALTO / G); return VEL * (sube + ((SALTO - dz) / PLANEO if planeo else math.sqrt(2 * (SALTO - dz) / (G * CAIDA))))
def hueco(a, b): return math.hypot(max(0, abs(a[0]-b[0]) - (a[3]+b[3])/2), max(0, abs(a[1]-b[1]) - (a[4]+b[4])/2))

def arboles(s):
    v, f = [], []; b = 0
    for o in s.objects:
        if o.type == 'MESH' and o.get('choque'): v += [o.matrix_world @ x.co for x in o.data.vertices]; f += [[b+i for i in p.vertices] for p in o.data.polygons]; b = len(v)
    return BVHTree.FromPolygons(v, f)

def caminar(bvh, nombre, pts):
    """Avanza cada 0.25 m: tiene que haber suelo (escalón de 0.55 como mucho) y sitio para el cuerpo."""
    z = pts[0][2]; mal = 0
    for a, b in zip(pts, pts[1:]):
        a, b = Vector(a[:2]), Vector(b[:2]); n = max(1, int((b-a).length / .25)); d = Vector((*(b-a).normalized(), 0)); l = Vector((-d.y, d.x, 0))
        for i in range(n+1):
            p = a.lerp(b, i/n); h = bvh.ray_cast(Vector((*p, z + .9)), Vector((0, 0, -1)), 1.6)
            if h[0] is None or h[0].z - z > .56: print(f'  MAL {nombre}: sin suelo o escalón alto en ({p.x:.1f}, {p.y:.1f}, z {z:.1f}) -> {h[0] and round(h[0].z, 2)}'); mal += 1; break
            z = h[0].z
            for k in (-.35, 0, .35):
                q = bvh.ray_cast(Vector((*p, z + 1.1)) + l*k, d, .3)
                if q[0] is not None: print(f'  MAL {nombre}: choca en ({q[0].x:.1f}, {q[0].y:.1f}, {q[0].z:.1f})'); mal += 1; break
            if mal: break
        if mal: break
    print(('BIEN ' if not mal else 'MAL  ') + 'camino: ' + nombre); return mal

esc = hacer(['plaza', 'camino', 'iglesia'] if len(sys.argv) < 2 else sys.argv[1:]); bpy.context.view_layer.update(); 
from zona_plaza import RUTAS
fallos = 0; bv = {n: arboles(s) for n, s in esc.items()}
for nombre, (modo, ps) in RUTAS.items():
    bvh = bv['iglesia' if nombre.startswith('Iglesia') else 'plaza']
    for i, (a, b) in enumerate(zip(ps, ps[1:])):
        dz = b[2] - a[2]; h = hueco(a, b); m = {'salto': alcance(dz), 'parpadeo': alcance(dz) + PARP, 'planeo': alcance(dz, True), 'hilo': 2*HILO}[modo]; ok = h <= m * .9 and (modo in ('hilo',) or dz <= SALTO - .2); nec = '' if modo == 'salto' else ' (con salto normal también se llega)' if h <= alcance(dz) else ' (pide la habilidad)'
        r = bvh.ray_cast(Vector((b[0], b[1], b[2] + .9)), Vector((0, 0, -1)), 2); suelo = r[0] is not None and abs(r[0].z - b[2]) < .3; t = bvh.ray_cast(Vector((b[0], b[1], b[2] + .3)), Vector((0, 0, 1)), 2.0); libre = t[0] is None
        med = [Vector(a[:3]).lerp(Vector(b[:3]), q) + Vector((0, 0, 1.6 + 1.2*math.sin(q*pi))) for q in (.0, .25, .5, .75, 1)]; paso = all(bvh.ray_cast(p, (q-p).normalized(), (q-p).length)[0] is None for p, q in zip(med, med[1:]))
        bien = ok and suelo and libre and paso; fallos += not bien; print(f"{'BIEN' if bien else 'MAL '} {modo:8} {nombre} {i+1}: hueco {h:.1f} m, sube {dz:+.1f} m, alcance {m:.1f} m{nec}{'' if suelo else ' SIN SUELO'}{'' if libre else ' SIN TECHO LIBRE'}{'' if paso else ' TRAYECTO TAPADO'}")
C = [('plaza', 'inicio a la puerta rosa y jardín', [(-2, -7, 0), (-7, -8, 0), (-9, -8, 0), (-27, -8, 0), (-31.6, -8, 0), (-32.6, -5.6, 0), (-35, -4.6, 0), (-37.4, -5.6, 0), (-38.3, -7.4, 0), (-42.8, -7.6, 0)]), ('plaza', 'jardín a invernadero', [(-51.6, -8, 0), (-57.6, -8, 0), (-57.6, -.2, 0), (-65.7, -.2, 0), (-65.9, -3, 0), (-66.0, -7.8, 0), (-75, -8, 2)]), ('plaza', 'altar al marco de vuelta', [(-94, -8, 2), (-95, -14, 2), (-97.4, -15, 2)]),
     ('plaza', 'escalera de la casa al balcón', [(-8.4, -4, 0), (-8.4, 2.4, 4.7), (-8.6, 5, 4.7)]), ('plaza', 'plaza al patio', [(-2, -7, 0), (-5, 6, 0), (-5, 32, 0), (-5, 39.5, 0)]), ('plaza', 'patio a la casa oscura', [(-5, 62.5, 0), (-5, 71, 0), (-5, 76.4, 3), (-5, 77.8, 3)]), ('plaza', 'cuarto: escalera de arriba', [(-13.2, 84.4, 7.5), (-13.2, 92, 11)]), ('plaza', 'al marco dorado', [(-2, -7, 0), (7, -5, 0), (9.6, -2.6, 0)]),
     ('camino', 'marco al laberinto', [(0, .5, 0), (0, 114, 0), (0, 117, 0)]), ('camino', 'laberinto a la iglesia', [(0, 141, 0), (0, 145, 0), (0, 162, 0)]), ('iglesia', 'pórtico', [(0, 2, 0), (0, 29, 0)]), ('iglesia', 'cocina', [(0, 18.7, 0), (-12, 18.7, 0), (-17, 20, 0)]), ('iglesia', 'arena al sapo', [(-3.4, 70.5, 4), (-3.4, 73, 4), (0, 80, 4), (0, 101.5, 5.3)])]
for e, n, p in C:
    if e in bv: fallos += caminar(bv[e], n, p)
print('FALLOS:', fallos)
