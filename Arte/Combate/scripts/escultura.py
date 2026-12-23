"""Formas y materiales para las propuestas del protagonista. Mira hacia -Y, mide 1,75 m, en metros."""
import bpy, sys, math, os
import numpy as np
from math import pi
from mathutils import Vector
from skimage.measure import marching_cubes
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import formas
from formas import curva, marcos
import addon_utils; addon_utils.enable('cycles')
A = lambda *a: np.array(a, float)
def lin(h): c = [int(h[i:i+2], 16)/255 for i in (0, 2, 4)]; return tuple(v/12.92 if v < .04045 else ((v+.055)/1.055)**2.4 for v in c)
def paso(a, b, x): t = np.clip((x-a)/(b-a), 0, 1); return t*t*(3-2*t)

# ---------- materiales ----------
def mat(n, c1, c2=None, rug=.8, luz=0, metal=0, raya=None, tela=.0, esc=9, borde=None):
    """c1 color, c2 sombra pintada. raya=(color, repeticiones) usa la UV.x"""
    n = 'Prota '+n; k = bpy.data.materials.get(n)
    if k: return k
    m = bpy.data.materials.new(n); m.use_nodes = True; m.use_backface_culling = False; nt = m.node_tree; b = nt.nodes['Principled BSDF']; L = nt.links.new
    N = lambda t: nt.nodes.new(t)
    def mez(f, a, c, modo='MIX'):
        x = N('ShaderNodeMix'); x.data_type = 'RGBA'; x.blend_type = modo
        for i, v in ((0, f), (6, a), (7, c)):
            if isinstance(v, str): x.inputs[i].default_value = (*lin(v), 1)
            elif isinstance(v, (int, float)): x.inputs[i].default_value = v
            else: L(v, x.inputs[i])
        return x.outputs[2]
    ob = N('ShaderNodeTexCoord').outputs['Object']; no = N('ShaderNodeTexNoise'); no.inputs['Scale'].default_value = esc; no.inputs['Detail'].default_value = 5; L(ob, no.inputs['Vector'])
    r = N('ShaderNodeMapRange'); r.interpolation_type = 'SMOOTHSTEP'; L(no.outputs[0], r.inputs[0]); r.inputs[1].default_value = .32; r.inputs[2].default_value = .68
    col = mez(r.outputs[0], c2 or c1, c1)
    if raya:
        uv = N('ShaderNodeSeparateXYZ'); L(N('ShaderNodeTexCoord').outputs['UV'], uv.inputs[0]); s = N('ShaderNodeMath'); s.operation = 'SINE'; q = N('ShaderNodeMath'); q.operation = 'MULTIPLY'; q.inputs[1].default_value = 2*pi*raya[1]; L(uv.outputs[raya[2] if len(raya) > 2 else 0], q.inputs[0]); L(q.outputs[0], s.inputs[0])
        t = N('ShaderNodeMapRange'); L(s.outputs[0], t.inputs[0]); t.inputs[1].default_value = .1; t.inputs[2].default_value = .3; col = mez(t.outputs[0], col, raya[0])
    ao = N('ShaderNodeAmbientOcclusion'); ao.samples = 6; ao.inputs['Distance'].default_value = .09; a = N('ShaderNodeMapRange'); L(ao.outputs['AO'], a.inputs[0]); a.inputs[1].default_value = .1; a.inputs[2].default_value = .8; a.inputs[3].default_value = .55
    if not luz: col = mez(1.0, col, _gris(nt, a.outputs[0]), 'MULTIPLY')
    L(col, b.inputs['Base Color']); b.inputs['Roughness'].default_value = rug; b.inputs['Metallic'].default_value = metal
    if tela: b.inputs['Sheen Weight'].default_value = tela; b.inputs['Sheen Roughness'].default_value = .5
    if luz: L(col, b.inputs['Emission Color']); b.inputs['Emission Strength'].default_value = luz
    n2 = N('ShaderNodeTexNoise'); n2.inputs['Scale'].default_value = 150; L(ob, n2.inputs['Vector']); bp = N('ShaderNodeBump'); bp.inputs['Strength'].default_value = .12; bp.inputs['Distance'].default_value = .003; L(n2.outputs[0], bp.inputs['Height']); L(bp.outputs[0], b.inputs['Normal'])
    return m
def _gris(nt, s): c = nt.nodes.new('ShaderNodeCombineColor'); [nt.links.new(s, c.inputs[i]) for i in range(3)]; return c.outputs[0]

