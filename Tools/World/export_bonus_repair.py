from pathlib import Path
s=Path('Tools/World/export_level_one.py').read_text()
exec(compile(s.split('for i in range(1,4):')[0],'setup','exec'))
exec(compile(s[s.index('def mat('):s.index('for name,sides,color,elongation')],'island','exec'))
