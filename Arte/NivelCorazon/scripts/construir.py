"""Construye el nivel del corazón. Uso: python construir.py [plaza camino iglesia] [--render cam1,cam2] [--guardar]"""
import sys, os, time; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from kit import *
import kit, addon_utils
kit.MATERIALES['Vista del marco'] = ('vista_marco', 1, 'luz', 1.0)

def hacer(partes):
    esc = {}
    if 'plaza' in partes:
        s = escena('1 Plaza y alas', .0135); rnd.seed(21); import zona_plaza; zona_plaza.construir(s)
        for mod, sem in (('zona_azul', 5), ('zona_roja', 9)):
            if os.path.exists(os.path.join(kit.AQUI, mod + '.py')): rnd.seed(sem); __import__(mod).construir(s)
        esc['plaza'] = s
    if 'camino' in partes: s = escena('2 Camino y laberinto', .0085); rnd.seed(12); import zona_camino; zona_camino.construir(s); esc['camino'] = s
    if 'iglesia' in partes: s = escena('3 Iglesia por dentro', .012, (150, 138, 176), .55); rnd.seed(33); import zona_iglesia; zona_iglesia.construir(s); esc['iglesia'] = s
    for s in esc.values():
        if s.name[0] != '3':
            l = bpy.data.lights.new('Luz del cielo nublado', 'SUN'); l.energy = 1.9; l.color = (.96, .93, 1); l.angle = .25; o = bpy.data.objects.new(l.name, l); o.rotation_euler = (rad(42), rad(18), rad(-35)); s.collection.objects.link(o)
    v = bpy.data.scenes.get('Scene')
    if v and esc: bpy.data.scenes.remove(v)
    return esc

def renderizar(s, camara, ruta, ancho=1280, alto=720, muestras=24):
    s.camera = bpy.data.objects[camara]; r = s.render; r.engine = 'CYCLES'; s.cycles.samples = muestras; s.cycles.use_denoising = True; s.cycles.max_bounces = 4; s.cycles.transparent_max_bounces = 24
    r.resolution_x, r.resolution_y, r.filepath = ancho, alto, ruta; r.use_persistent_data = True; t = time.time(); bpy.ops.render.render(write_still=True, scene=s.name); print(f'{camara}: {time.time()-t:.0f} s')

if __name__ == '__main__':
    addon_utils.enable('cycles'); a = sys.argv[1:]; partes = [p for p in a if p in ('plaza', 'camino', 'iglesia')] or ['plaza', 'camino', 'iglesia']; t = time.time(); esc = hacer(partes); print(f'construido en {time.time()-t:.0f} s')
    for s in esc.values():
        o = [x for x in s.objects if x.type == 'MESH']; print(s.name, len(o), 'mallas', sum(len(p.vertices) - 2 for x in o for p in x.data.polygons), 'triángulos')
    if '--render' in a:
        os.makedirs('/tmp/r', exist_ok=True); an = int(a[a.index('--ancho')+1]) if '--ancho' in a else 800
        for n in a[a.index('--render')+1].split(','):
            for s in esc.values():
                for c in [x for x in s.objects if x.type == 'CAMERA' and (n in x.name)]: renderizar(s, c.name, f'/tmp/r/{c.name}.png', an, an*9//16, 8)
