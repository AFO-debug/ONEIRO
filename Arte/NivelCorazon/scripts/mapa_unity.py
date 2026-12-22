"""Lleva NivelCorazon.blend al proyecto "Pruebas Unity/Mapa Corazon", partido en zonas que se cargan por separado.
Uso: python mapa_unity.py
Lee el .blend tal como está guardado, así que respeta los cambios hechos a mano en Blender, y no lo modifica.
Cada zona tiene dos versiones: la completa, que Unity carga solo cuando el jugador está cerca, y una ligera para verla
de lejos (todas juntas en <mapa>_lejos.fbx). Además calcula con rayos qué zonas se alcanzan a ver desde cada lugar."""
import bpy, addon_utils, json, math, multiprocessing as mp, os, re, shutil, sys, time
import numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree

AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.dirname(AQUI)
ANTES = os.path.join(RAIZ, '..', '..', 'Pruebas Unity', 'O.01', 'Assets', 'NivelCorazon')
UNITY = os.path.join(RAIZ, '..', '..', 'Pruebas Unity', 'Mapa Corazon', 'Assets', 'Mapa')
CUADRO = 22.0           # tamaño de cada zona, en metros
CELDA = (6.0, 6.0, 5.0) # desde dónde se mira: una casilla de x, y (suelo) y z (altura)
CLAVES = {'1': 'plaza', '2': 'camino', '3': 'iglesia'}
# Por dónde puede andar el jugador (x, y, z de Blender) y a partir de qué distancia la niebla ya lo tapa todo
MIRADORES = {'plaza': ((-106, 24), (-30, 108), (-6, 34)), 'camino': ((-42, 42), (-12, 180), (-1, 24)), 'iglesia': ((-30, 45), (-4, 116), (-10, 25))}
FUERA = re.compile('por fuera|Isla')    # lo de afuera de una casa va aparte de sus muebles
SIN_CHOQUE = re.compile('Muro de espinas')  # el juego lo romperá con el Golpe pesado: aquí se atraviesa
ORGANICO = re.compile('Petalo|Tallo|Espina|Hierba|Seto|Corteza')  # de lejos alcanza con menos hojas, pero más grandes
QUEDAN = .3
TRANSPARENTES = ('Vidrio', 'Nube', 'Nube de la nave', 'Nube exp')

def triangulos(o):
    """Vértices en el mundo, triángulos, uv por esquina, material y cara de cada triángulo."""
    me = o.data; me.calc_loop_triangles(); n = len(me.loop_triangles)
    v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get('co', v); v = v.reshape(-1, 3)
    M = np.array(o.matrix_world); v = v @ M[:3, :3].T + M[:3, 3]
    t, l, p = np.empty(n * 3, int), np.empty(n * 3, int), np.empty(n, int)
    me.loop_triangles.foreach_get('vertices', t); me.loop_triangles.foreach_get('loops', l); me.loop_triangles.foreach_get('polygon_index', p)
    m = np.empty(len(me.polygons), int); me.polygons.foreach_get('material_index', m)
    uv = np.zeros((len(me.loops), 2))
    if me.uv_layers.active: u = np.empty(len(me.loops) * 2); me.uv_layers.active.data.foreach_get('uv', u); uv = u.reshape(-1, 2)
    t, l = t.reshape(-1, 3), l.reshape(-1, 3)
    if np.linalg.det(M[:3, :3]) < 0: t, l = t[:, ::-1], l[:, ::-1]   # un objeto espejado tiene las caras al revés
    nombres = [m_.name for m_ in me.materials]
    return v[t], uv[l], np.array(nombres)[m[p]], p

