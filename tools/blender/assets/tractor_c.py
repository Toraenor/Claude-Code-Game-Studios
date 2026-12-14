"""Traffic tractor variant c (see _traffic.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _traffic


def build():
    return _traffic.tractor("c")
