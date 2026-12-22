"""El claro: un campo abierto para probar el combate, hecho con las piezas del nivel del corazón.
Uso: python mapa.py   (escribe Claro.blend, el FBX, sus texturas y los materiales para Unity)"""
import os, sys, json, shutil
AQUI = os.path.dirname(os.path.abspath(__file__)); RAIZ = os.path.dirname(AQUI); sys.path.insert(0, os.path.join(os.path.dirname(RAIZ), 'NivelCorazon', 'scripts'))
import bpy, addon_utils
from kit import *
from piezas import *
UNITY = os.path.join(os.path.dirname(os.path.dirname(RAIZ)), 'Pruebas Unity', 'Combate', 'Assets', 'Modelos')
RADIO = 31   # hasta donde se camina (el mismo número está en CombatBuilder.cs)

def en(a, q, z=0): return Vector((q*cos(rad(a)), q*sin(rad(a)), z))
def disco(g, r0, r1, m, z, n=72, onda=0):
    f = lambda i, r: r*(1+onda*(sin(5*2*pi*i/n)*.6+sin(11*2*pi*i/n+1)*.4)) if r else 0
    for i in range(n):
        a, b = 2*pi*i/n, 2*pi*(i+1)/n; p = lambda t, k, r: (f(k, r)*cos(t), f(k, r)*sin(t), z)
        g.cara([p(a, i, r0), p(a, i, r1), p(b, (i+1) % n, r1), p(b, (i+1) % n, r0)] if r0 else [(0, 0, z), p(a, i, r1), p(b, (i+1) % n, r1)], m)

