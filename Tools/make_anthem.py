"""Composes an original electronic-rock entrance track (F sharp minor, 140 BPM). No samples, no existing melody."""
import sys,wave,numpy as np
SR=44100;B=60/140;HIT=1.4;LEN=14.0;N=int(LEN*SR);R=np.random.default_rng(21);out=np.zeros(N)
hz=lambda m:440*2**((m-69)/12)
def band(x,lo,hi):
    F=np.fft.rfft(x);f=np.fft.rfftfreq(len(x),1/SR)+1e-6;return np.fft.irfft(F/(1+(lo/f)**6)/(1+(f/hi)**6),len(x))
def add(t,x,g=1.):
    i=int(t*SR)
    if i<N:x=x[:N-i];out[i:i+len(x)]+=x*g
def saw(m,d,voices=5,det=.007,cut=16):
    t=np.arange(int(d*SR))/SR;x=np.zeros(len(t))
    for v in np.linspace(-1,1,voices):
        f=hz(m)*(1+det*v);p=R.uniform(0,6.28)
        for h in range(1,cut):
            if f*h<9000:x+=np.sin(2*np.pi*f*h*t+p*h)/h
    return x/voices*np.minimum(1,t/.008)*np.minimum(1,(d-t)/.05).clip(0)
def kick():t=np.arange(int(.38*SR))/SR;return np.sin(2*np.pi*(44*t+9*(1-np.exp(-t*30))))*np.exp(-t*8)+R.normal(0,.35,len(t))*np.exp(-t*180)
def snare():t=np.arange(int(.32*SR))/SR;return band(R.normal(0,1,len(t)),900,7500)*np.exp(-t*15)*1.7+np.sin(2*np.pi*190*t)*np.exp(-t*24)*.7
def tom(f):t=np.arange(int(.4*SR))/SR;return np.sin(2*np.pi*(f*t+3*(1-np.exp(-t*20))))*np.exp(-t*8)
def crash():t=np.arange(int(2.4*SR))/SR;return band(R.normal(0,1,len(t)),3500,14000)*np.exp(-t*2.1)*1.5
def hat():t=np.arange(int(.06*SR))/SR;return band(R.normal(0,1,len(t)),7000,15000)*np.exp(-t*70)
# riser: noise, climbing tone and accelerating toms
t=np.arange(int(HIT*SR))/SR;add(0,band(R.normal(0,1,len(t)),700,9000)*(t/HIT)**3,1.0);add(0,np.sin(2*np.pi*np.cumsum(110*2**(2*t/HIT))/SR)*(t/HIT)**2,.35)
for q,f in((.55,85),(.8,95),(1.0,105),(1.12,120),(1.22,135),(1.31,155)):add(q,tom(f),.7)
bars=6;roots=[42,38,45,40,42,40]                                   # F#  D  A  E  F#  E
lead=[[(0,66),(1.5,73),(2,71),(3,69),(3.5,68)],[(0,66),(1,69),(2.5,74),(3,73)],[(0,76),(1.5,73),(2.5,71),(3.5,69)],[(0,68),(1,71),(2,75),(3,76)],[(0,78),(1.5,76),(2,73),(3,71),(3.5,69)],[(0,68),(1,71),(2,75),(3,78)]]
K,Sn,H=kick(),snare(),hat()
for b in range(bars):
    T=HIT+b*4*B;r=roots[b]
    if b%2==0:add(T,crash(),.42)
    for q in(0,.75,2,2.5):add(T+q*B,K,1.25)
    for q in(1,3):add(T+q*B,Sn,.85)
    if b in(3,5):[add(T+(3+k*.25)*B,Sn,.35+.13*k) for k in range(4)]
    for k in range(8):add(T+k*.5*B,H,.16 if k%2 else .24)
    for q in(0,.5,.75,1.5,2,2.5,3,3.5):                             # driving power-chord riff
        g=np.tanh(2.6*(saw(r,.42*B,3)+.8*saw(r+7,.42*B,3)+.5*saw(r+12,.42*B,3)));add(T+q*B,g,.30)
    for n in(r+12,r+19,r+24,r+(28 if r in(38,45,40) else 27)):add(T,saw(n,4*B,5,.01,9),.075)
    notes=lead[b]+[(4,0)]
    for (q,m),(q2,_) in zip(notes,notes[1:]):
        d=(q2-q)*B*.95;x=saw(m,d,7,.006,20)+.5*saw(m+12,d,3,.004,9);add(T+q*B,x,.30);add(T+q*B+.75*B,x,.07)
E0=HIT+bars*4*B
for n in(30,42,49,54,57,61):add(E0,saw(n,1.9,5,.008,14)*np.exp(-np.arange(int(1.9*SR))/SR*1.3),.22)
add(E0,K,1.4);add(E0,crash(),.6)
ir=R.normal(0,1,int(.9*SR))*np.exp(-np.arange(int(.9*SR))/SR*6);n=N+len(ir);wet=np.fft.irfft(np.fft.rfft(out,n)*np.fft.rfft(ir,n),n)[:N];out=out+wet/np.abs(wet).max()*np.abs(out).max()*.16
tt=np.arange(N)/SR;out=np.tanh(out*.95/np.percentile(np.abs(out),99.5))*np.clip((LEN-tt)/.6,0,1);out*=.92/np.abs(out).max()
w=wave.open(sys.argv[1],'wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((out*32767).astype('<i2').tobytes());w.close()
print('anthem',LEN,'s, ends musically at',round(E0,2),'rms',round(float(np.sqrt((out**2).mean())),3))
for k in range(0,14,2):print(k,round(float(np.sqrt((out[k*SR:(k+2)*SR]**2).mean())),2),end=' | ')
