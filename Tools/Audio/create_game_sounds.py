"""Original deterministic synthesis; no downloaded recordings or external samples."""
from pathlib import Path
import json, wave
import numpy as np

RATE=48000
ROOT=Path('Assets/Audio')
RNG=np.random.default_rng(6132026)
report=[]

def noise(n,low,high):
    frequencies=np.fft.rfftfreq(n,1/RATE)
    spectrum=np.fft.rfft(RNG.normal(size=n))
    spectrum*=np.minimum(1,frequencies/max(1,low))**2*np.exp(-(frequencies/high)**4)
    spectrum[0]=0
    result=np.fft.irfft(spectrum,n)
    return result/max(1e-8,np.std(result))

def envelope(n,attack=.012,release=.07):
    t=np.arange(n)/RATE
    return np.minimum(1,t/attack)*np.minimum(1,(n/RATE-t)/release)

def save(name,samples,peak=.62,loop=False):
    samples=np.asarray(samples)
    samples-=np.mean(samples,axis=0)
    samples*=peak/max(1e-8,np.max(np.abs(samples)))
    if not loop:samples*=envelope(len(samples))[:,None] if samples.ndim==2 else envelope(len(samples))
    path=ROOT/(name+'.wav');path.parent.mkdir(parents=True,exist_ok=True)
    with wave.open(str(path),'wb') as wav:
        wav.setnchannels(samples.shape[1] if samples.ndim==2 else 1);wav.setsampwidth(2);wav.setframerate(RATE)
        wav.writeframes((np.clip(samples,-1,1)*32767).astype('<i2').tobytes())
    report.append({'file':str(path),'seconds':len(samples)/RATE,'peakDbFS':float(20*np.log10(max(np.max(np.abs(samples)),1e-8))),
        'rmsDbFS':float(20*np.log10(max(np.sqrt(np.mean(samples*samples)),1e-8))),
        'seamStep':float(np.max(np.abs(samples[-1]-samples[0]))) if loop else None,'loop':loop})
    return samples

def swoosh(duration,seed):
    n=int(duration*RATE);t=np.arange(n)/RATE
    air=noise(n,350,3500+seed*250)
    body=np.sin(2*np.pi*(115*t-60*t*t))*.12
    return (air*.4+body)*np.sin(np.pi*t/duration)**1.6

jumps=[];dashes=[]
for variant in range(3):
    duration=.23+variant*.018;n=int(duration*RATE);t=np.arange(n)/RATE
    f=230+variant*23+430*(1-np.exp(-t*14))
    phase=2*np.pi*np.cumsum(f)/RATE
    hop=(np.sin(phase)+.15*np.sin(phase*2))*np.exp(-t*16)
    hop+=noise(n,600,2600)*.1*np.exp(-((t-.06)/.055)**2)
    jumps.append(save(f'SFX/Jump_{variant+1}',hop))
    duration=.3;n=int(duration*RATE);t=np.arange(n)/RATE
    phase=2*np.pi*np.cumsum(430+variant*17+420*t)/RATE
    pop=np.sin(phase)*np.exp(-t*11)*.6
    pop+=np.sin(phase*1.5)*np.exp(-((t-.10)/.055)**2)*.3
    save(f'SFX/DoubleJump_{variant+1}',pop,.52)
    dashes.append(save(f'SFX/Dash_{variant+1}',swoosh(.30+variant*.025,variant),.68))

duration=24;n=RATE*duration;t=np.arange(n)/RATE
wind=[]
for channel in range(2):
    air=noise(n,90,1900)
    swell=.65+.22*np.sin(2*np.pi*t/duration*3+channel)+.13*np.sin(2*np.pi*t/duration*7+channel*.5)
    wind.append(air*swell)
wind=save('Ambience/IslandWind',np.array(wind).T,.60,True)
duration=12;n=RATE*duration;t=np.arange(n)/RATE
leaves=noise(n,1000,6500)*(.3+.7*(.5+.5*np.sin(2*np.pi*t/duration*9))**3)
save('Ambience/TreeLeaves',leaves,.48,True)
duration=8;n=RATE*duration;t=np.arange(n)/RATE
hum=np.sin(2*np.pi*110*t)*.5+np.sin(2*np.pi*165*t)*.14+noise(n,200,1000)*.10
hum*=.75+.25*np.sin(2*np.pi*t/duration*3)
save('Ambience/PortalHum',hum,.38,True)
for variant in range(4):
    duration=1.1+variant*.15;n=int(RATE*duration);t=np.arange(n)/RATE;bird=np.zeros(n)
    for chirp in range(3+variant%2):
        start=.06+chirp*.23;u=t-start
        active=(u>=0)&(u<.15)
        chirp_t=u[active]
        f=1900+variant*220+650*np.sin(chirp_t*20)
        phase=2*np.pi*np.cumsum(f)/RATE
        bird[active]+=np.sin(phase)*np.sin(np.pi*chirp_t/.15)**2
    save(f'Ambience/Bird_{variant+1}',bird,.45)

ROOT.joinpath('sound-manifest.json').write_text(json.dumps({'sampleRate':RATE,'authorship':'Original procedural synthesis, seed 6132026','clips':report},indent=2),encoding='utf-8')
# Review reel: quiet wind, two hops, double jump and dash. Not imported as gameplay audio.
preview=np.zeros((RATE*8,2));preview+=wind[:len(preview)]*.16
for second,sound in [(1,jumps[0]),(2,jumps[1]),(3.5,dashes[0]),(5,dashes[1])]:
    start=int(second*RATE);preview[start:start+len(sound)]+=sound[:,None]*.7
path=Path('Screenshots/Audio/sounds-preview.wav');path.parent.mkdir(parents=True,exist_ok=True)
with wave.open(str(path),'wb') as wav:
    wav.setnchannels(2);wav.setsampwidth(2);wav.setframerate(RATE);wav.writeframes((preview*32767).astype('<i2').tobytes())
print(json.dumps({'clips':len(report),'maximumPeakDbFS':max(c['peakDbFS'] for c in report),'loopSeams':[c['seamStep'] for c in report if c['loop']]}))
