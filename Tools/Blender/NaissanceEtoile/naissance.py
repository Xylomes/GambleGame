# Naissance d'une étoile (Blender 4.5, Cycles) : protoétoile, disque de poussière, jets et nuage en sablier.
# Fabrique toute la scène. À lancer dans Blender (onglet Scripting), ou :
#   blender -b --python Tools/Blender/NaissanceEtoile/naissance.py -- sortie.blend
# Tout s'anime avec l'objet « Controle » : Temps, Allumage, Jets, Echelle, Choc (propriétés personnalisées).
import bpy, math, sys
import numpy as np

IPS, DUREE = 30, 8            # images par seconde, secondes
FIN = IPS * DUREE
ALLUME = 100                  # image où l'étoile s'allume
rng = np.random.default_rng(7)

# ---------- scène vide
for o in list(bpy.data.objects): bpy.data.objects.remove(o)
for bloc in (bpy.data.meshes, bpy.data.materials, bpy.data.lights, bpy.data.cameras, bpy.data.node_groups):
    for d in list(bloc):
        if not d.users: bloc.remove(d)
S = bpy.context.scene
COL = S.collection

# ---------- contrôle et animation
ctrl = bpy.data.objects.new('Controle', None); COL.objects.link(ctrl)
CLES = {
    'Temps':    [(1, 0.0), (FIN, 8.0)],
    'Allumage': [(1, .05), (60, .12), (92, .26), (ALLUME, .10), (ALLUME + 5, 2.6), (ALLUME + 30, 1.0), (FIN, 1.0)],
    'Jets':     [(1, 0.0), (ALLUME + 2, 0.0), (ALLUME + 45, 1.0), (FIN, 1.12)],
    'Echelle':  [(1, 2.1), (ALLUME, .93), (ALLUME + 14, 1.03), (ALLUME + 50, 1.0), (FIN, 1.0)],
    'Coeur':    [(1, .12), (50, .45), (92, 1.15), (ALLUME, .6), (ALLUME + 6, 1.35), (ALLUME + 30, 1.0), (FIN, 1.0)],
    'Choc':     [(1, 0.0), (ALLUME, 0.0), (ALLUME + 70, 8.0), (FIN, 8.0)],
}
for nom, cles in CLES.items():
    for f, v in cles:
        ctrl[nom] = float(v); ctrl.keyframe_insert(f'["{nom}"]', frame=f)
for c in ctrl.animation_data.action.fcurves:
    for k in c.keyframe_points:
        k.interpolation = 'LINEAR' if 'Temps' in c.data_path else 'BEZIER'
        k.handle_left_type = k.handle_right_type = 'AUTO_CLAMPED'

def pilote(cible, chemin, nom, expr='v'):
    d = cible.driver_add(chemin).driver; d.type = 'SCRIPTED'; d.expression = expr
    v = d.variables.new(); v.name = 'v'; v.targets[0].id = ctrl; v.targets[0].data_path = f'["{nom}"]'

# ---------- petites maths pour écrire les matériaux comme des formules
class V:
    def __init__(s, sock): s.s = sock
    def __add__(a, b): return m('ADD', a, b)
    __radd__ = __add__
    def __sub__(a, b): return m('SUBTRACT', a, b)
    def __rsub__(a, b): return m('SUBTRACT', b, a)
    def __mul__(a, b): return m('MULTIPLY', a, b)
    __rmul__ = __mul__
    def __truediv__(a, b): return m('DIVIDE', a, b)
    def __rtruediv__(a, b): return m('DIVIDE', b, a)
    def __pow__(a, b): return m('POWER', a, b)

NT = None
def mets(sock, x):
    if isinstance(x, V): NT.links.new(x.s, sock)
    else: sock.default_value = x
def m(op, *a):
    n = NT.nodes.new('ShaderNodeMath'); n.operation = op
    for i, x in enumerate(a): mets(n.inputs[i], x)
    return V(n.outputs[0])
exp = lambda x: m('EXPONENT', x)
racine = lambda x: m('SQRT', x)
absv = lambda x: m('ABSOLUTE', x)
borne = lambda x: m('MINIMUM', m('MAXIMUM', x, 0.0), 1.0)
cloche = lambda x, c, l: exp(m('MULTIPLY', m('MULTIPLY', (x - c) / l, (x - c) / l), -1.0))
def pas(a, b, x):
    n = NT.nodes.new('ShaderNodeMapRange'); n.interpolation_type = 'SMOOTHSTEP'
    mets(n.inputs['Value'], x); mets(n.inputs['From Min'], a); mets(n.inputs['From Max'], b)
    return V(n.outputs[0])
