"""Pasa las piezas a Blender, pinta los materiales y los hornea en una textura por arma."""
import bpy, bmesh, os, addon_utils
import numpy as np
from mathutils import Matrix, Vector
addon_utils.enable('cycles'); addon_utils.enable('io_scene_fbx')
RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))

def lin(h): c = [int(h[i:i+2], 16) / 255 for i in (0, 2, 4)]; return tuple(v / 12.92 if v < .04045 else ((v + .055) / 1.055)**2.4 for v in c)
# hondo, medio, arista, metal, rugosidad, relieve, luz
MATS = {'Lavanda': ('3d2a4c', '8a68a0', 'd9bfe2', .4, .45, .12, 0), 'Filo': ('6a5a78', 'b9a9c8', 'f0e6f5', .5, .38, .08, 0),
        'Azul': ('1c2c5c', '4a66b0', '9db8e6', .1, .38, .08, 0), 'Azul claro': ('5f7cab', 'a9c3e8', 'e0ecfb', 0, .5, .05, 0), 'Hueso': ('9a8f92', 'e6dfd6', 'fffaf2', 0, .45, .05, 0), 'Hoja': ('16302f', '3b6862', '86b3a4', 0, .6, .1, 0), 'Agua': ('6fb0e0', 'a8e0ff', 'e0f6ff', 0, .15, 0, .8),
        'Madera': ('24121a', '5e3640', '96626a', 0, .7, .35, 0), 'Teja': ('4a0a18', 'b3233c', 'ea6f7c', 0, .55, .12, 0), 'Oro': ('5c3610', 'cf9640', 'ffe09a', .55, .36, .12, 0), 'Rosa': ('8a3352', 'e58ba6', 'ffd0dc', 0, .5, .05, 0),
        'Vitral rosa': ('e0557c', 'ff7f9f', 'ffc0d0', 0, .15, 0, .6), 'Vitral lila': ('8a78d8', 'b3a0ff', 'dcd4ff', 0, .15, 0, .5), 'Vitral claro': ('ffd9c0', 'fff0dc', 'ffffff', 0, .15, 0, .7)}
LISOS = ('Hueso', 'Agua', 'Vitral rosa', 'Vitral lila', 'Vitral claro')   # sin manchas

