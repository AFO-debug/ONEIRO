"""Escribe todos los movimientos en Sujeto.blend y Estatua.blend, y los FBX y texturas del proyecto de Unity.
Uso: python exportar.py   (después de modelo.py). Al final vuelve a abrir cada FBX y comprueba que los huesos quedaron donde debían."""
import os, sys, shutil, subprocess
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, addon_utils
import numpy as np
import animar, clips
from modelo import RAIZ
UNITY = os.path.join(os.path.dirname(os.path.dirname(RAIZ)), 'Pruebas Unity', 'Combate', 'Assets', 'Modelos')

def exportar(quien):
    addon_utils.enable('io_scene_fbx'); bpy.ops.wm.open_mainfile(filepath=os.path.join(RAIZ, quien+'.blend')); esq = bpy.data.objects['Esqueleto']; s = bpy.context.scene; s.render.fps = animar.FPS*animar.FINO
    for a in list(bpy.data.actions): bpy.data.actions.remove(a)
    ocultas = animar.en_mano() if quien == 'Sujeto' else None; fin = 0; prueba = {}
    for n, c in clips.CLIPS[quien].items():
        cs, av = animar.resolver(c, ocultas); animar.accion(esq, n, cs); fin = max(fin, len(cs)-1); f = len(cs)//2; prueba[n] = (f, {h: animar.W@cs[f].p[h] for h in ('mano.R', 'mano.L', 'cabeza', 'pie.R', 'falda2.delL')})
        if av and max(av) > .06: print('aviso:', n, 'la mano izquierda se separa', round(max(av), 3), 'm')
        for i in range(1, len(cs)):   # nada debe saltar de un cuadro al siguiente
            d = max(np.linalg.norm(cs[i].p[h]-cs[i-1].p[h]) for h in ('cadera', 'cabeza', 'mano.R', 'mano.L', 'pie.R', 'pie.L'))
            if d > .55/animar.FINO: print('aviso: salto en', n, i/animar.FINO, round(d, 2))
        if c.bucle:
            d = max(np.linalg.norm(cs[0].p[h]-cs[-1].p[h]) for h in cs[0].p)
            if d > .06: print('aviso: el bucle', n, 'no cierra', round(d, 3))
    s.frame_start, s.frame_end = 0, fin; esq.animation_data.action = bpy.data.actions['Quieto_T' if quien == 'Sujeto' else 'Quieto']; bpy.context.preferences.filepaths.save_version = 0; bpy.ops.wm.save_as_mainfile(filepath=os.path.join(RAIZ, quien+'.blend'), compress=True)
    os.makedirs(UNITY, exist_ok=True); f = os.path.join(UNITY, quien+'.fbx'); bpy.ops.object.select_all(action='SELECT')
    bpy.ops.export_scene.fbx(filepath=f, use_selection=True, object_types={'ARMATURE', 'MESH'}, axis_forward='-Z', axis_up='Y', apply_scale_options='FBX_SCALE_ALL', add_leaf_bones=False, mesh_smooth_type='OFF', use_tspace=False, bake_anim=True, bake_anim_use_all_bones=True,
        bake_anim_use_nla_strips=False, bake_anim_use_all_actions=True, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0, path_mode='STRIP')
    # comprobación: abrir el FBX y medir
    bpy.ops.wm.read_factory_settings(use_empty=True); addon_utils.enable('io_scene_fbx'); bpy.context.scene.render.fps = animar.FPS*animar.FINO; bpy.ops.import_scene.fbx(filepath=f, automatic_bone_orientation=False); esq = next(o for o in bpy.data.objects if o.type == 'ARMATURE'); peor = 0; faltan = []
    for n, (fr, P) in prueba.items():
        a = next((a for a in bpy.data.actions if a.name.split('|')[-1] == n or a.name.split('|')[-2:-1] == [n]), None)
        if not a: faltan.append(n); continue
        esq.animation_data.action = a
        if a.slots: esq.animation_data.action_slot = a.slots[0]
        bpy.context.scene.frame_set(int(a.frame_range[0])+fr); dg = bpy.context.evaluated_depsgraph_get(); e = esq.evaluated_get(dg)
        for h, p in P.items(): d = np.linalg.norm(np.array(e.matrix_world@e.pose.bones[h].head)-p); peor = max(peor, d)
    print(quien, len(prueba), 'movimientos; faltan', faltan, '; error máximo de huesos', round(float(peor), 4), 'm;', [a.name for a in bpy.data.actions][:3], round(os.path.getsize(f)/1e6, 1), 'MB')

if __name__ == '__main__':
    if len(sys.argv) > 1: exportar(sys.argv[1]); sys.exit()
    ps = [subprocess.Popen([sys.executable, '-W', 'ignore', os.path.abspath(__file__), q]) for q in clips.CLIPS]; mal = [p.wait() for p in ps]
    T = os.path.join(UNITY, 'Texturas'); os.makedirs(T, exist_ok=True); [shutil.copy(os.path.join(RAIZ, 'texturas', q+'_color.png'), T) for q in clips.CLIPS]
    A = os.path.join(os.path.dirname(RAIZ), 'Armas', 'texturas'); [shutil.copy(os.path.join(A, f), T) for f in os.listdir(A)]
    sys.exit(max(mal))