def vec(x, y, z):
    n = NT.nodes.new('ShaderNodeCombineXYZ')
    for i, a in enumerate((x, y, z)): mets(n.inputs[i], a)
    return V(n.outputs[0])
def xyz(v):
    n = NT.nodes.new('ShaderNodeSeparateXYZ'); mets(n.inputs[0], v)
    return [V(o) for o in n.outputs]
def bruit(v, ech, detail=8., rug=.6, w=0., torsion=0., couleur=False):
    n = NT.nodes.new('ShaderNodeTexNoise'); n.noise_dimensions = '4D'; n.normalize = True
    mets(n.inputs['Vector'], v); mets(n.inputs['W'], w)
    for k, x in (('Scale', ech), ('Detail', detail), ('Roughness', rug), ('Distortion', torsion)): mets(n.inputs[k], x)
    return V(n.outputs['Color' if couleur else 0])
def rampe(x, points):
    n = NT.nodes.new('ShaderNodeValToRGB'); mets(n.inputs[0], x); e = n.color_ramp.elements
    while len(e) < len(points): e.new(.5)
    for el, (p, c) in zip(e, points): el.position = p; el.color = (*c, 1)
    return V(n.outputs[0])
def melange(f, a, b):
    n = NT.nodes.new('ShaderNodeMix'); n.data_type = 'RGBA'; ent = [i for i in n.inputs if i.enabled]
    mets(ent[0], f); mets(ent[1], a); mets(ent[2], b)
    return V([o for o in n.outputs if o.enabled][0])
def valeur(nom, expr='v'):
    n = NT.nodes.new('ShaderNodeValue'); n.label = nom; pilote(n.outputs[0], 'default_value', nom, expr)
    return V(n.outputs[0])
def coords():
    return V(NT.nodes.new('ShaderNodeTexCoord').outputs['Object'])
def materiau(nom, pas_volume=None):
    global NT
    mat = bpy.data.materials.new(nom); mat.use_nodes = True; NT = mat.node_tree; NT.nodes.clear()
    if pas_volume: mat.cycles.volume_step_rate = pas_volume; mat.cycles.homogeneous_volume = False
    return mat, NT.nodes.new('ShaderNodeOutputMaterial')
def volume(sortie, densite, albedo, lumiere, teinte, aniso=.35):
    n = NT.nodes.new('ShaderNodeVolumePrincipled')
    for k, x in (('Density', densite), ('Color', albedo), ('Emission Strength', lumiere), ('Emission Color', teinte), ('Anisotropy', aniso)): mets(n.inputs[k], x)
    NT.links.new(n.outputs[0], sortie.inputs['Volume'])

def boite(nom, op, mat, **k):
    op(**k); o = bpy.context.object; o.name = nom; bpy.ops.object.transform_apply(scale=True)
    o.data.materials.append(mat); o.display_type = 'BOUNDS'; return o

