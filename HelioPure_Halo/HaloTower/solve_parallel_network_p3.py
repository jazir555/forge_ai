"""Illustrative laminar resistance network for one P3 seven-cell stage.

Uses nominal CAD centerlines, fully developed closed-channel approximations,
equal fluid properties and constant total flow. It does NOT model leakage,
free surfaces, vapor removal, entrance losses, fouling, wick flow or vents.
It does not establish product quality or actual tower performance.
"""
from math import hypot, pi
from pathlib import Path
import json
import numpy as np

mu = .0011                # Pa s, assumed seawater viscosity
rho, gravity = 1025., 9.81
flow_total = 5.0e-3 / 3600.0  # m³/s, 40 L/day over 8 hours
z = 69.282                # mm

def point(side, x, y):
    return (side, float(x), float(y))

def rect_resistance(length_mm, width_mm, height_mm):
    length, width, height = length_mm / 1000, width_mm / 1000, height_mm / 1000
    return 12 * mu * length / (width * height**3 * (1 - .63 * height / width))

def round_resistance(length_mm, diameter_mm):
    length, diameter = length_mm / 1000, diameter_mm / 1000
    return 128 * mu * length / (pi * diameter**4)

edges = []
def link(side, points):
    for a, b in zip(points, points[1:]):
        length = hypot(a[0] - b[0], a[1] - b[1])
        edges.append((point(side, *a), point(side, *b),
                      rect_resistance(length, 6, 2), "manifold"))

feed_source, reject_sink = point("F", -108, -81), point("R", 108, 81)
link("F", [(-108, -81), (-100, -75), (-65, -75), (-25, -75), (15, -75), (55, -75)])
link("F", [(-100, -75), (-105, 0)])
link("F", [(-65, -75), (-65, -z), (-65, z)])
link("F", [(-25, -75), (-25, 0)])
link("F", [(15, -75), (15, -z), (15, z)])
link("F", [(55, -75), (55, 0)])

link("R", [(-55, 75), (-15, 75), (25, 75), (65, 75), (100, 75), (108, 81)])
link("R", [(-55, 75), (-55, 0)])
link("R", [(-15, 75), (-15, z), (-15, -z)])
link("R", [(25, 75), (25, 0)])
link("R", [(65, 75), (65, z), (65, -z)])
link("R", [(100, 75), (105, 0)])

centres = [(0, 0), (80, 0), (40, z), (-40, z),
           (-80, 0), (-40, -z), (40, -z)]
cell_edges = []
for i, (x, y) in enumerate(centres):
    sleeve_length = 4.2 + 2 * i
    resistance = rect_resistance(45, 1.2, .8) / 4 + 2 * round_resistance(sleeve_length, 1.2)
    edge = (point("F", x - 25, y), point("R", x + 25, y), resistance, f"cell_{i+1}")
    edges.append(edge)
    cell_edges.append(edge)

nodes = sorted({p for a, b, _, _ in edges for p in (a, b)})
unknown = [p for p in nodes if p != reject_sink]
index = {p: i for i, p in enumerate(unknown)}
matrix = np.zeros((len(unknown), len(unknown)))
rhs = np.zeros(len(unknown))
rhs[index[feed_source]] = flow_total
for a, b, resistance, _ in edges:
    conductance = 1 / resistance
    if a != reject_sink:
        matrix[index[a], index[a]] += conductance
    if b != reject_sink:
        matrix[index[b], index[b]] += conductance
    if a != reject_sink and b != reject_sink:
        matrix[index[a], index[b]] -= conductance
        matrix[index[b], index[a]] -= conductance

solution = np.linalg.solve(matrix, rhs)
pressure = {p: float(solution[i]) for p, i in index.items()}
pressure[reject_sink] = 0.0
cell_flows = [(pressure[a] - pressure[b]) / resistance for a, b, resistance, _ in cell_edges]
mass_residual = abs(sum(cell_flows) - flow_total) / flow_total
assert mass_residual < 1e-9 and all(q > 0 for q in cell_flows)

