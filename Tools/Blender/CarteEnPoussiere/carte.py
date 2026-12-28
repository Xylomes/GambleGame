# Carte construite par la poussière (Blender 4.5, Cycles). La même animation sert pour toutes les cartes :
#  - poussière sur fond noir, à ajouter par-dessus l'écran (mode « additif ») ;
#  - ordre.png : pour chaque point de la carte, le moment où il se forme (noir = tôt, blanc = tard).
# Voir la scène : l'ouvrir dans Blender (onglet Scripting) et la lancer. Calculer les images, depuis la racine du projet :
#   blender -b --python Tools/Blender/CarteEnPoussiere/carte.py -- dossier [pourcent échantillons images(ex. 1,20,50, ou « tout ») images_par_seconde]
# Repère : 1 unité = 100 points de l'écran 540×960 ; la carte (3 × 4,2) est au centre, z vient vers nous.
import bpy, sys, os, math, time
import numpy as np

ARGS = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
IPS, DUREE, QUEUE = int(ARGS[4]) if len(ARGS) > 4 else 30, 3.0, .5            # la carte est complète à DUREE ; ensuite les derniers grains s'éteignent
FIN = round((DUREE + QUEUE) * IPS)
HAUT = 128            # image prolongée en haut (sur 1080×1920), pour les écrans plus hauts ; 2048 = le plus haut que lisent bien les téléphones à 60 images/s
LC, HC, SOURCE = 3.0, 4.2, np.array([2.36, 2.61, .3])      # SOURCE = le compteur de poussière, en haut à droite
rng = np.random.default_rng(11)
lisse = lambda v: (lambda q: q * q * (3 - 2 * q))(np.clip(v, 0, 1))

# ---------- l'ordre : une spirale qui part du centre, avec un bord irrégulier
GX, GY = 300, 420
def nuage(n):      # bruit doux entre 0 et 1
    s = np.zeros((GY, GX)); yy, xx = np.mgrid[0:GY, 0:GX] / 60.0
    for o in range(5):
        for _ in range(5):
            a, p = rng.uniform(0, 2 * np.pi, 2); f = 2 ** o * n
            s += np.sin((xx * np.cos(a) + yy * np.sin(a)) * f * 2.2 + p + .8 * np.sin(yy * f + p)) * .55 ** o
    return (s - s.min()) / (s.max() - s.min())
yy, xx = np.mgrid[0:GY, 0:GX]; u = (xx + .5) / GX * 2 - 1; v = 1 - (yy + .5) / GY * 2      # v vers le haut
ro = np.hypot(u, v) / math.sqrt(2); an = np.arctan2(v * 1.4, u)
champ = ro + .10 * np.sin(2 * an + 7 * ro) + .16 * (nuage(1.0) - .5) + rng.normal(0, .012, ro.shape)
rang = np.empty(GX * GY); rang[np.argsort(champ.ravel())] = np.linspace(0, 1, GX * GY)
ORDRE = (rang ** .86).reshape(GY, GX)
DEBUT, PLEIN = .80, DUREE - .06            # premier et dernier grain posé, en secondes