# ---------- 1. le disque de poussière
mat, out = materiau('Disque', .10)
T, A, E = valeur('Temps'), valeur('Allumage'), valeur('Echelle')
x, y, z = xyz(coords()); x, y, z = x / E, y / E, z / E
r = racine(x * x + y * y) + 1e-4
ang = m('ARCTAN2', y, x) + 2.6 * m('LOGARITHM', r, math.e) - (T + 3.0) * .42 / (r + .25) ** 1.5      # spirale + rotation plus rapide au centre
ca, sa = m('COSINE', ang), m('SINE', ang)
gros = bruit(vec(ca * r, sa * r, z * .8), 1.7, 10., .64, T * .05, .35)
fils = bruit(vec(ca * 1.5, sa * 1.5, r * 6.0 + z * .8), 1.35, 9., .62, T * .04)      # filaments en anneaux
fin = bruit(vec(ca * r, sa * r, z), 8., 6., .68, T * .08)
h = .012 + .042 * r ** 1.3
zz = z + (gros - .5) * h * 2.4
vert = exp((zz / h) * (zz / h) * -1.0)
bord = pas(.2, .42, r) * (1.0 - pas(1.9, 3.15, r + (gros - .5) * 2.2))
trous = 1.0 - .82 * cloche(r, 1.22, .10) - .7 * cloche(r, 1.95, .13) - .5 * cloche(r, .74, .05)
grain = (.05 + 1.5 * pas(.40, .66, gros * .45 + fils * .55)) * (.25 + 1.5 * pas(.40, .66, fin))
bras = .35 + 1.1 * pas(-.5, 1.0, m('SINE', ang * 2.0 + (gros - .5) * 5.0))      # deux bras spiraux
sombre = pas(.50, .62, bruit(vec(ca * r, sa * r, z * .8 + 9.0), 2.6, 8., .66, T * .04, .5))      # traînées de poussière
d = vert * bord * trous * grain * bras
chaud = rampe(r / 3.2 + (gros - .5) * .16, [(0, (1, .86, .66)), (.12, (1, .60, .24)), (.25, (1, .30, .06)), (.5, (.85, .12, .02)), (.78, (.34, .04, .02)), (1, (.10, .025, .03))])
volume(out, d * 16.0 + sombre * vert * bord * 14.0, (.42, .20, .10, 1), d * (1.0 - sombre * .85) * (.10 + A) * 6.5 / (r + .10) ** 1.7, chaud)
boite('Disque', bpy.ops.mesh.primitive_cylinder_add, mat, vertices=96, radius=4.7, depth=2.2)

# ---------- 2. le nuage en sablier
mat, out = materiau('Nuage', .15)
T, A, J = valeur('Temps'), valeur('Allumage'), valeur('Jets')
p = coords()
serre = valeur('Echelle', '1 / (.55 + .45 * v)')      # le gaz tombe vers le centre
def vmath(op, a, b):
    n = NT.nodes.new('ShaderNodeVectorMath'); n.operation = op
    mets(n.inputs[0], a)
    mets(n.inputs[3] if op == 'SCALE' else n.inputs[1], b)
    return V(n.outputs[0])
pw = vmath('ADD', vmath('SCALE', p, serre), vmath('SCALE', vmath('SUBTRACT', bruit(p, .42, 3., .55, T * .03, 0., True), (.5, .5, .5)), 2.3))
x, y, z = xyz(p); R = racine(x * x + y * y + z * z) + 1e-3; r = racine(x * x + y * y)
n1 = bruit(pw, .62, 8., .62, T * .025)
n2 = bruit(pw, 2.1, 6., .66, T * .03)
filaments = 1.0 - absv(n1 * 2.0 - 1.0) * 3.2
paroi = r / (.30 + .62 * absv(z) ** .82) + (n1 - .5) * 1.5
ouvert = pas(0.0, .55, J)      # nuage fermé au début, percé par les jets
creux = 1.0 - (1.0 - pas(.70, 1.12, paroi)) * ouvert
enveloppe = (1.0 - pas(3.6, 6.4, R + (n2 - .5) * 3.0)) * pas(.9, 2.2, R)
devant = pas(-2.6, 1.8, y + absv(z) * .45)      # on dégage la vue du disque
d = borne(creux * enveloppe * devant * (pas(.50, .70, n1) * (.10 + 1.6 * pas(.42, .62, n2)) + .8 * pas(.5, 1.0, filaments) * pas(.42, .66, n2)))
eclat = (cloche(paroi, 1.05, .26) * 2.2 * ouvert + (1.0 - ouvert) * .55 + .10) / (.40 + R * R * .15)
teinte = rampe(pas(.15, .95, d + (n1 - .5) * .9), [(0, (.03, .17, .85)), (.36, (.08, .27, .55)), (.56, (.60, .40, .20)), (.76, (1, .40, .07)), (1, (.95, .20, .02))])      # fin = bleu, épais = orange, comme sur les photos infrarouges
volume(out, d * 2.6, (.24, .15, .11, 1), d * eclat * (A + .13), teinte, .2)
boite('Nuage', bpy.ops.mesh.primitive_uv_sphere_add, mat, radius=7, segments=48, ring_count=24)

