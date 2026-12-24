"""Draws every original texture used by the arena (no third-party logos or art)."""
import sys,math,random,os
import numpy as np
from PIL import Image,ImageDraw,ImageFont,ImageFilter,ImageChops
OUT=sys.argv[1];os.makedirs(OUT,exist_ok=True);random.seed(7);rng=np.random.default_rng(7)
NAVY=(8,13,32);RED=(214,24,44);BLUE=(22,96,235);GOLD=(255,196,52);WHITE=(245,248,255)
def font(s,f='impact.ttf'):
    return ImageFont.truetype('C:/Windows/Fonts/'+f,s)
def fit(text,w,h,f='impact.ttf'):
    s=h
    while s>8:
        b=font(s,f).getbbox(text)
        if b[2]-b[0]<=w and b[3]-b[1]<=h:break
        s-=2
    return font(s,f)
def center(d,box,text,fill,f='impact.ttf',pad=0,**k):
    x0,y0,x1,y1=box;ft=fit(text,x1-x0-2*pad,y1-y0-2*pad,f)
    d.text(((x0+x1)/2,(y0+y1)/2),text,font=ft,fill=fill,anchor='mm',**k)
def star(cx,cy,R,r=None,n=5,rot=-90):
    r=r or R*.42
    return [(cx+(R if i%2==0 else r)*math.cos(math.radians(rot+i*180/n)),cy+(R if i%2==0 else r)*math.sin(math.radians(rot+i*180/n))) for i in range(2*n)]
def save(i,n):i.save(f'{OUT}/{n}.png',optimize=True)
def noise(w,h,a):return rng.normal(0,a,(h,w))
def blurnoise(w,h,cells):
    n=Image.fromarray((rng.random((cells,cells))*255).astype(np.uint8)).resize((w,h),Image.BICUBIC);return np.asarray(n)/255.
# ---- ring canvas
N=1024;y,x=np.mgrid[0:N,0:N]
base=216+6*np.sin(x*math.pi/2)*np.sin(y*math.pi/2)+noise(N,N,3)+14*(blurnoise(N,N,9)-.5)+8*(blurnoise(N,N,40)-.5)
im=Image.fromarray(np.clip(np.dstack([base,base+3,base+9]),0,255).astype(np.uint8));d=ImageDraw.Draw(im,'RGBA')
for k in(341,683):d.line([(k,0),(k,N)],fill=(120,130,150,90),width=3);d.line([(k+4,0),(k+4,N)],fill=(255,255,255,90),width=2)
d.rectangle([26,26,N-27,N-27],outline=(*BLUE,220),width=12);d.rectangle([48,48,N-49,N-49],outline=(*RED,220),width=6)
d.ellipse([212,212,812,812],outline=(*NAVY,235),width=20);d.ellipse([246,246,778,778],outline=(*RED,220),width=7)
d.polygon(star(512,512,250),fill=(*BLUE,205));d.polygon(star(512,512,196),fill=(236,240,248,240));d.polygon(star(512,512,150),fill=(*RED,215))
for a in range(0,360,45):
    cx,cy=512+283*math.cos(math.radians(a)),512+283*math.sin(math.radians(a));d.polygon(star(cx,cy,14),fill=(*NAVY,235))
center(d,(300,840,724,930),'CENA AR ARENA',(*NAVY,235));t=Image.new('RGBA',(424,90));center(ImageDraw.Draw(t),(0,0,424,90),'CENA AR ARENA',(*NAVY,235));im.paste(t.rotate(180),(300,94),t.rotate(180))
for _ in range(60):
    a,b=random.randint(80,940),random.randint(80,940);d.line([(a,b),(a+random.randint(-60,60),b+random.randint(-25,25))],fill=(90,95,110,28),width=random.randint(2,6))
save(im,'Canvas')
# ---- apron
im=Image.new('RGB',(2048,320),NAVY);d=ImageDraw.Draw(im,'RGBA')
for i in range(-2,26):
    c=(RED if i%2 else BLUE);o=i*90
    if i<7 or i>16:d.polygon([(o,320),(o+34,320),(o+150,0),(o+116,0)],fill=(*c,190))
d.polygon([(560,320),(660,0),(1488,0),(1388,320)],fill=(5,8,20,255));d.line([(560,320),(660,0)],fill=GOLD,width=8);d.line([(1388,320),(1488,0)],fill=GOLD,width=8)
center(d,(690,60,1360,260),'JOHN CENA AR',WHITE,stroke_width=3,stroke_fill=RED)
a=np.asarray(im).astype(float);xx=np.arange(2048);a*=(0.86+.14*np.sin(xx/2048*math.pi*36))[None,:,None];save(Image.fromarray(a.clip(0,255).astype(np.uint8)),'Apron')
# ---- LED text masks (white on black; the shader colours them)
def mask(w,h,fn,n):
    im=Image.new('L',(w,h),0);fn(ImageDraw.Draw(im));save(im.filter(ImageFilter.GaussianBlur(.7)),n)
