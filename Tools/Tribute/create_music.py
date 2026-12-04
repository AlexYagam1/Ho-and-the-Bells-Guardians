"""Original quiet piano-like miniature for Ho and Granulado. Standard-library synthesis, no samples."""
import math,wave,struct,json
from pathlib import Path
rate=32000;beat=60/64;duration=32*beat;n=round(rate*duration);samples=[0.0]*n

def piano(midi,onset,length,gain):
 frequency=440*2**((midi-69)/12);start=int(onset*rate)
 for i in range(int(length*rate)):
  t=i/rate;attack=1-math.exp(-t/0.014);release=min(1,max(0,(length-t)/.35));v=0
  for harmonic,weight,decay in [(1,1,2.0),(2,.38,1.2),(3,.16,.8),(4,.06,.5),(5,.025,.35)]:
   v+=math.sin(2*math.pi*frequency*harmonic*(1+.0001*harmonic)*t)*weight*math.exp(-t/decay)
  samples[(start+i)%n]+=v*attack*release*gain
melody=[64,67,72,71,69,64,62,60,60,65,69,67,62,67,71,72]
for i,note in enumerate(melody):piano(note,i*2*beat,3.4,.30)
for bar,chord in enumerate([(48,55,60),(45,52,57),(41,48,53),(43,50,55)]):
 for j in range(4):piano(chord[j%3],(bar*8+j*2)*beat,4.2,.12)
# Short, quiet room reflections; cyclic tail keeps the musical loop continuous.
original=samples[:]
for seconds,gain in [(.17,.10),(.29,.07),(.43,.045)]:
 delay=int(seconds*rate)
 for i,v in enumerate(original):samples[(i+delay)%n]+=v*gain
peak=max(abs(x) for x in samples);scale=.80/peak
values=[]
for i,x in enumerate(samples):
 fade=min(1,i/(rate*.04),(n-1-i)/(rate*.04));values.append(x*scale*fade)
path=Path('Assets/Art/Tribute/MelodiaDosPequenos.wav')
with wave.open(str(path),'wb') as audio:
 audio.setnchannels(1);audio.setsampwidth(2);audio.setframerate(rate);audio.writeframes(b''.join(struct.pack('<h',round(v*32767)) for v in values))
Path('Assets/Art/Tribute/music-source.json').write_text(json.dumps({'author':'Original synthesis for this project','source':'Tools/Tribute/create_music.py','bpm':64,'durationSeconds':duration,'sampleRate':rate,'peakDbFS':20*math.log10(max(abs(v) for v in values)),'rmsDbFS':20*math.log10(math.sqrt(sum(v*v for v in values)/n))},indent=2),encoding='utf8')
print('Original piano melody rendered:',duration,'seconds')
