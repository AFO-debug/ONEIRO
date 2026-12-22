"""Herramientas para construir el nivel en Blender por código.
Coordenadas: x e y son el suelo y z es arriba. (x, y, z) de Blender = (x, z, y) de Unity."""
import bpy, os, math, random
import numpy as np
from mathutils import Matrix, Vector, Euler, Quaternion, noise

AQUI = os.path.dirname(os.path.abspath(__file__))
TEXTURAS = os.path.join(os.path.dirname(AQUI), 'texturas')
rnd = random.Random(21)
def R(a, b): return rnd.uniform(a, b)
def prob(p): return rnd.random() < p
pi, sin, cos, rad = math.pi, math.sin, math.cos, math.radians

# material: (textura, metros por repetición, opciones)
MATERIALES = {
    'Damero': ('damero', 6), 'Piedra lavanda': ('piedra_lavanda', 4), 'Piedra clara': ('piedra_clara', 3), 'Piedra azul': ('piedra_azul', 4),
    'Piedra rosa': ('piedra_rosa', 4), 'Piedra lisa': ('piedra_lisa', 2.2), 'Roca': ('roca', 5), 'Losas': ('losas', 4), 'Madera': ('madera', 2),
    'Madera oscura': ('madera_oscura', 2.4), 'Madera de la iglesia': ('madera_iglesia', 3), 'Tejas': ('tejas', 3), 'Dorado': ('dorado', 1.2, 'metal'),
    'Hierro': ('hierro', 1.6, 'metal'), 'Seto': ('seto', 2), 'Seto con rosas': ('seto_rosas', 2.6), 'Campo de rosas': ('campo_rosas', 5), 'Hierba': ('hierba', 4), 'Tierra': ('tierra', 3),
    'Petalo rojo': ('petalo_rojo', 1), 'Petalo rosa': ('petalo_rosa', 1), 'Petalo lila': ('petalo_lila', 1), 'Petalo azul': ('petalo_azul', 1), 'Petalo negro': ('petalo_negro', 1),
    'Tallo': ('tallo', 1), 'Espina': ('espina', 1.5), 'Corteza': ('corteza', 1.5), 'Tela': ('tela', 2), 'Terciopelo': ('terciopelo', 2),
    'Estandarte azul': ('estandarte_azul', 1), 'Estandarte rosa': ('estandarte_rosa', 1), 'Estandarte rojo': ('estandarte_rojo', 1),
    'Papel tapiz': ('papel_tapiz', 2.6), 'Puerta rosa': ('puerta_rosa', 1.6), 'Puerta blanca': ('puerta_blanca', 1), 'Azulejo': ('azulejo', 2.4), 'Suelo de hospital': ('suelo_hospital', 3),
    'Ceramica': ('ceramica', 1), 'Barro': ('barro', 1), 'Pizarra': ('pizarra', 1), 'Libros': ('libros', 2), 'Cuadro cielo': ('cuadro_cielo', 1, 'luz', .9),
    'Vidrio': ('vidrio', 2, 'alfa'), 'Agua': ('agua', 4, 'agua'), 'Vitral azul': ('vitral_azul', 3, 'luz', .9), 'Vitral rosa': ('vitral_rosa', 3, 'luz', .9), 'Roseton': ('roseton', 1, 'luz', 1.1),
    'Ventana': ('ventana', 1), 'Ventana encendida': ('ventana_luz', 1, 'luz', 1.0), 'Esclera': ('esclera', 1, 'luz', .75), 'Iris': ('iris', 1, 'luz', .9),
    'Piel de sapo': ('piel_sapo', .8), 'Peluche': ('peluche', .5), 'Nube': ('nube', 1, 'nube', 1), 'Nube de la nave': ('nube', 1, 'nube', .42), 'Nube exp': ('exp_nube', 1, 'nube', 1), 'Cielo': ('cielo', 1, 'cielo', 1),
}
LISOS = {  # nombre: (color, emisión)
    'Vacio': ((.012, .01, .018), 0), 'Luz calida': ((1, .62, .3), 1.5), 'Luz rosa': ((1, .15, .3), 1.0), 'Luz azul': ((.2, .4, 1), 1.0), 'Luz blanca': ((1, .95, .92), 1.2), 'Hilo rojo': ((.62, .02, .06), .5),
    'Puerta encendida': ((1, .42, .58), 1.5), 'Porcelana': ((.86, .84, .9), 0), 'Jugador': ((.02, .02, .025), 0),
}

