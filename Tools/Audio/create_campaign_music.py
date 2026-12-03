import math,struct,wave
from pathlib import Path
out=Path('Assets/Art/Campaign');rate=24000
for name,notes in [('Calm',[60,64,67,72,67,64,62,67]),('Tension',[48,55,58,60,48,55,61,58]),('Finale',[60,64,67,72,74,76,79,84])]:
 duration=12;samples=[]
 for i in range(rate*duration):
  t=i/rate;beat=int(t/.75);u=(t%.75)/.75;midi=notes[beat%len(notes)];f=440*2**((midi-69)/12)
  bell=(math.sin(2*math.pi*f*t)+.22*math.sin(2*math.pi*f*2*t))*math.exp(-u*4)*min(1,u*30)
  pad=sum(math.sin(2*math.pi*(440*2**((n-69)/12))*t)for n in notes[:3])*.07
  fade=min(1,t/.05,(duration-t)/.05)
  samples.append(struct.pack('<h',int((bell*.19+pad)*fade*32767)))
 with wave.open(str(out/(name+'.wav')),'wb') as w:w.setnchannels(1);w.setsampwidth(2);w.setframerate(rate);w.writeframes(b''.join(samples))