# ---------- les grains
N, ECL, BR = 220000, 9000, 1500
dx_, dy_ = np.maximum(np.abs(xx - 149.5) - 126, 0), np.maximum(np.abs(yy - 209.5) - 186, 0)
plein = np.flatnonzero(np.hypot(dx_, dy_).ravel() < 23.5)      # coins arrondis
i = plein[rng.integers(0, len(plein), N)]; cy, cx = np.divmod(i, GX)
but = np.c_[(cx + rng.random(N)) / 100 - LC / 2, HC / 2 - (cy + rng.random(N)) / 100, np.full(N, .02)]
pose = DEBUT + ORDRE[cy, cx] * (PLEIN - DEBUT)
vol = rng.uniform(.72, 1.25, N); vol = np.minimum(vol, pose * .98); depart = pose - vol
NB = 7; bras = rng.integers(0, NB, N); g = rng.normal(0, 1, (N, 3)); flou = rng.lognormal(-.55, .75, N)[:, None]      # 7 rubans ; quelques grains s'en écartent
taille = np.clip(rng.lognormal(-5.75, .50, N), .0016, .015)
ph = bras * 2 * np.pi / NB; an0 = .85 + .55 * np.sin(ph * 2 + depart * 1.3)      # chaque ruban a sa propre orbite, qui bouge lentement
tour = (1.05 + .30 * np.sin(ph * 3 + 1)) * 2 * np.pi; ray = 1.95 + .55 * np.sin(ph * 2 + depart * 1.9 + 2); inc = 1.5 * np.cos(ph + depart * .8)
def trajet(t):
    s = np.clip((t - depart) / vol, 0, 1); w = an0 + tour * s; R_ = ray * (1.08 - .42 * s)
    orb = np.c_[np.cos(w) * R_ * .92, np.sin(w) * R_ * 1.12, np.sin(w + ph) * inc + .35]
    orb += .10 * np.sin(orb[:, [1, 2, 0]] * 3.1 + t * 1.7 + ph[:, None]) + .05 * np.sin(orb[:, [2, 0, 1]] * 7.3 - t * 2.3)      # tourbillons
    orb += g * .075 * flou * (1 - s[:, None] ** 3)
    dep = SOURCE + g * np.array([.03, .03, .06]) * (1 + 6 * s[:, None]) * flou
    m1 = lisse(s / .38)[:, None]; m2 = lisse((s - .42) / .58)[:, None]
    return (dep * (1 - m1) + orb * m1) * (1 - m2) + but * m2, s
# éclats : quelques grains rebondissent vers nous en se posant
ie = rng.integers(0, N, ECL); ve = np.c_[rng.normal(0, .75, ECL), rng.normal(.35, .75, ECL), rng.gamma(2.0, .9, ECL)]; vie_e = rng.uniform(.25, .75, ECL)
te = np.clip(rng.lognormal(-5.5, .4, ECL), .002, .010)
# brume : poussière qui flotte autour
pb = np.c_[rng.normal(0, 2.0, BR), rng.normal(.2, 2.3, BR), rng.normal(.4, 2.0, BR)]; fb = rng.uniform(0, 2 * np.pi, (BR, 3)); tb = np.clip(rng.lognormal(-5.4, .5, BR), .002, .012)
OR, CHAUD, BRAISE = np.array([1, .50, .11]), np.array([1, .74, .36]), np.array([1, .27, .05])
eclat = rng.lognormal(-.7, 1.05, N)

def etat(t):
    p, s = trajet(t); p0, _ = trajet(t - 1 / 50); vit = (p - p0) * 50
    age = t - pose; vole = (s > 0) & (age < 0); posee = np.clip(1 - age / .24, 0, 1) * (age >= 0)
    force = np.where(vole, .8 * lisse(s / .08) * (.50 + .55 * s ** 2), posee ** 2 * .75) * eclat
    col = (OR * (1 - s[:, None] ** 3) + CHAUD * s[:, None] ** 3); col = np.where(age[:, None] >= 0, BRAISE + (CHAUD - BRAISE) * posee[:, None], col)
    ta = taille * np.where(vole, 1, posee ** .5) * ((s > 0) & (age < .30))
    a = t - pose[ie]; k = np.clip(a / vie_e, 0, 1); ok = (a > 0) & (k < 1)
    pe = but[ie] + ve * a[:, None] * np.exp(-1.4 * np.maximum(a, 0))[:, None] + np.c_[np.zeros(ECL), -1.1 * a * a, np.zeros(ECL)]
    fe = 2.2 * (1 - k) ** 1.5; ce = CHAUD * (1 - k[:, None]) + BRAISE * k[:, None]
    fond = lisse(t / .6) * (1 - lisse((t - DUREE + .1) / QUEUE)); pbr = pb + .16 * np.sin(fb + t * np.array([.9, 1.1, .7])) + np.array([0, .10, 0]) * t
    return (np.r_[p, np.where(ok[:, None], pe, 0), pbr], np.r_[vit * vole[:, None], ve * (1 - k[:, None]), np.zeros((BR, 3))],
            np.r_[ta, te * ok, tb * fond], np.r_[col * force[:, None], ce * fe[:, None], np.tile(OR * .30, (BR, 1)) * fond])