def material(n, canal='color'):
    """Material por nodos. canal elige qué se emite para hornear: color, mascara (metal, rugosidad), luz, o None para verlo normal."""
    k = f'{n}|{canal}'; m = bpy.data.materials.get(k)
    if m: return m
    m = bpy.data.materials.new(k); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); N = lambda t, **a: _nodo(nt, t, a); L = nt.links.new; hondo, medio, arista, metal, rug, rel, luz = MATS[n]
    geo = N('ShaderNodeNewGeometry'); obj = N('ShaderNodeTexCoord').outputs['Object']; r1 = N('ShaderNodeTexNoise'); r1.inputs['Scale'].default_value = 38; r1.inputs['Detail'].default_value = 6; r2 = N('ShaderNodeTexNoise'); r2.inputs['Scale'].default_value = 260; r2.inputs['Detail'].default_value = 4
    [L(obj, r.inputs['Vector']) for r in (r1, r2)]
    def mate(op, a, b, c=None):
        x = N('ShaderNodeMath', operation=op, use_clamp=True)
        for i, v in enumerate((a, b, c)):
            if v is None: continue
            if isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: L(v, x.inputs[i])
        return x.outputs[0]
    def rampa(x, a, b): r = N('ShaderNodeMapRange', interpolation_type='SMOOTHSTEP'); L(x, r.inputs[0]); r.inputs[1].default_value = a; r.inputs[2].default_value = b; return r.outputs[0]
    ao = N('ShaderNodeAmbientOcclusion', samples=12); ao.inputs['Distance'].default_value = .022; bi = N('ShaderNodeBevel', samples=6); bi.inputs['Radius'].default_value = .0016; pe = N('ShaderNodeVectorMath', operation='DOT_PRODUCT'); L(bi.outputs[0], pe.inputs[0]); L(geo.outputs['Normal'], pe.inputs[1]); at2 = N('ShaderNodeAttribute', attribute_name='borde')
    luzao = rampa(ao.outputs['AO'], .05, .85); filo = mate('MULTIPLY', mate('ADD', at2.outputs['Fac'], rampa(pe.outputs['Value'], .985, .86)), rampa(r2.outputs[0], .1, .55)); manchas = rampa(r1.outputs[0], .3, .72)
    def mezcla(f, a, b, modo='MIX'):
        x = N('ShaderNodeMix', data_type='RGBA', blend_type=modo); L(f, x.inputs[0]) if not isinstance(f, (int, float)) else setattr(x.inputs[0], 'default_value', f)
        for i, v in ((6, a), (7, b)):
            if isinstance(v, str): x.inputs[i].default_value = (*lin(v), 1)
            else: L(v, x.inputs[i])
        return x.outputs[2]
    c = mezcla(luzao, hondo, medio); v = mezcla(manchas, 'd8d0de', 'ffffff'); c = mezcla(1.0, c, v, 'MULTIPLY') if n not in LISOS else c
    c = mezcla(mate('MULTIPLY', filo, .85 if n not in LISOS else .3), c, arista); at = N('ShaderNodeVertexColor', layer_name='tono'); c = mezcla(1.0, c, at.outputs[0], 'MULTIPLY')
    rr = mate('ADD', mate('MULTIPLY', r2.outputs[0], .2), rug - .1); bump = N('ShaderNodeBump'); bump.inputs['Strength'].default_value = rel; bump.inputs['Distance'].default_value = .0016; L(mate('ADD', mate('MULTIPLY', r2.outputs[0], .5), mate('MULTIPLY', r1.outputs[0], .5)), bump.inputs['Height'])
    out = N('ShaderNodeOutputMaterial')
    if canal == 'normal': b = N('ShaderNodeBsdfDiffuse'); L(bump.outputs[0], b.inputs['Normal'])
    else:
        b = N('ShaderNodeEmission')
        if canal == 'color': L(c, b.inputs[0])
        elif canal == 'mascara': x = N('ShaderNodeCombineColor'); x.inputs[0].default_value = metal; L(rr, x.inputs[1]); x.inputs[2].default_value = 1; L(x.outputs[0], b.inputs[0])
        elif canal == 'luz': L(c, b.inputs[0]); b.inputs[1].default_value = luz
    L(b.outputs[0], out.inputs[0]); t = N('ShaderNodeTexImage', name='destino'); nt.nodes.active = t; return m

def _nodo(nt, t, a):
    x = nt.nodes.new(t)
    for k, v in a.items(): setattr(x, k, v)
    return x

def objeto(nombre, pieza, origen, col):
    v = np.vstack(pieza.v) - origen; me = bpy.data.meshes.new(nombre); me.from_pydata(v.tolist(), [], pieza.f); nombres = sorted(set(pieza.m))
    for n in nombres: me.materials.append(material(n))
    me.polygons.foreach_set('material_index', [nombres.index(x) for x in pieza.m]); a = me.color_attributes.new('tono', 'FLOAT_COLOR', 'POINT'); a.data.foreach_set('color', np.c_[np.vstack(pieza.c), np.ones(len(v))].ravel().astype('f'))
    b = me.attributes.new('borde', 'FLOAT', 'POINT'); b.data.foreach_set('value', np.concatenate(pieza.b).astype('f')); me.polygons.foreach_set('use_smooth', [not p for p in pieza.p]); bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bmesh.ops.triangulate(bm, faces=[f for f in bm.faces if len(f.verts) > 4]); bm.to_mesh(me); bm.free()
    me.set_sharp_from_angle(angle=np.radians(48)); me['mats'] = nombres; o = bpy.data.objects.new(nombre, me); col.objects.link(o); o.location = origen; return o

