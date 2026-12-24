"""Synthesises every sound effect from maths - no samples, no existing music."""
import sys,os,wave,numpy as np
OUT=sys.argv[1];os.makedirs(OUT,exist_ok=True);SR=44100;R=np.random.default_rng(11)
def T(s):return np.arange(int(SR*s))/SR
def band(x,lo,hi,soft=.35):
    F=np.fft.rfft(x);f=np.fft.rfftfreq(len(x),1/SR)+1e-6
    return np.fft.irfft(F/(1+(lo/f)**(2/soft))/(1+(f/hi)**(2/soft)),len(x))
def save(n,x,peak=.85,fade=.01):
    x=x-x.mean();k=int(fade*SR)
    if k:x[:k]*=np.linspace(0,1,k);x[-k:]*=np.linspace(1,0,k)
    x=x/np.abs(x).max()*peak
    w=wave.open(f'{OUT}/{n}.wav','wb');w.setnchannels(1);w.setsampwidth(2);w.setframerate(SR);w.writeframes((x*32767).astype('<i2').tobytes());w.close();print(n,round(len(x)/SR,2))
def slow(n,rate):
    k=max(4,int(n/SR*rate));return np.interp(np.linspace(0,k-1,n),np.arange(k),R.random(k))
def voices(sec,count,lo,hi,length,excite=0):
    n=int(sec*SR);out=np.zeros(n)
    for _ in range(count):
        L=int(SR*R.uniform(*length));s=R.integers(0,n);t=np.arange(L)/SR;f0=R.uniform(lo,hi)
        f=f0*(1+excite*np.sin(np.pi*t/t[-1])*.35+.012*np.sin(2*np.pi*R.uniform(4,7)*t+R.uniform(0,6)));ph=2*np.pi*np.cumsum(f)/SR
        F1,F2=R.choice([700,560,800,450]),R.choice([1150,950,1500,1250]);v=np.zeros(L)
        for h in range(1,14):
            fh=f0*h;v+=np.sin(ph*h+R.uniform(0,6))*(np.exp(-((fh-F1)/220)**2)+.6*np.exp(-((fh-F2)/300)**2)+.15*np.exp(-((fh-2600)/500)**2)+.04/h)
        v*=np.clip(np.sin(np.pi*t/t[-1]),0,1)**.6*R.uniform(.3,1);idx=(s+np.arange(L))%n;np.add.at(out,idx,v)   # wraps round => seamless loop
    return out
def room(x,sec=1.1,mix=.45):
    ir=R.normal(0,1,int(sec*SR))*np.exp(-T(sec)*5);n=len(x)+len(ir);w=np.fft.irfft(np.fft.rfft(x,n)*np.fft.rfft(ir,n),n)[:len(x)];return x*(1-mix)+mix*w/np.abs(w).max()*np.abs(x).max()
def claps(sec,rate,env=None):
    n=int(sec*SR);o=np.zeros(n)
    for _ in range(int(sec*rate)):
        L=int(SR*.018);s=R.integers(0,n);c=R.normal(0,1,L)*np.exp(-np.arange(L)/SR*R.uniform(180,420));np.add.at(o,(s+np.arange(L))%n,c*R.uniform(.2,1))
    return band(o,700,4200)
j=sys.argv[2]
if j=='crowd':
    n=int(12*SR);noise=band(R.normal(0,1,n),180,1500);noise/=noise.std();v=voices(12,420,110,330,(.5,1.8));v/=v.std();m=.75+.5*slow(n,.8);m[-SR:]=m[-SR:]*np.linspace(1,0,SR)+m[0]*np.linspace(0,1,SR)
    save('CrowdAmbience',(noise*.55+v*.6)*m,.7,0)