# ---------- mallas ----------
COL = [None]
def malla(n, v, f, m, uv=None, plano=False):
    me = bpy.data.meshes.new(n); me.from_pydata(np.asarray(v).tolist(), [], [tuple(int(i) for i in q) for q in f]); me.materials.append(m)
    me.polygons.foreach_set('use_smooth', [not plano]*len(me.polygons))
    if uv is not None:
        li = np.empty(len(me.loops), 'i'); me.loops.foreach_get('vertex_index', li); me.uv_layers.new(name='UVMap').uv.foreach_set('vector', np.asarray(uv, 'f')[li].ravel())
    o = bpy.data.objects.new(n, me); COL[0].objects.link(o); return o

def tela(n, S, m, g=.007, cerrada=False, sub=1):
    """Superficie [a, b, 3] con grosor. cerrada: las columnas dan la vuelta."""
    a, b = S.shape[:2]; f = [(i*b+j, i*b+(j+1) % b, (i+1)*b+(j+1) % b, (i+1)*b+j) for i in range(a-1) for j in range(b if cerrada else b-1)]
    U, W = np.meshgrid(np.linspace(0, 1, b), np.linspace(0, 1, a)); 
    if cerrada: U = np.minimum(U, 1)
    o = malla(n, S.reshape(-1, 3), f, m, np.stack([U.ravel(), W.ravel()], 1))
    if g: q = o.modifiers.new('g', 'SOLIDIFY'); q.thickness = g; q.offset = 0
    if sub: q = o.modifiers.new('s', 'SUBSURF'); q.levels = q.render_levels = sub
    return o

def tubo(n, P, r, m, k=14, aplastar=1, ref=None, puntas=48, cerrado=False, fold=0, sem=0):
    P = curva(P, puntas, cerrado) if len(P) < 30 else np.asarray(P); t = np.linspace(0, 1, len(P)); R = np.interp(t, np.linspace(0, 1, len(r)), r) if np.ndim(r) else np.full(len(P), float(r))
    T, N, B = marcos(P, ref); a = np.linspace(0, 2*pi, k, endpoint=False)[None]
    q = R[:, None]*(1 + fold*(np.sin(3*a+sem+9*t[:, None])*.6+np.sin(5*a-14*t[:, None]+2*sem)*.4))
    S = P[:, None] + q[..., None]*(np.cos(a)[..., None]*N[:, None]*aplastar + np.sin(a)[..., None]*B[:, None])
    v = np.vstack([S.reshape(-1, 3), P[:1], P[-1:]]); L = len(P); f = [(i*k+j, i*k+(j+1) % k, (i+1)*k+(j+1) % k, (i+1)*k+j) for i in range(L-1) for j in range(k)]
    f += [(L*k, (j+1) % k, j) for j in range(k)] + [(L*k+1, (L-1)*k+j, (L-1)*k+(j+1) % k) for j in range(k)]
    u = np.stack([np.tile(np.arange(k)/k, L), np.repeat(t, k)], 1); return malla(n, v, f, m, np.vstack([u, [[0, 0], [0, 1]]]))

def pieza(n, p, m, M=np.eye(3), t=(0, 0, 0), e=1, sub=0):
    """Pieza de formas.py (rosas, hojas, bolas). m: diccionario de materiales"""
    q = formas.Pieza().poner(p, M, t, e); v = np.vstack(q.v); noms = sorted(set(q.m)); o = malla(n, v, q.f, m[noms[0]])
    for x in noms[1:]: o.data.materials.append(m[x])
    o.data.polygons.foreach_set('material_index', [noms.index(x) for x in q.m]); 
    if sub: s = o.modifiers.new('s', 'SUBSURF'); s.levels = s.render_levels = sub
    return o

def bola(n, c, r, m, k=20): p = formas.Pieza(); p.bola((0, 0, 0), r, 'x', k); return pieza(n, p, {'x': m}, t=c)

# ---------- distancias ----------
def cono(a, b, ra, rb):
    a, b = np.array(a, float), np.array(b, float)
    def f(P): ab = b-a; h = np.clip(((P-a)@ab)/(ab@ab), 0, 1); return np.linalg.norm(P-a-h[..., None]*ab, axis=-1) - (ra+(rb-ra)*h)
    return f, np.minimum(a-ra, b-rb), np.maximum(a+ra, b+rb)
