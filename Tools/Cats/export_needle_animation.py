"""Compatibility entry point: export current rigs, UVs and nine actions including Hit and Die.

Run Blender with --factory-startup --disable-autoexec. Arguments remain Gatos and
Assets/Art/Cats; the authoritative exporter also refreshes the authored barrel.
"""
from pathlib import Path
import runpy

runpy.run_path(str(Path(__file__).parent.parent/'Combat'/'export_combat_assets.py'),run_name='__main__')