def main(d):
    center(d,(50,70,1486,440),'JOHN CENA',255)
    d.polygon([(60,462),(1476,462),(1456,480),(80,480)],fill=255)
    for i in range(5):d.polygon(star(568+i*100,40,26),fill=255)
mask(1536,512,main,'LedMain')
def side(words):
    def f(d):
        for i,w in enumerate(words):center(d,(30,60+i*230,482,250+i*230),w,255)
        d.polygon(star(256,865,95),fill=255)
    return f
mask(512,1024,side(['NEVER','GIVE','UP']),'LedLeft');mask(512,1024,side(['THE','CHAMP','LIVE']),'LedRight')
def strip(d):
    X=20
    for w in('NEVER GIVE UP','THE CHAMP','JOHN CENA','CHAMPION'):
        f=font(84);d.text((X,64),w,font=f,fill=255,anchor='lm');X+=int(d.textlength(w,font=f))+30;d.polygon(star(X+22,64,30),fill=255);X+=76
    print('strip',X)
mask(2048,128,strip,'LedStrip')
# ---- signs atlas (2x3)
im=Image.new('RGB',(1024,768));d=ImageDraw.Draw(im)
S=[('JOHN CENA',WHITE,RED),('NEVER GIVE UP',BLUE,WHITE),('THE CHAMP',GOLD,NAVY),("LET'S GO CENA",RED,WHITE),('CHAMPION',NAVY,GOLD),('CENA!',WHITE,BLUE)]
for i,(t,b,f) in enumerate(S):
    X,Y=(i%2)*512,(i//2)*256;d.rectangle([X,Y,X+511,Y+255],fill=b);d.rectangle([X+10,Y+10,X+501,Y+245],outline=f,width=7)
    w=t.split(' ')
    if len(t)>10:center(d,(X+30,Y+24,X+482,Y+125),' '.join(w[:-1]) if len(w)<3 or w[0]=="LET'S" else w[0],f);center(d,(X+30,Y+132,X+482,Y+232),w[-1] if w[0]=="LET'S" else ' '.join(w[1:]),f)
    else:center(d,(X+34,Y+40,X+478,Y+216),t,f)
save(im,'Signs')
# ---- name plate
im=Image.new('RGB',(1024,256),(10,14,30));d=ImageDraw.Draw(im);d.rectangle([8,8,1015,247],outline=GOLD,width=10);d.rectangle([28,28,995,227],outline=(120,86,20),width=3)
center(d,(150,44,874,176),'JOHN CENA',GOLD);center(d,(300,184,724,218),'THE CHAMP  •  NEVER GIVE UP',WHITE,'arialbd.ttf')
for X in(90,934):d.polygon(star(X,128,44),fill=RED)
save(im,'NamePlate')
# ---- soft sprites
def rgba(a,n,rgb=(255,255,255)):
    h,w=a.shape;save(Image.fromarray(np.dstack([np.full((h,w),c) for c in rgb]+[a*255]).clip(0,255).astype(np.uint8)),n)
M=128;yy,xx=(np.mgrid[0:M,0:M]-63.5)/63.5;r=np.hypot(xx,yy);soft=np.clip(1-r,0,1);rgba(soft**1.6,'Glow')
fl=np.clip(1-r,0,1)**3+np.clip(1-abs(xx)*22,0,1)*np.clip(1-abs(yy),0,1)**2*.8+np.clip(1-abs(yy)*22,0,1)*np.clip(1-abs(xx),0,1)**2*.8;rgba(fl.clip(0,1)*np.clip((1-np.maximum(abs(xx),abs(yy)))*8,0,1),'Flash')
M=256;yy,xx=(np.mgrid[0:M,0:M]-127.5)/127.5;r=np.hypot(xx,yy);f=.55*blurnoise(M,M,6)+.3*blurnoise(M,M,13)+.15*blurnoise(M,M,28);rgba((np.clip(1-r,0,1)**1.1*np.clip(f*1.9-.35,0,1)).clip(0,1),'Smoke')
q=np.maximum(abs(xx),abs(yy));rgba((np.clip((1-q)/.42,0,1)**1.7*.8),'ContactShadow',(0,0,0))
# ---- metal / floor
b=92+noise(512,512,5)+26*(blurnoise(512,512,5)-.5)+np.repeat(rng.normal(0,7,(512,1)),512,1);save(Image.fromarray(np.clip(np.dstack([b,b+2,b+6]),0,255).astype(np.uint8)),'BrushedMetal')
im=Image.new('RGB',(1024,1024),(17,19,27));a=np.asarray(im).astype(float)+noise(1024,1024,2)[...,None]+8*(blurnoise(1024,1024,14)[...,None]-.5);im=Image.fromarray(a.clip(0,255).astype(np.uint8));d=ImageDraw.Draw(im)
for k in range(0,1025,128):d.line([(k,0),(k,1024)],fill=(9,10,15),width=3);d.line([(0,k),(1024,k)],fill=(9,10,15),width=3)
save(im,'ArenaFloor')
# ---- UI
def panel(n,fill,edge,w=96,h=96,cut=20,accent=None):
    s=4;im=Image.new('RGBA',(w*s,h*s));d=ImageDraw.Draw(im);c=cut*s;W,H=w*s-1,h*s-1;p=[(c,0),(W,0),(W,H-c),(W-c,H),(0,H),(0,c)]
    d.polygon(p,fill=fill);d.line(p+[p[0],p[1]],fill=edge,width=3*s,joint='curve')
    if accent:d.rectangle([0,H-5*s,W-c,H],fill=accent)
    save(im.resize((w,h),Image.LANCZOS),n)
panel('UI_Panel',(7,11,26,232),(40,92,190,255));panel('UI_Button',(14,22,50,240),(52,110,225,255));panel('UI_Card',(6,9,22,248),(*GOLD,255));panel('UI_Status',(7,11,26,225),(*WHITE,255),cut=16)
def icon(n,fn):
    im=Image.new('RGBA',(256,256));fn(ImageDraw.Draw(im));save(im.resize((128,128),Image.LANCZOS),'Icon_'+n)
W_=(255,255,255,255)
def rep(d):d.arc([44,44,212,212],-40,250,fill=W_,width=24);d.polygon([(168,30),(232,92),(150,112)],fill=W_)
def bell(d):d.pieslice([58,40,198,200],180,360,fill=W_);d.rectangle([58,118,198,172],fill=W_);d.rounded_rectangle([36,170,220,194],10,fill=W_);d.ellipse([108,200,148,236],fill=W_);d.ellipse([114,20,142,52],fill=W_)
def cheer(d):
    for cx,cy,s in((74,104,.8),(182,104,.8),(128,84,1)):
        d.ellipse([cx-26*s,cy-26*s,cx+26*s,cy+26*s],fill=W_);d.rounded_rectangle([cx-34*s,cy+34*s,cx+34*s,cy+130*s],16,fill=W_)
        d.line([(cx-30*s,cy+44*s),(cx-52*s,cy-46*s)],fill=W_,width=int(17*s));d.line([(cx+30*s,cy+44*s),(cx+52*s,cy-46*s)],fill=W_,width=int(17*s))
def light(d):
    d.polygon([(70,40),(150,24),(166,92),(86,108)],fill=W_);d.polygon([(92,126),(168,110),(236,232),(60,232)],fill=(255,255,255,150))
def snd(d):
    d.polygon([(30,98),(74,98),(130,48),(130,208),(74,158),(30,158)],fill=W_);d.arc([110,82,190,174],-55,55,fill=W_,width=17);d.arc([96,48,230,208],-55,55,fill=W_,width=17)
def mute(d):
    d.polygon([(30,98),(74,98),(130,48),(130,208),(74,158),(30,158)],fill=W_);d.line([(160,94),(228,162)],fill=W_,width=20);d.line([(228,94),(160,162)],fill=W_,width=20)
def plus(d):d.rounded_rectangle([112,44,144,212],8,fill=W_);d.rounded_rectangle([44,112,212,144],8,fill=W_)
def minus(d):d.rounded_rectangle([44,112,212,144],8,fill=W_)
def reset(d):
    d.ellipse([104,104,152,152],fill=W_);d.ellipse([60,60,196,196],outline=W_,width=16)
    for a,b in(((128,18),(128,66)),((128,190),(128,238)),((18,128),(66,128)),((190,128),(238,128))):d.line([a,b],fill=W_,width=18)
def info(d):d.ellipse([34,34,222,222],outline=W_,width=18);d.ellipse([113,72,143,102],fill=W_);d.rounded_rectangle([114,114,142,186],6,fill=W_)
for n,f in dict(Replay=rep,Bell=bell,Cheer=cheer,Lights=light,Sound=snd,Mute=mute,Plus=plus,Minus=minus,Reset=reset,Info=info).items():icon(n,f)
im=Image.new('RGBA',(512,384));d=ImageDraw.Draw(im)
for X,Y,sx,sy in((14,14,1,1),(498,14,-1,1),(14,370,1,-1),(498,370,-1,-1)):d.line([(X,Y+90*sy),(X,Y),(X+90*sx,Y)],fill=GOLD,width=12,joint='curve')
save(im,'UI_ScanFrame')