# ---------- scène
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
S = bpy.context.scene; COL = S.collection; TOT = N + ECL + BR
me = bpy.data.meshes.new('Grains'); me.vertices.add(TOT); ob = bpy.data.objects.new('Grains', me); COL.objects.link(ob)
for n_, t_ in (('vitesse', 'FLOAT_VECTOR'), ('forme', 'FLOAT_VECTOR'), ('teinte', 'FLOAT_COLOR')): me.attributes.new(n_, t_, 'POINT')
def pose_image(scene, *_):
    t = (scene.frame_current - 1) / IPS; p, vi, ta, co = etat(t); m = bpy.data.objects['Grains'].data
    m.vertices.foreach_set('co', p.astype('f').ravel())
    lon = 1 + np.minimum(np.linalg.norm(vi, axis=1) / 170 / np.maximum(ta, 1e-5), 5) * (ta > 0)      # grain étiré par la vitesse
    at = m.attributes; at['vitesse'].data.foreach_set('vector', (vi + [0, 0, 1e-4]).astype('f').ravel())
    at['forme'].data.foreach_set('vector', np.c_[ta, ta, ta * lon].astype('f').ravel())
    at['teinte'].data.foreach_set('color', np.c_[co / lon[:, None] ** .45, np.ones(TOT)].astype('f').ravel()); m.update()

mat = bpy.data.materials.new('Poussiere d or'); mat.use_nodes = True; nt = mat.node_tree; nt.nodes.clear()
a = nt.nodes.new('ShaderNodeAttribute'); a.attribute_type = 'INSTANCER'; a.attribute_name = 'teinte'
em, out = nt.nodes.new('ShaderNodeEmission'), nt.nodes.new('ShaderNodeOutputMaterial'); em.inputs[1].default_value = 3.0
nt.links.new(a.outputs['Color'], em.inputs[0]); nt.links.new(em.outputs[0], out.inputs[0]); mat.cycles.emission_sampling = 'NONE'

ng = bpy.data.node_groups.new('Grains', 'GeometryNodeTree'); X, L = ng.nodes.new, ng.links.new
for d in ('INPUT', 'OUTPUT'): ng.interface.new_socket('G', in_out=d, socket_type='NodeSocketGeometry')
def attr(n_):
    q = X('GeometryNodeInputNamedAttribute'); q.data_type = 'FLOAT_VECTOR'; q.inputs['Name'].default_value = n_; return q.outputs['Attribute']
ge, gs, inst, ico, sm, al = X('NodeGroupInput'), X('NodeGroupOutput'), X('GeometryNodeInstanceOnPoints'), X('GeometryNodeMeshIcoSphere'), X('GeometryNodeSetMaterial'), X('FunctionNodeAlignRotationToVector')
al.axis = 'Z'; ico.inputs['Subdivisions'].default_value = 1; sm.inputs['Material'].default_value = mat
L(attr('vitesse'), al.inputs['Vector']); L(ico.outputs[0], sm.inputs[0]); L(sm.outputs[0], inst.inputs['Instance']); L(ge.outputs[0], inst.inputs['Points'])
L(al.outputs[0], inst.inputs['Rotation']); L(attr('forme'), inst.inputs['Scale']); L(inst.outputs[0], gs.inputs[0]); ob.modifiers.new('Grains', 'NODES').node_group = ng

# la carte : noire, elle cache seulement ce qui passe derrière sa partie déjà formée
im = bpy.data.images.new('Ordre', GX, GY, float_buffer=True, is_data=True); im.pixels.foreach_set(np.repeat(ORDRE[::-1].ravel()[:, None], 4, 1).astype('f').ravel()); im.pack()
bpy.ops.mesh.primitive_plane_add(size=1); carte = bpy.context.object; carte.name = 'Carte'; carte.scale = (LC, HC, 1)
mc = bpy.data.materials.new('Carte'); mc.use_nodes = True; nt = mc.node_tree; nt.nodes.clear(); Y, K = nt.nodes.new, nt.links.new
tx, va, cp, tr, no, mx, out = Y('ShaderNodeTexImage'), Y('ShaderNodeValue'), Y('ShaderNodeMath'), Y('ShaderNodeBsdfTransparent'), Y('ShaderNodeEmission'), Y('ShaderNodeMixShader'), Y('ShaderNodeOutputMaterial')
tx.image = im; no.inputs[1].default_value = 0; cp.operation = 'LESS_THAN'
va.outputs[0].driver_add('default_value').driver.expression = f'((frame - 1) / {IPS} - {DEBUT}) / {PLEIN - DEBUT}'
K(tx.outputs[0], cp.inputs[0]); K(va.outputs[0], cp.inputs[1]); K(cp.outputs[0], mx.inputs[0]); K(tr.outputs[0], mx.inputs[1]); K(no.outputs[0], mx.inputs[2]); K(mx.outputs[0], out.inputs[0]); carte.data.materials.append(mc)