# ---------- 3. les jets
mat, out = materiau('Jets', .10)
T, A, J = valeur('Temps'), valeur('Allumage'), valeur('Jets')
x, y, z = xyz(coords()); az = absv(z)
flot = bruit(vec(x * 2.4, y * 2.4, z * .8 - m('SIGN', z, 0.0) * T * .55), 2.4, 7., .66, 0., .9)
onde = bruit(vec(0., 0., z * .8), 1.0, 2., .5, T * .1, 0., True); ox, oy, _ = xyz(onde)
rx, ry = x + (ox - .5) * .20 * az, y + (oy - .5) * .20 * az
r = racine(rx * rx + ry * ry)
lar = .018 + .020 * az
coeur = exp((r / lar) * (r / lar) * -1.0)
gaine = exp((r / (lar * 4.6)) * (r / (lar * 4.6)) * -1.0) * pas(.47, .70, flot)
noeuds = .10 + 2.2 * pas(.46, .72, bruit(vec(x * 1.5, y * 1.5, z * .8 - m('SIGN', z, 0.0) * T * .7), 1.25, 4., .55))
tete = J * 6.6
vie = (1.0 - pas(tete - .9, tete, az + (flot - .5) * .8)) * pas(.10, .3, az) * pas(0.0, .06, J)
force = (coeur * 8.0 * noeuds * (.35 + 1.3 * pas(.40, .62, flot)) + gaine * 1.3) * vie / (.45 + az * az * .16)
couleur = melange(borne(coeur * 1.1), (.08, .32, 1.0, 1), (.55, .80, 1.0, 1))
volume(out, 0.0, (1, 1, 1, 1), force * (.4 + A * .6), couleur)
boite('Jets', bpy.ops.mesh.primitive_cylinder_add, mat, vertices=48, radius=.95, depth=13.4)

# ---------- 4. l'onde de choc de l'allumage
mat, out = materiau('Onde', .06)
C = valeur('Choc'); p = coords(); x, y, z = xyz(p); R = racine(x * x + y * y + z * z)
n = bruit(p, 1.3, 9., .62)
coque = cloche(R + (n - .5) * 1.6, C, .05 + .05 * C) * pas(.46, .68, n)
volume(out, 0.0, (1, 1, 1, 1), coque * pas(.02, .3, C) * (1.0 - pas(.8, 5.5, C)) * .9 / (.3 + C * .8), (1.0, .62, .36, 1))
onde = boite('Onde de choc', bpy.ops.mesh.primitive_uv_sphere_add, mat, radius=7.2, segments=48, ring_count=24)
for ch in ('hide_render', 'hide_viewport'): pilote(onde, ch, 'Choc', 'v < 0.01 or v > 7.5')

# ---------- 5. l'étoile
mat, out = materiau('Etoile')
T, A = valeur('Temps'), valeur('Allumage')
g = bruit(coords(), 16., 6., .6, T * .5)
face = NT.nodes.new('ShaderNodeLayerWeight'); face.inputs[0].default_value = .35
em = NT.nodes.new('ShaderNodeEmission')
mets(em.inputs['Color'], melange(borne(A), (1.0, .16, .03, 1), melange(V(face.outputs['Facing']), (1.0, .90, .76, 1), (1.0, .55, .22, 1))))
mets(em.inputs['Strength'], (A * 60.0 + 2.0) * (.55 + g * .9))
NT.links.new(em.outputs[0], out.inputs['Surface'])
bpy.ops.mesh.primitive_uv_sphere_add(radius=.125, segments=96, ring_count=48); et = bpy.context.object
et.name = 'Etoile'; bpy.ops.object.shade_smooth(); et.data.materials.append(mat); et.visible_shadow = False
for i in range(3): pilote_axe = et.driver_add('scale', i).driver; pilote_axe.expression = 'v'; q = pilote_axe.variables.new(); q.name = 'v'; q.targets[0].id = ctrl; q.targets[0].data_path = '["Coeur"]'
lum = bpy.data.lights.new('Lumiere etoile', 'POINT'); lum.color = (1, .74, .48); lum.shadow_soft_size = .12
pilote(lum, 'energy', 'Allumage', 'v * 260'); lo = bpy.data.objects.new('Lumiere etoile', lum); COL.objects.link(lo)