def partir(s):
    """Zonas de una escena: {nombre: [pieza, ...]}. Cada pieza es un objeto, o un trozo si el objeto es muy grande."""
    zonas = {}
    for zona in s.collection.children:
        for c in [zona, *zona.children]:
            for o in c.objects:
                if o.type != 'MESH' or not o.data.polygons: continue
                P, uv, mat, cara = triangulos(o); lo, hi = P.min((0, 1)), P.max((0, 1)); cielo = 'Cielo' in c.name or c is zona
                base = {'nombre': o.name, 'choque': bool(o.get('choque')) and not SIN_CHOQUE.search(o.name), 'sinNiebla': round(float(o.get('sin_niebla', 0)), 3), 'cielo': cielo}
                entero = max(hi[:2] - lo[:2]) > 200 and len(P) < 5000   # el campo de fondo: enorme y casi sin detalle, no vale la pena partirlo
                lugar = 'Cielo' if cielo else 'Campo' if entero else c.name + (' fuera' if FUERA.search(o.name) else '')
                if cielo or entero or max(hi[:2] - lo[:2]) < CUADRO * 1.3: k = np.repeat(np.floor((lo + hi)[None, :2] / 2 / CUADRO), len(P), 0)
                else: k = np.floor(P.mean(1)[:, :2] / CUADRO)
                if cielo or entero: k[:] = 0
                for q in np.unique(k, axis=0):
                    e = (k == q).all(1); zonas.setdefault((lugar, *map(int, q)), []).append({**base, 'P': P[e], 'uv': uv[e], 'mat': mat[e], 'cara': cara[e]})
    # las zonas con cuatro cosas se juntan con la vecina del mismo lugar
    centro = lambda z: np.concatenate([p['P'].reshape(-1, 3) for p in z]).mean(0); tam = lambda z: sum(len(p['P']) for p in z)
    for k in sorted(zonas, key=lambda k: tam(zonas[k])):
        otras = [j for j in zonas if j[0] == k[0] and j != k]
        if tam(zonas[k]) < 700 and otras: j = min(otras, key=lambda j: np.linalg.norm(centro(zonas[j]) - centro(zonas[k]))); zonas[j] += zonas.pop(k)
    return zonas

def ligera(piezas, r):
    """La zona vista de lejos: quedan algunas de las hojas, pétalos y espinas, agrandadas para cubrir lo mismo, y todo va junto."""
    grupos, total = {}, 0
    for p in piezas:
        P = p['P'].copy(); _, c = np.unique(p['cara'], return_inverse=True); n = c.max() + 1
        lo, hi = np.full((n, 3), np.inf), np.full((n, 3), -np.inf); np.minimum.at(lo, c, P.min(1)); np.maximum.at(hi, c, P.max(1))
        hoja = np.array([bool(ORGANICO.match(m)) for m in p['mat']]) & ((hi - lo).max(1) < .6)[c]; queda = ~hoja | (r.random(n) < QUEDAN)[c]
        P = np.where(hoja[:, None, None], (P - ((lo + hi) / 2)[c][:, None]) / math.sqrt(QUEDAN) + ((lo + hi) / 2)[c][:, None], P)
        grupos.setdefault(p['sinNiebla'], []).append((P[queda], p['uv'][queda], p['mat'][queda], c[queda] + total)); total += n
    return [{'sinNiebla': k, **{q: np.concatenate(v) for q, v in zip(('P', 'uv', 'mat', 'cara'), zip(*g))}} for k, g in grupos.items()]

def exportar_zona(archivo, piezas):
    """Un FBX con las piezas p000, p001... Sus datos van en mapa.json."""
    s = bpy.data.scenes.new('exportar'); bpy.context.window.scene = s
    for i, p in enumerate(piezas):
        nombres = sorted(set(p['mat'])); me = bpy.data.meshes.new(f'p{i:03}')
        v, t = np.unique(p['P'].reshape(-1, 3).round(4), axis=0, return_inverse=True); t = t.reshape(-1, 3)
        bien = (t[:, 0] != t[:, 1]) & (t[:, 1] != t[:, 2]) & (t[:, 0] != t[:, 2]); t, uv, mat, cara = t[bien], p['uv'][bien], p['mat'][bien], p['cara'][bien]
        # dos triángulos seguidos de la misma cara vuelven a ser un cuadrado: el archivo pesa la mitad
        par = np.zeros(len(t), bool); par[:-1] = (cara[:-1] == cara[1:]) & (t[:-1, 0] == t[1:, 0]) & (t[:-1, 2] == t[1:, 1]) & (t[:-1, 1] != t[1:, 2])
        repetida = np.bincount(cara, minlength=cara.max() + 1)[cara] == 2; par &= repetida; segundo = np.roll(par, 1); caras, uvs, ms = [], [], []
        for j in np.flatnonzero(~segundo):
            caras.append([*t[j].tolist(), int(t[j + 1, 2])] if par[j] else t[j].tolist()); uvs += uv[j].tolist() + ([uv[j + 1, 2].tolist()] if par[j] else []); ms.append(mat[j])
        me.from_pydata(v.tolist(), [], caras); me.uv_layers.new(name='UV').data.foreach_set('uv', np.array(uvs, np.float32).ravel())
        for m in nombres: me.materials.append(bpy.data.materials[m])
        me.polygons.foreach_set('material_index', np.searchsorted(nombres, ms).astype(np.int32)); me.update()
        s.collection.objects.link(bpy.data.objects.new(me.name, me))
    bpy.ops.export_scene.fbx(filepath=os.path.join(UNITY, 'Modelos', archivo + '.fbx'), object_types={'MESH'}, axis_forward='Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', bake_anim=False, use_mesh_modifiers=False, path_mode='STRIP')
    for o in list(s.objects): me = o.data; bpy.data.objects.remove(o); bpy.data.meshes.remove(me)
    bpy.data.scenes.remove(s)

