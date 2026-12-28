# Création d'une carte Supernova (Blender 4.5, Cycles) : la poussière construit une étoile, elle s'effondre, explose, et ses débris forment la carte.
# Même principe que CarteEnPoussiere/carte.py : tout est sur fond noir, à ajouter par-dessus l'écran, et la même vidéo sert pour toutes les cartes.
# L'ordre où la carte se forme est celui de Assets/Art/Creation/Ordre.png (fabriqué par carte.py) : ne pas changer l'un sans l'autre.
# Voir la scène : l'ouvrir dans Blender (onglet Scripting) et la lancer. Calculer les images, depuis la racine du projet :
#   blender -b --python Tools/Blender/ExplosionSupernova/explosion.py -- dossier [largeur échantillons images(ex. 1,20,50 ou 1-60) images_par_seconde]
# Repère : 1 unité = 200 points de l'écran (image de 1224×2400 points : un peu plus large qu'un écran 1080×2400, pour ne pas voir ses bords) ; la carte (3 × 4,2) est à l'origine, z vient vers nous.
import bpy, sys, os, math, time
import numpy as np

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
IPS = int(ARGS[4]) if len(ARGS) > 4 else 30      # 5e réglage : images par seconde ; les images déjà calculées sont gardées
FIN = 200 * IPS // 30 + 1
GROSSIT, CHUTE, NOIR, BOUM, RETOUR, DEBUT, PLEIN, FINI = .70, 2.30, 2.60, 2.80, 3.30, 4.15, 5.94, 6.0      # secondes ; DEBUT / PLEIN = premier et dernier grain posé
LC, HC, SOURCE, RE = 3.0, 4.2, np.array([2.36, 2.61, .3]), 1.6      # SOURCE = le compteur de poussière ; RE = rayon de l'étoile
rng = np.random.default_rng(23)
lisse = lambda v: (lambda q: q * q * (3 - 2 * q))(np.clip(v, 0, 1))
def sphere(n): d = rng.normal(0, 1, (n, 3)); return d / np.linalg.norm(d, axis=1)[:, None]

# ---------- ordre de formation de la carte
GX, GY = 300, 420
racine = os.path.abspath(os.path.join(os.path.dirname(__file__), '..', '..', '..'))
im = bpy.data.images.load(os.path.join(racine, 'Assets/Art/Creation/Ordre.png')); im.colorspace_settings.name = 'Non-Color'
px = np.empty(GX * GY * 4, 'f'); im.pixels.foreach_get(px); ORDRE = px.reshape(GY, GX, 4)[::-1, :, 0]
yy, xx = np.mgrid[0:GY, 0:GX]

# ---------- les grains
N, NR, PRES, BR = 400000, 250000, 260, 1500      # NR = ceux qui reviennent former la carte ; PRES = débris qui frôlent la caméra
dx_, dy_ = np.maximum(np.abs(xx - 149.5) - 126, 0), np.maximum(np.abs(yy - 209.5) - 186, 0)
plein = np.flatnonzero(np.hypot(dx_, dy_).ravel() < 23.5)
i = plein[rng.integers(0, len(plein), N)]; cy, cx = np.divmod(i, GX)
but = np.c_[(cx + rng.random(N)) / 100 - LC / 2, HC / 2 - (cy + rng.random(N)) / 100, np.full(N, .02)]
revient = np.arange(N) < NR
pose = DEBUT + ORDRE[cy, cx] * (PLEIN - DEBUT); volr = np.minimum(rng.uniform(.95, 1.55, N), pose - RETOUR)
taille = np.clip(rng.lognormal(-5.75, .50, N), .0016, .015); eclat = rng.lognormal(-.7, 1.05, N); g = rng.normal(0, 1, (N, 3)); flou = rng.lognormal(-.55, .75, N)[:, None]
# 1. rubans jusqu'à l'étoile
NB = 11; bras = rng.integers(0, NB, N); ph = bras * 2 * np.pi / NB
depart = 1.30 * rng.random(N) ** .85; vol = rng.uniform(.60, .95, N)
an0 = .85 + .6 * np.sin(ph * 2 + depart * 1.3); tour = (1.05 + .30 * np.sin(ph * 3 + 1)) * 2 * np.pi; ray = 2.15 + .55 * np.sin(ph * 2 + depart * 1.9 + 2); inc = 1.7 * np.cos(ph + depart * .8)
# 2. l'étoile : une peau de grains qui tourne, et des boucles qui en sortent
di = sphere(N); boucle = rng.random(N) < .16; garde = boucle | (rng.random(N) < .12); haut = np.where(boucle, rng.gamma(2.0, .10, N), rng.normal(.015, .02, N)); fb0 = rng.uniform(0, 2 * np.pi, N)
def rayon(t): return (.35 + (RE - .35) * lisse((t - GROSSIT) / 1.35)) * (1 + .025 * math.sin(t * 19) * lisse((t - 1.6) / .5)) * (1 - float(lisse((t - CHUTE) / (NOIR - CHUTE))) ** 1.4 * .985)
def etoile(t):
    a = t * (1.5 - .8 * np.abs(di[:, 1])) + 6 * float(lisse((t - CHUTE + .1) / .4)); c, s = np.cos(a), np.sin(a)
    d = np.c_[di[:, 0] * c + di[:, 2] * s, di[:, 1], -di[:, 0] * s + di[:, 2] * c]
    r = rayon(t) * (1 + haut * (1 + .5 * np.sin(fb0 + t * 7 * boucle)))
    return d * r[:, None]
