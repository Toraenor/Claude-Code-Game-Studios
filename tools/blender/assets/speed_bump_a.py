"""Road hazard speed_bump variant a (see _hazards.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _hazards


def build():
    return _hazards.speed_bump("a")