def solve_fixed_branch_flows(side, reference, injections):
    side_edges = [edge for edge in edges if edge[3] == "manifold" and edge[0][0] == side]
    side_nodes = sorted({p for a, b, _, _ in side_edges for p in (a, b)})
    side_unknown = [p for p in side_nodes if p != reference]
    side_index = {p:i for i,p in enumerate(side_unknown)}
    laplacian = np.zeros((len(side_unknown), len(side_unknown)))
    current = np.zeros(len(side_unknown))
    for p, q in injections.items():
        if p != reference:
            current[side_index[p]] += q
    for a, b, resistance, _ in side_edges:
        conductance = 1 / resistance
        if a != reference: laplacian[side_index[a], side_index[a]] += conductance
        if b != reference: laplacian[side_index[b], side_index[b]] += conductance
        if a != reference and b != reference:
            laplacian[side_index[a], side_index[b]] -= conductance
            laplacian[side_index[b], side_index[a]] -= conductance
    values = np.linalg.solve(laplacian, current)
    answer = {p:float(values[i]) for p,i in side_index.items()}
    answer[reference] = 0.0
    return answer

equal_flow = flow_total / 7
feed_injection = {edge[0]:-equal_flow for edge in cell_edges}
reject_injection = {edge[1]:equal_flow for edge in cell_edges}
equal_feed = solve_fixed_branch_flows("F", feed_source, feed_injection)
equal_reject = solve_fixed_branch_flows("R", reject_sink, reject_injection)
minimum_equal_pressure = max(-equal_feed[a] + equal_reject[b] + equal_flow * resistance
                             for a,b,resistance,_ in cell_edges)
extra_pressure = [minimum_equal_pressure + equal_feed[a] - equal_reject[b] - equal_flow * resistance
                  for a,b,resistance,_ in cell_edges]
extra_bore_length_mm = [max(0, dp / (equal_flow * round_resistance(1, 1.2))) for dp in extra_pressure]

result = {"assumptions": {"viscosity_pa_s": mu, "seawater_density_kg_m3": rho,
            "total_feed_l_h": 5.0, "manifold_width_mm": 6, "manifold_depth_mm": 2,
            "cell_grooves": 4, "cell_groove_mm": [45, 1.2, .8],
            "port_bore_mm": 1.2, "sleeve_lengths_mm": [4.2 + 2*i for i in range(7)]},
          "feed_to_brine_drop_pa": pressure[feed_source],
          "feed_to_brine_head_mm_seawater": pressure[feed_source] / (rho*gravity) * 1000,
          "interstage_riser_length_mm": 65,
          "interstage_riser_bore_mm": 2.4,
          "one_riser_full_flow_pressure_drop_pa": round_resistance(65, 2.4) * flow_total,
          "stage_and_one_riser_head_mm_seawater":
              (pressure[feed_source] + round_resistance(65, 2.4) * flow_total) / (rho*gravity) * 1000,
          "cell_flows_l_h": [q * 3.6e6 for q in cell_flows],
          "lowest_to_highest_cell_flow_ratio": min(cell_flows) / max(cell_flows),
          "relative_flow_conservation_residual": mass_residual,
          "candidate_balancing_screen": {
              "ideal_equal_flow_l_h_per_cell": 5.0 / 7,
              "minimum_pressure_drop_pa_if_only_add_resistance": minimum_equal_pressure,
              "minimum_head_mm_if_only_add_resistance": minimum_equal_pressure / (rho*gravity) * 1000,
              "additional_1p2mm_bore_length_mm_per_cell": extra_bore_length_mm,
              "note": "Hypothetical equal-flow restrictions under this simplified network; not implemented in CAD, and clogging/entrance losses and actual flow variation are not addressed."},
          "scope": "Ideal laminar network only. Excludes ports into/out of stage, leaks, wick bypass, air, membrane vapor transfer, entry/bend losses, temperature effects and fouling. Not a validated design."}
Path(__file__).with_name("hydraulic_network_p3_screen.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps(result, indent=2))
