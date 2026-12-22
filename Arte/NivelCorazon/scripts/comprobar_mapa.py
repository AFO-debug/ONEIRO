"""Comprueba, caminando por el mapa, que lo que Unity va a dibujar desde cada punto alcanza para no ver huecos.
Uso: python comprobar_mapa.py (después de mapa_unity.py)"""
import json, sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from mapa_unity import *
CERCA, LISTO, DETALLE = 2.5, 7.0, 30.0   # iguales a drawMargin, loadMargin y detailDistance de ZoneStreamer.cs
ANDAR = {'plaza': [[(-2,-7,0),(-7,-8,0),(-27,-8,0),(-31.6,-8,0),(-35,-4.6,0),(-42.8,-7.6,0),(-57.6,-8,0),(-57.6,-.2,0),(-65.7,-.2,0),(-66,-7.8,0),(-75,-8,2),(-94,-8,2)], [(-2,-7,0),(-5,6,0),(-5,39.5,0),(-15,47,0),(-5,62.5,0),(-5,71,0),(-5,77.8,3)], [(-13.2,84.4,7.5),(-13.2,92,11)], [(-8.4,-4,0),(-8.4,2.4,4.7),(-8.6,5,4.7)], [(-2,-7,0),(9.6,-2.6,0)]],
         'camino': [[(0,.5,0),(0,117,0)], [(0,141,0),(0,162,0)]], 'iglesia': [[(0,2,0),(0,29,0)], [(0,18.7,0),(-12,18.7,0),(-17,20,0)], [(-3.4,70.5,4),(0,80,4),(0,101.5,5.3)]]}

def zonas_desde(v, p, m):
    """Lo mismo que hace ZoneStreamer.cs: todas las casillas a menos de m metros (la mitad en altura). p en ejes de Unity."""
    o, c, q = np.array(v['origen']), np.array(v['casilla']), np.array(v['cantidad']); r = np.array((m, m / 2, m))
    a, b = (np.clip(np.floor((p + k * r - o) / c), 0, q - 1).astype(int) for k in (-1, 1)); s = set()
    for x in range(a[0], b[0] + 1):
        for y in range(a[1], b[1] + 1):
            for z in range(a[2], b[2] + 1): i = x + q[0] * (y + q[1] * z); s |= set(v['zonas'][v['inicio'][i]:v['inicio'][i + 1]])
    return s

def lejania(z, p): return float(np.linalg.norm(np.maximum(0, np.maximum(np.array(z['minimo']) - p, p - z['maximo']))))

if __name__ == '__main__':
    datos = json.load(open(os.path.join(UNITY, 'mapa.json'), encoding='utf-8')); bpy.ops.wm.open_mainfile(filepath=os.path.join(RAIZ, 'NivelCorazon.blend')); r = np.random.default_rng(3); mal = 0
    for m in datos['mapas']:
        s = next(x for x in bpy.data.scenes if x.name[0] == {b: a for a, b in CLAVES.items()}[m['clave']]); bpy.context.window.scene = s; bpy.context.view_layer.update(); z = partir(s); z = [z[k] for k in sorted(z)]; assert len(z) == len(m['zonas'])
        P = np.concatenate([p['P'] for q in z for p in q]); de = np.concatenate([np.full(len(p['P']), i) for i, q in enumerate(z) for p in q]); bvh = BVHTree.FromPolygons(P.reshape(-1, 3).tolist(), np.arange(len(P) * 3).reshape(-1, 3).tolist(), all_triangles=True)
        tam = [sum(len(p['P']) for p in q) for q in z]; lig = {}; [lig.__setitem__(e['zona'], lig.get(e['zona'], 0) + e['triangulos']) for e in m['lejanas']]; siempre = {i for i, q in enumerate(m['zonas']) if q['siempre']}; dib, car, huecos, n = [], [], {}, 0
        for ruta in ANDAR[m['clave']]:
            for a, b in zip(ruta, ruta[1:]):
                a, b = np.array(a, float), np.array(b, float)
                for k in np.arange(0, 1, 1 / max(1, np.linalg.norm(b - a) / 1.5)):
                    p = a + (b - a) * k + (0, 0, 1.6 + r.uniform(-.2, 1.9)); u = p[[0, 2, 1]]; d, l = zonas_desde(m['vista'], u, CERCA) | siempre, zonas_desde(m['vista'], u, LISTO) | siempre
                    dib.append(sum(tam[i] for i in d)); car.append(sum(tam[i] for i in siempre | {i for i in l if lejania(m['zonas'][i], u) < DETALLE})); dib[-1] = sum(tam[i] if i in siempre or lejania(m['zonas'][i], u) < DETALLE else lig.get(i, 0) for i in d); D_ = r.normal(size=(2500, 3)); D_ /= np.linalg.norm(D_, axis=1)[:, None]
                    for v in D_:
                        h = bvh.ray_cast(Vector(p), Vector(v), m['lejos']); n += 1
                        if h[0] is not None and de[h[2]] not in d: q = int(de[h[2]]); huecos.setdefault(q, []).append(h[3])
        f = sum(map(len, huecos.values())) / n; mal += f > .0005
        print(f"{m['clave']}: {len(z)} zonas, {sum(tam)} triángulos. Caminando se cargan completas {np.mean(car) / sum(tam):.0%} (mín {min(car) / sum(tam):.0%}) y se dibuja como mucho, antes de quitar lo que queda a la espalda, {np.mean(dib) / sum(tam):.0%} (mín {min(dib) / sum(tam):.0%}). Rayos que dan en algo no dibujado: {f:.4%} de {n}", {m['zonas'][k]['lugar']: (len(v), round(min(v))) for k, v in huecos.items()})
    print('BIEN' if not mal else 'HAY HUECOS')
