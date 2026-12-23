"""Motor de animación por poses. Cada clip es una lista de claves con valores sencillos
(dónde está el puño, hacia dónde apunta el arma, dónde pisa cada pie) y de ahí salen los huesos.

Todo se piensa desde el personaje: x derecha, y adelante, z arriba, en metros. Los ángulos van en grados:
azimut 0 = adelante, + = derecha; giros + = a la derecha; inclinación + = hacia adelante o hacia la derecha.

Canales:
 giro               vuelta de todo el cuerpo          px py pz        cadera (desplazada de su sitio)
 pyaw ppit prol     cadera                            tyaw tpit trol  pecho          hyaw hpit  cabeza
 gaz grad gh        puño derecho: azimut, radio y altura alrededor del cuerpo
 waz wel wrol       el arma: azimut y elevación de su eje, y giro del filo (0 golpea hacia abajo, 90 izquierda, -90 derecha)
 dos                1 = la mano izquierda va en el arma, a 'ldist' del puño (y 'llado' hacia un costado)
 laz lrad lh        mano izquierda libre              cr cl           giro de los codos
 abre               cuánto se abren las tijeras       gira_rosa       giro de la flor de la regadera
 rx ry rz ryaw rt   pie derecho: sitio, altura, giro y talón levantado (lx ly lz lyaw lt, el izquierdo)"""
import numpy as np
from math import radians, sin, cos, pi
import huesos
from huesos import A
FPS = 30      # los tiempos de clips.py
FINO = 2      # muestras por cuadro: los huesos se guardan a 60 por segundo para que no se note el salto entre cuadros
P0 = huesos.POSE; H = huesos.esqueleto(); HA = huesos.armas()
W = np.diag([-1., -1., 1.])   # del personaje a Blender
BASE = dict(giro=0, px=0, py=0, pz=-.05, pyaw=0, ppit=0, prol=0, tyaw=0, tpit=4, trol=0, hyaw=0, hpit=0, gaz=40, grad=.36, gh=.95, waz=20, wel=-20, wrol=0, dos=0, ldist=.4, llado=0, laz=-45, lrad=.36, lh=.98, cr=0, cl=0,
            abre=0, gira_rosa=0, rx=.12, ry=-.10, rz=0, ryaw=25, rt=0, lx=-.12, ly=.12, lz=0, lyaw=-5, lt=0)

def rot(eje, g): a = radians(g); k = np.array(eje, float); K = np.array([[0, -k[2], k[1]], [k[2], 0, -k[0]], [-k[1], k[0], 0]]); return np.eye(3)+sin(a)*K+(1-cos(a))*K@K
def giro3(yaw, pit, rol): return rot((0, 0, 1), -yaw)@rot((1, 0, 0), -pit)@rot((0, 1, 0), rol)
def uni(v): return v/(np.linalg.norm(v)+1e-12)
def dir_(az, el): a, e = radians(az), radians(el); return A(sin(a)*cos(e), cos(a)*cos(e), sin(e))
def entre(a, b):
    """Giro mínimo que lleva a hasta b."""
    a, b = uni(a), uni(b); c = np.cross(a, b); s = np.linalg.norm(c); d = a@b
    if s < 1e-8: return np.eye(3) if d > 0 else rot((1, 0, 0), 180)
    return rot(c/s, np.degrees(np.arctan2(s, d)))
def base(x, y): x = uni(x); y = uni(y-x*(x@y)); return np.stack([x, y, np.cross(x, y)], 1)
def suave(u): u = min(max(u, 0), 1); return u*u*(3-2*u)
# Cuánto se adelanta (+) o se atrasa (-) cada parte, en cuadros. El movimiento nace en la cadera, sube por el pecho
# y llega al arma; el brazo libre va detrás. Así las partes no arrancan ni frenan todas a la vez.
DESFASE = {**dict.fromkeys(('pyaw', 'ppit', 'prol', 'px', 'py'), 1.5), **dict.fromkeys(('tyaw', 'tpit', 'trol'), .9), **dict.fromkeys(('hyaw', 'hpit'), 1.2), **dict.fromkeys(('gaz', 'grad', 'gh'), .3),
           **dict.fromkeys(('waz', 'wel', 'wrol'), -.3), **dict.fromkeys(('laz', 'lrad', 'lh'), -1.5)}
