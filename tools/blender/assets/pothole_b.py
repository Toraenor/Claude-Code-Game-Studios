"""Road hazard pothole variant b (see _hazards.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _hazards


def build():
    return _hazards.pothole("b")
