# Fabrique le booster 3D dans Blender, puis l'exporte pour Unity.
# À lancer DANS Blender (onglet Scripting > Ouvrir > Exécuter, ou par Blender MCP), APRÈS make_pack_textures.py.
# Efface la scène ouverte, construit PackBody + PackTop (enfants de l'objet vide Pack3D), enregistre Tools/Pack3D/Pack3D.blend
# et exporte Tools/Pack3D/out/Pack3D.fbx. Ensuite : copier le FBX dans Assets/Art/Pack3D/ (Unity met le jeu à jour tout seul).
#
# Le sachet : coussin gonflé par les cartes (côtés arrondis, pincé vers les soudures, petits plis),
# bandes de soudure striées en haut et en bas (48 stries), bords en dents de scie (24 dents),
# découpé en 2 morceaux à la ligne de déchirure (bord irrégulier) : PackTop = la bande qu'on arrache.
# Repère Blender : largeur = X (0,70), hauteur = Z (1,00, de -0,5 à 0,5), recto tourné vers -Y.
# UV : x 0..1 de gauche à droite, y 0..1 de bas en haut (comme les images PackFront / PackBack).
import bpy, bmesh, math, random, os

ROOT = r"G:/Fork/GambleGame/Tools/Pack3D"
TEX = ROOT + "/out"
W, H = 0.70, 1.0
CRIMP = 0.088            # hauteur des soudures : même valeur que make_pack_textures.py
SEAL = 0.5 - CRIMP       # bord des bandes de soudure
TEAR = SEAL - 0.02       # ligne de déchirure (juste sous la soudure du haut) ; PackView.Body et Top en dépendent
HMAX = 0.034             # gonflement (demi-épaisseur au centre)
EPS = 0.0012             # demi-épaisseur des soudures
RIDGE = 0.0035           # profondeur des stries
SERR = 0.012             # dents de scie des bords
NX = 96                  # colonnes (48 stries, 24 dents)

for o in list(bpy.data.objects):
    bpy.data.objects.remove(o, do_unlink=True)
for coll in (bpy.data.meshes, bpy.data.materials, bpy.data.images):
    for d in list(coll):
        if d.users == 0:
            coll.remove(d)


def rows(a, b, n):
    return [a + (b - a) * i / n for i in range(n + 1)]


def puff(x, z):
    if abs(z) >= SEAL:
        return 0.0
    t = abs(2 * x / W)
    fx = max(0.0, 1 - t ** 8) ** 0.5
    u = abs(z) / SEAL
    fz = max(0.0, 1 - u ** 4) ** 1.5
    h = HMAX * fx * fz
    pinch = max(0.0, (u - 0.75) / 0.25) ** 2            # plis près des soudures
    h *= 1 + 0.18 * pinch * math.sin(x / W * 2 * math.pi * 9 + (3 if z > 0 else 0))
    return h


def ridge(c, z):
    return RIDGE * (c % 2) if abs(z) >= SEAL - 1e-6 else 0.0


rng = random.Random(7)
tear_jitter = [rng.uniform(-0.004, 0.004) for _ in range(NX + 1)]


def zpos(z, c):
    tooth = [0, 0.5, 1, 0.5][c % 4]
    if z >= 0.5 - 1e-9: return 0.5 - SERR * tooth
    if z <= -0.5 + 1e-9: return -0.5 + SERR * tooth
    if abs(z - TEAR) < 1e-9: return z + tear_jitter[c]
    return z