PISAR = {q+c for q in 'rl' for c in ('x', 'y', 'yaw')}

class Clip:
    """claves: (cuadro, curva, {canales}). Cada clave hereda lo que no cambia.
    Las claves se unen con una sola curva continua: el movimiento pasa por ellas sin detenerse, salvo donde cambia de sentido.
    curva: 'in' llega acelerando y sigue de largo; 'choque' llega acelerando y se frena en seco (el suelo); las demás, normal."""
    def __init__(s, claves, bucle=False, vel=0, arma='tijeras', desde=None):
        # desde=(clip, cuadro): empieza en la pose y con la velocidad que ese golpe lleva en ese cuadro, así el combo no se detiene
        s.bucle, s.vel, s.arma = bucle, vel, arma; act = dict(BASE); s.t, s.c, s.v = [], [], []; impulso = {}
        if desde:
            otro, q = desde; act = {**otro.en(q)}; vuelta = round(act['giro']/360)*360; act['giro'] -= vuelta; a, b = otro.en(q-.25), otro.en(q+.25); impulso = {k: (b[k]-a[k])*2 for k in BASE if k not in PISAR and k not in ('rz', 'lz', 'rt', 'lt')}
        for t, c, d in claves:
            malos = set(d)-set(BASE); assert not malos, malos
            act = {**act, **d}; s.t.append(t); s.c.append(c); s.v.append(act)
        s.fin = s.t[-1]; n = len(s.t); s.sale = {}; s.entra = {}   # pendiente de cada canal al salir de una clave y al llegar a ella
        for k in BASE:
            d = [(s.v[i+1][k]-s.v[i][k])/(s.t[i+1]-s.t[i]) for i in range(n-1)]; e, l = [0.]*n, [0.]*n
            for i in range(1, n-1):
                a, b = d[i-1], d[i]
                if s.c[i] == 'choque': l[i], e[i] = 2.2*a, 1.2*b; continue
                if a*b <= 0: continue
                h0, h1 = s.t[i]-s.t[i-1], s.t[i+1]-s.t[i]; w0, w1 = 2*h1+h0, h1+2*h0; m = (w0+w1)/(w0/a+w1/b)
                if s.c[i] == 'in': m = np.sign(a)*min(max(abs(m), 1.4*abs(a)), 3*min(abs(a), abs(b)))
                l[i] = e[i] = m
            if k in impulso: e[0] = impulso[k]
            s.sale[k], s.entra[k] = e, l
    def valor(s, k, f):
        f = min(max(f, 0), s.fin); i = min(max(np.searchsorted(s.t, f, 'right')-1, 0), len(s.t)-2); h = s.t[i+1]-s.t[i]; u = (f-s.t[i])/h; a, b = s.v[i][k], s.v[i+1][k]
        if a == b and not s.sale[k][i] and not s.entra[k][i+1]: return a
        return a+(b-a)*(3*u*u-2*u**3)+h*(s.sale[k][i]*(u**3-2*u*u+u)+s.entra[k][i+1]*(u**3-u*u))
    def en(s, f):
        orilla = suave(f/4)*suave((s.fin-f)/4); r = {k: s.valor(k, f+DESFASE.get(k, 0)*orilla) for k in BASE if k not in PISAR}
        s.pasos(f, r)
        return r
    def pasos(s, f, r):
        """Los pies no se arrastran: para cambiar de sitio se levantan, primero uno y después el otro."""
        i = min(max(np.searchsorted(s.t, f, 'right')-1, 0), len(s.t)-2); a, b = s.v[i], s.v[i+1]; t0, t1 = s.t[i], s.t[i+1]; dist = {}
        for q in 'rl': dist[q] = np.hypot(b[q+'x']-a[q+'x'], b[q+'y']-a[q+'y'])+abs(b[q+'yaw']-a[q+'yaw'])/250
        ambos = min(dist.values()) > .05; primero = 'r' if b['ry']-a['ry'] > b['ly']-a['ly'] else 'l'
        for q in 'rl':
            u = (f-t0)/(t1-t0)
            if ambos: u = u/.66 if q == primero else (u-.34)/.66
            u = min(max(u, 0), 1); e = suave(u)
            for c in ('x', 'y', 'yaw'): r[q+c] = a[q+c]+(b[q+c]-a[q+c])*e
            if dist[q] > .05 and max(a[q+'z'], b[q+'z']) < .03: alto = min(.13, .03+.17*dist[q]); r[q+'z'] += alto*sin(pi*u)**1.5; r[q+'t'] += 130*alto*sin(pi*u)**1.5*(1-u)
        # en las vueltas gira sobre la punta de un pie y el otro va por el aire
        g = abs(s.valor('giro', f+1)-s.valor('giro', f-1))/2; w = suave((g-6)/20)*(1-suave(min(r['rz'], r['lz'])/.12))
        if w > 0:
            q, o = ('l', 'r') if s.valor('giro', f+1) > s.valor('giro', f-1) else ('r', 'l'); m = 1 if o == 'r' else -1
            for c, v in ((q+'x', r['px']-.03*m), (q+'y', r['py']), (q+'z', 0), (q+'t', 34), (o+'x', r['px']+.20*m), (o+'y', r['py']-.16), (o+'z', .15), (o+'t', 30)): r[c] += (v-r[c])*w
    def ultima(s): return s.v[-1]
