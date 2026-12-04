from pathlib import Path
script=Path('Tools/World/export_level_one.py').read_text(encoding='utf-8')
exec(compile(script.split('for i in range(1,4):')[0], 'export_level_one.py', 'exec'))
obj=static('Quadro','PartyBoard',True)
(output/'board-source.json').write_text(json.dumps(manifest,indent=2),encoding='utf-8')
