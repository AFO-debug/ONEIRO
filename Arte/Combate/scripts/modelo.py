"""Convierte los cuerpos en modelos de juego: menos polígonos, una textura, huesos y pesos.
Uso: python modelo.py   (escribe Sujeto.blend y Estatua.blend con su esqueleto y, en el protagonista, las armas)"""
import os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
import numpy as np
import cuerpos, huesos
from escultura import limpiar, coleccion
from mathutils import Vector
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.dirname(AQUI); ARMAS = os.path.join(os.path.dirname(RAIZ), 'Armas', 'Armas.blend')
H = huesos.esqueleto()
CARAS = {'Cuerpo': 6500, 'Cabeza': 1500, 'Bata': 5200, 'Cuello': 500, 'Manga': 900, 'Banda': 160, 'Estola': 420, 'Cinto': 360, 'Venda': 420, 'Venda pierna': 110, 'Marco': 500, 'Correa': 300, 'Corazon': 900, 'Halo': 600, 'Rayo': 60, 'Cuenta': 60, 'Soporte': 160, 'Pelo': 70, 'Cuenca': 60, 'Fondo marco': 120, 'Hilacha': 70,
         'Manos': 1400, 'Manto': 4200, 'Esclavina': 1000, 'Capucha': 1800, 'Hueco': 200, 'Punta': 40, 'Rosa': 1000, 'Tallo': 260, 'Pincho': 30}   # triángulos por pieza

# ---------- pesos ----------
def dist(P, n):
    a, b, _ = H[n]; ab = b-a; t = np.clip(((P-a)@ab)/(ab@ab), 0, 1); return np.linalg.norm(P-a-t[:, None]*ab, axis=1)
def por_distancia(P, nombres, k=5): W = np.stack([1/(dist(P, n)+.004)**k for n in nombres], 1); return dict(zip(nombres, (W/W.sum(1, keepdims=True)).T))
def suave(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)
def torso(P):
    """Cadera, columna y pecho según la altura; los hombros siguen un poco a la clavícula y al brazo."""
    z = P[:, 2]; a = suave(1.00, 1.09, z); b = suave(1.13, 1.27, z); c = suave(1.44, 1.50, z); W = {'cadera': 1-a, 'columna': a*(1-b), 'pecho': a*b*(1-c), 'cuello': a*b*c}; ax = np.abs(P[:, 0]); q = suave(.07, .17, ax)*suave(1.24, 1.36, z)*.8; br = suave(.13, .20, ax)*suave(1.24, 1.36, z)*.45
    for k in list(W): W[k] = W[k]*(1-q)
    for s, l in (('R', -1), ('L', 1)): m = (P[:, 0]*l > 0)*q; W['clavicula.'+s] = m*(1-br); W['brazo.'+s] = m*br
    return W
def falda(P, tope=1.03):
    z = P[:, 2]; W = torso(P); g = np.degrees(np.arctan2(P[:, 0], -P[:, 1])); ns = sorted(huesos.FALDA, key=huesos.FALDA.get); an = np.array([huesos.FALDA[n] for n in ns]); f = suave(tope, .90, z) if False else 1-suave(.90, tope, z); lo = 1-suave(.66, .84, z)
    for k in W: W[k] = W[k]*(1-f)
    m = len(ns); aa = np.r_[an, an[0]+360]; gg = np.where(g < an[0], g+360, g); i = np.clip(np.searchsorted(aa, gg, 'right')-1, 0, m-1); t = (gg-aa[i])/(aa[i+1]-aa[i]); t = t*t*(3-2*t)
    for j, n in enumerate(ns): w = f*((i == j)*(1-t)+((i+1) % m == j)*t); W['falda1.'+n] = w*(1-lo); W['falda2.'+n] = w*lo
    return W
def estola(P):
    z = P[:, 2]; a, b, c = 1-suave(1.02, 1.09, z), 1-suave(.80, .92, z), 1-suave(.60, .72, z); return {'cadera': 1-a, 'estola1': a*(1-b), 'estola2': a*b*(1-c), 'estola3': a*b*c}