class Funcion(Clip):
    """Clip que sale de una función del tiempo (caminar, correr, respirar)."""
    def __init__(s, n, f, bucle=True, vel=0, arma='tijeras'): s.fin, s.f, s.bucle, s.vel, s.arma = n, f, bucle, vel, arma
    def en(s, f): return {**BASE, **s.f(2*pi*f/s.fin)}

# ---------- reposo, en coordenadas del personaje ----------
R0 = {n: W@h[0] for n, h in {**H, **HA}.items()}
def _mano0(s):
    w, c, l = P0['mu'+s], P0['co'+s], -1 if s == 'R' else 1; d = uni(w-c); fr = A(0, -1, 0); fr = uni(fr-d*(fr@d)); ad = np.cross(d, fr); ad *= -np.sign(ad[0]*l); palma = w+d*.078+ad*.020; return W@d, W@fr, W@ad, W@palma
M0 = {s: _mano0(s) for s in 'RL'}
def dos_huesos(a, L1, L2, meta, polo):
    """Codo o rodilla: devuelve la articulación y dónde llega la punta. Se estira poco a poco, sin trabarse de golpe."""
    v = meta-a; D = np.linalg.norm(v); T = (L1+L2)*.999; d = max(D if D < T-.03 else T-.03*np.exp(-(D-T+.03)/.03), abs(L1-L2)+.02); u = v/(D+1e-9); p = uni(polo-u*(polo@u)); x = (L1**2-L2**2+d*d)/(2*d); return a+u*x+p*np.sqrt(max(L1**2-x*x, 0)), a+u*d, p

