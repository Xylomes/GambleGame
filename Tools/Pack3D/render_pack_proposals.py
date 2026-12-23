# Rendu 3D des propositions, sans rien enregistrer :
#   blender -b Boosters_Collections.blend -P render_pack_proposals.py -- <dossier de sortie> [style ...]
import bpy, os, sys
HERE = os.path.dirname(os.path.abspath(__file__)); args = sys.argv[sys.argv.index("--") + 1:]
sc = bpy.data.scenes["Boosters"]
for style in args[1:] or ("or", "plein", "metal"):
    n = 0
    for mat in bpy.data.materials:
        if not (mat.name.startswith("Pack_") and mat.name.endswith("_Front")): continue
        key = mat.name.split("_")[1]
        for node in mat.node_tree.nodes:
            if node.type == "TEX_IMAGE":
                kind = "Glow" if "Glow" in node.image.filepath else "Front"
                cs = node.image.colorspace_settings.name
                node.image = bpy.data.images.load(os.path.join(HERE, "out", "Propositions", f"{style}_{key}_{kind}.png")); node.image.colorspace_settings.name = cs; n += 1
    assert n == 16, n
    sc.render.filepath = os.path.join(args[0], f"prop_{style}.png"); bpy.ops.render.render(write_still=True, scene=sc.name)
