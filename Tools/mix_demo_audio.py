"""Mixes the demo soundtrack from the project's own sounds, using the recorded caption times."""
import sys,wave,numpy as np
folder,audio=sys.argv[1:3];SR=48000;LEN=77
tl=[l.rstrip('\n').split('\t') for l in open(folder+'/timeline.txt',encoding='utf-8')];T={c:float(t) for t,c in tl}
def at(s):return next(v for k,v in T.items() if k.startswith(s))
def clip(n):
    w=wave.open(f'{audio}/{n}.wav');x=np.frombuffer(w.readframes(w.getnframes()),'<i2')/32768.
    return np.interp(np.arange(int(len(x)*SR/44100))*44100/SR,np.arange(len(x)),x)
C={n:clip(n) for n in('CrowdAmbience','CrowdCheer','Applause','RingBell','EntranceWhoosh','SparksFirework','UIClick','EntranceAnthem')}
out=np.zeros(LEN*SR);ts=np.arange(len(out))/SR
def play(n,t,g):
    i=int(t*SR);x=C[n][:max(0,len(out)-i)];out[i:i+len(x)]+=x*g
F=at('Card found: the');again=at('Card found again')+.8;lost=at('Card lost')+.8
act=at('NILE FALCON');tap=.72;champ,wave,fire,bell=[at('TAP the '+k)+tap for k in('champion','audience','stage','ring')];cheer,lights,size=at('CHEER'),at('LIGHTS'),at('SIZE')
want=np.zeros(len(out))
for a,l in((F,.25),(F+1,.6),(F+5,.9),(F+8,.3)):want[ts>=a]=l
want[ts>=lost]=0;want[ts>=again]=.3
lev=np.zeros(len(out));v=0;st=480
for i in range(0,len(out),st):
    w=want[i];r=(2 if lost<=ts[i]<again else .7)*st/SR;v=min(w,v+r) if v<w else max(w,v-r);lev[i:i+st]=v
lev=np.convolve(lev,np.ones(960)/960,'same');loop=np.resize(C['CrowdAmbience'],len(out));out+=loop*lev*.8
for n,t,g in(('EntranceWhoosh',F+1,.45),('EntranceAnthem',F+1.6,.85),('SparksFirework',F+3,.51),('CrowdCheer',F+5,.64),('RingBell',F+7,.72),('Applause',F+7,.38),
    ('CrowdCheer',act,.6),('CrowdCheer',at('ACTION: victory'),.6),('CrowdCheer',at('TAP him')+tap,.6),('CrowdCheer',champ,.64),('CrowdCheer',wave,.64),('SparksFirework',fire,.6),('RingBell',bell,.72),('CrowdCheer',cheer,.64)):play(n,t,g)
for t in(act,at("ACTION: he"),at("ACTION: victory"),cheer,lights,lights+2.5,size,size+1,wave-1.6):play('UIClick',t,.6)
out*=np.clip((75-ts)/1.5,0,1);out=np.tanh(out*1.1);out*=.89/np.abs(out).max()
np.repeat(out[:,None],2,1).astype('<f4').tofile(folder+'/mix.f32');print('mix ok, seconds',LEN,'found',F,'again',again)