# 3. l'explosion : des doigts de gaz de longueurs très différentes
ND = 420; dd = sphere(ND); portee = np.clip(rng.lognormal(.95, .62, ND), .8, 9.0); doigt = rng.integers(0, ND, N)
fr = np.clip(rng.beta(3.4, 1.0, N), .05, 1); travers = g - (g * dd[doigt]).sum(1)[:, None] * dd[doigt]
vexp = (dd[doigt] + travers * (.012 + .045 * (1 - fr[:, None])) * flou) * (portee[doigt] * fr)[:, None]
diffus = rng.random(N) < .12; vexp[diffus] = sphere(diffus.sum()) * (rng.uniform(.4, 1, diffus.sum()) ** .5 * 3.6)[:, None]
def souffle(a): return 1 - np.exp(-np.maximum(a, 0) / .34) + .10 * np.maximum(a, 0)
def nova(t):
    p = vexp * souffle(t - BOUM); return p + .09 * lisse((t - BOUM) / .6) * np.sin(p[:, [1, 2, 0]] * 2.6 + ph[:, None] + t * .8) + .04 * np.sin(p[:, [2, 0, 1]] * 6.1 - t)
NR_ = 9; phr = rng.integers(0, NR_, N) * 2 * np.pi / NR_; rr = 2.35 + .50 * np.sin(phr * 2 + pose * 1.7); tr = 1.5 * np.pi      # les débris reviennent aussi en rubans
def trajet(t):
    if t < BOUM:
        s = np.clip((t - depart) / vol, 0, 1); w = an0 + tour * s; R_ = ray * (1.08 - .32 * s)
        orb = np.c_[np.cos(w) * R_ * .92, np.sin(w) * R_ * 1.12, np.sin(w + ph) * inc + .35]
        orb += .12 * np.sin(orb[:, [1, 2, 0]] * 3.1 + t * 1.7 + ph[:, None]) + .05 * np.sin(orb[:, [2, 0, 1]] * 7.3 - t * 2.3) + g * .085 * flou * (1 - s[:, None] ** 3)
        dep = SOURCE + g * np.array([.03, .03, .06]) * (1 + 6 * s[:, None]) * flou
        m1 = lisse(s / .38)[:, None]; m2 = lisse((s - .42) / .58)[:, None]
        return (dep * (1 - m1) + orb * m1) * (1 - m2) + etoile(t) * m2, s
    p = nova(t); s = np.clip((t - pose + volr) / volr, 0, 1) * revient; w = phr + pose * .9 - tr * (1 - s); R_ = rr * (1.15 - .45 * s)
    orb = np.c_[np.cos(w) * R_ * .92, np.sin(w) * R_ * 1.15, np.sin(w * 1.3 + phr) * 1.1 * (1 - s) + .35] + .10 * np.sin(p[:, [1, 2, 0]] * 1.1 + t * 2 + phr[:, None]) + g * .10 * flou * (1 - s[:, None] ** 3)
    m1 = lisse(s / .52)[:, None]; m2 = lisse((s - .46) / .54)[:, None]
    return (p * (1 - m1) + orb * m1) * (1 - m2) + but * m2, s
