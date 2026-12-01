"""Original vehicle foley and loopable northern ambience. Render mono emitters and stereo beds."""
from pathlib import Path
import wave
import numpy as np

root=Path(__file__).resolve().parents[1]/'LastDeliveryBoris/Assets/Resources/Audio/Winter'
root.mkdir(parents=True,exist_ok=True)
rate=32000
rng=np.random.default_rng(15281)
def clock(sec):return np.arange(round(sec*rate))/rate
def band(t,center,width):
    freq=np.fft.rfftfreq(len(t),1/rate)
    magnitude=np.exp(-.5*((freq-center)/width)**2)
    magnitude[0]=0
    phase=rng.uniform(0,2*np.pi,len(freq))
    result=np.fft.irfft(magnitude*np.exp(1j*phase),n=len(t))
    return result/(np.std(result)+1e-10)
def emit(name,x,level=.22,loop=False):
    if not loop:
        n=min(len(x)//3,round(.008*rate));x[:n]*=np.linspace(0,1,n);x[-n:]*=np.linspace(1,0,n)
    x=x-x.mean(axis=0)
    x=x*(level/max(.0001,np.sqrt(np.mean(x*x))))
    x=.92*np.tanh(x/.92)
    channels=1 if x.ndim==1 else x.shape[1]
    with wave.open(str(root/(name+'.wav')),'wb') as f:
        f.setparams((channels,2,rate,0,'NONE',''));f.writeframes(np.round(x*32767).astype('<i2').tobytes())
def strike(t,at,modes,decay):
    u=np.maximum(t-at,0)
    return (t>=at)*(1-np.exp(-u*750))*sum(g*np.sin(2*np.pi*f*u)*np.exp(-u*decay*(1+.16*j)) for j,(f,g) in enumerate(modes))
def burst(t,at,center,width,decay):
    u=np.maximum(t-at,0)
    return (t>=at)*(1-np.exp(-u*850))*np.exp(-u*decay)*band(t,center,width)
def periodic(t,hz):return 2*np.pi*round(hz*(len(t)/rate))*np.arange(len(t))/len(t)

# Wide valley air and spindrift, with long irregular gust envelopes and independent stereo detail.
for name,duration,body,whistle in [('NightAir',23,150,690),('Spindrift',19,455,1380),('Whiteout',29,225,920)]:
    t=clock(duration);p=2*np.pi*t/duration
    slow=.61+.21*np.sin(p+.4)+.09*np.cos(3*p-.6)+.06*np.sin(5*p)
    shared=band(t,body,body*.66)*.76+band(t,whistle,130)*.21
    channels=[]
    for j in range(2):
        flutter=.72+.18*np.sin(2*p+j*.9)+.09*np.cos(5*p-j*.8)
        edge=band(t,whistle+240*j,80+body*.2)*(.09 if name=='NightAir' else .28)
        channels.append(slow*(shared+flutter*(edge+band(t,body*2,body)*.35)))
    emit(name,np.stack(channels,axis=1),.23,True)

t=clock(6);cycle=periodic(t,24)+.038*np.sin(periodic(t,1.3))
firing=np.exp(-7*(1-np.cos(cycle))) * (1+.19*np.sin(cycle*.5))
emit('Diesel',.41*np.sin(cycle*2)+.32*np.sin(cycle*3+.4)+.16*np.sin(cycle*5)+
     .47*(firing-firing.mean())+.20*band(t,110,55)+.12*firing*band(t,600,270),.22,True)
t=clock(5);p=periodic(t,7.6)
rollers=np.exp(-11*(1-np.cos(p+.12*np.sin(periodic(t,1.0)))))
emit('Tracks',rollers*(.3*band(t,260,125)+.65*band(t,900,530))+.13*band(t,190,75)+.10*np.sin(4*p),.22,True)
emit('Powder',(.55+.35*rollers)*band(t,950,630)+.16*band(t,2600,690),.20,True)
t=clock(3);p=periodic(t,98)
emit('Winch',.28*np.sin(p)+.36*np.sin(2*p)+.14*np.sin(5*p+.09*np.sin(periodic(t,11)))+.12*band(t,920,300),.20,True)
t=clock(7);emit('RadioHiss',.62*band(t,2350,800)+.07*np.sin(periodic(t,100)),.20,True)
# Short mechanisms have separate attacks and resonances, so successive actions can be identified by ear.
specs={
 'Switch':(.15,[(0,[(840,.7),(1810,.3)],83)],[(.016,2200,880,86)]),
 'Ignition':(1.34,[(a,[(95,.5),(169,.32)],16) for a in [0,.16,.31,.44,.55,.65,.74,.82,.89]],[(.02,730,250,4),(.67,220,110,3.8)]),
 'BrakeOn':(.68,[(.06,[(163,.9),(321,.4)],16),(.23,[(240,.4)],24)],[(.05,1600,820,7)]),
 'BrakeOff':(.55,[(.02,[(292,.8),(610,.4)],31)],[(.04,2250,900,9)]),
 'CraneOut':(.91,[(.02,[(178,.8),(410,.3)],18),(.66,[(115,.9),(320,.3)],17)],[(.09,780,370,3.3)]),
 'CraneIn':(.77,[(.03,[(290,.6)],18),(.49,[(128,1),(333,.6)],14)],[(.08,620,295,4)]),
 'MagnetOn':(.58,[(.018,[(78,1),(198,.57),(498,.19),(1216,.12)],9),(.072,[(189,.35)],17)],[(.016,780,390,32)]),
 'MagnetOff':(.39,[(.018,[(227,.58),(570,.4)],25),(.073,[(106,.52)],16)],[(.04,1260,480,21)]),
 'LockOn':(.43,[(.01,[(620,.5),(1230,.2)],27),(.106,[(210,.84),(477,.6)],23)],[(.08,1530,550,22)]),
 'LockOff':(.50,[(.01,[(230,.75),(480,.3)],25),(.15,[(710,.60),(1260,.38)],25)],[(.08,1070,590,19)]),
 'SetDown':(.59,[(.018,[(75,.9),(153,.42),(229,.20)],11),(.14,[(138,.26)],20)],[(.04,530,320,24)]),
 'Timber':(.44,[(.01,[(97,.9),(202,.43),(316,.15)],15),(.099,[(164,.32)],20)],[(.025,1220,680,38)]),
 'Cargo':(.54,[(.03,[(166,.85),(441,.33)],24),(.13,[(355,.43),(881,.18)],28)],[(.014,780,290,27)]),
 'Bottles':(.69,[(.015,[(1030,.41),(1732,.45),(2645,.12)],17),(.13,[(1160,.29),(1810,.32)],16)],[(.04,495,180,21)]),
 'Impact':(.82,[(.026,[(60,.94),(130,.57),(257,.34),(583,.2)],11),(.123,[(205,.4)],15)],[(.014,500,310,13),(.10,1680,890,17)]),
 'SnowHit':(.77,[(.03,[(68,.91),(117,.34)],10)],[(.007,480,310,11),(.063,1700,690,9)]),
 'RadioDial':(.34,[(.01,[(626,.5)],47)],[(.04,1750,700,17)]),
}
for name,(length,rings,noises) in specs.items():
    t=clock(length);x=np.zeros(len(t))
    for at,modes,decay in rings:x+=strike(t,at,modes,decay)
    for at,center,width,decay in noises:x+=burst(t,at,center,width,decay)
    emit(name,x,.115)

# Timber under wind load: irregular stick-slip, then a short dry release.
t=clock(2.1)
pressure=np.sin(np.pi*t/2.1)**1.8
f=143+24*np.sin(2*np.pi*t*.82)+5*np.sin(2*np.pi*t*5.2)
angle=2*np.pi*np.cumsum(f)/rate
grain=(.38+.62*np.maximum(0,np.cos(2*np.pi*t*(10+1.6*t))))**2
wood=pressure*grain*(.31*np.sin(angle)+.14*np.sin(2*angle)+.23*band(t,580,230))
emit('Spruce',wood+strike(t,1.53,[(274,.35),(764,.19)],23),.11)
# A granular gust sweeps one cab window and trails off at the corner of the glass.
t=clock(1.7)
abrasion=(np.sin(np.pi*t/1.7)**2)*(.16+.12*np.sin(2*np.pi*t*2.7))*band(t,2100,800)
for at in [0.19,.31,.36,.53,.74,.77,.94,1.05,1.29]:
    abrasion+=.14*burst(t,at,2720,720,75)
emit('WindowGrit',abrasion,.105)
# Hairline surface ice gives a short bright crack under the weight of the track.
t=clock(.86)
emit('Ice',strike(t,.018,[(410,.48),(1080,.36),(1980,.28)],18)
     +strike(t,.094,[(620,.33),(1450,.24)],25)+.63*burst(t,.021,1580,990,27),.11)
