"""Short original cartoon movement/impact accents, deterministic and sample-free."""
import wave,json
from pathlib import Path
import numpy as np
rate=48000;rng=np.random.default_rng(9274)
root=Path('Assets/Art/Combat/Audio');root.mkdir(parents=True,exist_ok=True)
report=[]
def save(name,seconds,build):
    t=np.arange(int(rate*seconds))/rate
    noise=rng.normal(size=len(t));noise=np.convolve(noise,np.ones(5)/5,mode='same')
    samples=build(t,noise)*np.minimum(1,t/.008)*np.minimum(1,(seconds-t)/.035)
    samples-=samples.mean();samples*=.55/max(1e-8,np.max(np.abs(samples)))
    with wave.open(str(root/(name+'.wav')),'wb') as wav:
        wav.setnchannels(1);wav.setsampwidth(2);wav.setframerate(rate);wav.writeframes((samples*32767).astype('<i2').tobytes())
    report.append({'file':name+'.wav','seconds':seconds,'peakDbFS':-5.192746210115122})
save('Attack',.24,lambda t,n:n*np.sin(np.pi*t/.24)**2+.12*np.sin(2*np.pi*(190*t-180*t*t)))
save('Impact',.17,lambda t,n:(.6*n+.6*np.sin(2*np.pi*(150*t-180*t*t)))*np.exp(-t*24))
save('Yarn',.5,lambda t,n:(np.sin(2*np.pi*(410*t-260*t*t))*.3+n*.2)*np.sin(np.pi*t/.5)**2)
save('Break',.42,lambda t,n:(n*.9+np.sin(2*np.pi*105*t)*.15)*(np.exp(-t*18)+.5*np.exp(-((t-.11)/.025)**2)+.25*np.exp(-((t-.22)/.03)**2)))
save('Pickup',.37,lambda t,n:np.sin(2*np.pi*(720*t+450*t*t))*np.exp(-t*8)+np.sin(2*np.pi*1080*t)*np.exp(-((t-.14)/.06)**2)*.5)
root.joinpath('manifest.json').write_text(json.dumps(report,indent=2),encoding='utf-8')
print(json.dumps(report))