def elip(c, r):
    c, r = np.array(c, float), np.array(r, float)
    def f(P): q = (P-c)/r; k = np.linalg.norm(q, axis=-1); return k*(k-1)/(np.linalg.norm(q/r, axis=-1)+1e-9)
    return f, c-r, c+r
def une(a, b, k): h = np.clip(.5+.5*(b-a)/k, 0, 1); return b+(a-b)*h-k*h*(1-h)
def quita(a, b, k): h = np.clip(.5-.5*(a+b)/k, 0, 1); return a+(-b-a)*h+k*h*(1-h)

def esculpir(n, partes, m, h=.007, k=.03, menos=(), func=None):
    """partes: [(f, lo, hi), k opcional]; menos: lo que se resta"""
    ps = [(p if len(p) == 4 else (*p, k)) for p in partes]; mg = .06; lo = np.min([p[1] for p in ps], 0)-mg; hi = np.max([p[2] for p in ps], 0)+mg
    ej = [np.arange(lo[i], hi[i]+h, h) for i in range(3)]; D = np.full([len(e) for e in ej], .2, 'f'); 
    def region(a, b, g): return tuple(slice(max(0, int((a[i]-g-lo[i])/h)), min(len(ej[i]), int((b[i]+g-lo[i])/h)+2)) for i in range(3))
    def puntos(s): return np.stack(np.meshgrid(*[ej[i][s[i]] for i in range(3)], indexing='ij'), -1)
    for f, a, b, kk in ps: s = region(a, b, mg+.02); D[s] = une(D[s], f(puntos(s)), kk)
    for f, a, b, kk in menos: s = region(a, b, .05); D[s] = quita(D[s], f(puntos(s)), kk)
    if func: D = func(np.stack(np.meshgrid(*ej, indexing='ij'), -1), D)
    v, c, _, _ = marching_cubes(D, 0, spacing=(h,)*3); o = malla(n, v+lo, c[:, ::-1], m)
    q = o.modifiers.new('suave', 'SMOOTH'); q.iterations = 3; q.factor = .5; return o

# ---------- el ser ----------
POSE = dict(hoR=(-.150, .005, 1.385), coR=(-.232, .035, 1.135), muR=(-.262, -.035, .905), hoL=(.150, .005, 1.385), coL=(.235, .035, 1.135), muL=(.270, -.03, .905),
            caR=(-.082, 0, .90), roR=(-.105, -.025, .495), toR=(-.118, .02, .085), piR=(-.145, -.125, .035), caL=(.082, 0, .90), roL=(.100, -.015, .495), toL=(.112, .03, .085), piL=(.150, -.110, .035))
CZ = 1.605  # centro de la cabeza
def mano(w, d, lado, puno=False, r=1.0, abre=0):
    """Mano sencilla: palma y cinco dedos. d: dirección del antebrazo; lado: -1 derecha, 1 izquierda."""
    w = np.array(w, float); d = np.array(d, float); d /= np.linalg.norm(d); fr = A(0, -1, 0); fr = fr-d*(fr@d); fr /= np.linalg.norm(fr); ad = np.cross(d, fr); ad *= -np.sign(ad[0]*lado) or 1   # ad: hacia el muslo
    out = [(*cono(w, w+d*.055, .021*r, .027*r), .02), (*cono(w+d*.05+fr*.016, w+d*.05-fr*.018, .019*r, .017*r), .02)]
    for i, l in enumerate((.070, .080, .074, .058)):
        b = w+d*.072+fr*(.026-.0175*i); 
        if puno: m1 = b+d*.022+ad*.012; m2 = m1+ad*.032-d*.006; m3 = m2-d*.03; seg = [(b, m1), (m1, m2), (m2, m3)]
        else: ab = fr*(.010-.0066*i)*(1+abre); m1 = b+d*l*.5+ab*.6+ad*.004; m2 = m1+d*l*.48+ab*.4+ad*.016; seg = [(b, m1), (m1, m2)]
        out += [(*cono(p, q, .0098*r, .0088*r), .007) for p, q in seg]
    b = w+d*.022+fr*.022; m1 = b+d*.032+fr*.024+ad*.008; m2 = m1+d*.032+fr*(.002 if not puno else -.012)+ad*(.01 if not puno else .03)
    return out+[(*cono(b, m1, .012*r, .0105*r), .01), (*cono(m1, m2, .0105*r, .0085*r), .007)]

