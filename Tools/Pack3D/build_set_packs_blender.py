# Construit les 8 boosters d'album dans Blender (un par collection), à partir du sachet de Pack3D.fbx / build_pack_blender.py.
# À lancer DANS Blender, APRÈS make_set_pack_textures.py. Travaille dans une nouvelle scène « Boosters » : ne touche pas aux autres.
# Les 8 boosters partagent les mêmes maillages (PackBody, PackTop) ; seuls les matériaux changent.
import bpy, math, os, re

ROOT = globals().get("ROOT") or os.path.dirname(os.path.abspath(__file__))
TEX = os.path.join(ROOT, "out", "Sets")
SETS = [("solar", "Systeme solaire"), ("const", "Constellations"), ("stars", "Etoiles celebres"), ("deep", "Ciel profond"),
        ("caldwell", "Caldwell"), ("ngc", "NGC"), ("explo", "Exploration"), ("astro", "Astronautes")]

# --- sachet : on reprend les fonctions de build_pack_blender.py (sans sa partie qui efface la scène et exporte)
src = open(os.path.join(ROOT, "build_pack_blender.py"), encoding="utf-8").read()
a, b = src.index("W, H = 0.70, 1.0"), src.index("for o in list(bpy.data.objects):")
c, d = src.index("def rows("), src.index("def mat(")
ns = {"__name__": "pack"}
exec("import bpy, bmesh, math, random, os\n" + src[a:b] + src[c:d], ns)

old = bpy.data.scenes.get("Boosters")
sc = bpy.data.scenes.new("Boosters"); bpy.context.window.scene = sc
if old: bpy.data.scenes.remove(old)
rows, SEAL, TEAR = ns["rows"], ns["SEAL"], ns["TEAR"]
body = ns["build"]("PackBody", rows(-0.5, -SEAL, 6) + rows(-SEAL, TEAR, 120)[1:], 1, 2)
top = ns["build"]("PackTop", rows(TEAR, SEAL, 3) + rows(SEAL, 0.5, 6)[1:], 2, 1)


def mat(name, image=None, glow=None, metallic=.35, rough=.3, color=(.05, .03, .08, 1)):
    if name in bpy.data.materials: bpy.data.materials.remove(bpy.data.materials[name])
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; p = nt.nodes["Principled BSDF"]
    p.inputs["Metallic"].default_value = metallic; p.inputs["Roughness"].default_value = rough
    if image:
        t = nt.nodes.new("ShaderNodeTexImage"); t.image = bpy.data.images.load(os.path.join(TEX, image), check_existing=True); t.location = (-400, 200)
        nt.links.new(t.outputs["Color"], p.inputs["Base Color"])
    else: p.inputs["Base Color"].default_value = color
    if glow:
        g = nt.nodes.new("ShaderNodeTexImage"); g.image = bpy.data.images.load(os.path.join(TEX, glow), check_existing=True); g.location = (-400, -200)
        nt.links.new(g.outputs["Color"], p.inputs["Emission Color"]); p.inputs["Emission Strength"].default_value = 1.0
    return m


inside = mat("PackInside", metallic=.2, rough=.6)
for o in (body, top):
    for _ in range(3): o.data.materials.append(inside)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.object.shade_smooth_by_angle(angle=math.radians(50))

for i, (key, label) in enumerate(SETS):
    col = bpy.data.collections.new("Booster " + label); sc.collection.children.link(col)
    root = bpy.data.objects.new("Pack_" + key, None); root.empty_display_size = .1; col.objects.link(root)
    root.location = ((i % 4 - 1.5) * .84, 0, .58 - (i // 4) * 1.14)
    f, r = mat(f"Pack_{key}_Front", f"Pack_{key}_Front.png", f"Pack_{key}_Glow.png"), mat(f"Pack_{key}_Back", f"Pack_{key}_Back.png")
    for src_o, part in ((body, "Body"), (top, "Top")):
        o = src_o.copy(); o.name = f"Pack_{key}_{part}"; col.objects.link(o); o.parent = root
        for s, mm in zip(o.material_slots, (f, r, inside)): s.link = "OBJECT"; s.material = mm
for o in (body, top): bpy.data.objects.remove(o, do_unlink=True)

# --- caméra, lumières, fond
cam = bpy.data.objects.new("Camera", bpy.data.cameras.new("Camera")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.lens = 85; cam.location = (0, -9.2, 0.01); cam.rotation_euler = (math.pi / 2, 0, 0)
for n, loc, size, e, c in (("Cle", (-3, -5, 4), 4, 330, (1, .96, .9)), ("Contre", (4, -3.5, 1), 3, 170, (.75, .85, 1)), ("Face", (0, -7, -1), 5, 90, (1, 1, 1))):
    l = bpy.data.lights.new(n, "AREA"); l.size = size; l.energy = e; l.color = c
    o = bpy.data.objects.new(n, l); sc.collection.objects.link(o); o.location = loc
    from mathutils import Vector
    o.rotation_euler = (-Vector(loc)).to_track_quat("-Z", "Y").to_euler()
w = bpy.data.worlds.new("Boosters"); w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.02, .02, .045, 1); w.node_tree.nodes["Background"].inputs[1].default_value = 1; sc.world = w
engines = [e.identifier for e in bpy.types.RenderSettings.bl_rna.properties["engine"].enum_items]
sc.render.engine = "BLENDER_EEVEE_NEXT" if "BLENDER_EEVEE_NEXT" in engines else "BLENDER_EEVEE"
sc.render.resolution_x, sc.render.resolution_y = 1920, 1300; sc.view_settings.view_transform = "Standard"
bpy.ops.object.select_all(action="DESELECT")