class Cuerpo:
    """Resuelve una pose: matrices 4x4 (giro y sitio) de cada hueso, en coordenadas del personaje."""
    def __init__(s, k, arma, avisos=None):
        s.R, s.p = {}, {}; k = dict(k); G = rot((0, 0, 1), -k['giro']); cad = R0['cadera']+A(k['px'], k['py'], k['pz']); Rc = giro3(k['pyaw'], k['ppit'], k['prol'])
        pies = {}
        for q, S in (('r', 'R'), ('l', 'L')):
            yaw = k[q+'yaw']; Ry = giro3(yaw, 0, 0); f0 = R0['pie.'+S]; punta = W@P0['pi'+S]-f0; t = A(k[q+'x'], k[q+'y'], k[q+'z']); lev = giro3(yaw, k[q+'t'], 0); plano = giro3(0, 0, 0)
            bola = t+Ry@(plano@A(0, punta[1], 0)); bola[2] += .028; tob = bola+lev@A(0, -punta[1], f0[2]-.028) if k[q+'t'] >= 0 else t+A(0, 0, f0[2]); pies[S] = (tob, lev)
        # la cadera baja si un pie que pisa no llega
        for _ in range(3):
            for S in 'RL':
                an = cad+Rc@(R0['muslo.'+S]-R0['cadera']); v = pies[S][0]-an; L = .803; h = np.hypot(v[0], v[1]); pisa = (1-suave(k[('r' if S == 'R' else 'l')+'z']/.12))*(1-suave((h/L-.72)/.22))   # si el pie quedó muy lejos no se hunde: levanta el talón
                if np.linalg.norm(v) > L and h < L and pisa > 0: cad[2] -= max(0, -v[2]-np.sqrt(L*L-h*h))*pisa
        Rt = giro3(k['tyaw'], k['tpit'], k['trol']); Rh = giro3(k['hyaw'], k['hpit'], 0); medio = entre_giros(Rc, Rt, .5)
        s.pon('cadera', Rc, cad); s.hijo('columna', 'cadera', medio); s.hijo('pecho', 'columna', Rt); s.hijo('cuello', 'pecho', entre_giros(Rt, Rh, .5)); s.hijo('cabeza', 'cuello', Rh)
        # arma y manos
        eje = dir_(k['waz'], k['wel']); a, e = radians(k['waz']), radians(k['wel']); baja = A(sin(a)*sin(e), cos(a)*sin(e), -cos(e)); izq = A(-cos(a), sin(a), 0); cara = cos(radians(k['wrol']))*baja+sin(radians(k['wrol']))*izq
        Rw = np.stack([np.cross(cara, eje), cara, eje], 1)   # arma: +z el eje, +y lo que golpea
        eje_flor = np.array([cad[0], cad[1], 0]); puno = eje_flor+A(k['grad']*sin(radians(k['gaz'])), k['grad']*cos(radians(k['gaz'])), k['gh'])
        if arma == 'regadera': Rw = np.stack([np.cross(eje, -baja), eje, -baja], 1); mango = Rw[:, 2]
        else: mango = Rw[:, 2]
        libre = arma is None
        puno = s.brazo('R', puno, None if libre else mango, k['cr'], avisos)
        if not libre: s.pon(arma, Rw, puno)
        iz = eje_flor+A(k['lrad']*sin(radians(k['laz'])), k['lrad']*cos(radians(k['laz'])), k['lh']); m2 = None
        if k['dos'] > 0 and not libre:
            sobre = puno+Rw@(A(k['llado'], k['ldist'], .0) if arma == 'regadera' else A(k['llado'], 0, k['ldist'])); iz = iz+(sobre-iz)*k['dos']; m2 = Rw[:, 1 if arma == 'regadera' else 2]
        s.brazo('L', iz, m2, k['cl'], avisos if k['dos'] > .99 else None, k['dos'])
        for S in 'RL':
            tob, lev = pies[S]; an = s.punto('cadera', R0['muslo.'+S]); rod0, tob0 = R0['pierna.'+S], R0['pie.'+S]; L1 = np.linalg.norm(rod0-R0['muslo.'+S]); L2 = np.linalg.norm(tob0-rod0); polo = uni(lev@A(0, 1, 0)*A(1, 1, 0)+Rc@A(0, 1, 0)*.8+A(.15 if S == 'R' else -.15, 0, .25))
            r, t, n = dos_huesos(an, L1, L2, tob, polo); s.limbo('muslo.'+S, an, rod0-R0['muslo.'+S], r-an, A(0, 1, 0), n); s.limbo('pierna.'+S, r, tob0-rod0, t-r, A(0, 1, 0), n); s.pon('pie.'+S, lev, t)
        if arma == 'tijeras':
            for h, g in (('hoja_A', 1), ('hoja_B', -1)): s.pon(h, Rw@rot((0, 1, 0), g*k['abre']), s.punto('tijeras', R0[h]))
        if arma == 'regadera': s.pon('rosa', Rw@rot((0, 1, 0), k['gira_rosa']), s.punto('regadera', R0['rosa']))
        for n in s.R: s.R[n] = G@s.R[n]; s.p[n] = G@s.p[n]
        s.pon('raiz', np.eye(3), A(0, 0, 0))
    def pon(s, n, R, p): s.R[n], s.p[n] = R, np.array(p, float)
    def punto(s, n, x0): return s.p[n]+s.R[n]@(x0-R0[n])
    def hijo(s, n, padre, R): s.pon(n, R, s.punto(padre, R0[n]))
    def limbo(s, n, p, d0, d1, ref0, ref1): s.pon(n, base(d1, ref1)@base(d0, ref0).T, p)
    def brazo(s, S, puno, mango, codo, avisos, fuerza=1.0):
        l = 1 if S == 'R' else -1; Rt = s.R['pecho']; d0, fr0, ad0, pal0 = M0[S]; mu0, co0, ho0 = R0['mano.'+S], R0['antebrazo.'+S], R0['brazo.'+S]; L1, L2 = np.linalg.norm(co0-ho0), np.linalg.norm(mu0-co0)
        # la clavícula acompaña
        cl = s.punto('pecho', R0['clavicula.'+S]); r0 = Rt@(ho0-R0['clavicula.'+S]); v = uni(puno-cl); q = entre_giros(np.eye(3), entre(r0, v), .22); s.pon('clavicula.'+S, q@Rt, cl); ho = s.punto('clavicula.'+S, ho0); mun = puno.copy()
        eje = uni(puno-ho)
        # el codo apunta afuera y abajo con el brazo al frente, y acompaña el giro del brazo: así nunca se da vuelta de golpe
        frente = uni(A(.25*l, .8, -.5)); polo = A(.75*l, -.45, -.8); polo = uni(polo-frente*(polo@frente)); polo = rot(eje, codo*l)@Rt@entre(frente, Rt.T@eje)@polo
        for _ in range(5):
            alcance = (L1+L2)*.985+.05
            co, llega, n = dos_huesos(ho, L1, L2, mun, polo); fd = uni(llega-co)
            if mango is not None:
                m = mango; c = np.clip(fd@m, -.99, .99); lim = .62; perp = uni(fd-m*c); incl = np.clip(c, -lim, lim); d1 = uni(perp*np.sqrt(1-incl**2)+m*incl); f1 = uni(m-d1*(m@d1)); ad1 = np.cross(d1, f1)*np.sign(np.cross(d0, fr0)@ad0); Rm = np.stack([d1, f1, ad1], 1)@np.stack([d0, fr0, ad0], 1).T
                if fuerza < 1: Rm = entre_giros(entre(d0, fd), Rm, fuerza)
            else: Rm = base(fd, n)@base(d0, W@uni(np.cross(A(0, -1, 0), W@d0))*0+uni(A(.5*l, -.3, -.8))).T
            mun = puno-Rm@(pal0-mu0); D = mun-ho
            if np.linalg.norm(D) > (L1+L2)*.99:
                falta = np.linalg.norm(D)-(L1+L2)*.99; mov = uni(D)*falta; mun = mun-mov
                if S == 'R': puno = puno-mov
                elif avisos is not None: avisos.append(falta)
        co, llega, n = dos_huesos(ho, L1, L2, mun, polo); n0 = uni(np.cross(A(0, 0, 1), np.cross(co0-ho0, A(0, 0, 1)))); ref = uni(A(.5*l, -.3, -.8))
        s.limbo('brazo.'+S, ho, co0-ho0, co-ho, ref, n); s.limbo('antebrazo.'+S, co, mu0-co0, llega-co, ref, n); s.pon('mano.'+S, Rm, llega); return llega+Rm@(pal0-mu0)

