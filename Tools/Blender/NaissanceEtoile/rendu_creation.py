# 40 images de l'effondrement à l'éclair, pour la création de carte. Depuis la racine du projet :
#   blender -b Tools/Blender/NaissanceEtoile/naissance.blend --python Tools/Blender/NaissanceEtoile/rendu_creation.py -- dossier
import bpy,sys,time
S=bpy.context.scene; R=S.render; t=time.time()
p=bpy.context.preferences.addons['cycles'].preferences; p.compute_device_type='OPTIX'; p.get_devices()
for d in p.devices: d.use=d.type=='OPTIX'
S.cycles.samples=16; S.cycles.volume_step_rate=1.8; R.resolution_percentage=50
for i,f in enumerate(range(28,108,2)):
    S.frame_set(f); R.filepath=f'{sys.argv[-1]}/{i:02d}.png'; bpy.ops.render.render(write_still=True)
print('FINI',i+1,round(time.time()-t),flush=True)
