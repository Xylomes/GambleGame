# Maquettes : 3 façons de changer d'album sur l'accueil (images de Temp/Screenshots/album, prises dans Unity)
from PIL import Image, ImageDraw, ImageFont, ImageFilter
D='Temp/Screenshots/album/'; W,H=1080,2160
GOLD=(229,184,92); IV=(240,235,225); INK=(35,28,15)
NAMES=['Tous les albums','Système solaire','Constellations','Étoiles célèbres','Ciel profond','Caldwell','NGC','Exploration','Astronautes']
TOT=[664,78,88,50,110,109,105,78,46]; OWN=[37,9,6,2,5,4,3,4,4]
def font(s,k='Bold'): return ImageFont.truetype(f'Assets/Art/UI/ChakraPetch-{k}.ttf',s)
def fond(i): return Image.open(D+f'fond_{i}.png').convert('RGBA')
def raw(i):
    p=Image.open(D+f'body_{i}.png').convert('RGBA'); p.alpha_composite(Image.open(D+f'top_{i}.png').convert('RGBA')); return p
def put(im,p,cx,cy): im.alpha_composite(p,(int(cx-p.width/2),int(cy-p.height/2)))
def pack(im,i,cx,cy,k,dark=0.):
    p=raw(i); p=p.resize((int(560*k),int(780*k)),Image.LANCZOS); a=p.getchannel('A')
    sh=Image.new('RGBA',(p.width+80,p.height+80)); sh.paste((0,0,0,150),(40,40),a); put(im,sh.filter(ImageFilter.GaussianBlur(16)),cx+8,cy+18)
    if dark: q=Image.blend(p,Image.new('RGBA',p.size,(5,5,10,255)),dark); q.putalpha(a); p=q
    put(im,p,cx,cy)
def ell(im,box,fill=None,outline=None,width=0):
    x0,y0,x1,y1=box; s=3; w,h=int(x1-x0),int(y1-y0); l=Image.new('RGBA',(w*s,h*s)); ImageDraw.Draw(l).ellipse((0,0,w*s-1,h*s-1),fill=fill,outline=outline,width=width*s); im.alpha_composite(l.resize((w,h),Image.LANCZOS),(int(x0),int(y0)))
def rr(im,box,r,fill,outline=None,width=0):
    l=Image.new('RGBA',im.size); ImageDraw.Draw(l).rounded_rectangle(box,r,fill=fill,outline=outline,width=width); im.alpha_composite(l)
def txt(im,xy,t,f,c=IV,a='mm'):
    l=Image.new('RGBA',im.size); ImageDraw.Draw(l).text((xy[0]+2,xy[1]+3),t,font=f,fill=(0,0,0,200),anchor=a); im.alpha_composite(l.filter(ImageFilter.GaussianBlur(3))); ImageDraw.Draw(im).text(xy,t,font=f,fill=c,anchor=a)
def badge(im,cx,cy): ell(im,(cx-68,cy-68,cx+68,cy+68),fill=GOLD+(255,)); ImageDraw.Draw(im).text((cx,cy),'x5',font=font(52),fill=INK,anchor='mm')
def disc(i,d):
    p=raw(i).crop((108,212,452,556) if i else (148,277,408,537)).resize((d*3,d*3),Image.LANCZOS)
    m=Image.new('L',(d*3,d*3)); ImageDraw.Draw(m).ellipse((0,0,d*3-1,d*3-1),fill=255); p.putalpha(m); return p.resize((d,d),Image.LANCZOS)
def head(im,i,y=285): txt(im,(540,y),NAMES[i],font(98)); txt(im,(540,y+88),f'{OWN[i]} cartes sur {TOT[i]}',font(44,'Regular'))
def chevron(im,x,y,c,up=False):
    k=-1 if up else 1; ImageDraw.Draw(im).line([(x-20,y-10*k),(x,y+11*k),(x+20,y-10*k)],fill=c,width=9,joint='curve')

