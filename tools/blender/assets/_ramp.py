"""Stunt ramp: a wedge matching Ramp.cs. Origin = centre of the LOW edge on the ground; the slope rises toward +Y.

Footprint: width 7.0 m (X, = CityTuning.parkPathWidth), length 7.0 m (Y, = RouteTuning.rampLength), height 1.1 m at the
lip (= RouteTuning.rampHeight). Everything stays inside that wedge (nothing sticks out above the slope or past the sides).
Ramp.cs builds this wedge at runtime with the road half width; the model keeps the same slope and the programmer scales X.
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from lib import material, empty
import _common as C

W, L, H = 7.0, 7.0, 1.1


def _wedge(name, y0, y1, x0, x1, mat, root, k=1.0):
    """Slice of the wedge between y0 and y1 and x0..x1; k < 1 lowers the sloped top."""
    C.prism_x(name, [(y0, 0.0), (y1, 0.0), (y1, H * y1 / L * k), (y0, H * y0 / L * k)], x0, x1, mat, root)


def ramp(v):
    yellow = material("RampYellow", (0.95, 0.78, 0.12), 0.6)
    black = material("RampBlack", (0.04, 0.04, 0.045), 0.7)
    root = empty("Ramp_" + v.upper())
    hw = W / 2
    if v == "a":  # warm sand concrete deck between orange/white hazard kerbs, steel-plate lip
        sand1 = material("RampSand", (0.78, 0.66, 0.46), 0.95)
        sand2 = material("RampSandB", (0.7, 0.58, 0.4), 0.95)
        orange = material("RampHazardOrange", (1.0, 0.45, 0.05), 0.7)
        cream = material("RampHazardWhite", (0.98, 0.94, 0.82), 0.7)
        lipsteel = material("RampLipSteel", (0.45, 0.48, 0.52), 0.45)
        edge = 0.55
        for i in range(6):  # deck slabs 1 m long, slightly below the kerbs so the incline profile shows
            _wedge("Deck_%d" % i, i, i + 1, -hw + edge, hw - edge, sand1 if i % 2 == 0 else sand2, root, k=0.96)
        _wedge("LipPlate", 6.0, L, -hw + edge, hw - edge, lipsteel, root)
        for i in range(14):  # kerbs: 0.5 m alternating orange / white blocks along the slope
            m = orange if i % 2 == 0 else cream
            _wedge("EdgeL_%d" % i, i * 0.5, i * 0.5 + 0.5, -hw, -hw + edge, m, root)
            _wedge("EdgeR_%d" % i, i * 0.5, i * 0.5 + 0.5, hw - edge, hw, m, root)
    elif v == "b":  # wooden planks, black skirts, yellow lip
        w1 = material("RampWoodA", (0.5, 0.33, 0.16), 0.9)
        w2 = material("RampWoodB", (0.42, 0.27, 0.13), 0.9)
        skirt = 0.3
        for i in range(13):
            _wedge("Plank_%d" % i, i * 0.5, i * 0.5 + 0.5, -hw + skirt, hw - skirt, w1 if i % 2 == 0 else w2, root)
        _wedge("Plank_Lip", 6.5, 7.0, -hw + skirt, hw - skirt, yellow, root)
        _wedge("SkirtL", 0, L, -hw, -hw + skirt, black, root)
        _wedge("SkirtR", 0, L, hw - skirt, hw, black, root)
    else:  # steel plate: lowered deck, full-height cross ribs, yellow side rails
        steel = material("RampSteel", (0.36, 0.4, 0.45), 0.5)
        rib = material("RampRib", (0.22, 0.25, 0.29), 0.6)
        rail = 0.35
        _wedge("Deck", 0, 6.7, -hw + rail, hw - rail, steel, root, k=0.94)
        for i in range(7):
            y0 = i + 0.4
            _wedge("Rib_%d" % i, y0, y0 + 0.2, -hw + rail, hw - rail, rib, root)
        _wedge("RailL", 0, L, -hw, -hw + rail, yellow, root)
        _wedge("RailR", 0, L, hw - rail, hw, yellow, root)
        _wedge("LipPlate", 6.7, 7.0, -hw + rail, hw - rail, black, root)
    return root
