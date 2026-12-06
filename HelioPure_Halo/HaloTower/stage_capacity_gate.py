"""Conditional LP upper bound for the eight-stage tower.

Each stage i is assigned nonnegative product y_i (L/day) and an independently
justified upper bound u_i (L/day). The LP maximizes sum(y_i), subject to
y_i <= u_i. The unit dual weights certify sum(y_i) <= sum(u_i).
This does not model thermal coupling or establish actual membrane flux.
"""
from argparse import ArgumentParser
from fractions import Fraction
import json
from pathlib import Path


def rational(value):
    return Fraction(str(value))


def main():
    ap = ArgumentParser(description=__doc__)
    ap.add_argument("--cell-area-mm2-upper", default="2661")
    ap.add_argument("--cells-per-stage", type=int, default=7)
    ap.add_argument("--stage-flux-upper", nargs=8, default=["5"] * 8,
                    metavar="L_PER_M2_H")
    ap.add_argument("--hours", default="8")
    ap.add_argument("--target-liters", default="10")
    ap.add_argument("--output", type=Path,
                    default=Path(__file__).with_name("stage_capacity_gate.json"))
    args = ap.parse_args()
    area = rational(args.cell_area_mm2_upper)
    hours = rational(args.hours)
    target = rational(args.target_liters)
    fluxes = [rational(x) for x in args.stage_flux_upper]
    if area <= 0 or args.cells_per_stage <= 0 or hours <= 0 or target <= 0:
        ap.error("area, cell count, hours and target must be positive")
    if any(f < 0 for f in fluxes):
        ap.error("flux upper bounds must be nonnegative")
    stage_area = area * args.cells_per_stage / 1_000_000
    caps = [stage_area * f * hours for f in fluxes]
    cap = sum(caps, Fraction(0))
    # Primal y=u and unit dual weights are feasible for this deliberately
    # simplified LP, and have the same objective: sum(u_i).
    report = {
        "assumptions": {
            "upper_cell_area_mm2": float(area),
            "cells_per_stage": args.cells_per_stage,
            "stages": 8,
            "upper_flux_l_m2_h_by_stage": [float(f) for f in fluxes],
            "operating_hours": float(hours),
            "target_l_day": float(target),
        },
        "conditional_capacity_l_day_by_stage": [float(x) for x in caps],
        "conditional_total_upper_bound_l_day": float(cap),
        "exact_total_upper_bound_fraction_l_day": f"{cap.numerator}/{cap.denominator}",
        "target_exceeds_assumed_upper_bound": target > cap,
        "uniform_flux_needed_for_target_l_m2_h": float(target / (8 * stage_area * hours)),
        "primal_dual_certificate": {
            "primal_stage_values_equal_to_capacity": True,
            "dual_weights_for_stage_capacity_constraints": [1] * 8,
            "exact_primal_and_dual_objectives_equal": True,
            "interpretation": "sum(y_i) <= sum(u_i) when 0 <= y_i <= u_i",
        },
        "scope": "Area and flux limits are inputs, not measurements. Flux caps must hold for every stage at actual operating conditions. The simple bound ignores thermal coupling, startup, wetting, degradation and all other constraints. It neither predicts output nor proves a device safe or affordable.",
    }
    args.output.write_text(json.dumps(report, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(report, indent=2))


if __name__ == "__main__":
    main()