def p1(cur=8):                       # une rangée de médaillons, tous visibles
    im=fond(cur); head(im,cur,270); pack(im,cur,540,790,1.03); badge(im,770,480)
    rr(im,(22,1300,1058,1470),85,(8,8,12,190))
    xs=[104+i*109 for i in range(9)]
    for i,x in enumerate(xs):
        d=118 if i==cur else 92
        if i==cur: ell(im,(x-d/2-8,1385-d/2-8,x+d/2+8,1385+d/2+8),fill=GOLD+(255,))
        q=disc(i,d); 
        if i!=cur: q=Image.blend(q,Image.new('RGBA',q.size,(8,8,12,255)),.28); q.putalpha(disc(i,d).getchannel('A'))
        put(im,q,x,1385)
    return im
def p2(cur=8):                       # carrousel : les boosters voisins en entier, plus petits
    im=fond(cur); head(im,cur,270); l,r=(cur-1)%9,(cur+1)%9
    pack(im,l,170,905,.60,.42); pack(im,r,910,905,.60,.42); pack(im,cur,540,870,1.12); badge(im,790,535)
    rr(im,(310,1385,770,1455),35,(8,8,12,170))
    for i in range(9):
        x=540+(i-4)*46; s=13 if i==cur else 8; ell(im,(x-s,1420-s,x+s,1420+s),fill=(GOLD if i==cur else IV)+(255 if i==cur else 130,))
    return im
def p3(cur=8):                       # le titre est un bouton
    im=fond(cur); f=font(76); w=f.getlength(NAMES[cur])+190
    rr(im,(540-w/2,215,540+w/2,345),65,(8,8,12,205),GOLD+(255,),4); txt(im,(505,280),NAMES[cur],f); chevron(im,540+w/2-68,281,GOLD)
    txt(im,(540,395),f'{OWN[cur]} cartes sur {TOT[cur]}',font(44,'Regular')); pack(im,cur,540,930,1.24); badge(im,815,560); return im
def p3b(cur=8):
    im=p3(cur); im.alpha_composite(Image.new('RGBA',im.size,(0,0,0,175)))
    rr(im,(30,190,1050,1900),50,(16,16,22,252),GOLD+(120,),3); txt(im,(540,270),'Choisis ton album',font(62))
    for i in range(9):
        x=200+(i%3)*340; y=560+(i//3)*515
        rr(im,(x-155,y-215,x+155,y+270),30,(40,33,18,255) if i==cur else (28,28,36,255),GOLD+(255,) if i==cur else None,5 if i==cur else 0)
        pack(im,i,x,y-25,.44); f=font(32); ImageDraw.Draw(im).text((x,y+170),NAMES[i],font=f,fill=IV,anchor='mm')
        ImageDraw.Draw(im).text((x,y+212),f'{OWN[i]} / {TOT[i]}',font=font(28,'Regular'),fill=(170,170,180),anchor='mm')
        ImageDraw.Draw(im).rounded_rectangle((x-115,y+238,x+115,y+246),4,fill=(70,70,80)); ImageDraw.Draw(im).rounded_rectangle((x-115,y+238,x-115+max(8,230*OWN[i]/TOT[i]),y+246),4,fill=GOLD)
    return im
S={'1_medaillons':p1(),'2_carrousel':p2(),'3_menu_ferme':p3(),'3_menu_ouvert':p3b()}
B=Image.new('RGB',(4*1080+5*60,H+230),(24,24,30)); d=ImageDraw.Draw(B)
for i,(n,t) in enumerate(zip(S,['1. Médaillons','2. Carrousel','3. Menu (fermé)','3. Menu (ouvert)'])):
    S[n].convert('RGB').save(D+n+'.png'); x=60+i*1140; B.paste(S[n].convert('RGB'),(x,170)); d.text((x+540,88),t,font=font(88),fill=GOLD,anchor='mm')
B.resize((B.width//2,B.height//2),Image.LANCZOS).save(D+'les_3_propositions.png')