def preparar(clave, zonas, lejos):
    """Datos para los rayos: lo opaco tapa; lo transparente se ve pero no tapa."""
    global D
    piezas = [(i, p) for i, z in enumerate(zonas) for p in z if not p['cielo']]
    op = np.concatenate([p['P'][~np.isin(p['mat'], TRANSPARENTES)] for _, p in piezas]).reshape(-1, 3)
    bvh = BVHTree.FromPolygons(op.tolist(), np.arange(len(op)).reshape(-1, 3).tolist(), all_triangles=True)
    r = np.random.default_rng(7); blancos, cajas = {}, {}
    for i in {i for i, _ in piezas}:
        P = np.concatenate([p['P'] for j, p in piezas if j == i]); a = np.linalg.norm(np.cross(P[:, 1] - P[:, 0], P[:, 2] - P[:, 0]), axis=1)
        # la mitad de los puntos según el área y la otra mitad según la cantidad de detalle
        e = np.concatenate([r.choice(len(P), 1500, p=a / a.sum()), r.choice(len(P), 1500)]); w = r.dirichlet((1, 1, 1), len(e)); q = (P[e] * w[:, :, None]).sum(1); r.shuffle(q)
        blancos[i] = q.tolist(); cajas[i] = (P.min((0, 1)), P.max((0, 1)))
    D = {'bvh': bvh, 'blancos': blancos, 'cajas': cajas, 'lejos': lejos, 'clave': clave}

def visto(a, b):
    d = b - a; L = d.length
    return L < .1 or D['bvh'].ray_cast(a, d / L, L - .08)[0] is None

def mirar_casilla(arg):
    """Zonas que se ven desde algún punto de la casilla, más las que la tocan (hacen falta para no caerse)."""
    n, lo = arg; r = np.random.default_rng(n); hi = lo + np.array(CELDA); res = []
    ojos = [Vector(p) for p in r.uniform(lo, hi, (16, 3))]
    for i, (a, b) in D['cajas'].items():
        d = np.linalg.norm(np.maximum(0, np.maximum(a - hi, lo - b)))
        if d < 3: res.append(i); continue
        if d > D['lejos']: continue
        B = D['blancos'][i]; e = r.integers(len(B), size=(16, 24))
        if any(visto(o, Vector(B[k])) for o, f in zip(ojos, e) for k in f): res.append(i)
    return res

def visibilidad(clave, zonas, lejos):
    preparar(clave, zonas, lejos); lim = np.array(MIRADORES[clave], float); dim = np.ceil((lim[:, 1] - lim[:, 0]) / CELDA).astype(int)
    casillas = [lim[:, 0] + np.array((x, y, z)) * CELDA for y in range(dim[1]) for z in range(dim[2]) for x in range(dim[0])]  # mismo orden que lee Unity: x, luego altura, luego fondo
    with mp.get_context('fork').Pool(4) as pool: v = pool.map(mirar_casilla, list(enumerate(casillas)), chunksize=16)
    inicio, lista = [0], []
    for c in v: lista += sorted(c); inicio.append(len(lista))
    o = lim[:, 0]
    return {'origen': [o[0], o[2], o[1]], 'casilla': [CELDA[0], CELDA[2], CELDA[1]], 'cantidad': [int(dim[0]), int(dim[2]), int(dim[1])], 'inicio': inicio, 'zonas': lista}