if j=='cheer':
    s=5.5;n=int(s*SR);t=T(s);v=voices(s,520,170,460,(.8,2.4),1);v/=v.std();w=band(R.normal(0,1,n),500,3800);w/=w.std();c=claps(s,260);c/=c.std();wh=np.zeros(n)
    for _ in range(7):
        L=int(SR*R.uniform(.35,.8));q=np.arange(L)/SR;f=R.uniform(1900,2700)*(1+.22*np.sin(np.pi*q/q[-1]));a=R.integers(int(.5*SR),n-L-SR);wh[a:a+L]+=np.sin(2*np.pi*np.cumsum(f)/SR)*np.sin(np.pi*q/q[-1])*R.uniform(.3,.7)
    env=np.clip(t/.9,0,1)**1.3*np.clip((s-t)/2.6,0,1)**1.2;save('CrowdCheer',room((v*.75+w*.4+c*.25+wh*.8)*env))
if j=='rest':
    save('Applause',room(claps(4,420)*np.clip(T(4)/.4,0,1)*np.clip((4-T(4))/1.8,0,1),.6,.3))
    b=np.zeros(int(3.6*SR))
    for k,s in enumerate((0,.42,.84)):
        t=T(3.6-s);x=sum(a*np.sin(2*np.pi*f*t+i)*np.exp(-t*dc) for i,(f,a,dc) in enumerate([(622,.5,1.6),(1250,1,1.9),(1262,.5,2.1),(1874,.6,3),(2611,.55,4),(3420,.35,6),(4490,.25,9)]));x[:600]+=R.normal(0,1.2,600)*np.exp(-np.arange(600)/90);b[int(s*SR):int(s*SR)+len(x)]+=x
    save('RingBell',room(b,.8,.15),.8)
    t=T(1.6);n=len(t);x=np.zeros(n);nz=R.normal(0,1,n)
    for i in range(14):
        c=300*1.28**i;x+=band(nz,c*.8,c*1.25,.2)*np.exp(-((t-.12-i*.075)/.12)**2)
    save('EntranceWhoosh',x*np.sin(np.pi*t/1.6))
    t=T(3);boom=np.sin(2*np.pi*np.cumsum(38+90*np.exp(-t*9))/SR)*np.exp(-t*3.2);cr=np.zeros(len(t))
    for _ in range(420):
        L=int(R.uniform(60,500));s=int(SR*np.clip(R.exponential(.7)+.12,0,2.8));cr[s:s+L]+=R.normal(0,1,L)*np.exp(-np.arange(L)/(L/4))*R.uniform(.1,.7)*np.exp(-s/SR*.8)
    save('SparksFirework',room(boom*1.6+band(cr,1200,9000)*1.1+band(R.normal(0,1,len(t)),60,900)*np.exp(-t*6)*2.5,.9,.25))
    t=T(.09);save('UIClick',(np.sin(2*np.pi*1500*t)*np.exp(-t*90)+.5*np.sin(2*np.pi*2600*t)*np.exp(-t*140)),.5,.001)
    # original entrance sting: riser, then one low cinematic chord with drum hits (no melody)
    s=5;t=T(s);x=np.zeros(len(t));ri=band(R.normal(0,1,len(t)),900,7000)*np.clip(t/1.4,0,1)**3*(t<1.4);x+=ri*1.2
    for f in(55,82.4,110,164.8,220,246.9):
        e=np.clip((t-1.4)/.03,0,1)*np.exp(-np.clip(t-1.4,0,9)*.75)
        for dt in(-.6,0,.7):x+=sum(np.sin(2*np.pi*(f+dt*f/220)*h*t)/h**1.25 for h in range(1,9))*e*.16
    for q in(1.4,1.9,2.15,2.9,3.4,3.65):
        u=np.clip(t-q,0,9);x+=(t>=q)*(np.sin(2*np.pi*(45*u+7*(1-np.exp(-u*22))))*np.exp(-u*7)*1.5+R.normal(0,1,len(t))*np.exp(-u*32)*.3)
    save('EntranceSting',room(np.tanh(x*.9)*np.clip((s-t)/1.5,0,1),1.2,.25))
