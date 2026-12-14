"""Customer variant d (see _customer.py)."""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import _customer


def build():
    return _customer.person("d", skin=(0.45, 0.28, 0.17), hair=(0.70, 0.55, 0.20), shirt=(0.85, 0.30, 0.05), shirt2=(0.10, 0.45, 0.35), trousers=(0.07, 0.35, 0.30), shoes=(0.2, 0.12, 0.06), hat="straw", hair_style="long", sleeves="short")
