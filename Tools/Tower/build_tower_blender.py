# Image de la tour sans fin (écran TowerScreen). À lancer dans Blender :
#   blender --python Tools/Tower/build_tower_blender.py
# Écrit Tools/Tower/Tower.blend et Tools/Tower/out/Tower.png (fond transparent) :
# copier ensuite le PNG dans Assets/Art/Tower/.
import bpy, math, os, random
from mathutils import Vector

HERE = os.path.dirname(os.path.abspath(__file__))
random.seed(7)
bpy.ops.wm.read_factory_settings(use_empty=True)
sc = bpy.context.scene

def mat(name, color, metal=0.0, rough=0.5, glow=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True
    b = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
    b.inputs["Base Color"].default_value = (*color, 1)
    b.inputs["Metallic"].default_value = metal
    b.inputs["Roughness"].default_value = rough
    if glow:
        b.inputs["Emission Color"].default_value = (*color, 1)
        b.inputs["Emission Strength"].default_value = glow
    return m

STONE = mat("Pierre", (0.10, 0.07, 0.24), 0.2, 0.55)
DARK  = mat("PierreSombre", (0.045, 0.03, 0.12), 0.2, 0.6)
GOLD  = mat("Or", (1.0, 0.55, 0.13), 1.0, 0.25)
LIGHT = mat("Fenetre", (1.0, 0.62, 0.2), glow=1.05)
STAR  = mat("Etoile", (1.0, 0.78, 0.35), glow=1.15)
CYAN  = mat("Cristal", (0.25, 0.65, 1.0), glow=1.1)
ROCK  = mat("Roche", (0.09, 0.06, 0.16), 0, 0.9)

def add(op, material, **k):
    op(**k); o = bpy.context.view_layer.objects.active; o.data.materials.append(material); return o

def bevel(o, w=0.03):
    b = o.modifiers.new("Bevel", "BEVEL"); b.width = w; b.segments = 2; return o

cyl, cone, cube = bpy.ops.mesh.primitive_cylinder_add, bpy.ops.mesh.primitive_cone_add, bpy.ops.mesh.primitive_cube_add
torus, ico = bpy.ops.mesh.primitive_torus_add, bpy.ops.mesh.primitive_ico_sphere_add

# Île de roche flottante
rock = add(cone, ROCK, vertices=14, radius1=0.25, radius2=2.5, depth=2.6, location=(0, 0, -1.35))
sub = rock.modifiers.new("Sub", "SUBSURF"); sub.subdivision_type = "SIMPLE"; sub.levels = sub.render_levels = 4
tex = bpy.data.textures.new("Bosses", "VORONOI"); tex.noise_scale = 0.8
d = rock.modifiers.new("Relief", "DISPLACE"); d.texture = tex; d.strength = 0.5
bevel(add(cyl, DARK, vertices=8, radius=2.15, depth=0.3, location=(0, 0, 0.05)))

# Étages : de plus en plus étroits vers le haut
z, r = 0.2, 1.6
for i in range(7):
    h = 1.35 - i * 0.07
    bevel(add(cyl, STONE if i % 2 == 0 else DARK, vertices=8, radius=r, depth=h, location=(0, 0, z + h / 2)))
    bevel(add(cyl, GOLD, vertices=8, radius=r + 0.12, depth=0.1, location=(0, 0, z + h)), 0.02)
    for k in range(8):                                   # une fenêtre par face, un pilier par angle
        a = math.radians(45 * k + 22.5)
        ap = r * math.cos(math.radians(22.5))
        w = add(cube, LIGHT, size=1, location=(ap * math.cos(a), ap * math.sin(a), z + h * 0.5), rotation=(0, 0, a))
        w.scale = (0.05, r * 0.2, h * 0.42)
        a = math.radians(45 * k)
        add(cyl, GOLD, vertices=8, radius=0.05, depth=h, location=(r * math.cos(a), r * math.sin(a), z + h / 2))
    z += h; r *= 0.86

# Flèche et étoile au sommet
add(cone, DARK, vertices=8, radius1=r + 0.18, radius2=0.03, depth=1.7, location=(0, 0, z + 0.9))
top = z + 2.2
pts = [((0.62 if k % 2 == 0 else 0.2) * math.sin(math.pi * k / 4), 0, (0.85 if k % 4 == 0 else 0.62 if k % 2 == 0 else 0.2) * math.cos(math.pi * k / 4)) for k in range(8)]
me = bpy.data.meshes.new("Etoile")
me.from_pydata(pts + [(0, -0.16, 0), (0, 0.16, 0)], [], [f for k in range(8) for f in ((k, (k + 1) % 8, 8), ((k + 1) % 8, k, 9))])
star = bpy.data.objects.new("Etoile", me); sc.collection.objects.link(star)
star.location = (0, 0, top); me.materials.append(STAR)

# Anneaux d'orbite et cristaux
for zz, R, tilt in ((2.3, 2.75, 14), (5.6, 2.05, -16)):
    add(torus, GOLD, major_radius=R, minor_radius=0.035, major_segments=96, location=(0, 0, zz), rotation=(math.radians(tilt), math.radians(tilt * 0.6), 0))
for k in range(9):
    a = k * 2.4; R = random.uniform(2.0, 2.8)
    c = add(ico, CYAN if k % 3 else STAR, subdivisions=1, radius=random.uniform(0.07, 0.17), location=(R * math.cos(a), R * math.sin(a), 0.6 + k * 0.85))
    c.scale.z = 1.8

# Lumières
def light(kind, loc, energy, color, size=3):
    l = bpy.data.lights.new(kind, kind); l.energy = energy; l.color = color
    if kind == "AREA": l.size = size
    o = bpy.data.objects.new(kind, l); sc.collection.objects.link(o); o.location = loc
    o.rotation_euler = (Vector((0, 0, 4)) - Vector(loc)).to_track_quat("-Z", "Y").to_euler()
light("AREA", (-7, -8, 9), 1700, (0.72, 0.7, 1.0), 4)
light("AREA", (8, -3, 4), 1300, (0.65, 0.25, 1.0), 4)
light("AREA", (2, 8, 8), 1800, (0.2, 0.55, 1.0), 4)
light("POINT", (0, -1.6, top), 160, (1.0, 0.7, 0.3))
w = bpy.data.worlds.new("Espace"); sc.world = w; w.use_nodes = True
bg = next(n for n in w.node_tree.nodes if n.type == "BACKGROUND")
bg.inputs[0].default_value = (0.05, 0.04, 0.12, 1); bg.inputs[1].default_value = 1.0

# Caméra (vue un peu d'en bas : la tour paraît haute)
cd = bpy.data.cameras.new("Camera"); cam = bpy.data.objects.new("Camera", cd); sc.collection.objects.link(cam); sc.camera = cam
cd.lens = 50; cam.location = (0, -22, 2.2)
cam.rotation_euler = (Vector((0, 0, 4.0)) - cam.location).to_track_quat("-Z", "Y").to_euler()

try: sc.render.engine = "CYCLES"
except TypeError: pass
sc.cycles.samples = int(os.environ.get("SAMPLES", 96)); sc.cycles.use_denoising = True
sc.render.resolution_x, sc.render.resolution_y = 768, 1408
cd.sensor_fit = "VERTICAL"; cd.sensor_height = 34
sc.render.film_transparent = True
sc.view_settings.view_transform = "Standard"
sc.render.image_settings.file_format = "PNG"; sc.render.image_settings.color_mode = "RGBA"
sc.render.filepath = os.path.join(HERE, "out", "Tower.png")
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE, "Tower.blend"))
bpy.ops.render.render(write_still=True)
print("TOUR OK", sc.render.filepath)

# Fenêtre Blender ouverte : on montre la vue de la caméra
if not bpy.app.background:
    for win in bpy.context.window_manager.windows:
        for area in win.screen.areas:
            if area.type == "VIEW_3D":
                area.spaces[0].region_3d.view_perspective = "CAMERA"
                area.spaces[0].shading.type = "MATERIAL"
