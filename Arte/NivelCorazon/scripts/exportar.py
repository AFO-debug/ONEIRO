"""Guarda el .blend y exporta a Unity: un FBX por lugar, las texturas y un JSON con materiales, luces, choques y puntos de juego."""
import sys, os, json, shutil, unicodedata; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from construir import *
import zona_plaza
RAIZ = os.path.dirname(kit.AQUI); REPO = os.path.dirname(os.path.dirname(RAIZ)); UNITY = os.path.join(REPO, 'Pruebas Unity', 'O.01', 'Assets', 'NivelCorazon')
u = lambda v: [round(v[0], 4), round(v[2], 4), round(v[1], 4)]   # Blender (x, y, z) -> Unity (x, z, y)

def lugares(s):
    """Colecciones que se exportan: las hijas de cada zona."""
    for z in s.collection.children:
        for c in z.children:
            ms = [o for o in c.all_objects if o.type == 'MESH']
            if ms: yield c.name, ms

def exportar(esc):
    for d in ('Modelos', 'Texturas'): os.makedirs(os.path.join(UNITY, d), exist_ok=True)
    datos = {'materiales': [], 'escenas': []}; usados = set()
    for clave, s in esc.items():
        e = {'nombre': s.name, 'archivo': {'plaza': 'NivelCorazon_1_Plaza', 'camino': 'NivelCorazon_2_Camino', 'iglesia': 'NivelCorazon_3_Iglesia'}[clave], 'niebla': s['niebla_densidad'], 'colorNiebla': list(NIEBLA[clave]), 'ambiente': AMBIENTE[clave], 'modelos': [], 'decoracion': [], 'sinNiebla': [], 'apoyos': [], 'luces': [], 'puntos': []}; bpy.context.window.scene = s
        for nombre, ms in lugares(s):
            f = unicodedata.normalize('NFD', nombre).encode('ascii', 'ignore').decode().replace(',', '').replace(' ', '_') + '.fbx'; [o.select_set(False) for o in s.objects]; [o.select_set(True) for o in ms]; s.view_layers[0].objects.active = ms[0]
            bpy.ops.export_scene.fbx(filepath=os.path.join(UNITY, 'Modelos', f), use_selection=True, object_types={'MESH'}, axis_forward='Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', bake_anim=False, use_mesh_modifiers=False, path_mode='STRIP')
            e['modelos'].append(f[:-4]); e['decoracion'] += [o.name for o in ms if not o['choque']]; e['sinNiebla'] += [{'nombre': o.name, 'cuanto': o['sin_niebla']} for o in ms if o['sin_niebla'] > 0]; usados |= {m.name for o in ms for m in o.data.materials}
        # apoyos provisionales en los huecos que piden habilidades que el juego todavía no tiene
        for n, (modo, ps) in zona_plaza.RUTAS.items():
            if modo in ('planeo', 'hilo') and n.startswith('Iglesia') == (clave == 'iglesia') and clave != 'camino':
                for a, b in zip(ps, ps[1:]): e['apoyos'].append(dict(zip('xyz', u([(a[i] + b[i]) / 2 for i in range(3)]))))
        for o in s.objects:
            p, q = o.matrix_world.translation, o.matrix_world.to_euler()
            if o.type == 'LIGHT' and o.data.type == 'POINT': e['luces'].append({'nombre': o.name, 'posicion': u(p), 'color': [round(c, 3) for c in o.data.color], 'intensidad': round(min(2.6, .55 + o.data.energy ** .5 / 24), 2), 'alcance': round(min(34, 4 + o.data.energy ** .5 * .55), 1)})
            if o.type == 'EMPTY': e['puntos'].append({'nombre': o.name, 'posicion': u(p), 'giro': round(-math.degrees(q.z), 1), 'radio': round(o.empty_display_size, 2)})
        datos['escenas'].append(e)
    for n in sorted(usados):
        if n in LISOS: c, l = LISOS[n]; datos['materiales'].append({'nombre': n, 'textura': '', 'tipo': 'luz' if l else '', 'color': [round(1.055 * v ** (1/2.4) - .055 if v > .0031 else v * 12.92, 3) for v in c]})
        else: d = MATERIALES[n]; datos['materiales'].append({'nombre': n, 'textura': d[0], 'tipo': d[2] if len(d) > 2 else '', 'color': [d[3]] * 3 if d[2:3] == ('nube',) else [1, 1, 1]}); shutil.copy(os.path.join(TEXTURAS, d[0] + '.png'), os.path.join(UNITY, 'Texturas'))
    json.dump(datos, open(os.path.join(UNITY, 'nivel_corazon.json'), 'w', encoding='utf-8'), ensure_ascii=False, indent=1)

NIEBLA = {'plaza': (.8, .79, .87), 'camino': (.8, .79, .87), 'iglesia': (.59, .54, .69)}; AMBIENTE = {'plaza': 1.0, 'camino': 1.0, 'iglesia': .62}

def enlazar_directo(directo):
    """El exportador FBX solo encuentra las texturas si el material va directo a la salida, sin el grupo de niebla."""
    for m in bpy.data.materials:
        if not m.use_nodes: continue
        nt = m.node_tree; g = next((n for n in nt.nodes if n.type == 'GROUP'), None); o = next((n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL'), None); b = next((n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'), None)
        if g: nt.links.new((b if directo else g).outputs[0], o.inputs['Surface'])

if __name__ == '__main__':
    addon_utils.enable('cycles'); addon_utils.enable('io_scene_fbx'); esc = hacer(['plaza', 'camino', 'iglesia'])
    if '--sin-blend' not in sys.argv:
        for i in bpy.data.images: i.source == 'FILE' and i.pack()
        for s, c in zip(esc.values(), ('Plaza - entrada', 'Camino - la llegada', 'Interior - la nave')):
            s.camera = bpy.data.objects[c]; s.render.engine = 'BLENDER_EEVEE'; s.render.resolution_x, s.render.resolution_y = 1920, 1080; s.cycles.samples = 64; s.cycles.use_denoising = True
        bpy.context.window.scene = esc['plaza']
        for sc in bpy.data.screens:
            for a in sc.areas:
                for sp in a.spaces:
                    if sp.type == 'VIEW_3D': sp.shading.type = 'MATERIAL'; sp.shading.use_scene_lights = True; sp.shading.use_scene_world = True; sp.clip_end = 1500
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, 'NivelCorazon.blend'), compress=True, relative_remap=True)
    enlazar_directo(True); exportar(esc); print('listo')