def _grupo_niebla():
    g = bpy.data.node_groups.get('Niebla') or bpy.data.node_groups.new('Niebla', 'ShaderNodeTree')
    if g.nodes: return g
    g.interface.new_socket('Superficie', in_out='INPUT', socket_type='NodeSocketShader'); g.interface.new_socket('Superficie', in_out='OUTPUT', socket_type='NodeSocketShader')
    n, l = g.nodes, g.links; i, o = n.new('NodeGroupInput'), n.new('NodeGroupOutput')
    dens, col = n.new('ShaderNodeAttribute'), n.new('ShaderNodeAttribute')
    for a, nom in ((dens, 'niebla_densidad'), (col, 'niebla_color')): a.attribute_type = 'VIEW_LAYER'; a.attribute_name = nom
    cam, lp = n.new('ShaderNodeCameraData'), n.new('ShaderNodeLightPath')
    def m(op, a, b=None, v=None):
        k = n.new('ShaderNodeMath'); k.operation = op; l.new(a, k.inputs[0])
        if b is not None: l.new(b, k.inputs[1])
        elif v is not None: k.inputs[1].default_value = v
        return k.outputs[0]
    # la misma niebla exponencial al cuadrado que usa Unity en el proyecto
    d = m('MULTIPLY', cam.outputs['View Distance'], dens.outputs['Fac']); e = m('EXPONENT', m('MULTIPLY', m('MULTIPLY', d, d), v=-1))
    inv = n.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; l.new(e, inv.inputs[1])
    den = n.new('ShaderNodeAttribute'); den.attribute_type = 'OBJECT'; den.attribute_name = 'sin_niebla'; dn = n.new('ShaderNodeMath'); dn.operation = 'SUBTRACT'; dn.inputs[0].default_value = 1; l.new(den.outputs['Fac'], dn.inputs[1])   # interiores oscuros
    f = m('MULTIPLY', m('MULTIPLY', inv.outputs[0], dn.outputs[0]), lp.outputs['Is Camera Ray']); em, mix = n.new('ShaderNodeEmission'), n.new('ShaderNodeMixShader')
    l.new(col.outputs['Color'], em.inputs[0]); l.new(f, mix.inputs[0]); l.new(i.outputs[0], mix.inputs[1]); l.new(em.outputs[0], mix.inputs[2]); l.new(mix.outputs[0], o.inputs[0])
    for k, nodo in enumerate(n): nodo.location = (k * 190 - 900, (k % 3) * -160)
    return g