# débris proches : ils partent vers nous et passent flous devant l'écran
vp = np.c_[rng.uniform(-1, 1, PRES) * 2.6, rng.uniform(-1.5, 1.1, PRES) * 3.0, rng.uniform(8, 17, PRES)]; tp = np.clip(rng.lognormal(-4.1, .5, PRES), .006, .05); cp_ = rng.random(PRES)[:, None]
pb = np.c_[rng.normal(0, 2.0, BR), rng.normal(-.6, 3.0, BR), rng.normal(.4, 2.0, BR)]; fb = rng.uniform(0, 2 * np.pi, (BR, 3)); tb = np.clip(rng.lognormal(-5.4, .5, BR), .002, .012)
OR, CHAUD, BRAISE, BLANC = np.array([1, .50, .11]), np.array([1, .74, .36]), np.array([1, .27, .05]), np.array([.72, .86, 1])
gaz = np.array([[1, .46, .07], [1, .30, .03], [1, .68, .22], [.16, .50, 1], [.25, .80, 1]])[np.where(portee > 3.2, rng.choice(3, ND), rng.choice(5, ND, p=[.22, .10, .18, .28, .22]))][doigt]
def fondu(t): return 1 - float(lisse((t - FINI + .15) / .75))

def etat(t):
    p, s = trajet(t); p0, _ = trajet(t - 1 / 50 if not BOUM <= t < BOUM + 1 / 50 else t); vit = (p - p0) * 50; un = np.ones(N)
    if t < BOUM:
        ch = float(lisse((t - 1.5) / .8)); arrive = lisse((s - .75) / .25)[:, None]
        col = (OR * (1 - s[:, None] ** 3) + CHAUD * s[:, None] ** 3); col = col * (1 - arrive * ch) + BLANC * arrive * ch
        force = .8 * lisse(s / .08) * (.50 + .55 * s ** 2) * (s > 0) * (1 - .45 * arrive[:, 0] * ~boucle) * (1 - .985 * float(lisse((t - NOIR + .05) / .06))); ta = taille * (s > 0) * un * (t < NOIR + .02) * np.where(garde, 1, 1 - arrive[:, 0])
        cap = 5
    else:
        a = t - BOUM; age = t - pose; posee = np.clip(1 - age / .24, 0, 1) * (age >= 0) * revient; vole = ~revient | (age < 0)
        fr_ = float(np.exp(-a / .20)); col = gaz * (1 - fr_) + BLANC * fr_; s3 = (s ** 2)[:, None]; col = col * (1 - s3) + CHAUD * s3
        col = np.where((age >= 0)[:, None] & revient[:, None], BRAISE + (CHAUD - BRAISE) * posee[:, None], col)
        dedans = (np.abs(p[:, 0]) < LC / 2 + .3) & (np.abs(p[:, 1]) < HC / 2 + .3) & (p[:, 2] > 0); k_ = float(lisse((t - 4.1) / .9)); reste = np.where(revient, 1, fondu(t) * (1 - .5 * k_) * (1 - .97 * k_ * dedans))
        force = np.where(vole, (1.0 * math.exp(-a / .22) + .34 + .55 * s) * reste * np.where(revient, 1, 1.5), posee ** 2 * .75)
        ta = taille * np.where(vole, 1.25 - .25 * s, posee ** .5) * (~revient | (age < .30)); cap = 5 + 11 * math.exp(-a / .5)
    force = force * eclat; ta = ta * (p[:, 2] < 12.5)
    ap = t - BOUM; pp = vp * max(ap, 0) * (1 - .10 * max(ap, 0)); okp = (ap > 0) & (pp[:, 2] < 12.8); f_p = 1.5 * math.exp(-max(ap, 0) / .9) * fondu(t)
    fd = float(lisse(t / .6)) * (1 - .8 * float(lisse((t - CHUTE) / .3)) * (t < BOUM)) * fondu(t); pbr = pb + .16 * np.sin(fb + t * np.array([.9, 1.1, .7]))
    return (np.r_[p, np.where(okp[:, None], pp, 0), pbr], np.r_[vit, vp * .35, np.zeros((BR, 3))], np.r_[ta, tp * okp, tb * fd],
            np.r_[col * force[:, None], (OR * cp_ + BLANC * .8 * (1 - cp_)) * f_p, np.tile(OR * .30, (BR, 1)) * fd], np.r_[np.full(N, cap), np.full(PRES, 7), np.full(BR, 1)])