def a_quat(R):
    from mathutils import Matrix
    return Matrix(R.tolist()).to_quaternion()
def entre_giros(a, b, t): return np.array(a_quat(np.asarray(a)).slerp(a_quat(np.asarray(b)), t).to_matrix())

# ---------- tela: la bata y la estola, con peso y chocando con las piernas ----------
CADENAS = [['falda1.'+n, 'falda2.'+n] for n in huesos.FALDA]+[['estola1', 'estola2', 'estola3']]
def tela(cuerpos, vel, bucle, pesada=False):
    """Añade los huesos de tela a cada pose. Se simula a 6 pasos por cuadro; en los bucles se dan tres vueltas para que cierre.
    pesada: el manto de piedra, que apenas se mueve y es más ancho que las piernas."""
    n = len(cuerpos); pas = 6//FINO; X = {}; V = {}; puntas = {}
    for c in CADENAS:
        for h in c: puntas[h] = W@H[h][1]
    def capsulas(c): return [(c.p['muslo.'+S], c.p['pierna.'+S], .085, .062) for S in 'RL']+[(c.p['pierna.'+S], c.p['pie.'+S], .060, .045) for S in 'RL']
    def paso(c0, c1, u, dt, primero=False):
        mezcla = lambda f: f(c0)*(1-u)+f(c1)*u; caps = [tuple(a*(1-u)+b*u for a, b in zip(q0, q1)) for q0, q1 in zip(capsulas(c0), capsulas(c1))]
        for ca in CADENAS:
            est = ca[0] == 'estola1'; ancla = mezcla(lambda c: c.punto('cadera', R0[ca[0]]))
            for j, h in enumerate(ca):
                L = np.linalg.norm(puntas[h]-R0[h]); reposo = mezcla(lambda c: c.punto('cadera', puntas[h])); quieta = mezcla(lambda c: c.p['cadera']+giro_plano(c)@(puntas[h]-R0['cadera'])); reposo = reposo*.45+quieta*.55
                if primero: X[h] = reposo.copy(); V[h] = A(0, 0, 0)
                x, v = X[h], V[h]; k = ((260, 130, 90)[j] if not est else (200, 90, 60)[j])*(4 if pesada else 1)
                ac = k*(reposo-x)-(9 if not est else 7)*(2.5 if pesada else 1)*(v+A(0, vel, 0)*.55)+A(0, 0, -2.0); v = v+ac*dt; y = x+v*dt
                for a, b, ra, rb in caps:
                    ab = b-a; t = np.clip(((y-a)@ab)/(ab@ab), 0, 1); q = a+ab*t; r = ra+(rb-ra)*t+(-.03 if pesada else .028 if not est else .034); e = y-q; D = np.linalg.norm(e)
                    if D < r: fuera = uni((reposo-q)*A(1, 1, .2)); e = uni(e+fuera*.05); y = q+e*r
                y[2] = max(y[2], .03); y = ancla+uni(y-ancla)*L; V[h] = (y-x)/dt; m = np.linalg.norm(V[h]); V[h] *= min(1, 9/(m+1e-6)); X[h] = y; ancla = y
    def giro_plano(c): f = c.R['cadera']@A(0, 1, 0); f = uni(f*A(1, 1, 0)); return np.stack([A(f[1], -f[0], 0), f, A(0, 0, 1)], 1)
    def guarda(c, X):
        for ca in CADENAS:
            p = c.punto('cadera', R0[ca[0]]); Rp = c.R['cadera']
            for h in ca: d0 = Rp@(puntas[h]-R0[h]); c.pon(h, entre(d0, X[h]-p)@Rp, p); Rp = c.R[h]; p = c.punto(h, puntas[h])
    paso(cuerpos[0], cuerpos[0], 0, 1, True); dt = 1/FPS/FINO/pas
    for _ in range(40): paso(cuerpos[0], cuerpos[0], 0, dt)
    if bucle:
        for _ in range(2):
            for i in range(n-1): [paso(cuerpos[i], cuerpos[i+1], (q+1)/pas, dt) for q in range(pas)]
    fotos = [dict(X)]
    for i in range(n-1): [paso(cuerpos[i], cuerpos[i+1], (q+1)/pas, dt) for q in range(pas)]; fotos.append(dict(X))
    if bucle:   # lo que falte para cerrar se reparte en la segunda mitad
        falta = {h: fotos[0][h]-fotos[-1][h] for h in X}; m = n//2
        for i in range(m, n): u = (i-m)/(n-1-m); u = u*u*(3-2*u); fotos[i] = {h: fotos[i][h]+falta[h]*u for h in X}
    for c, x in zip(cuerpos, fotos): guarda(c, x)

