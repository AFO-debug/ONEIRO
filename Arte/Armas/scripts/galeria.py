"""Hace los renders de Armas.blend, sin modificarlo. Uso: python galeria.py [Tijeras] [Regadera] [Capilla] [Las_tres]"""
import os, sys, math
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
import taller
from taller import RAIZ
ARMAS = ('Tijeras', 'Regadera', 'Capilla')

def fotos(cual):
    R = lambda n: os.path.join(RAIZ, 'renders', n + '.png'); os.makedirs(os.path.join(RAIZ, 'renders'), exist_ok=True); O = bpy.data.objects; V = taller.Vector
    def solo(n):
        for a in ARMAS: bpy.data.collections[a].hide_render = n not in (a, None)
        return O[n].location if n else V((0, 0, 0))
    F = lambda n, c, d, h, mm, tam=(1200, 1200), arriba=None: taller.foto(R(n), c + V(d), c + V(h), mm, tam, arriba, 32)
    # las luces del estudio siguen al arma
    def luces(c): O['Luces'].location = (c.x, c.y, 0)
    if 'Tijeras' in cual: c = solo('Tijeras'); luces(c); F('Tijeras-como_el_dibujo', c, (0, -3, .175), (0, 0, .175), 100, arriba=(0, 0, -1)); F('Tijeras-detalle', c, (-.35, -1.0, .02), (0, 0, .02), 62, arriba=(0, 0, -1)); abrir(17); F('Tijeras-abiertas', c, (1.0, -2.7, .75), (0, 0, .15), 82); abrir(0)
    if 'Regadera' in cual: c = solo('Regadera'); luces(c); F('Regadera-de_lado', c, (2.4, -.75, .45), (0, -.24, .02), 88); F('Regadera-la_rosa', c, (.85, -1.7, .4), (0, -.25, .02), 72)
    if 'Capilla' in cual: c = solo('Capilla'); luces(c); F('Capilla-entera', c, (2.5, -2.4, 1.1), (0, 0, .5), 62); F('Capilla-detalle', c, (1.35, -1.7, 1.2), (0, 0, .93), 60)
    if 'Las_tres' in cual: solo(None); luces(V((0, 0, 0))); O['Tijeras'].location.x = -.72; O['Regadera'].location.x = .02; O['Regadera'].rotation_euler.z = math.radians(-52); O['Capilla'].rotation_euler.z = math.radians(-40); F('Las_tres', V((0, 0, 0)), (.1, -6, 1.3), (0, 0, .85), 76, (1650, 1100))

def abrir(g): bpy.data.objects['Tijeras_Hoja_A'].rotation_euler.y = math.radians(g); bpy.data.objects['Tijeras_Hoja_B'].rotation_euler.y = -math.radians(g)

if __name__ == '__main__':
    bpy.ops.wm.open_mainfile(filepath=os.path.join(RAIZ, 'Armas.blend')); s = bpy.context.scene; s.render.engine = 'CYCLES'; fotos(sys.argv[1:] or [*ARMAS, 'Las_tres'])