# ---------- scène
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
S = bpy.context.scene; COL = S.collection; TOT = N + PRES + BR
me = bpy.data.meshes.new('Grains'); me.vertices.add(TOT); ob = bpy.data.objects.new('Grains', me); COL.objects.link(ob)
for n_, t_ in (('vitesse', 'FLOAT_VECTOR'), ('forme', 'FLOAT_VECTOR'), ('teinte', 'FLOAT_COLOR')): me.attributes.new(n_, t_, 'POINT')
VAL = {}      # valeurs des matériaux qui changent à chaque image
def pose_image(scene, *_):
    t = (scene.frame_current - 1) / IPS; p, vi, ta, co, cap = etat(t); m = bpy.data.objects['Grains'].data
    m.vertices.foreach_set('co', p.astype('f').ravel()); at = m.attributes
    lon = 1 + np.minimum(np.linalg.norm(vi, axis=1) / 170 / np.maximum(ta, 1e-5), cap) * (ta > 0)
    at['vitesse'].data.foreach_set('vector', (vi + [0, 0, 1e-4]).astype('f').ravel()); at['forme'].data.foreach_set('vector', np.c_[ta, ta, ta * lon].astype('f').ravel())
    at['teinte'].data.foreach_set('color', np.c_[co / lon[:, None] ** .45, np.ones(TOT)].astype('f').ravel()); m.update()
    a = max(t - BOUM, 0); ap = t >= BOUM; O = bpy.data.objects
    r = rayon(t); vu = GROSSIT + .15 < t < NOIR + .02; O['Etoile'].scale = [r * .985 if vu else 1e-4] * 3; O['Etoile'].rotation_euler = (.25, t * .9 + 5 * float(lisse((t - CHUTE + .1) / .4)), 0)
    VAL['chaleur'].default_value = float(lisse((t - 1.45) / .85)); VAL['etoile'].default_value = float(lisse((t - GROSSIT - .15) / .7)) * (1 + 1.6 * float(lisse((t - CHUTE) / .25))); VAL['temps'].default_value = t * .9
    R_ = max(.05, 4.3 * float(souffle(a)) * (1 - .10 * float(lisse((t - 3.9) / 2)))); O['Gaz'].scale = (1, 1, R_ if ap else 1e-4); VAL['rayon'].default_value = R_
    VAL['gaz'].default_value = (2.6 * math.exp(-a / .22) + 1.25 * math.exp(-a / 1.6)) * fondu(t) if ap else 0; VAL['devant'].default_value = 1 - float(lisse((t - 4.0) / 1.0))
    O['Onde'].scale = [max(1e-4, 9.5 * (1 - math.exp(-a / .30)))] * 3 if ap else [1e-4] * 3; O['Anneau'].scale = O['Onde'].scale; VAL['onde'].default_value = 1.6 * math.exp(-a / .20) if ap else 0; VAL['anneau'].default_value = 5.0 * math.exp(-a / .24) if ap else 0
    O['Coeur'].scale = [.16 + .55 * math.exp(-a / .09) if ap and a < 1.6 else 1e-4] * 3; VAL['coeur'].default_value = 50 * math.exp(-a / .08) + 4 * math.exp(-a / .4); S.node_tree.nodes['Rayons'].inputs['Strength'].default_value = .9 * math.exp(-a / .22) if ap else 0

def matiere(nom):
    m = bpy.data.materials.new(nom); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); m.cycles.emission_sampling = 'NONE'
    def n(type_, *entrees, **props):
        q = nt.nodes.new(type_); [setattr(q, k, v) for k, v in props.items()]
        for k, e in enumerate(entrees):
            if e is None: continue
            if isinstance(e, bpy.types.NodeSocket): nt.links.new(e, q.inputs[k])
            elif isinstance(e, bpy.types.Node): nt.links.new(e.outputs[0], q.inputs[k])
            else: q.inputs[k].default_value = e
        return q
    def math_(op, *e): return n('ShaderNodeMath', *e, operation=op)
    def val(cle): q = n('ShaderNodeValue'); VAL[cle] = q.outputs[0]; return q
    def rampe(f, *pts):
        q = n('ShaderNodeValToRGB', f); e = q.color_ramp.elements
        while len(e) < len(pts): e.new(.5)
        for el, (x, c) in zip(e, pts): el.position = x; el.color = (*c, 1)
        return q
    def sortie(sh): nt.links.new(sh.outputs[0], n('ShaderNodeOutputMaterial').inputs[0])
    def lumiere(col, force): return n('ShaderNodeEmission', col, force)
    def ajoute(em): return n('ShaderNodeAddShader', em, n('ShaderNodeBsdfTransparent'))
    return m, n, math_, val, rampe, sortie, lumiere, ajoute