NEGRO = lambda: mat('Vacio', '17141f', '0e0c15', rug=.62, esc=5)
def cuerpo(p=None, puno=(False, False), pies=True, cabeza=True, giro=0, delgado=1.0, extra=(), bajo=1.0):
    # bajo: afina torso y piernas cuando los tapa la ropa
    P = {k: np.array(v, float) for k, v in {**POSE, **(p or {})}.items()}; q = []; g = delgado*bajo
    q += [(*elip((0, .0, 1.27), (.132*g, .088*g, .17)), .05), (*elip((0, .005, 1.08), (.106*g, .072*g, .16)), .07), (*elip((0, .01, .96), (.128*g, .084*g, .13)), .07), (*cono((-.12, .008, 1.392), (.12, .008, 1.392), .042, .042), .05), (*cono((0, .012, 1.40), (0, .004, 1.52), .043, .038), .035)]
    for s, l in (('R', -1), ('L', 1)):
        g = delgado; q += [(*cono(P['ho'+s], P['co'+s], .042*g, .030*g), .035), (*cono(P['co'+s], P['mu'+s], .031*g, .021*g), .02)] + mano(P['mu'+s], P['mu'+s]-P['co'+s], l, puno[l > 0]); g = delgado*bajo
        q += [(*cono(P['ca'+s]*A(.92, 1, 1), P['ro'+s], .070*g, .043*g), .06), (*cono(P['ro'+s], P['to'+s]+A(0, 0, .02), .044*g, .027*g), .025), (*elip(P['ro'+s]*.55+P['to'+s]*.45+A(0, .018, .05), (.040*g, .042*g, .11)), .03)]
        if pies: d = P['pi'+s]-P['to'+s]; q += [(*cono(P['to'+s]-A(0, 0, .02), P['to'+s]+A(0, .03, -.052), .027, .028), .02), (*cono(P['to'+s]+A(0, 0, -.02), P['pi'+s]+A(0, .02, -.004), .034, .027), .035), (*cono(P['pi'+s]+A(-.018*l, .012, -.012), P['pi'+s]+A(.018*l, .018, -.014), .023, .020), .03)]
    o = esculpir('Cuerpo', [*q, *extra], NEGRO(), .006)
    if cabeza: cara(giro)
    return o, P
def cara(giro=0, m=None, extra=()):
    c = A(0, -.005, CZ)
    q = [(*elip(c+A(0, .012, .028), (.108, .122, .122)), .05), (*elip(c+A(0, -.018, -.058), (.074, .088, .092)), .07), (*cono(c+A(0, -.075, -.125), c+A(0, -.07, -.125), .02, .02), .05), *extra]
    s = [(*elip(c+A(x, -.122, -.004), (.031, .040, .037)), .032) for x in (-.044, .044)]
    o = esculpir('Cabeza', q, m or NEGRO(), .005, menos=s); hondo = mat('Cuenca', '020203', rug=1)
    for x in (-.044, .044): pieza('Cuenca', formas.Pieza().bola((0, 0, 0), (.025, .012, .031), 'x', 18), {'x': hondo}, t=c+A(x, -.0925, -.004))
    return o

def corazon(c=(.02, -.102, 1.30), e=.036, luz=2.2, M=np.eye(3), suave=False):
    """Corazón rosa. Se ve pequeño, y una luz lo rodea."""
    t = np.linspace(0, 2*pi, 40, endpoint=False); x = 16*np.sin(t)**3/17; z = (13*np.cos(t)-5*np.cos(2*t)-2*np.cos(3*t)-np.cos(4*t))/17
    a = np.linspace(-1, 1, 11)[:, None]; k = np.sqrt(np.clip(1-a**2, 0, 1)); S = np.stack([x*k, a*.45+0*x, z*k+.0], 2)
    p = formas.Pieza(); p.red(S, 'x'); m = mat('Latido', 'ff6f97', 'ff4d7d', rug=.3, luz=luz); o = pieza('Corazon', p, {'x': m}, M, c, e)
    l = bpy.data.lights.new('Latido', 'POINT'); l.energy = .22; l.color = lin('ff7fa0'); l.shadow_soft_size = .02; lo = bpy.data.objects.new('Luz latido', l); lo.location = A(*c)+A(0, -.07, 0); COL[0].objects.link(lo); return o