def principal():
    addon_utils.enable('io_scene_fbx'); bpy.ops.wm.open_mainfile(filepath=os.path.join(RAIZ, 'NivelCorazon.blend')); t = time.time()
    from kit import MATERIALES
    viejo = json.load(open(os.path.join(ANTES, 'nivel_corazon.json'), encoding='utf-8')); datos = {'materiales': viejo['materiales'], 'mapas': []}
    for d in ('Modelos', 'Texturas'): shutil.rmtree(os.path.join(UNITY, d), ignore_errors=True); os.makedirs(os.path.join(UNITY, d))
    for m in datos['materiales']:
        if m['textura']: shutil.copy(os.path.join(ANTES, 'Texturas', m['textura'] + '.png'), os.path.join(UNITY, 'Texturas'))
    # un material puesto a mano en Blender que el juego no conoce: sale con su color, sin textura
    conocidos = {m['nombre'] for m in datos['materiales']}
    for e in viejo['escenas']:
        s = bpy.data.scenes[e['nombre']]; clave = CLAVES[e['nombre'][0]]; bpy.context.window.scene = s; bpy.context.view_layer.update()
        z = partir(s); nombres = sorted(z); lejos = {'plaza': 175, 'camino': 275, 'iglesia': 195}[clave]; zonas = []
        for m in sorted({str(x) for k in nombres for p in z[k] for x in p['mat']} - conocidos):
            c = bpy.data.materials[m].diffuse_color; print('  material nuevo, sale solo con color:', m); conocidos.add(m); datos['materiales'].append({'nombre': m, 'textura': '', 'tipo': '', 'color': [round(v, 3) for v in c[:3]]})
        for i, k in enumerate(nombres):
            archivo = f'{clave}_{i:02}'; exportar_zona(archivo, z[k]); P = np.concatenate([p['P'].reshape(-1, 3) for p in z[k]]); a, b = P.min(0), P.max(0); u = lambda v: [round(float(v[0]), 2), round(float(v[2]), 2), round(float(v[1]), 2)]
            zonas.append({'archivo': archivo, 'lugar': k[0], 'siempre': k[0] in ('Cielo', 'Campo'), 'minimo': u(a), 'maximo': u(b), 'piezas': [{q: p[q] for q in ('nombre', 'choque', 'sinNiebla', 'cielo')} for p in z[k]]})
        azar = np.random.default_rng(11); lejanas = [(i, p) for i, k in enumerate(nombres) if not zonas[i]['siempre'] for p in ligera(z[k], azar)]; exportar_zona(clave + '_lejos', [p for _, p in lejanas])
        v = visibilidad(clave, [z[k] for k in nombres], lejos); cuantas = np.diff(v['inicio']); tri = [sum(len(p['P']) for p in z[k]) for k in nombres]
        print(f"{clave}: {len(nombres)} zonas, {sum(tri)} triángulos ({sum(len(p['P']) for _, p in lejanas)} en la versión ligera), {len(cuantas)} casillas, se ven de media {cuantas.mean():.1f} zonas ({time.time() - t:.0f} s)")
        datos['mapas'].append({'nombre': e['nombre'][2:], 'clave': clave, 'niebla': e['niebla'], 'colorNiebla': e['colorNiebla'], 'ambiente': e['ambiente'], 'sol': .15 if e['ambiente'] < 1 else .8, 'lejos': lejos, 'zonas': zonas, 'lejanas': [{'zona': i, 'sinNiebla': p['sinNiebla'], 'triangulos': len(p['P'])} for i, p in lejanas], 'vista': v, 'luces': e['luces'], 'puntos': [p for p in e['puntos'] if p['nombre'].startswith(('INICIO', 'PORTAL'))]})
    json.dump(datos, open(os.path.join(UNITY, 'mapa.json'), 'w', encoding='utf-8'), ensure_ascii=False, separators=(',', ':'))
    print(f'listo en {time.time() - t:.0f} s')

if __name__ == '__main__': sys.path.insert(0, AQUI); principal()
