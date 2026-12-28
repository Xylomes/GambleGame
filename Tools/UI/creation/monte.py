# assemble les images filmées et les sons en vidéo : blender -b --python monte.py -- animation rareté dossier_images Assets/Audio/Sfx sortie.mp4
import bpy,sys,os
mode,rar,d,snd,out=sys.argv[-5:]; rar=int(rar); S=bpy.context.scene; S.sequence_editor_create(); q=S.sequence_editor.sequences; R=S.render
f=sorted(os.listdir(d)); st=q.new_image('v',d+'/'+f[0],1,1)
for n in f[1:]: st.elements.append(n)
R.resolution_x,R.resolution_y,R.resolution_percentage,R.fps=1080,1920,100,30; S.view_settings.view_transform='Standard'; S.frame_start,S.frame_end=1,len(f)
SONS={'6':[('dust',0,.7,0),('riser',1.2,.25+.07*rar,3.3),('whoosh',.15,.45,0),('dust',1.53,.4,0),('zap',2.99,.35,0),(f'reveal{rar}',3.5,.8,0)],
 '7':[('dust',0,.7,0),('riser',.8,.25+.07*rar,3.0),('whoosh',.1,.35,0),('dust',1.3,.45,0)]+[('step',.85+i*.23,.16,0) for i in range(9)]+[(f'reveal{rar}',3.0,.8,0)]}      # les mêmes que play() dans la page
for i,(n,t,v,fin) in enumerate(SONS[mode]):
    s=q.new_sound(n,f'{snd}/Cristal_{n}.wav',2+i,1+round(t*30)); s.volume=v
    if fin: s.frame_final_end=min(s.frame_final_end,1+round(fin*30))
R.image_settings.file_format='FFMPEG'; g=R.ffmpeg; g.format='MPEG4'; g.codec='H264'; g.constant_rate_factor='HIGH'; g.audio_codec='AAC'; g.audio_bitrate=160
R.filepath=out; R.use_file_extension=False; bpy.ops.render.render(animation=True)