def build(name, zr, close_bottom_mat, close_top_mat):
    """Matériaux : 0 = recto, 1 = verso (et côtés), 2 = intérieur (bord déchiré)"""
    me = bpy.data.meshes.new(name)
    bm = bmesh.new()
    uv = bm.loops.layers.uv.new("UVMap")
    F, B = [], []
    for z0 in zr:
        fr, br = [], []
        for c in range(NX + 1):
            x = -W / 2 + W * c / NX
            z, h, rd = zpos(z0, c), puff(x, z0), ridge(c, z0)
            fr.append(bm.verts.new((x, -(h + EPS) + rd, z)))
            br.append(bm.verts.new((x, (h + EPS) + rd, z)))
        F.append(fr); B.append(br)

    def uvf(v, back):
        u = v.co.x / W + 0.5
        return ((1 - u) if back else u, v.co.z + 0.5)

    def face(vs, mat, back=False, uvfun=None):
        f = bm.faces.new(vs)
        f.material_index = mat
        for l in f.loops:
            l[uv].uv = uvfun(l.vert) if uvfun else uvf(l.vert, back)

    n = len(zr)
    for r in range(n - 1):
        for c in range(NX):
            face([F[r][c], F[r][c + 1], F[r + 1][c + 1], F[r + 1][c]], 0)
            face([B[r][c + 1], B[r][c], B[r + 1][c], B[r + 1][c + 1]], 1, back=True)
    side_uv = lambda v: (0.02, v.co.z + 0.5)
    for r in range(n - 1):
        face([B[r][0], F[r][0], F[r + 1][0], B[r + 1][0]], 1, uvfun=side_uv)
        face([F[r][NX], B[r][NX], B[r + 1][NX], F[r + 1][NX]], 1, uvfun=side_uv)
    edge_uv = lambda v: (v.co.x / W + 0.5, 0.02)
    for c in range(NX):
        face([F[0][c + 1], F[0][c], B[0][c], B[0][c + 1]], close_bottom_mat, uvfun=edge_uv)
        face([F[-1][c], F[-1][c + 1], B[-1][c + 1], B[-1][c]], close_top_mat, uvfun=edge_uv)
    bm.normal_update()
    bm.to_mesh(me); bm.free()
    ob = bpy.data.objects.new(name, me)
    bpy.context.collection.objects.link(ob)
    return ob


def mat(name, image=None, glow=None, metallic=0.5, rough=0.3, color=(0.05, 0.03, 0.08, 1)):
    """Aperçu dans Blender seulement : Unity a ses propres matériaux (Assets/Art/Pack3D/*.mat)"""
    m = bpy.data.materials.new(name); m.use_nodes = True
    bsdf = m.node_tree.nodes["Principled BSDF"]
    bsdf.inputs["Metallic"].default_value = metallic
    bsdf.inputs["Roughness"].default_value = rough
    if image:
        t = m.node_tree.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(TEX, image))
        m.node_tree.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    else:
        bsdf.inputs["Base Color"].default_value = color
    if glow:
        g = m.node_tree.nodes.new("ShaderNodeTexImage"); g.image = bpy.data.images.load(os.path.join(TEX, glow))
        m.node_tree.links.new(g.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = 1.5
    return m


mats = [mat("PackFront", "PackFront.png", "PackFront_Glow.png", 0.45, 0.28),
        mat("PackBack", "PackBack.png", None, 0.45, 0.3),
        mat("PackInside", None, None, 0.2, 0.6)]
body = build("PackBody", rows(-0.5, -SEAL, 6) + rows(-SEAL, TEAR, 120)[1:], 1, 2)
top = build("PackTop", rows(TEAR, SEAL, 3) + rows(SEAL, 0.5, 6)[1:], 2, 1)
root = bpy.data.objects.new("Pack3D", None)
bpy.context.collection.objects.link(root)
for o in (body, top):
    for m in mats:
        o.data.materials.append(m)
    o.data.shade_smooth()
    bpy.context.view_layer.objects.active = o
    o.select_set(True)
    bpy.ops.object.shade_auto_smooth(angle=math.radians(50))
    o.select_set(False)
    o.parent = root

os.makedirs(TEX, exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=ROOT + "/Pack3D.blend")
bpy.ops.object.select_all(action='DESELECT')
for o in (root, body, top):
    o.select_set(True)
bpy.ops.export_scene.fbx(filepath=TEX + "/Pack3D.fbx", use_selection=True, object_types={'EMPTY', 'MESH'},
                         use_mesh_modifiers=True, mesh_smooth_type='FACE', axis_forward='-Z', axis_up='Y',
                         bake_space_transform=True, apply_scale_options='FBX_SCALE_UNITS', path_mode='STRIP',
                         embed_textures=False, add_leaf_bones=False, bake_anim=False)
