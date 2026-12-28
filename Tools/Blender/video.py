# assemble des images en vidéo H.264 sans son : blender -b --python Tools/Blender/video.py -- dossier sortie.mp4 images_par_seconde qualité(MEDIUM, HIGH…)
import bpy,sys,os
d,out,fps,q=sys.argv[-4:]; S=bpy.context.scene; S.sequence_editor_create(); R=S.render
f=sorted(os.listdir(d)); st=S.sequence_editor.sequences.new_image('v',d+'/'+f[0],1,1)
for n in f[1:]: st.elements.append(n)
i=bpy.data.images.load(d+'/'+f[0]); R.resolution_x,R.resolution_y=[v//2*2 for v in i.size]; R.resolution_percentage=100; st.transform.scale_x=st.transform.scale_y=1
S.view_settings.view_transform='Standard'; S.frame_start,S.frame_end,R.fps=1,len(f),int(fps)
R.image_settings.file_format='FFMPEG'; g=R.ffmpeg; g.format='MPEG4'; g.codec='H264'; g.constant_rate_factor=q; g.gopsize=15; g.audio_codec='NONE'
R.filepath=os.path.abspath(out); R.use_file_extension=False; bpy.ops.render.render(animation=True)