def fijo(n): return lambda P: {n: np.ones(len(P))}
def lado(P): return 'R' if P[:, 0].mean() < 0 else 'L'
def cuerpo(P):
    W = {}; ax = np.abs(P[:, 0]); mano = ax > .5; todos = ['cadera', 'columna', 'pecho', 'cuello', 'clavicula.R', 'clavicula.L', 'brazo.R', 'brazo.L', 'antebrazo.R', 'antebrazo.L', 'mano.R', 'mano.L', 'muslo.R', 'muslo.L', 'pierna.R', 'pierna.L', 'pie.R', 'pie.L']
    M = np.stack([1/(dist(P, n)+.006)**5 for n in todos], 1)
    for j, n in enumerate(todos):
        if n[-1] in 'RL' and n[-2] == '.': M[:, j] *= (P[:, 0]*(-1 if n[-1] == 'R' else 1) > -.004)
    brazo = [i for i, n in enumerate(todos) if n.startswith(('brazo', 'ante', 'mano', 'clav'))]; pierna = [i for i, n in enumerate(todos) if n.startswith(('muslo', 'pierna', 'pie'))]
    M[np.ix_(P[:, 2] < .95, brazo)] *= (np.abs(P[P[:, 2] < .95][:, :1]) > .3); M[:, pierna] *= (P[:, 2] < 1.0)[:, None]
    M /= M.sum(1, keepdims=True); return {n: M[:, j] for j, n in enumerate(todos)}
def manga(P): s = lado(P); return por_distancia(P, ['clavicula.'+s, 'brazo.'+s, 'antebrazo.'+s], 6)
def manto(P):
    W = falda(P); return W
REGLAS = {'Cuerpo': cuerpo, 'Bata': falda, 'Manga': manga, 'Banda': manga, 'Estola': estola, 'Cinto': torso, 'Correa': torso, 'Venda pierna': lambda P: {'pierna.'+lado(P): np.ones(len(P))}, 'Cuello': fijo('pecho'),
          'Manos': lambda P: {'mano.R': (P[:, 0] < 0)*1., 'mano.L': (P[:, 0] >= 0)*1.}, 'Manto': manto, 'Esclavina': lambda P: torso(P), 'Rosa': fijo('pecho'), 'Tallo': falda, 'Pincho': falda}
RIGIDAS_PECHO = ('Marco', 'Fondo marco', 'Corazon')

# ---------- armado ----------
def base(n): return n.split('.')[0]
def aplicar(o):
    vl = bpy.context.view_layer; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); vl.objects.active = o
    if o.modifiers: bpy.ops.object.convert(target='MESH')
    n = sum(len(p.vertices)-2 for p in o.data.polygons); meta = CARAS[base(o.name)]
    if n > meta*1.1: d = o.modifiers.new('d', 'DECIMATE'); d.ratio = meta/n; bpy.ops.object.convert(target='MESH')
def pesar(o):
    me = o.data; P = np.empty(len(me.vertices)*3); me.vertices.foreach_get('co', P); P = P.reshape(-1, 3); n = base(o.name); W = REGLAS.get(n, fijo('pecho' if n in RIGIDAS_PECHO else 'cabeza'))(P); N = list(W); M = np.stack([W[k] for k in N], 1)
    orden = np.argsort(-M, 1); M[np.arange(len(M))[:, None], orden[:, 4:]] = 0; M[M < .01] = 0; M /= M.sum(1, keepdims=True)   # Unity usa hasta cuatro huesos por vértice
    for j, k in enumerate(N):
        i = np.nonzero(M[:, j])[0]
        if len(i): g = o.vertex_groups.new(name=k); [g.add([int(x)], float(M[x, j]), 'REPLACE') for x in i]