# ---------- ropa ----------
def pliegue(th, n, s=0): return .55*np.sin(n*th+s)+.3*np.sin((n*1.62)*th+1.3*s+1)+.25*np.sin((n*.47)*th+2.1*s)
def vuelta(perfil, th, fold=0, n=9, sem=0, bajo=None, mece=(0, 0), filas=44):
    """Ropa que rodea el cuerpo. perfil: [(z, rx, ry, cy)] de arriba abajo; th: ángulos (0 espalda, pi frente); fold crece hacia abajo; bajo(th): cuánto cambia el largo."""
    p = np.array(perfil, float); s = np.r_[0, np.cumsum(np.hypot(np.diff(p[:, 0]), np.diff(p[:, 1])))]; t = np.linspace(0, s[-1], filas)
    from scipy.interpolate import PchipInterpolator as I
    z, rx, ry, cy = [I(s, p[:, k])(t)[:, None] for k in range(4)]; v = (t/s[-1])[:, None]; th = th[None]
    w = paso(.25, 1, v); f = 1+fold*w*pliegue(th, n, sem); zz = z + (bajo(th)*paso(.45, 1, v) if bajo else 0)
    return np.stack([rx*f*np.sin(th)+mece[0]*w**2, cy+ry*f*np.cos(th)+mece[1]*w**2, zz+0*th], 2)
def aro(gap=0, n=120): return np.linspace(-pi+gap, pi-gap, n, endpoint=bool(gap))
def ribete(n, S, m, r=.007, fila=-1, cerrado=True): return tubo(n, S[fila] if not cerrado else np.vstack([S[fila], S[fila][:1]]), r, m, 8)
def manga(n, P, s, r, m, fold=.05, hasta=1.0, g=.006, sem=0):
    a, b, c = P['ho'+s], P['co'+s], P['mu'+s]; ini = a+A(-np.sign(a[0])*.052, 0, .0); c = b+(c-b)*hasta
    C = curva([ini, a*.86+b*.14+A(np.sign(a[0])*.006, 0, 0), b, c], 40); t = np.linspace(0, 1, 40); R = np.interp(t, np.linspace(0, 1, len(r)), r); T, N, B = marcos(C); an = np.linspace(0, 2*pi, 36, endpoint=False)[None]; q = R[:, None]*(1+fold*(np.sin(2*an+16*t[:, None]+sem)+.6*np.sin(3*an-23*t[:, None])))
    S = C[:, None]+q[..., None]*(np.cos(an)[..., None]*N[:, None]+np.sin(an)[..., None]*B[:, None]); tela(n, S, m, g, True); return S
def pernera(n, P, s, r, m, hasta=.9, fold=.05):
    a, b, c = P['ca'+s]+A(0, 0, .03), P['ro'+s], P['to'+s]; c = b+(c-b)*hasta; C = curva([a, b, c], 40); t = np.linspace(0, 1, 40); R = np.interp(t, np.linspace(0, 1, len(r)), r); T, N, B = marcos(C); an = np.linspace(0, 2*pi, 36, endpoint=False)[None]; q = R[:, None]*(1+fold*paso(.2, 1, t)[:, None]*(np.sin(2*an+20*t[:, None])+.5*np.sin(3*an-31*t[:, None])))
    S = C[:, None]+q[..., None]*(np.cos(an)[..., None]*N[:, None]+np.sin(an)[..., None]*B[:, None]); tela(n, S, m, .006, True); return S
def bota(P, s, m, alto=.32, suela=None, r=1.0):
    t, p, k = P['to'+s], P['pi'+s], P['ro'+s]; l = np.sign(t[0]); up = t+(k-t)*(alto/.41)
    q = [(*cono(t, up, .040*r, .052*r), .02), (*cono(t+A(0, .02, -.03), t, .042*r, .040*r), .03), (*cono(t+A(0, 0, -.018), p+A(0, .02, .004), .050*r, .037*r), .04), (*cono(p+A(-.010*l, .02, .002), p+A(.010*l, .018, .002), .036*r, .034*r), .04)]
    def corta(X, D): return np.maximum(D, .012-X[..., 2])
    esculpir('Bota', q, m, .006, func=corta)
    if suela: esculpir('Suela', [(f, a-.008, b+.008, kk) for f, a, b, kk in [(*cono(t+A(0, .02, -.03), t+A(0, 0, -.02), .047*r, .047*r), .03), (*cono(t+A(0, 0, -.018), p+A(0, .015, .012), .046*r, .047*r), .03)]], suela, .006, func=lambda X, D: np.maximum(np.maximum(D, -X[..., 2]), X[..., 2]-.024))
