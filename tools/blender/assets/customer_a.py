"""Customer variant a (see _customer.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _customer


def build():
    return _customer.person("a", skin=(0.62, 0.40, 0.27), hair=(0.12, 0.07, 0.04), shirt=(0.10, 0.25, 0.60), shirt2=(0.75, 0.10, 0.08), trousers=(0.06, 0.08, 0.16), shoes=(0.9, 0.9, 0.9), hat="cap", hair_style="short", sleeves="short")