def hornear(o, nombre, lado=2048):
    """Pinta todos los materiales en una sola textura de color, con su sombra."""
    vl = bpy.context.view_layer; bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); vl.objects.active = o
    while o.data.uv_layers: o.data.uv_layers.remove(o.data.uv_layers[0])
    o.data.uv_layers.new(name='UVMap'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.uv.smart_project(angle_limit=np.radians(66), island_margin=.002, area_weight=.3, margin_method='FRACTION'); bpy.ops.object.mode_set(mode='OBJECT')
    im = bpy.data.images.new(nombre+'_color', lado, lado, alpha=False)
    for m in o.data.materials:
        nt = m.node_tree; b = nt.nodes['Principled BSDF']; e = nt.nodes.new('ShaderNodeEmission'); L = b.inputs['Base Color'].links; nt.links.new(L[0].from_socket, e.inputs[0]); nt.links.new(e.outputs[0], next(x for x in nt.nodes if x.type == 'OUTPUT_MATERIAL').inputs[0]); t = nt.nodes.new('ShaderNodeTexImage'); t.image = im; nt.nodes.active = t
    s = bpy.context.scene; s.cycles.samples = 16; s.render.bake.margin = 6; bpy.ops.object.bake(type='EMIT', use_clear=True); d = os.path.join(RAIZ, 'texturas'); os.makedirs(d, exist_ok=True); im.filepath_raw = os.path.join(d, im.name+'.png'); im.file_format = 'PNG'; im.save(); im.pack(); return im
def pintado(nombre, im, luz=0):
    m = bpy.data.materials.new(nombre); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']; b.inputs['Roughness'].default_value = .75; t = m.node_tree.nodes.new('ShaderNodeTexImage'); t.image = im; m.node_tree.links.new(t.outputs[0], b.inputs['Base Color'])
    if luz: m.node_tree.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = luz
    return m
def armadura(con_armas):
    ar = bpy.data.armatures.new('Esqueleto'); o = bpy.data.objects.new('Esqueleto', ar); bpy.context.scene.collection.objects.link(o); bpy.ops.object.select_all(action='DESELECT'); o.select_set(True); bpy.context.view_layer.objects.active = o; bpy.ops.object.mode_set(mode='EDIT')
    for n, (a, b, p) in {**H, **(huesos.armas() if con_armas else {})}.items():
        e = ar.edit_bones.new(n); e.head, e.tail = a, b; e.align_roll(Vector((0, -1, 0)) if abs((b-a)[1]) < .9*np.linalg.norm(b-a) else Vector((0, 0, 1)))
        if p: e.parent = ar.edit_bones[p]
    bpy.ops.object.mode_set(mode='OBJECT'); return o
def unir(obs, nombre):
    bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; bpy.context.view_layer.objects.active = obs[0]; bpy.ops.object.join(); obs[0].name = obs[0].data.name = nombre; return obs[0]
def vestir(o, esq): m = o.modifiers.new('Esqueleto', 'ARMATURE'); m.object = esq; o.parent = esq

def hacer(nombre, forma):
    limpiar(); coleccion('Cuerpo'); forma(); obs = [o for o in bpy.context.scene.objects if o.type == 'MESH']
    for o in [o for o in bpy.context.scene.objects if o.type != 'MESH']: bpy.data.objects.remove(o)
    for o in obs: aplicar(o); pesar(o)
    luz = [o for o in obs if base(o.name) == 'Corazon']; brillan = {m.name for o in luz for m in o.data.materials}
    o = unir(obs, nombre); bpy.ops.object.shade_smooth(); lum = [i for i, m in enumerate(o.data.materials) if m.name in brillan]; es = np.array([p.material_index in lum for p in o.data.polygons]); im = hornear(o, nombre)
    o.data.materials.clear(); o.data.materials.append(pintado(nombre, im)); mi = np.zeros(len(es), 'i')
    if lum: o.data.materials.append(pintado('Corazon', im, 2)); mi = es.astype('i')
    o.data.polygons.foreach_set('material_index', mi); print(nombre, sum(len(p.vertices)-2 for p in o.data.polygons), 'triángulos')
    esq = armadura(nombre == 'Sujeto'); vestir(o, esq)
    if nombre == 'Sujeto':
        with bpy.data.libraries.load(ARMAS) as (de, a): a.collections = ['Tijeras', 'Regadera', 'Capilla']
        for c in a.collections:
            obs = list(c.objects); [bpy.context.scene.collection.objects.link(x) for x in obs]; raiz = next(x for x in obs if not x.parent); raiz.location = (0, 0, 0); bpy.context.view_layer.update()
            for x in obs:
                g = {'Tijeras': 'tijeras', 'Tijeras_Hoja_A': 'hoja_A', 'Tijeras_Hoja_B': 'hoja_B', 'Regadera': 'regadera', 'Regadera_Rosa': 'rosa', 'Capilla': 'capilla'}[x.name]; M = x.matrix_world.copy(); x.data.transform(M); x['g'] = g
            for x in obs: x.parent = None; x.matrix_world.identity(); x.vertex_groups.new(name=x['g']).add(range(len(x.data.vertices)), 1, 'REPLACE')
            vestir(unir(obs, 'Arma_'+c.name), esq); bpy.data.collections.remove(c)
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.file.pack_all(); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, nombre+'.blend'), compress=True)

if __name__ == '__main__':
    for n, f in (('Sujeto', cuerpos.sujeto), ('Estatua', cuerpos.estatua)):
        if len(sys.argv) < 2 or n in sys.argv[1:]: hacer(n, f)