def armar(nombre, partes):
    """Crea la colección con sus objetos y jerarquía."""
    col = bpy.data.collections.new(nombre); bpy.context.scene.collection.children.link(col); obs = {n: objeto(n, p, np.array(o, float), col) for n, (p, o, _) in partes.items()}; bpy.context.view_layer.update()
    for n, (_, _, pa) in partes.items():
        if pa: obs[n].parent = obs[pa]; obs[n].location = np.array(partes[n][1]) - np.array(partes[pa][1])
    bpy.context.view_layer.update(); return obs

def triangulos(obs): return sum(sum(len(p.vertices) - 2 for p in o.data.polygons) for o in obs.values())

def desplegar(obs):
    """Una sola hoja de UV para todas las partes: se despliega una copia unida y se reparte el resultado."""
    bm = bmesh.new(); [bm.from_mesh(o.data) for o in obs]; me = bpy.data.meshes.new('uv'); bm.to_mesh(me); bm.free(); t = bpy.data.objects.new('uv', me); bpy.context.scene.collection.objects.link(t)
    bpy.ops.object.select_all(action='DESELECT'); t.select_set(True); bpy.context.view_layer.objects.active = t; me.uv_layers.new(name='UVMap'); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
    bpy.ops.uv.smart_project(angle_limit=np.radians(66), island_margin=.0015, area_weight=.3, margin_method='FRACTION'); bpy.ops.uv.select_all(action='SELECT'); bpy.ops.uv.pack_islands(shape_method='CONVEX', margin_method='FRACTION', margin=.0008); bpy.ops.object.mode_set(mode='OBJECT'); uv = np.empty(len(me.loops) * 2, 'f'); me.uv_layers[0].uv.foreach_get('vector', uv); k = 0
    for o in obs: n = len(o.data.loops) * 2; o.data.uv_layers.new(name='UVMap').uv.foreach_set('vector', uv[k:k+n]); k += n
    bpy.data.objects.remove(t); bpy.data.meshes.remove(me)