# ---------- 6. grains de poussière et étoiles du fond : des milliers de petites billes
def billes(nom, pos, taille, teinte, omega=None, force=1.0, suit_allumage=False):
    global NT
    n = len(pos); me = bpy.data.meshes.new(nom); me.vertices.add(n); me.vertices.foreach_set('co', pos.astype('f').ravel())
    me.attributes.new('taille', 'FLOAT', 'POINT').data.foreach_set('value', taille.astype('f'))
    me.attributes.new('omega', 'FLOAT', 'POINT').data.foreach_set('value', (np.zeros(n) if omega is None else omega).astype('f'))
    me.attributes.new('teinte', 'FLOAT_COLOR', 'POINT').data.foreach_set('color', np.c_[teinte, np.ones(n)].astype('f').ravel())
    ob = bpy.data.objects.new(nom, me); COL.objects.link(ob)
    mat, out = materiau(nom); at = NT.nodes.new('ShaderNodeAttribute'); at.attribute_type = 'INSTANCER'; at.attribute_name = 'teinte'
    em = NT.nodes.new('ShaderNodeEmission'); NT.links.new(at.outputs['Color'], em.inputs['Color'])
    mets(em.inputs['Strength'], (valeur('Allumage') + .06) * force if suit_allumage else force)
    NT.links.new(em.outputs[0], out.inputs['Surface'])
    ng = bpy.data.node_groups.new(nom, 'GeometryNodeTree'); NT = ng
    ng.interface.new_socket('G', in_out='INPUT', socket_type='NodeSocketGeometry'); ng.interface.new_socket('G', in_out='OUTPUT', socket_type='NodeSocketGeometry')
    N = lambda t: ng.nodes.new(t); L = ng.links.new
    def attr(a):
        q = N('GeometryNodeInputNamedAttribute'); q.data_type = 'FLOAT'; q.inputs['Name'].default_value = a; return V(q.outputs['Attribute'])
    ge, gs, sp, rot, ech = N('NodeGroupInput'), N('NodeGroupOutput'), N('GeometryNodeSetPosition'), N('ShaderNodeVectorRotate'), N('ShaderNodeVectorMath')
    rot.rotation_type = 'Z_AXIS'; L(N('GeometryNodeInputPosition').outputs[0], rot.inputs['Vector'])
    mets(rot.inputs['Angle'], attr('omega') * valeur('Temps')); ech.operation = 'SCALE'; L(rot.outputs[0], ech.inputs[0])
    if omega is not None: mets(ech.inputs[3], valeur('Echelle'))
    else: ech.inputs[3].default_value = 1
    ico, inst, sm = N('GeometryNodeMeshIcoSphere'), N('GeometryNodeInstanceOnPoints'), N('GeometryNodeSetMaterial')
    ico.inputs['Radius'].default_value = 1; ico.inputs['Subdivisions'].default_value = 2; sm.inputs['Material'].default_value = mat
    L(ge.outputs[0], sp.inputs[0]); L(ech.outputs[0], sp.inputs['Position']); L(ico.outputs[0], sm.inputs[0]); L(sp.outputs[0], inst.inputs['Points'])
    L(sm.outputs[0], inst.inputs['Instance']); mets(inst.inputs['Scale'], attr('taille')); L(inst.outputs[0], gs.inputs[0])
    ob.modifiers.new('Billes', 'NODES').node_group = ng
    ob.visible_diffuse = ob.visible_glossy = ob.visible_volume_scatter = ob.visible_shadow = False
    mat.cycles.emission_sampling = 'NONE'
    return ob

n = 30000
r = .45 + 3.0 * rng.beta(1.5, 2.2, n); th = rng.uniform(0, 2 * np.pi, n); h = .03 + .10 * r ** 1.3
pos = np.c_[r * np.cos(th), r * np.sin(th), rng.normal(0, 1, n) * h * 1.15]
chaleur = np.clip(1.25 - r / 2.7, 0, 1)[:, None]
teinte = chaleur * np.array([1, .62, .28]) + (1 - chaleur) * np.array([.95, .22, .06])
teinte *= (rng.lognormal(-.6, .9, n) / (.35 + r ** 1.5))[:, None]
billes('Grains du disque', pos, np.clip(rng.lognormal(-6.05, .40, n), .0012, .007), teinte, .42 / (r + .25) ** 1.5, 1.1, True)

