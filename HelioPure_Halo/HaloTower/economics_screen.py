"""Calculate a conditional discounted cost per liter and break-even capital.

All values are inputs, not quotations or evidence that the tower can meet its
production target. Constant annual output/operating days are assumed. Operating
costs are paid at each year end; replacement costs are paid at the stated year
end. Input prices and discount rate must use a consistent real-currency basis.
"""
import argparse
import json
from pathlib import Path

ROOT = Path(__file__).resolve().parent


def calculate(s):
    years = s["project_years"]
    rate = s["real_discount_rate"]
    days = s["operating_days_per_year"]
    liters = s["daily_product_liters_assumed"]
    capital = s["initial_capital_usd"]
    electricity_day = s["electricity_kwh_per_operating_day"]
    tariff = s["electricity_usd_per_kwh"]
    comparator = s["comparison_cost_usd_per_liter_assumed"]
    expenses = s["annual_expenses_usd"]
    if not isinstance(years, int) or years < 1 or rate <= -1 or days <= 0 or liters <= 0:
        raise ValueError("project years, operating days, and daily output must be positive; discount rate must exceed -1")
    if days > 366 or min(capital, electricity_day, tariff, comparator, *expenses.values()) < 0:
        raise ValueError("costs and energy must be nonnegative and annual operating days <= 366")
    discount_factors = [1 / (1 + rate) ** y for y in range(1, years + 1)]
    annuity = sum(discount_factors)
    electricity_annual = days * electricity_day * tariff
    annual_cost = electricity_annual + sum(expenses.values())
    replacement_pv = 0.0
    for replacement in s["replacement_events"]:
        year, cost = replacement["end_of_year"], replacement["cost_usd"]
        if not isinstance(year, int) or not 1 <= year <= years or cost < 0:
            raise ValueError("replacement events must have a valid year and nonnegative cost")
        replacement_pv += cost / (1 + rate) ** year
    operating_pv = annual_cost * annuity
    total_pv = capital + operating_pv + replacement_pv
    water_pv = days * liters * annuity
    results = {
        "scenario": s["description"],
        "discounted_water_liters": water_pv,
        "discounted_capital_usd": capital,
        "discounted_electricity_usd": electricity_annual * annuity,
        "discounted_other_annual_costs_usd": sum(expenses.values()) * annuity,
        "discounted_replacements_usd": replacement_pv,
        "discounted_total_usd": total_pv,
        "cost_usd_per_liter_if_assumptions_hold": total_pv / water_pv,
        "assumed_comparator_usd_per_liter": comparator,
        "maximum_initial_capital_for_parity_usd": comparator * water_pv - operating_pv - replacement_pv,
        "yield_sensitivity": [],
        "scope": "Purely conditional arithmetic, not a quote, measured cost or evidence of potable output. Uses constant annual yield and expenses; include all site-specific capital, treatment, financing, labor, testing, maintenance and disposal costs before comparison. Energy, productivity, service life and comparator are unverified inputs.",
    }
    for q in s["sensitivity_daily_product_liters"]:
        if q <= 0:
            raise ValueError("sensitivity outputs must be positive")
        results["yield_sensitivity"].append({"daily_liters": q,
                                              "cost_usd_per_liter": total_pv / (days * q * annuity)})
    return results


def main():
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument("--scenario", type=Path, default=ROOT / "economics_example.json")
    ap.add_argument("--output", type=Path, default=ROOT / "economics_screen_example.json")
    args = ap.parse_args()
    scenario = json.loads(args.scenario.read_text(encoding="utf-8"))
    result = calculate(scenario)
    args.output.write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
    print(json.dumps(result, indent=2))


if __name__ == "__main__":
    main()
