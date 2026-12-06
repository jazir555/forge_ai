"""Plot the conditional P3 stage flow screen, not measured performance."""
import json
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt

root = Path(__file__).resolve().parent
data = json.loads((root / "hydraulic_network_p3_screen.json").read_text(encoding="utf-8"))
flows = data["cell_flows_l_h"]
target = data["candidate_balancing_screen"]["ideal_equal_flow_l_h_per_cell"]
fig, ax = plt.subplots(figsize=(8.8, 5.0), dpi=200)
fig.patch.set_facecolor("#f6f7f3")
ax.set_facecolor("#f6f7f3")
bars = ax.bar(range(1, 8), flows, color="#367f84", width=.65, zorder=3)
ax.axhline(target, color="#a05a37", linestyle=(0, (5, 4)), linewidth=1.5,
           label=f"Equal split: {target:.2f} L/h")
for bar, value in zip(bars, flows):
    near_line = value < target and target - value < .08
    ax.text(bar.get_x() + bar.get_width()/2, value - .05 if near_line else value + .025,
            f"{value:.2f}", ha="center", va="center", fontsize=10,
            color="#ffffff" if near_line else "#263c3b")
ax.set_xticks(range(1, 8), [f"Cell {i}" for i in range(1, 8)])
ax.set_ylim(0, 1.12)
ax.set_ylabel("Modeled feed through each cell (L/h)")
ax.grid(axis="y", color="#d9e0da", zorder=0)
ax.spines[["top", "right", "left"]].set_visible(False)
ax.spines["bottom"].set_color("#c7d2ce")
ax.tick_params(axis="both", length=0, pad=6, colors="#405652")
ax.legend(frameon=False, loc="upper right")
fig.text(.08, .94, "P3 manifold: preliminary flow distribution", fontsize=15,
         fontweight="bold", color="#1d3838")
fig.text(.08, .885, "Idealized one-stage calculation · 5 L/h total feed", fontsize=10.5,
         color="#526c68")
fig.text(.08, .025, "Not measured: excludes leaks, air, fouling, wick bypass and connection losses.",
         fontsize=9, color="#526c68")
fig.subplots_adjust(left=.08, right=.97, bottom=.16, top=.80)
fig.savefig(root / "views" / "p3_flow_screen.png", facecolor=fig.get_facecolor())
