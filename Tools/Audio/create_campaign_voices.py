import math,random,struct,wave
from pathlib import Path
out=Path('Assets/Art/Campaign');rng=random.Random(836)
for k in range(6):
 rate=24000;duration=.24+k*.035;phase=0;samples=[]
 for i in range(int(rate*duration)):
  t=i/rate;u=t/duration;f=(360+k*55)*(1+.32*math.sin(u*math.pi)-.25*u);phase+=2*math.pi*f/rate
  envelope=math.sin(math.pi*u)**.65
  s=(math.sin(phase)+.28*math.sin(phase*2.03)+.14*math.sin(phase*3.01)+rng.uniform(-.03,.03))*envelope*.24
  samples.append(struct.pack('<h',int(max(-1,min(1,s))*32767)))
 with wave.open(str(out/f'Meow{k}.wav'),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(rate);w.writeframes(b''.join(samples))
