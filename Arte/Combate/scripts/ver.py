"""Lámina de cuadros para revisar movimientos. Uso: python ver.py salida.png Sujeto Tijera1:0,5,8,12 ..."""
import sys, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
import animar, clips
from modelo import RAIZ
from escultura import lin
from mathutils import Vector
def escena(quien, tam=(330, 330), n=6):
    bpy.ops.wm.open_mainfile(filepath=os.path.join(RAIZ, quien+'.blend')); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = n; s.cycles.use_denoising = True; s.cycles.max_bounces = 2; s.render.use_persistent_data = True; s.view_settings.view_transform = 'Standard'; s.render.resolution_x, s.render.resolution_y = tam; s.render.image_settings.file_format = 'PNG'
    w = bpy.data.worlds.new('w'); w.use_nodes = True; s.world = w; w.node_tree.nodes['Background'].inputs[0].default_value = (*lin('8f88ad'), 1); w.node_tree.nodes['Background'].inputs[1].default_value = .8
    l = bpy.data.objects.new('sol', bpy.data.lights.new('sol', 'SUN')); l.data.energy = 2.6; l.data.angle = .1; l.rotation_euler = (.7, -.35, .3); s.collection.objects.link(l)
    bpy.ops.mesh.primitive_plane_add(size=40); m = bpy.data.materials.new('suelo'); m.use_nodes = True; m.node_tree.nodes['Principled BSDF'].inputs['Base Color'].default_value = (*lin('5d5480'), 1); bpy.context.object.data.materials.append(m)
    c = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); s.collection.objects.link(c); s.camera = c; c.data.lens = 50; esq = bpy.data.objects['Esqueleto']; esq.animation_data_clear(); return s, esq
def camara(desde, hacia, mm=72): c = bpy.context.scene.camera; c.data.lens = mm; c.location = desde; c.rotation_euler = (Vector(hacia)-Vector(desde)).to_track_quat('-Z', 'Y').to_euler()
def posar(esq, c):
    M = animar.matrices(c, esq)
    for b in esq.data.bones:
        B = animar.base_de(M, b)
        if B is not None: esq.pose.bones[b.name].matrix_basis = B
def ver_arma(arma):
    for a, o in (('tijeras', 'Tijeras'), ('capilla', 'Capilla'), ('regadera', 'Regadera')):
        if 'Arma_'+o in bpy.data.objects: bpy.data.objects['Arma_'+o].hide_render = a != arma
if __name__ == '__main__':
    from PIL import Image, ImageDraw
    sal, quien = sys.argv[1:3]; s, esq = escena(quien); filas = []; vistas = {'': ((2.1, -4.2, 1.9), (0, -.15, .95)), '@l': ((4.6, -.3, 1.2), (0, -.2, .95)), '@a': ((-1.6, 4.2, 2.3), (0, 0, .95)), '@f': ((0, -4.8, 1.2), (0, 0, .95))}
    for q in sys.argv[3:]:
        n, fs = q.split(':'); n, v = (n.split('@')+[''])[:2] if '@' in n else (n, ''); cl = clips.CLIPS[quien][n]; camara(*vistas['@'+v if v else '']); cs, av = animar.resolver(cl); ver_arma(cl.arma); print(n, 'mano izquierda no llega:', round(max(av), 3) if av else 0); fila = []
        for f in map(int, fs.split(',')): posar(esq, cs[f*animar.FINO]); s.render.filepath = f'/tmp/_f{os.getpid()}.png'; bpy.ops.render.render(write_still=True); im = Image.open(f'/tmp/_f{os.getpid()}.png').convert('RGB'); ImageDraw.Draw(im).text((6, 6), f'{n} {f}', fill='white'); fila.append(im.copy())
        filas.append(fila)
    a, b = filas[0][0].size; L = Image.new('RGB', (a*max(map(len, filas)), b*len(filas))); [L.paste(im, (i*a, j*b)) for j, fl in enumerate(filas) for i, im in enumerate(fl)]; L.save(sal)
