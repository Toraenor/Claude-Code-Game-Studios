"""Customer variant b (see _customer.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _customer


def build():
    return _customer.person("b", skin=(0.18, 0.09, 0.05), hair=(0.02, 0.015, 0.012), shirt=(0.85, 0.65, 0.05), shirt2=(0.45, 0.35, 0.03), trousers=(0.25, 0.25, 0.28), shoes=(0.08, 0.08, 0.08), hat=None, hair_style="afro", sleeves="long")