cam = bpy.data.cameras.new('Camera'); co = bpy.data.objects.new('Camera', cam); COL.objects.link(co); S.camera = co; co.location = (0, 0, 14)
cam.sensor_fit = 'VERTICAL'; HV = 9.6 + HAUT / 200; cam.sensor_height = 24 * HV / 9.6; cam.lens = 12 / (4.8 / 14); cam.shift_y = (-1.91 + HAUT / 400) / HV      # la carte tombe pile à sa place dans l'écran du jeu
cam.dof.use_dof = True; cam.dof.focus_distance = 14; cam.dof.aperture_fstop = .16
w = S.world or bpy.data.worlds.new('Noir'); S.world = w; w.use_nodes = True; w.node_tree.nodes['Background'].inputs[1].default_value = 0

S.render.engine = 'CYCLES'; pr = bpy.context.preferences.addons['cycles'].preferences; pr.compute_device_type = 'OPTIX'; pr.get_devices()
for d in pr.devices: d.use = d.type == 'OPTIX'
c = S.cycles; c.device = 'GPU'; c.samples = 96; c.use_adaptive_sampling = False; c.use_denoising = False; c.max_bounces = 1; c.transparent_max_bounces = 4; c.filter_width = 1.2
R = S.render; R.resolution_x, R.resolution_y, R.resolution_percentage, R.fps = 1080, 1920 + HAUT, 100, IPS; S.frame_start, S.frame_end = 1, FIN
S.view_settings.view_transform = 'Standard'; S.view_settings.look = 'None'
S.use_nodes = True; ct = S.node_tree; ct.nodes.clear(); rl, gl, cm = ct.nodes.new('CompositorNodeRLayers'), ct.nodes.new('CompositorNodeGlare'), ct.nodes.new('CompositorNodeComposite')
gl.glare_type = 'BLOOM'; gl.quality = 'HIGH'
for n_, v_ in (('Threshold', .6), ('Strength', .55), ('Size', .5)): gl.inputs[n_].default_value = v_
ct.links.new(rl.outputs[0], gl.inputs['Image']); ct.links.new(gl.outputs['Image'], cm.inputs[0])
bpy.app.handlers.frame_change_pre[:] = [h for h in bpy.app.handlers.frame_change_pre if h.__name__ != 'pose_image'] + [pose_image]
S.frame_set(45)

if bpy.app.background and ARGS:
    a = ARGS; d = os.path.abspath(a[0]); os.makedirs(d, exist_ok=True)
    if len(a) > 1: R.resolution_percentage = int(a[1])
    if len(a) > 2: c.samples = int(a[2])
    o8 = bpy.data.images.new('o8', GX, GY, is_data=True); o8.pixels.foreach_set(np.c_[np.repeat(ORDRE[::-1].ravel()[:, None], 3, 1), np.ones(GX * GY)].astype('f').ravel())
    o8.filepath_raw = d + '/ordre.png'; o8.file_format = 'PNG'; o8.save()
    t0 = time.time(); R.image_settings.file_format = 'PNG'
    for f in ([int(q) for q in a[3].split(',')] if len(a) > 3 and a[3] != 'tout' else range(1, FIN + 1)):
        S.frame_set(f); R.filepath = f'{d}/{f:03d}.png'; bpy.ops.render.render(write_still=True)
        if f % 25 == 0 or len(a) > 3: print('TEMPS', f, round(time.time() - t0, 1), flush=True)
    print('FINI', FIN, flush=True)