def hacer():
    s = escena('Claro', .009, cielo=True); z = Zona('Claro', s)
    g = Malla(); isla(g, ovalo(0, 0, 37, 37, 40, .03), 26, 'Hierba', picos=7); z.obj('Suelo', g)
    g = Malla(); disco(g, 0, 8.2, 'Damero', .02); disco(g, 8.2, 9.15, 'Piedra clara', .035); disco(g, 8.65, 13.5, 'Losas', .02, onda=.05)
    for a in range(0, 360, 60): g.poner(Malla().caja((0, 0, .012), (R(8, 11), 2.4, .03), 'Losas'), TRS(en(a+10, 17.5), (0, 0, a+10)))
    z.obj('Plaza del claro', g, None, False)
    # el borde: ruinas bajas, columnas, zarzas y estatuas; se ve el cielo por todos lados
    g = Malla(); d = Malla()
    for i in range(24):
        a = i*15+R(-2, 2); q = 34+R(-.4, .6); T = TRS(en(a, q), (R(-2, 2), R(-3, 3), a+90))
        if i % 6 == 0: muro_arco(g, 5.2, 6.4, 1.1, 2.8, 4.9, 'Piedra lavanda', T, True, m_int='Piedra clara'); arco(g, 2.7, 4.85, .3, 1.35, 'Piedra clara', T, 8, True)
        elif i % 3 == 0: columna(g, en(a, q), R(3.4, 6.5), .5, rota=True); columna(g, en(a+4, q+.4), R(1.2, 2.6), .45, rota=True)
        elif i % 3 == 1: g.poner(pedestal(.95, .8, 'Piedra lisa'), TRS(en(a, q))); g.poner(estatua(('reza', 'rosa', 'vacias')[i//3 % 3], False), TRS(en(a, q, .8), (0, 0, a-90), 1.0))
        else: g.caja(en(a, q, .5), (R(3, 5), .7, R(1, 1.7)), 'Piedra lavanda', (0, R(-3, 3), a+90))
        if i % 2: b = en(a+6, 34.6); t = en(a+96, 1); zarza(d, [b-t*1.6-Vector((0, 0, .4)), b-t*.7+Vector((0, 0, 1.6)), b+t*.6+Vector((0, 0, 2.3)), b+t*1.8-Vector((0, 0, .3))], .16, .05, 'Espina', 5, .7, 2.4)
        mata(d, TRS(en(a+R(4, 9), 33+R(0, 1.6))), ('rosa', 'rojo', 'lila'), 5, R(.6, 1), R(.7, 1.1), det=0)
    z.obj('Ruinas del borde', g); 
    for a, h, c, r in ((35, 17, 'rosa', 5.4), (118, 21, 'rojo', 6.4), (200, 15, 'lila', 4.8), (262, 19, 'rosa', 5.6), (325, 14, 'rojo', 4.6)): rosa_gigante(d, en(a, 41, -5), h, c, r, 2, inclina=.6)
    petalos(d, 420, lambda: (lambda a, q: (q*cos(a), q*sin(a), .05))(R(0, 6.28), 31*rnd.random()**.5), ('rosa', 'rojo', 'rosa')); z.obj('Rosas y espinas', d, None, False)
    g = Malla()
    for a, q, h, r, m in ((80, 78, 40, 4.5, 'Piedra rosa'), (100, 88, 52, 5.2, 'Piedra lavanda'), (62, 92, 34, 3.6, 'Piedra azul'), (150, 84, 36, 4, 'Piedra lavanda'), (20, 86, 42, 4.6, 'Piedra rosa')): torre(g, en(a, q, -14), r, h, m, R(-1.5, 1.5))
    for a, q, h, k in ((240, 62, 6, 1.3), (285, 70, 14, 1.5), (330, 60, 9, 1.2), (180, 66, 16, 1.4)): ruina(g, en(a, q, h), k, R(0, 360))
    z.obj('Torres y ruinas lejanas', g, None, False)
    g = Malla(); cupula(g, 420); z.obj('Cielo', g, None, False)
    p = en(90, 175, 78); m = (Vector((0, 0, 0))-p).normalized(); g = Malla(); g.poner(ojo(.92), TRS(s=30)); z.obj('Ojo del cielo', g, Matrix.Translation(p) @ m.to_track_quat('-Y', 'Z').to_matrix().to_4x4(), False)
    g = Malla(); nubes(g, en(90, 168, 58), 9, 46, (12, 22), (0, 0, 10), .3); [nubes(g, en(a, 190, 30), 3, 40, (16, 30), (0, 0, 10), .25) for a in range(0, 360, 45)]; [nubes(g, en(a, R(78, 120), -20), 1, 6, (18, 28), (0, 0, -10), .1) for a in range(0, 360, 14)]; z.obj('Nubes', g, None, False)
    return s

if __name__ == '__main__':
    bpy.ops.wm.read_factory_settings(use_empty=True); addon_utils.enable('cycles'); addon_utils.enable('io_scene_fbx'); s = hacer(); bpy.context.window.scene = s; ms = [o for o in s.objects if o.type == 'MESH']; print({o.name: sum(len(p.vertices)-2 for p in o.data.polygons) for o in ms})
    os.makedirs(os.path.join(UNITY, 'Texturas'), exist_ok=True); usados = sorted({m.name for o in ms for m in o.data.materials}); datos = []
    for n in usados:
        if n in LISOS: c, l = LISOS[n]; datos.append({'nombre': n, 'textura': '', 'tipo': 'luz' if l else '', 'color': [round(1.055*v**(1/2.4)-.055 if v > .0031 else v*12.92, 3) for v in c]})
        else: d = MATERIALES[n]; datos.append({'nombre': n, 'textura': d[0], 'tipo': d[2] if len(d) > 2 else '', 'color': [1, 1, 1]}); shutil.copy(os.path.join(TEXTURAS, d[0]+'.png'), os.path.join(UNITY, 'Texturas'))
    json.dump({'materiales': datos, 'choques': [o.name for o in ms if o['choque']]}, open(os.path.join(UNITY, 'claro.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)
    [i.pack() for i in bpy.data.images if i.source == 'FILE']; bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, 'Claro.blend'), compress=True)
    for m in bpy.data.materials:   # el exportador no entiende el grupo de niebla
        nt = m.node_tree; b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None); o = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None)
        if b and o: nt.links.new(b.outputs[0], o.inputs['Surface'])
    [o.select_set(o.type == 'MESH') for o in s.objects]; bpy.context.view_layer.objects.active = ms[0]
    bpy.ops.export_scene.fbx(filepath=os.path.join(UNITY, 'Claro.fbx'), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', bake_anim=False, path_mode='STRIP')
