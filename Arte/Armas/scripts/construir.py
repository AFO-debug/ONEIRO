"""Construye las tres armas, las hornea y guarda Armas.blend, los FBX y las texturas.
Uso: python construir.py   (tarda un par de minutos; REEMPLAZA Armas.blend)"""
import os, sys, subprocess, tempfile
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import taller
from taller import RAIZ
ARMAS = {'Tijeras': ('tijeras', (-.85, 0, .33)), 'Regadera': ('regadera', (0, .1, .55)), 'Capilla': ('capilla', (.85, 0, .4))}   # módulo y sitio en la escena

def una(nombre, destino):
    import importlib
    bpy.ops.wm.read_factory_settings(use_empty=True); obs = taller.armar(nombre, importlib.import_module(ARMAS[nombre][0]).partes()); print(nombre, taller.triangulos(obs), 'triángulos'); taller.hornear(nombre, obs)
    bpy.data.libraries.write(destino, {bpy.data.collections[nombre]}, compress=False)

def exportar(nombre):
    """FBX con los ejes normales de Blender: lo que mira hacia -y mira hacia +z en Unity y no hay que girarlo."""
    os.makedirs(os.path.join(RAIZ, 'fbx'), exist_ok=True); bpy.ops.object.select_all(action='DESELECT'); o = bpy.data.objects[nombre]; p = o.location.copy(); o.location = (0, 0, 0); [x.select_set(True) for x in bpy.data.collections[nombre].objects]; bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(RAIZ, 'fbx', nombre + '.fbx'), use_selection=True, object_types={'MESH'}, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', use_tspace=True, bake_anim=False, path_mode='STRIP'); o.location = p

if __name__ == '__main__':
    if len(sys.argv) > 2: una(*sys.argv[1:3]); sys.exit()
    with tempfile.TemporaryDirectory() as d:
        ps = [subprocess.Popen([sys.executable, os.path.abspath(__file__), n, os.path.join(d, n + '.blend')]) for n in ARMAS]
        if any([p.wait() for p in ps]): sys.exit('falló un arma')
        bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.name = 'Armas'
        for n in ARMAS:
            with bpy.data.libraries.load(os.path.join(d, n + '.blend')) as (de, a): a.collections = [n]
            s.collection.children.link(bpy.data.collections[n])
    for i in bpy.data.images: i.filepath = '//texturas/' + i.name + '.png'
    [exportar(n) for n in ARMAS]
    for n, (_, p) in ARMAS.items(): bpy.data.objects[n].location = p
    col = taller.estudio(); e = bpy.data.objects.new('Luces', None); col.objects.link(e)
    for o in list(col.objects):
        if o.type == 'LIGHT': o.parent = e
    bpy.context.view_layer.update()
    s.render.engine = 'BLENDER_EEVEE'
    for i in bpy.data.images:
        if not i.packed_file and i.name != 'Render Result': i.pack()
    bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, 'Armas.blend'), compress=True); print('listo')
