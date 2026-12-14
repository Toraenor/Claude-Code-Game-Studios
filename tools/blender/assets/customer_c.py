"""Customer variant c (see _customer.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _customer


def build():
    return _customer.person("c", skin=(0.80, 0.55, 0.42), hair=(0.55, 0.18, 0.05), shirt=(0.40, 0.12, 0.55), shirt2=(0.9, 0.9, 0.85), trousers=(0.45, 0.33, 0.18), shoes=(0.35, 0.12, 0.08), hat=None, hair_style="bun", sleeves="long")