def mat(nombre):
    m = bpy.data.materials.get(nombre)
    if m: return m
    m = bpy.data.materials.new(nombre); m.use_nodes = True; nt = m.node_tree; b = next(n for n in nt.nodes if n.type == 'BSDF_PRINCIPLED'); out = next(n for n in nt.nodes if n.type == 'OUTPUT_MATERIAL')
    b.inputs['Roughness'].default_value = .92; b.inputs['Specular IOR Level'].default_value = .15; niebla = True
    if nombre in LISOS:
        c, e = LISOS[nombre]; b.inputs['Base Color'].default_value = (*c, 1); m.diffuse_color = (*c, 1)
        if e: b.inputs['Emission Color'].default_value = (*c, 1); b.inputs['Emission Strength'].default_value = e
    else:
        d = MATERIALES[nombre]; op = d[2] if len(d) > 2 else ''
        t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(os.path.join(TEXTURAS, d[0] + '.png'), check_existing=True); t.interpolation = 'Linear' if op == 'cielo' else 'Closest'; t.location = (-420, 200)
        nt.links.new(t.outputs[0], b.inputs['Base Color'])
        if op == 'metal': b.inputs['Metallic'].default_value = .35; b.inputs['Roughness'].default_value = .5
        if op == 'agua': b.inputs['Roughness'].default_value = .12; b.inputs['Specular IOR Level'].default_value = .6
        if op in ('luz', 'nube', 'cielo'):
            nt.links.new(t.outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = d[3]
        if op in ('nube', 'cielo'):  # solo color, sin sombras
            nt.links.remove(b.inputs['Base Color'].links[0]); b.inputs['Base Color'].default_value = (0, 0, 0, 1); b.inputs['Specular IOR Level'].default_value = 0; niebla = False
        if op in ('alfa', 'nube'): nt.links.new(t.outputs[1], b.inputs['Alpha']); m.surface_render_method = 'BLENDED'
    if niebla:
        g = nt.nodes.new('ShaderNodeGroup'); g.node_tree = _grupo_niebla(); g.location = (320, 200); out.location = (540, 200)
        nt.links.new(b.outputs[0], g.inputs[0]); nt.links.new(g.outputs[0], out.inputs['Surface'])
    return m

def escala_uv(nombre): return MATERIALES[nombre][1] if nombre in MATERIALES else 1

def TRS(p=(0, 0, 0), r=(0, 0, 0), s=1):
    """Posición, giro en grados (x, y, z) y escala."""
    s = (s, s, s) if isinstance(s, (int, float)) else s
    return Matrix.LocRotScale(Vector(p), Euler([rad(a) for a in r]), Vector(s))

def mirar(p, hacia, arriba=(0, 0, 1)):
    """Matriz en p con su eje z apuntando a 'hacia' (una dirección)."""
    return Matrix.Translation(Vector(p)) @ Vector(hacia).to_track_quat('Z', 'Y').to_matrix().to_4x4()

class Malla:
    """Acumula piezas de muchos materiales en una sola malla facetada."""
    def __init__(self): self.v, self.t, self.uv, self.m, self.mats, self.trozos, self.T = [], [], [], [], [], [], Matrix()
    def _mi(self, nombre):
        if nombre not in self.mats: self.mats.append(nombre)
        return self.mats.index(nombre)
    def cara(self, ps, m, uv=None, T=None):
        ps = [Vector(p) for p in ps]
        if uv is None:
            n = (ps[1] - ps[0]).cross(ps[-1] - ps[0]); a = [abs(c) for c in n]; e = escala_uv(m); k = a.index(max(a))
            uv = [((p.y, p.z) if k == 0 else (p.x, p.z) if k == 1 else (p.x, p.y)) for p in ps]; uv = [(u / e, w / e) for u, w in uv]
        M = self.T @ T if T else self.T; b = len(self.v)
        self.v += [M @ p for p in ps]; self.t.append(tuple(range(b, b + len(ps)))); self.uv += uv; self.m.append(self._mi(m)); return self
    def caja(self, c, t, m, r=(0, 0, 0), sin_base=False, uv1=False):
        """Caja con centro c, tamaño t y giro r. uv1: cada cara muestra la textura entera."""
        T = TRS(c, r); x, y, z = t[0] / 2, t[1] / 2, t[2] / 2; e = escala_uv(m); o = Vector(c)
        P = [(-x,-y,-z),(x,-y,-z),(x,y,-z),(-x,y,-z),(-x,-y,z),(x,-y,z),(x,y,z),(-x,y,z)]
        for q, eje in (((0,1,5,4),1),((1,2,6,5),0),((2,3,7,6),1),((3,0,4,7),0),((4,5,6,7),2),((3,2,1,0),2)):
            if sin_base and q == (3,2,1,0): continue
            ps = [P[i] for i in q]
            if uv1: uv = [(0,0),(1,0),(1,1),(0,1)]
            else:   # vetas a lo largo del lado más largo si es madera
                w = [Vector(p) + o for p in ps]; uv = [((p.y, p.z) if eje == 0 else (p.x, p.z) if eje == 1 else (p.x, p.y)) for p in w]
                if m.startswith('Madera') and m != 'Madera de la iglesia':
                    L = (t[1], t[2]) if eje == 0 else (t[0], t[2]) if eje == 1 else (t[0], t[1])
                    if L[0] > L[1]: uv = [(b, a) for a, b in uv]
                uv = [(a / e, b / e) for a, b in uv]
            self.cara(ps, m, uv, T)
        return self
    def torno(self, perfil, n, m, T=None, fase=0, tapa=True, base=False, m_tapa=None, arco=(0, 1)):
        """Gira un perfil [(radio, altura), ...] con n lados."""
        e = escala_uv(m); a0, a1 = arco; k = [2 * pi * (a0 + (a1 - a0) * i / n) + fase for i in range(n + 1)]; rm = max(r for r, _ in perfil); per = max(1, round(2 * pi * rm * (a1 - a0) / e)); s = 0
        for (r0, z0), (r1, z1) in zip(perfil, perfil[1:]):
            d = math.hypot(r1 - r0, z1 - z0) / e
            for i in range(n):
                a, b = k[i], k[i + 1]; u0, u1 = i / n * per, (i + 1) / n * per
                p = [(r0*cos(a), r0*sin(a), z0), (r0*cos(b), r0*sin(b), z0), (r1*cos(b), r1*sin(b), z1), (r1*cos(a), r1*sin(a), z1)]; uv = [(u0, s), (u1, s), (u1, s + d), (u0, s + d)]
                if r0 < 1e-4: p, uv = p[1:], uv[1:]
                elif r1 < 1e-4: p, uv = p[:3], uv[:3]
                self.cara(p, m, uv, T)
            s += d
        for si, (r, z), inv in ((tapa, perfil[-1], False), (base, perfil[0], True)):
            if si and r > 1e-4:
                p = [(r * cos(a), r * sin(a), z) for a in k[:n + (0 if a1 - a0 == 1 else 1)]]; self.cara(p[::-1] if inv else p, m_tapa or m, None, T)
        return self
    def prisma(self, n, r0, r1, h, m, T=None, fase=0, **k): return self.torno([(r0, 0), (r1, h)], n, m, T, fase, **k)
    def cono(self, n, r, h, m, T=None, fase=0): return self.torno([(r, 0), (0, h)], n, m, T, fase)
    def tubo(self, pts, radios, n, m, T=None, puntas=True):
        """Tubo a lo largo de puntos; radios es un número o una lista."""
        pts = [Vector(p) for p in pts]; rs = radios if isinstance(radios, (list, tuple)) else [radios] * len(pts); e = escala_uv(m); an = []; ref = None; s = 0; ss = []
        for i, p in enumerate(pts):
            t = (pts[min(i + 1, len(pts) - 1)] - pts[max(i - 1, 0)]).normalized()
            if ref is None: ref = t.orthogonal().normalized()
            ref = (ref - t * ref.dot(t)); ref = ref.normalized() if ref.length > 1e-5 else t.orthogonal().normalized(); b = t.cross(ref)
            an.append([p + (ref * cos(2*pi*k/n) + b * sin(2*pi*k/n)) * max(rs[i], 1e-4) for k in range(n)]); ss.append(s)
            if i < len(pts) - 1: s += (pts[i + 1] - p).length / e
        per = max(1, round(2 * pi * max(rs) / e))
        for i in range(len(pts) - 1):
            for k in range(n):
                q = (k + 1) % n; self.cara([an[i][k], an[i][q], an[i+1][q], an[i+1][k]], m, [(k/n*per, ss[i]), ((k+1)/n*per, ss[i]), ((k+1)/n*per, ss[i+1]), (k/n*per, ss[i+1])], T)
        if puntas:
            if rs[0] > .01: self.cara(an[0][::-1], m, None, T)
            if rs[-1] > .01: self.cara(an[-1], m, None, T)
        return self
    def extruir(self, contorno, prof, m, T=None, m_lado=None):
        """Contorno 2D (x, z) en sentido antihorario, extruido en y (centrado)."""
        h = prof / 2; f = [(x, -h, z) for x, z in contorno]; b = [(x, h, z) for x, z in contorno]
        self.cara(f, m, None, T); self.cara(b[::-1], m, None, T); k = len(contorno); s = 0; e = escala_uv(m_lado or m)
        for i in range(k):
            j = (i + 1) % k; d = math.dist(contorno[i], contorno[j]) / e; self.cara([b[i], b[j], f[j], f[i]][::-1], m_lado or m, [(0, s), (0, s + d), (prof / e, s + d), (prof / e, s)][::-1], T); s += d
        return self
    def plano(self, ancho, alto, m, T=None, uv=((0,0),(1,0),(1,1),(0,1)), doble=False):
        """Rectángulo de pie (mira hacia -y), con el centro abajo."""
        x = ancho / 2; p = [(-x, 0, 0), (x, 0, 0), (x, 0, alto), (-x, 0, alto)]; self.cara(p, m, list(uv), T)
        if doble: self.cara(p[::-1], m, list(uv)[::-1], T)
        return self
    def _hornear(self):
        if self.t:
            self.trozos.append((np.array([tuple(p) for p in self.v], 'f'), np.array([len(f) for f in self.t]), np.array(self.uv, 'f'), np.array(self.m))); self.v, self.t, self.uv, self.m = [], [], [], []
        return self.trozos
    def poner(self, otra, T=None):
        """Copia otra Malla dentro de ésta con una transformación."""
        self._hornear(); M = np.array(self.T @ (T or Matrix()), 'f'); mapa = None
        for v, n, uv, mi in otra._hornear():
            mapa = np.array([self._mi(x) for x in otra.mats]); nv = v @ M[:3, :3].T + M[:3, 3]
            if np.linalg.det(M[:3, :3]) < 0:
                idx = np.concatenate([np.arange(a + k - 1, a - 1, -1) for a, k in zip(np.cumsum(n) - n, n)]); nv, uv = nv[idx], uv[idx]
            self.trozos.append((nv, n, uv, mapa[mi]))
        return self
    @property
    def triangulos(self): return int(sum((n - 2).sum() for _, n, _, _ in self._hornear()))
    def malla(self, nombre):
        tr = self._hornear(); v = np.concatenate([t[0] for t in tr]); n = np.concatenate([t[1] for t in tr]); uv = np.concatenate([t[2] for t in tr]); mi = np.concatenate([t[3] for t in tr])
        # unir los vértices repetidos, para que la malla sea cómoda de editar
        clave = np.round(v * 2000).astype(np.int64); _, prim, inv = np.unique(clave, axis=0, return_index=True, return_inverse=True); inv = inv.ravel()
        me = bpy.data.meshes.new(nombre); me.vertices.add(len(prim)); me.vertices.foreach_set('co', v[prim].ravel()); me.loops.add(len(v)); me.loops.foreach_set('vertex_index', inv.astype('i'))
        me.polygons.add(len(n)); me.polygons.foreach_set('loop_start', (np.cumsum(n) - n).astype('i')); me.polygons.foreach_set('material_index', mi.astype('i'))
        l = me.uv_layers.new(name='UVMap'); l.data.foreach_set('uv', uv.ravel())
        for x in self.mats: me.materials.append(mat(x))
        me.update(calc_edges=True); me.validate(); me.polygons.foreach_set('use_smooth', [False] * len(me.polygons)); return me

# ---------- objetos ----------
class Zona:
    """Una colección de Blender. Los objetos con choque=False son solo decoración."""
    def __init__(self, nombre, escena, padre=None):
        self.sin_niebla = 0; self.col = bpy.data.collections.new(nombre); (padre.col if padre else escena.collection).children.link(self.col); self.escena = escena
    def sub(self, nombre): return Zona(nombre, self.escena, self)
    def obj(self, nombre, malla, T=None, choque=True):
        me = malla.malla(nombre) if isinstance(malla, Malla) else malla
        o = bpy.data.objects.new(nombre, me); o['choque'] = choque; o['sin_niebla'] = float(self.sin_niebla); o.matrix_world = T or Matrix(); self.col.objects.link(o); return o
    def vacio(self, nombre, p, r=(0, 0, 0), forma='PLAIN_AXES', t=.6, **props):
        o = bpy.data.objects.new(nombre, None); o.empty_display_type = forma; o.empty_display_size = t; o.matrix_world = TRS(p, r); self.col.objects.link(o)
        for k, v in props.items(): o[k] = v
        return o
    def luz(self, nombre, p, color, watts, radio=.25, tipo='POINT', r=(0, 0, 0), alcance=None):
        l = bpy.data.lights.new(nombre, tipo); l.color = color; l.energy = watts; o = bpy.data.objects.new(nombre, l); o.matrix_world = TRS(p, r); self.col.objects.link(o)
        if tipo == 'SUN': l.angle = radio
        else: l.shadow_soft_size = radio
        o['alcance'] = alcance or max(4, watts ** .5 * .6); return o
    def camara(self, nombre, p, hacia, mm=28):
        c = bpy.data.cameras.new(nombre); c.lens = mm; c.clip_end = 900; o = bpy.data.objects.new(nombre, c); o.location = p; o.rotation_euler = (Vector(hacia) - Vector(p)).to_track_quat('-Z', 'Y').to_euler(); self.col.objects.link(o); return o
    def bola(self, nombre, p, r):
        return self.vacio(nombre, p, forma='SPHERE', t=r)

def srgb(c): return tuple(((v / 255 + .055) / 1.055) ** 2.4 if v > 10 else v / 255 / 12.92 for v in c)

def escena(nombre, densidad, niebla=(204, 201, 222), ambiente=1.0, cielo=True):
    s = bpy.data.scenes.new(nombre); w = bpy.data.worlds.new(nombre); s.world = w; w.use_nodes = True; c = srgb(niebla)
    bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*c, 1); bg.inputs[1].default_value = ambiente
    s['niebla_densidad'] = densidad; s['niebla_color'] = c; s.unit_settings.system = 'METRIC'; s.view_settings.view_transform = 'Standard'; return s

def suave(pts, por=6):
    """Curva Catmull-Rom que pasa por los puntos."""
    P = [Vector(p) for p in pts]; P = [P[0] * 2 - P[1]] + P + [P[-1] * 2 - P[-2]]; out = []
    for i in range(1, len(P) - 2):
        a, b, c, d = P[i-1:i+3]
        for k in range(por):
            t = k / por; out.append(.5 * ((2*b) + (c - a) * t + (2*a - 5*b + 4*c - d) * t*t + (3*b - a - 3*c + d) * t**3))
    return out + [P[-2]]