# grains
mat, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Poussiere'); a_ = n('ShaderNodeAttribute', attribute_type='INSTANCER', attribute_name='teinte'); sortie(lumiere(a_, 3.0))
ng = bpy.data.node_groups.new('Grains', 'GeometryNodeTree'); X, L = ng.nodes.new, ng.links.new
for d in ('INPUT', 'OUTPUT'): ng.interface.new_socket('G', in_out=d, socket_type='NodeSocketGeometry')
def attr(n_):
    q = X('GeometryNodeInputNamedAttribute'); q.data_type = 'FLOAT_VECTOR'; q.inputs['Name'].default_value = n_; return q.outputs['Attribute']
ge, gs, inst, ico, sm, al = X('NodeGroupInput'), X('NodeGroupOutput'), X('GeometryNodeInstanceOnPoints'), X('GeometryNodeMeshIcoSphere'), X('GeometryNodeSetMaterial'), X('FunctionNodeAlignRotationToVector')
al.axis = 'Z'; ico.inputs['Subdivisions'].default_value = 1; sm.inputs['Material'].default_value = mat
L(attr('vitesse'), al.inputs['Vector']); L(ico.outputs[0], sm.inputs[0]); L(sm.outputs[0], inst.inputs['Instance']); L(ge.outputs[0], inst.inputs['Points'])
L(al.outputs[0], inst.inputs['Rotation']); L(attr('forme'), inst.inputs['Scale']); L(inst.outputs[0], gs.inputs[0]); ob.modifiers.new('Grains', 'NODES').node_group = ng

def boule(nom, m): bpy.ops.mesh.primitive_uv_sphere_add(segments=96, ring_count=48, radius=1); o = bpy.context.object; o.name = nom; bpy.ops.object.shade_smooth(); o.data.materials.append(m); return o
# surface de l'étoile : cellules qui bouillonnent, or puis blanc-bleu, bord plus sombre
m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Etoile'); co_ = n('ShaderNodeTexCoord').outputs['Object']; tt = val('temps')
b1 = n('ShaderNodeTexNoise', noise_dimensions='4D'); b2 = n('ShaderNodeTexNoise', noise_dimensions='4D')
for b_, ech, det, dis in ((b1, 2.0, 6, 1.8), (b2, 7, 4, 1.0)):
    for k, v in (('Scale', ech), ('Detail', det), ('Distortion', dis)): b_.inputs[k].default_value = v
    n.__closure__ and m.node_tree.links.new(co_, b_.inputs['Vector']); m.node_tree.links.new(tt.outputs[0], b_.inputs['W'])
