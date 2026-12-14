"""Stunt ramp variant b (see _ramp.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _ramp


def build():
    return _ramp.ramp("b")
