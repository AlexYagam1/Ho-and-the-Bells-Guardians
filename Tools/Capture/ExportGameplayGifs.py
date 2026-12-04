from pathlib import Path
import subprocess,json
from PIL import Image,ImageDraw

root=Path.cwd(); base=root/'Capturas do jogo/Gameplay pura'
ff=Path('C:/Program Files/Krita (x64)/bin/ffmpeg.exe')
probe=ff.with_name('ffprobe.exe')
# Only trim the recorded Game view; no new camera, retiming or artificial frames.
shots=[
 ('01-caminhada','01-caminhada',4.5,2),
 ('02-salto','02-salto-duplo',5.3,2),
 ('03-golpes-barril','03-ataque-tricoteiro',5.3,2),
 ('03-golpes-barril','04-quebra-barril',7.6,2),
 ('04-puzzle-la','05-puxada-mecanismo',7.8,2),
 ('05-estilingue','06-lancamento-estilingue',6.2,2),
 ('06-ancora-vertical','07-subida-vertical',5.2,2),
 ('07-cutscene-esmeralda','08-descoberta-esmeralda',6,2),
 ('08-cutscene-chefe','09-apresentacao-chefe',11.8,1.2),
 ('08-cutscene-chefe','10-gaiola-bombas',6,2),
 ('09-cutscene-abertura','11-dialogo-abertura',7,2),
 ('10-companheiros','12-party-caminhando',5.1,2),
]
def run(args): subprocess.run([str(ff),'-y','-hide_banner','-loglevel','error',*args],check=True)
manifest=[]
for source,name,start,duration in shots:
 src=base/'Originais Radeon'/f'{source}.mp4'
 mp4=base/'Clipes MP4'/f'{name}.mp4';gif=base/'GIFs'/f'{name}.gif'
 crop='crop=1344:752:128:124,scale=960:-2:flags=lanczos'
 run(['-ss',str(start),'-i',str(src),'-t',str(duration),'-vf',crop,'-r','30','-an','-c:v','mpeg4','-q:v','3','-pix_fmt','yuv420p',str(mp4)])
 run(['-i',str(mp4),'-filter_complex','fps=20,split[a][b];[a]palettegen=max_colors=192:stats_mode=diff[p];[b][p]paletteuse=dither=sierra2_4a','-loop','0',str(gif)])
 im=Image.open(gif);ms=0
 for i in range(im.n_frames):im.seek(i);ms+=im.info.get('duration',0)
 assert ms<=2000,(name,ms)
 manifest.append({'nome':name,'original':src.name,'inicio_segundos':start,'duracao_gif_segundos':ms/1000,'quadros':im.n_frames,'resolucao':im.size,'gif':str(gif.relative_to(base)),'clip':str(mp4.relative_to(base))})
(base/'manifesto.json').write_text(json.dumps(manifest,ensure_ascii=False,indent=2),encoding='utf-8')
sheet=Image.new('RGB',(1280,4*205),'#181818');d=ImageDraw.Draw(sheet)
for n,item in enumerate(manifest):
 im=Image.open(base/item['gif']);im.seek(im.n_frames//2);im=im.convert('RGB');im.thumbnail((310,176))
 x=(n%4)*320;y=(n//4)*205;sheet.paste(im,(x,y));d.text((x+4,y+178),item['nome'],fill='white')
sheet.crop((0,0,1280,615)).save(base/'Indice.jpg',quality=92)
print(json.dumps({'gifs':len(manifest),'duracao_maxima':max(m['duracao_gif_segundos'] for m in manifest),'pasta':str(base)},ensure_ascii=False))