def petalo(c, d, L, W, m, abre=.5, riza=.3, g=.006, arriba=(0, 0, 1), copa=.25, n='Petalo'):
    """Pétalo desde c hacia d, que se curva hacia afuera."""
    d = A(*d); d /= np.linalg.norm(d); up = A(*arriba); x = np.cross(d, up); x /= np.linalg.norm(x); nor = np.cross(x, d); u = np.linspace(-1, 1, 15)[None]; v = np.linspace(0, 1, 17)[:, None]
    w = W*(.35+.65*np.sin(np.clip(v, 0, 1)*pi*.62)**.9)*np.sqrt(np.clip(1-(np.clip(v-.55, 0, 1)/.47)**2.6, .0, 1)); vv = v*(1-.06*np.exp(-(u/.25)**2)*v**3)
    h = abre*L*vv**2+riza*L*np.clip(vv-.6, 0, 1)**2*2+copa*W*(u**2)*(1-v**2*.8)
    return tela(n, A(*c)+(vv*L)[..., None]*d+(u*w)[..., None]*x+h[..., None]*nor, m, g)

# ---------- estudio ----------
def girar(g):
    e = bpy.data.objects.new('Giro', None); COL[0].objects.link(e)
    for o in list(COL[0].objects):
        if o is not e: o.parent = e
    e.rotation_euler.z = g; return e
def limpiar():
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; s.render.engine = 'CYCLES'; s.cycles.use_denoising = True; s.view_settings.view_transform = 'Standard'
def coleccion(n): c = bpy.data.collections.new(n); bpy.context.scene.collection.children.link(c); COL[0] = c; return c
def estudio(fondo='9a93b4', ancho=1.0):
    s = bpy.context.scene; w = bpy.data.worlds.new('E'); s.world = w; w.use_nodes = True; b = w.node_tree.nodes['Background']; b.inputs[0].default_value = (*lin('c9c6de'), 1); b.inputs[1].default_value = .42
    c = coleccion('Estudio'); y = np.r_[np.linspace(-6, 2.2, 6), 2.2+1.4*np.sin(np.linspace(.15, pi/2, 12)), 3.6]; z = np.r_[np.zeros(6), 1.4-1.4*np.cos(np.linspace(.15, pi/2, 12)), 9]; X = np.linspace(-14, 14, 2)
    S = np.stack([np.tile(X, (len(y), 1)), np.tile(y[:, None], (1, 2)), np.tile(z[:, None], (1, 2))], 2); m = mat('Fondo', fondo, rug=1); m.node_tree.nodes['Principled BSDF'].inputs['Specular IOR Level'].default_value = 0; tela('Fondo', S, m, 0, sub=0)
    for n, p, e, t, col in (('Principal', (-2.2*ancho, -3.2, 3.2), 135*ancho, 1.4, 'fff0e4'), ('Relleno', (2.8*ancho, -2.4, 1.6), 55*ancho, 2, 'bccbff'), ('Contra izq', (-1.7*ancho, 1.9, 2.3), 70*ancho, .9, 'ffb7cb'), ('Contra der', (1.8*ancho, 1.8, 2.1), 75*ancho, .9, 'b9ccff')):
        l = bpy.data.lights.new(n, 'AREA'); l.energy = e; l.size = t; l.color = lin(col); o = bpy.data.objects.new(n, l); o.location = p; o.rotation_euler = (Vector((0, 0, 1.0))-o.location).to_track_quat('-Z', 'Y').to_euler(); c.objects.link(o)
def foto(f, desde, hacia, mm=70, tam=(800, 1200), n=24):
    s = bpy.context.scene; c = bpy.data.objects.get('Cam')
    if not c: c = bpy.data.objects.new('Cam', bpy.data.cameras.new('Cam')); s.collection.objects.link(c)
    c.data.lens = mm; c.data.sensor_fit = 'HORIZONTAL'; c.location = desde; c.rotation_euler = (Vector(hacia)-Vector(desde)).to_track_quat('-Z', 'Y').to_euler(); s.camera = c; s.cycles.samples = n; s.render.resolution_x, s.render.resolution_y = tam; s.render.filepath = f; bpy.ops.render.render(write_still=True)