def hornear(nombre, obs, lado=1024):
    s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.samples = 8; s.render.bake.margin = 0; vl = bpy.context.view_layer; obs = list(obs.values()); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; vl.objects.active = obs[0]
    desplegar(obs); bpy.ops.object.select_all(action='DESELECT'); [o.select_set(True) for o in obs]; vl.objects.active = obs[0]
    os.makedirs(os.path.join(RAIZ, 'texturas'), exist_ok=True); im = {}
    for canal in ('color', 'mascara', 'luz', 'normal'):
        i = im[canal] = bpy.data.images.new(f'{nombre}_{canal}', lado, lado, alpha=False); i.colorspace_settings.name = 'sRGB' if canal in ('color', 'luz') else 'Non-Color'
        for o in obs:
            for k, n in enumerate(o.data['mats']): m = material(n, canal); o.data.materials[k] = m; m.node_tree.nodes['destino'].image = i
        bpy.ops.object.bake(type='NORMAL' if canal == 'normal' else 'EMIT', use_clear=True); 
    # el azul de la máscara dice qué píxeles tienen dibujo; el resto se rellena con el vecino, para que no se vean costuras
    lee = lambda i: (lambda p: (i.pixels.foreach_get(p), p.reshape(lado, lado, 4))[1])(np.empty(lado*lado*4, 'f')); hay = lee(im['mascara'])[..., 2] > .5
    for i in im.values():
        p, h = lee(i), hay.copy()
        for _ in range(6):
            for eje, d in ((0, 1), (0, -1), (1, 1), (1, -1)): n = np.roll(h, d, eje) & ~h; p[n] = np.roll(p, d, eje)[n]; h |= n
        i.pixels.foreach_set(p.ravel())
    q = lee(im['mascara']).reshape(-1, 4); u = np.zeros_like(q); u[:, :3] = q[:, :1]; u[:, 3] = 1 - q[:, 1]   # Unity: metal en RGB, suavidad en alfa
    mu = bpy.data.images.new(f'{nombre}_metal', lado, lado, alpha=True); mu.colorspace_settings.name = 'Non-Color'; mu.alpha_mode = 'CHANNEL_PACKED'; mu.pixels.foreach_set(u.ravel()); im['metal'] = mu; bpy.data.images.remove(im.pop('mascara'))
    for i in im.values(): i.filepath_raw = os.path.join(RAIZ, 'texturas', i.name + '.png'); i.file_format = 'PNG'; i.save(); i.pack()
    # material final, uno solo por arma
    m = bpy.data.materials.new('Arma_' + nombre); m.use_nodes = True; nt = m.node_tree; b = next(x for x in nt.nodes if x.type == 'BSDF_PRINCIPLED'); T = {}
    for k, (c, i) in enumerate(im.items()): t = T[c] = nt.nodes.new('ShaderNodeTexImage'); t.image = i; t.location = (-700, 400 - 300*k)
    inv = nt.nodes.new('ShaderNodeMath'); inv.operation = 'SUBTRACT'; inv.inputs[0].default_value = 1; nm = nt.nodes.new('ShaderNodeNormalMap'); L = nt.links.new
    L(T['color'].outputs[0], b.inputs['Base Color']); L(T['metal'].outputs[0], b.inputs['Metallic']); L(T['metal'].outputs[1], inv.inputs[1]); L(inv.outputs[0], b.inputs['Roughness']); L(T['luz'].outputs[0], b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = 1; L(T['normal'].outputs[0], nm.inputs['Color']); L(nm.outputs[0], b.inputs['Normal'])
    for o in obs: o.data.materials.clear(); o.data.materials.append(m); o.data.polygons.foreach_set('material_index', [0] * len(o.data.polygons)); del o.data['mats']

def estudio():
    """Luces y fondo claro para los renders."""
    s = bpy.context.scene; w = bpy.data.worlds.new('Estudio'); s.world = w; w.use_nodes = True; bg = next(n for n in w.node_tree.nodes if n.type == 'BACKGROUND'); bg.inputs[0].default_value = (*lin('efecef'), 1); bg.inputs[1].default_value = .7; col = bpy.data.collections.new('Estudio'); s.collection.children.link(col)
    for n, p, e, t, c in (('Principal', (-1.6, -2.2, 2.4), 62, 1.2, 'fff1ea'), ('Relleno', (2.4, -1.6, .8), 34, 1.6, 'c9d6ff'), ('Contra', (.8, 2.2, 2.2), 70, 1, 'ffb3cf')):
        l = bpy.data.lights.new(n, 'AREA'); l.energy = e; l.size = t; l.color = lin(c); o = bpy.data.objects.new(n, l); o.location = p; o.rotation_euler = (Vector((0, 0, .4)) - o.location).to_track_quat('-Z', 'Y').to_euler(); col.objects.link(o)
    s.render.engine = 'CYCLES'; s.cycles.samples = 48; s.cycles.use_denoising = True; s.view_settings.view_transform = 'Standard'; return col

def foto(archivo, desde, hacia, mm=60, tam=(1100, 1100), arriba=None, muestras=48):
    s = bpy.context.scene; c = bpy.data.objects.get('Camara')
    if not c: c = bpy.data.objects.new('Camara', bpy.data.cameras.new('Camara')); bpy.data.collections['Estudio'].objects.link(c)
    c.data.lens = mm; d = Vector(hacia) - Vector(desde); R = d.to_track_quat('-Z', 'Y').to_matrix()
    if arriba: z = -d.normalized(); x = Vector(arriba).cross(z).normalized(); R = Matrix((x, z.cross(x), z)).transposed()
    c.matrix_world = Matrix.Translation(desde) @ R.to_4x4(); s.camera = c; s.cycles.samples = muestras; s.render.resolution_x, s.render.resolution_y = tam; s.render.filepath = archivo; bpy.ops.render.render(write_still=True)