n = 4200      # étoiles du fond, derrière la scène vue de la caméra
pos = np.c_[rng.uniform(-42, 42, n), rng.uniform(60, 95, n), rng.uniform(-72, 40, n)]
t = rng.uniform(0, 1, n)[:, None]
teinte = np.where(t < .55, [.80, .88, 1.0], np.where(t < .85, [1.0, .90, .74], [1.0, .62, .38])) * rng.lognormal(-.4, 1.0, n)[:, None]
billes('Etoiles du fond', pos, np.clip(rng.lognormal(-3.85, .55, n), .010, .13), teinte, None, 1.1)

# ---------- ciel, caméra, rendu
w = S.world or bpy.data.worlds.new('Ciel'); S.world = w; w.use_nodes = True
w.node_tree.nodes['Background'].inputs[0].default_value = (.0012, .0016, .0032, 1); w.node_tree.nodes['Background'].inputs[1].default_value = 1

cible = bpy.data.objects.new('Cible camera', None); COL.objects.link(cible)
pivot = bpy.data.objects.new('Pivot camera', None); COL.objects.link(pivot)
cam = bpy.data.cameras.new('Camera'); cam.lens = 50; cam.clip_end = 300; co = bpy.data.objects.new('Camera', cam); COL.objects.link(co); co.parent = pivot; S.camera = co
co.location = (0, -15.0, 6.6)
tr = co.constraints.new('TRACK_TO'); tr.target = cible; tr.track_axis = 'TRACK_NEGATIVE_Z'; tr.up_axis = 'UP_Y'
tr.use_target_z = True; cible.rotation_euler = (0, math.radians(-15), 0)      # image penchée
for f, a, e in ((1, -16, 1.10), (ALLUME, -4, .90), (FIN, 9, 1.0)):
    pivot.rotation_euler = (0, 0, math.radians(a)); pivot.scale = (e,) * 3
    pivot.keyframe_insert('rotation_euler', frame=f); pivot.keyframe_insert('scale', frame=f)

S.render.engine = 'CYCLES'; prefs = bpy.context.preferences.addons['cycles'].preferences
prefs.compute_device_type = 'OPTIX'; prefs.get_devices()
for dev in prefs.devices: dev.use = dev.type == 'OPTIX'
c = S.cycles; c.device = 'GPU'; c.samples = 160; c.use_adaptive_sampling = True; c.adaptive_threshold = .02
c.use_denoising = True; c.denoiser = 'OPENIMAGEDENOISE'; c.max_bounces = 4; c.volume_bounces = 0; c.transparent_max_bounces = 16
c.volume_step_rate = 1.6; c.use_animated_seed = True; c.volume_max_steps = 512; c.sample_clamp_direct = 0; c.sample_clamp_indirect = 4
S.render.use_persistent_data = True; S.render.use_motion_blur = False
S.render.resolution_x, S.render.resolution_y, S.render.resolution_percentage = 1080, 1920, 100
S.render.fps, S.frame_start, S.frame_end = IPS, 1, FIN
S.view_settings.view_transform = 'AgX'; S.view_settings.look = 'AgX - Medium High Contrast'; S.view_settings.exposure = 0

# éclat : halo doux + fines aiguilles de lumière, comme sur les photos de James Webb
S.use_nodes = True; ct = S.node_tree; ct.nodes.clear()
rl, comp = ct.nodes.new('CompositorNodeRLayers'), ct.nodes.new('CompositorNodeComposite')
def eclat_noeud(genre, **k):
    g = ct.nodes.new('CompositorNodeGlare'); g.glare_type = genre; g.quality = 'HIGH'
    for a, v in k.items():
        a = a.replace('_', ' ')
        if a in g.inputs: g.inputs[a].default_value = v
        else: print('réglage absent :', genre, a, [i.name for i in g.inputs])
    return g
g1 = eclat_noeud('BLOOM', Threshold=2.0, Strength=.22, Size=.5)
g2 = eclat_noeud('STREAKS', Threshold=20.0, Strength=.05, Streaks=6, Streaks_Angle=math.radians(30), Fade=.93, Iterations=4)
ct.links.new(rl.outputs['Image'], g2.inputs['Image']); ct.links.new(g2.outputs['Image'], g1.inputs['Image']); ct.links.new(g1.outputs['Image'], comp.inputs['Image'])

S.frame_set(FIN - 40)
if '--' in sys.argv and len(sys.argv) > sys.argv.index('--') + 1:
    bpy.ops.wm.save_as_mainfile(filepath=sys.argv[sys.argv.index('--') + 1])
print('Scène prête :', len(bpy.data.objects), 'objets')