gr = M('ADD', M('MULTIPLY', b1.outputs[0], .62), M('MULTIPLY', b2.outputs[0], .38)); froid = rampe(gr, (.36, (.10, .008, 0)), (.46, (.75, .12, .012)), (.55, (1, .45, .09)), (.68, (1, .86, .5))); chaud = rampe(gr, (.36, (.10, .16, .55)), (.46, (.30, .50, 1)), (.56, (.72, .86, 1)), (.68, (1, 1, 1)))
mx = n('ShaderNodeMix', data_type='RGBA'); [m.node_tree.links.new(a, mx.inputs[k]) for a, k in ((val('chaleur').outputs[0], 0), (froid.outputs[0], 6), (chaud.outputs[0], 7))]
bord = n('ShaderNodeLayerWeight', .5).outputs['Facing']; sortie(lumiere(mx.outputs[2], M('MULTIPLY', M('MULTIPLY', val('etoile'), 1.5), M('SUBTRACT', 1.0, M('MULTIPLY', bord, .55))))); boule('Etoile', m)
# coeur de l'explosion
m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Coeur'); sortie(lumiere((.86, .93, 1, 1), val('coeur'))); boule('Coeur', m)
# onde de choc : coque mince, visible sur son bord
m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Onde'); f = n('ShaderNodeLayerWeight', .5).outputs['Facing']; sortie(ajoute(lumiere((.45, .70, 1, 1), M('MULTIPLY', M('POWER', f, 9.0), val('onde'))))); boule('Onde', m)
# anneau de choc penché
m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Anneau'); q = n('ShaderNodeVectorMath', n('ShaderNodeTexCoord').outputs['Object'], operation='LENGTH').outputs['Value']
prof = M('MAXIMUM', M('SUBTRACT', 1.0, M('MULTIPLY', M('ABSOLUTE', M('SUBTRACT', q, .86)), 13.0)), 0.0); trainee = M('MULTIPLY', M('MULTIPLY', M('POWER', M('MINIMUM', M('DIVIDE', q, .86), 1.0), 9.0), M('LESS_THAN', q, .86)), .22)
sortie(ajoute(lumiere((1, .70, .36, 1), M('MULTIPLY', M('ADD', M('POWER', prof, 2.0), trainee), val('anneau'))))); bpy.ops.mesh.primitive_plane_add(size=2.4); o = bpy.context.object; o.name = 'Anneau'; o.rotation_euler = (math.radians(-68), math.radians(20), 0); o.data.materials.append(m)
# gaz : 26 tranches d'un nuage en 3D qui grandit avec l'explosion
K = 26; z = (np.arange(K) + .5) / K * 2 - 1; v = [(x * 9, y * 13 - 1, q) for q in z for x, y in ((-1, -1), (1, -1), (1, 1), (-1, 1))]; mg = bpy.data.meshes.new('Gaz'); mg.from_pydata(v, [], [tuple(range(4 * k, 4 * k + 4)) for k in range(K)])
o = bpy.data.objects.new('Gaz', mg); COL.objects.link(o); m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Gaz'); mg.materials.append(m); ry = val('rayon')
q = n('ShaderNodeVectorMath', n('ShaderNodeNewGeometry').outputs['Position'], None, None, None, operation='SCALE'); m.node_tree.links.new(M('DIVIDE', 1.0, ry).outputs[0], q.inputs['Scale']); lo = n('ShaderNodeVectorMath', q.outputs[0], operation='LENGTH').outputs['Value']
def bruit(ech, det, dis, dec):
    b_ = n('ShaderNodeTexNoise'); m.node_tree.links.new(n('ShaderNodeVectorMath', q.outputs[0], (dec, dec * 1.7, -dec), operation='ADD').outputs[0], b_.inputs['Vector'])
    for k, v in (('Scale', ech), ('Detail', det), ('Distortion', dis), ('Roughness', .6)): b_.inputs[k].default_value = v
    return b_.outputs[0]
def crete(b_, p): return M('POWER', M('MAXIMUM', M('SUBTRACT', 1.0, M('MULTIPLY', M('ABSOLUTE', M('SUBTRACT', b_, .5)), 7.0)), 0.0), p)
fil = M('ADD', crete(bruit(2.6, 6, 1.1, 0), 7.0), M('MULTIPLY', crete(bruit(6.0, 5, .6, 4), 6.0), .7)); zone = M('MULTIPLY', M('MAXIMUM', M('SUBTRACT', bruit(1.7, 3, .4, 9), .43), 0.0), 7.0)
bosse = M('ADD', lo, M('MULTIPLY', M('SUBTRACT', bruit(2.2, 4, .3, 2), .5), .75)); coque = rampe(bosse, (0, (.35,) * 3), (.42, (.50,) * 3), (.74, (1,) * 3), (.98, (0,) * 3))
teinte = rampe(M('ADD', bosse, M('MULTIPLY', M('SUBTRACT', bruit(1.3, 2, 0, 15), .5), 1.1)), (.18, (.10, .42, 1)), (.40, (.22, .62, 1)), (.52, (1, .54, .14)), (.72, (1, .33, .04)), (.95, (.80, .09, .01)))
dens = M('MULTIPLY', M('MULTIPLY', M('ADD', fil, .012), zone), coque.outputs[0]); zz = n('ShaderNodeSeparateXYZ', n('ShaderNodeNewGeometry').outputs['Position']).outputs[2]; av = M('MAXIMUM', M('LESS_THAN', zz, 0.0), val('devant'))      # le gaz devant la carte s'efface quand elle se forme
sortie(ajoute(lumiere(teinte, M('MULTIPLY', M('MULTIPLY', M('MULTIPLY', dens, val('gaz')), av), .30))))

