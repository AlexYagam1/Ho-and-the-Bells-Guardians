"""Original short synthetic fantasy cues, deterministic PCM mono, Gameplay routing set in scene."""
import wave, math, random, struct
from pathlib import Path
out=Path('Assets/Art/BossColiseum');rng=random.Random(1704);rate=22050
for name,duration in [('needle',1.5),('summon',1.8),('roar',5),('impact',.65),('release',.55),('fuse',1.5),('explosion',1.1),('ready',.65)]:
 data=[];smooth=0
 for i in range(int(rate*duration)):
  t=i/rate;p=t/duration;noise=rng.uniform(-1,1);smooth=smooth*.88+noise*.12
  env=min(t/.03,1)*max(0,1-p)**.7
  if name=='roar':v=(math.sin(2*math.pi*(65*t+12*t*t))+smooth*3)*.19*(.35+.65*p)*(1 if p<.94 else (1-p)/.06)
  elif name=='fuse':v=math.sin(2*math.pi*700*t)*max(0,math.sin(2*math.pi*(3*t+3*t*t)))**12*.35
  elif name in ('explosion','impact'):v=(smooth*3+math.sin(2*math.pi*55*t)*.4)*math.exp(-t*(4 if name=='explosion' else 7))*.7
  elif name=='needle':v=(smooth*2+math.sin(2*math.pi*(130*t+180*t*t))*.3)*env*.4
  elif name=='summon':v=(math.sin(2*math.pi*(180*t-35*t*t))+math.sin(2*math.pi*275*t)*.3)*env*.25
  elif name=='release':v=(smooth*3+math.sin(2*math.pi*120*t))*env*.25
  else:v=(math.sin(2*math.pi*660*t)+math.sin(2*math.pi*880*t)*.5)*env*.25
  data.append(struct.pack('<h',int(max(-.95,min(.95,v))*32767)))
 with wave.open(str(out/(name+'.wav')),'wb') as f:f.setnchannels(1);f.setsampwidth(2);f.setframerate(rate);f.writeframes(b''.join(data))