PARTES = {'tijeras': ('tijeras', 'hoja_A', 'hoja_B'), 'capilla': ('capilla',), 'regadera': ('regadera', 'rosa')}
def en_mano():
    """Cómo se sostiene cada arma en la guardia. Las que no se usan en un clip viajan así en la mano, escondidas:
    al cambiar de arma, la nueva aparece ya empuñada."""
    from clips import GUARDIA
    r = {}
    for a, partes in PARTES.items():
        c = Cuerpo({**BASE, **GUARDIA[a]}, a); Rm, pm = c.R['mano.R'], c.p['mano.R']
        for n in partes: r[n] = (Rm.T@c.R[n], Rm.T@(c.p[n]-pm))
    return r
def resolver(clip, escondidas=None):
    av = []; cs = [Cuerpo(clip.en(f/FINO), clip.arma, av) for f in range(int(clip.fin)*FINO+1)]; tela(cs, clip.vel, clip.bucle, clip.arma is None)
    for c in cs:
        for n, (R, p) in (escondidas or {}).items():
            if n not in c.R: c.pon(n, c.R['mano.R']@R, c.p['mano.R']+c.R['mano.R']@p)
    return cs, av

# ---------- a Blender ----------
def matrices(c, esq):
    """Matriz de cada hueso en el espacio de la armadura."""
    from mathutils import Matrix
    M = {}
    for b in esq.data.bones:
        n = b.name
        if n not in c.R: M[n] = None; continue
        R = W@c.R[n]@W; p = W@c.p[n]; p0 = np.array(b.head_local); T = np.eye(4); T[:3, :3] = R; T[:3, 3] = p-R@p0; M[n] = Matrix(T.tolist())@b.matrix_local
    return M