# la carte : noire, elle cache seulement ce qui passe derrière sa partie déjà formée
bpy.ops.mesh.primitive_plane_add(size=1); carte = bpy.context.object; carte.name = 'Carte'; carte.scale = (LC, HC, 1)
m, n, M, val, rampe, sortie, lumiere, ajoute = matiere('Carte'); tx = n('ShaderNodeTexImage', image=im); va = n('ShaderNodeValue'); va.outputs[0].driver_add('default_value').driver.expression = f'((frame - 1) / {IPS} - {DEBUT}) / {PLEIN - DEBUT}'
sortie(n('ShaderNodeMixShader', M('LESS_THAN', tx, va), n('ShaderNodeBsdfTransparent'), lumiere((0, 0, 0, 1), 0.0))); carte.data.materials.append(m)

cam = bpy.data.cameras.new('Camera'); co = bpy.data.objects.new('Camera', cam); COL.objects.link(co); S.camera = co; co.location = (0, 0, 14)
cam.sensor_fit = 'VERTICAL'; cam.sensor_height = 24; cam.lens = 12 / (6.0 / 14); cam.shift_y = -1.95 / 12      # la carte est à 810 points du haut d'un écran 1080×2400
cam.dof.use_dof = True; cam.dof.focus_distance = 14; cam.dof.aperture_fstop = .20
w = S.world or bpy.data.worlds.new('Noir'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 0
S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
for d in pr.devices: d.use = d.type == 'OPTIX'
c = S.cycles; c.device = 'GPU'; c.samples = 96; c.use_adaptive_sampling = False; c.use_denoising = False; c.max_bounces = 1; c.transparent_max_bounces = 40; c.filter_width = 1.2
R = S.render; R.resolution_x, R.resolution_y, R.resolution_percentage, R.fps = 1224, 2400, 100, IPS; S.frame_start, S.frame_end = 1, FIN
S.view_settings.view_transform = 'Khronos PBR Neutral'; S.view_settings.look = 'None'
S.use_nodes = True; ct = S.node_tree; ct.nodes.clear(); rl, gl, cm = ct.nodes.new('CompositorNodeRLayers'), ct.nodes.new('CompositorNodeGlare'), ct.nodes.new('CompositorNodeComposite')
gl.glare_type = 'BLOOM'; gl.quality = 'HIGH'
for n_, v_ in (('Threshold', .6), ('Strength', .6), ('Size', .6)): gl.inputs[n_].default_value = v_
ry_ = ct.nodes.new('CompositorNodeGlare'); ry_.name = 'Rayons'; ry_.glare_type = 'STREAKS'; ry_.quality = 'HIGH'      # rayons au moment de l'explosion
for n_, v_ in (('Threshold', 6.0), ('Streaks', 6), ('Streaks Angle', math.radians(14)), ('Fade', .93), ('Iterations', 4)):
    if n_ in ry_.inputs: ry_.inputs[n_].default_value = v_
    else: print('sans', n_, [q.name for q in ry_.inputs])
ct.links.new(rl.outputs[0], gl.inputs['Image']); ct.links.new(gl.outputs['Image'], ry_.inputs['Image']); ct.links.new(ry_.outputs['Image'], cm.inputs[0])
bpy.app.handlers.frame_change_pre[:] = [h for h in bpy.app.handlers.frame_change_pre if h.__name__ != 'pose_image'] + [pose_image]
S.frame_set(100)

if bpy.app.background and '--' in sys.argv:
    a = sys.argv[sys.argv.index('--') + 1:]; d = os.path.abspath(a[0]); os.makedirs(d, exist_ok=True)
    if len(a) > 1: R.resolution_x = int(a[1]); R.resolution_y = round(int(a[1]) * 2400 / 1224)
    if len(a) > 2: c.samples = int(a[2])
    L_ = range(1, FIN + 1)
    if len(a) > 3: L_ = [k for q in a[3].split(',') for k in (range(int(q.split('-')[0]), int(q.split('-')[1]) + 1) if '-' in q else [int(q)])]
    t0 = time.time(); R.image_settings.file_format = 'PNG'
    for f in L_:
        if os.path.exists(f'{d}/{f:03d}.png'): continue
        S.frame_set(f); R.filepath = f'{d}/{f:03d}.png'; bpy.ops.render.render(write_still=True)
        if f % 25 == 0 or len(L_) < 20: print('TEMPS', f, round(time.time() - t0, 1), flush=True)
    print('FINI', len(L_), flush=True)
