import numpy as np, wave, sys, os
SR=44100
out=sys.argv[1]; os.makedirs(out,exist_ok=True)
rng=np.random.default_rng(7)
def t(d): return np.arange(int(SR*d))/SR
def env(n,a=0.005,r=None,decay=None):
    x=np.arange(n)/SR; e=np.ones(n)
    na=max(1,int(a*SR)); e[:na]=np.linspace(0,1,na)
    if decay: e*=np.exp(-x/decay)
    if r: nr=int(r*SR); e[-nr:]*=np.linspace(1,0,nr)
    return e
def tone(f,d,decay=0.3,harm=(1,0.3,0.1),a=0.004):
    x=t(d); s=sum(h*np.sin(2*np.pi*f*(i+1)*x) for i,h in enumerate(harm))
    return s*env(len(x),a=a,r=0.02,decay=decay)
def bell(f,d=0.9,decay=0.5):
    x=t(d); s=np.sin(2*np.pi*f*x)+0.4*np.sin(2*np.pi*f*2.76*x)*np.exp(-x/0.15)+0.2*np.sin(2*np.pi*f*5.4*x)*np.exp(-x/0.08)
    return s*env(len(x),a=0.002,r=0.03,decay=decay)
def drop(f0,f1,d,decay=0.08):
    x=t(d); f=f0*(f1/f0)**(x/d); ph=2*np.cumsum(np.pi*f)/SR
    return np.sin(ph)*env(len(x),a=0.002,r=0.01,decay=decay)
def noise(d): return rng.standard_normal(int(SR*d))
def lp(x,k): # simple one-pole lowpass, k in (0,1)
    y=np.empty_like(x); acc=0.0
    for i,v in enumerate(x): acc+=k*(v-acc); y[i]=acc
    return y
def seq(notes,gap):
    L=int(SR*(gap*len(notes)+1.2)); o=np.zeros(L)
    for i,(f,fn) in enumerate(notes):
        s=fn(f); st=int(SR*gap*i); o[st:st+len(s)]+=s[:L-st]
    return o
def mix(*parts):
    L=max(len(p) for p in parts); o=np.zeros(L)
    for p in parts: o[:len(p)]+=p
    return o
def save(name,x,vol=0.6,loop=False):
    x=x/ (np.max(np.abs(x))+1e-9)*vol
    if loop:
        n=int(0.25*SR); fade=np.linspace(0,1,n); x[:n]=x[:n]*fade+x[-n:]*(1-fade); x=x[:-n]
    else:
        nz=np.where(np.abs(x)>1e-3)[0]; x=x[:nz[-1]+int(0.05*SR)] if len(nz) else x
    d=(np.clip(x,-1,1)*32767).astype('<i2')
    with wave.open(os.path.join(out,name+'.wav'),'wb') as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes(d.tobytes())
C5=523.25;E5=659.25;G5=783.99;A5=880.0;C6=1046.5;D5=587.33;F5=698.46;B5=987.77;E6=1318.5;G6=1567.98
# UI
save('ui_click', mix(drop(1800,900,0.06,decay=0.015), 0.3*lp(noise(0.02),0.5)*env(int(SR*0.02),decay=0.004)), vol=0.45)
save('ui_back', drop(900,500,0.08,decay=0.02), vol=0.4)
# Eau
save('water_tap', mix(drop(1400,500,0.12,decay=0.03), 0.5*drop(900,350,0.15,decay=0.04)), vol=0.5)
x=t(1.2); wv=lp(noise(1.2),0.06)*np.sin(np.pi*np.clip(x/1.2,0,1))**1.5
save('water_wave', mix(wv, 0.6*drop(300,120,0.6,decay=0.25)), vol=0.6)
cur=lp(noise(3.0),0.04)*(0.7+0.3*np.sin(2*np.pi*0.7*t(3.0)))
save('water_current', cur, vol=0.35, loop=True)
spl=lp(noise(0.5),0.25)*env(int(SR*0.5),a=0.001,decay=0.09)
save('splash', mix(spl, 0.5*drop(700,200,0.2,decay=0.05)), vol=0.6)
wf=lp(noise(4.0),0.15)+0.5*lp(noise(4.0),0.03)
save('waterfall_loop', wf, vol=0.35, loop=True)
# Nature
x=t(0.35); croak=np.sign(np.sin(2*np.pi*110*x))*0.6+np.sin(2*np.pi*220*x); croak=lp(croak,0.2)*(np.sin(2*np.pi*18*x)>0)*env(len(x),a=0.01,r=0.05)
save('frog_croak', croak, vol=0.45)
x=t(0.6); call=np.sin(2*np.cumsum(np.pi*(700-300*x/0.6))/SR)*env(len(x),a=0.02,r=0.1,decay=0.4)
save('heron_call', lp(np.sign(call)*0.4+call,0.3), vol=0.4)
save('leaves_rustle', lp(noise(1.0),0.35)*(0.4+0.6*np.abs(np.sin(2*np.pi*3*t(1.0))))*env(int(SR*1.0),a=0.1,r=0.3), vol=0.3)
# Découverte / récompense
save('discovery', seq([(C6,bell),(E6,bell),(G6,bell)],0.09), vol=0.5)
save('reward', mix(seq([(G5,bell),(C6,bell)],0.08), 0.4*lp(noise(0.6),0.6)*env(int(SR*0.6),a=0.2,decay=0.2)*np.sin(2*np.pi*3000*t(0.6))), vol=0.5)
save('complete', seq([(C5,lambda f:tone(f,0.8,0.4)),(E5,lambda f:tone(f,0.8,0.4)),(G5,lambda f:tone(f,0.8,0.4)),(C6,lambda f:tone(f,1.4,0.7))],0.13), vol=0.55)
# Jingles
save('jingle_discovery', seq([(G5,bell),(C6,bell),(E6,bell),(G6,bell)],0.08), vol=0.5)
save('jingle_level_complete', mix(seq([(C5,lambda f:tone(f,0.6,0.3)),(E5,lambda f:tone(f,0.6,0.3)),(G5,lambda f:tone(f,0.6,0.3)),(E5,lambda f:tone(f,0.4,0.2)),(G5,lambda f:tone(f,0.4,0.2)),(C6,lambda f:tone(f,1.6,0.8))],0.14), 0.3*seq([(C5/2,lambda f:tone(f,2.0,1.0))],0.1)), vol=0.55)
save('jingle_character_found', seq([(D5,bell),(F5,bell),(A5,bell),(D5*2,lambda f:bell(f,1.4,0.9))],0.12), vol=0.5)
save('jingle_medal', mix(seq([(G5,lambda f:tone(f,0.4,0.2)),(C6,lambda f:tone(f,0.4,0.2)),(E6,lambda f:bell(f,1.4,0.8))],0.1), 0.25*seq([(E6*2,bell),(G6*2,bell),(E6*2,bell)],0.06)), vol=0.55)
save('jingle_universe_complete', seq([(C5,lambda f:tone(f,0.7,0.4)),(G5,lambda f:tone(f,0.7,0.4)),(E5,lambda f:tone(f,0.7,0.4)),(A5,lambda f:tone(f,0.7,0.4)),(G5,lambda f:tone(f,0.7,0.4)),(C6,lambda f:bell(f,2.0,1.2))],0.18), vol=0.55)
print('ok')