def base_de(M, b):
    """Lo que va en las claves: respecto al padre y al reposo."""
    n = b.name
    if M[n] is None:   # armas guardadas: se quedan en la mano derecha
        return None
    if not b.parent: return b.matrix_local.inverted()@M[n]
    p = b.parent.name; Mp = M[p] if M[p] is not None else b.parent.matrix_local; return (b.parent.matrix_local.inverted()@b.matrix_local).inverted()@Mp.inverted()@M[n]
def accion(esq, nombre, cs):
    import bpy
    a = bpy.data.actions.new(nombre); a.use_fake_user = True; ad = esq.animation_data or esq.animation_data_create(); ad.action = a
    if hasattr(a, 'slots') and not a.slots: a.slots.new('OBJECT', esq.name)
    if hasattr(ad, 'action_slot') and a.slots: ad.action_slot = a.slots[0]
    for b in esq.pose.bones: b.rotation_mode = 'QUATERNION'
    from bpy_extras import anim_utils
    bolsa = anim_utils.action_ensure_channelbag_for_slot(a, a.slots[0]) if hasattr(a, 'layers') else a; Ms = [matrices(c, esq) for c in cs]; n = len(cs)
    for b in esq.data.bones:
        B = [base_de(M, b) for M in Ms]
        if B[0] is None: continue
        Q = []; 
        for m in B:
            q = m.to_quaternion()
            if Q and q.dot(Q[-1]) < 0: q.negate()
            Q.append(q)
        ruta = f'pose.bones["{b.name}"].'; canales = [('rotation_quaternion', i, [q[i] for q in Q]) for i in range(4)]
        if not b.parent or b.name in ('cadera', *HA) or b.name.startswith('raiz'): canales += [('location', i, [m.translation[i] for m in B]) for i in range(3)]
        for r, i, v in canales:
            fc = bolsa.fcurves.new(ruta+r, index=i); fc.keyframe_points.add(n); fc.keyframe_points.foreach_set('co', np.c_[np.arange(n), v].ravel()); fc.keyframe_points.foreach_set('interpolation', [1]*n); fc.update()
    a.frame_range  # noqa
    return a
