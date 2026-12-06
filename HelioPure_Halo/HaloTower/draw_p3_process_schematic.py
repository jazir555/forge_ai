"""Draw an unscaled, explicitly conceptual P3 process diagram."""
from pathlib import Path
import matplotlib
matplotlib.use("Agg")
import matplotlib.pyplot as plt
from matplotlib.patches import FancyBboxPatch, RegularPolygon, FancyArrowPatch

root = Path(__file__).resolve().parent
fig, ax = plt.subplots(figsize=(9.0, 10.5), dpi=180)
fig.patch.set_facecolor("#f6f7f3")
ax.set_facecolor("#f6f7f3")
ax.set_xlim(0, 10)
ax.set_ylim(0, 12)
ax.axis("off")
ink, muted = "#1d3838", "#536d68"
brine, clean, border = "#b26b3f", "#2492a3", "#a7bbb4"

def box(x, y, w, h, fc, ec=border, radius=.12, lw=1.2):
    ax.add_patch(FancyBboxPatch((x, y), w, h, boxstyle=f"round,pad=0.02,rounding_size={radius}",
                                facecolor=fc, edgecolor=ec, linewidth=lw))

def arrow(a, b, color, lw=2, style="-", scale=12, z=4):
    ax.add_patch(FancyArrowPatch(a, b, arrowstyle="-|>", mutation_scale=scale,
                                 linewidth=lw, linestyle=style, color=color, zorder=z))

ax.text(.45, 11.6, "HELIOPURE TOWER", fontsize=11, weight="bold", color=muted)
ax.text(.45, 11.14, "Gravity-fed process concept", fontsize=21, weight="bold", color=ink)
ax.text(.45, 10.75, "Eight honeycomb layers · one bottom collection tank", fontsize=10.5, color=muted)

box(3.05, 9.72, 3.7, .66, "#e3eeee")
ax.text(4.9, 10.05, "RAW SEAWATER FEED", ha="center", va="center", fontsize=11, weight="bold", color=ink)

stage_x, stage_w = 3.05, 3.7
ys = [9.08 - .82*i for i in range(8)]
arrow((6.51, 9.72), (6.51, ys[0]+.55), brine, 2.3)
for i, y in enumerate(ys):
    box(stage_x, y, stage_w, .56, "#e3ebe5", radius=.07)
    ax.text(3.19, y+.40, f"{8-i:02d}", fontsize=9, color=muted, va="center", weight="bold")
    # Seven hexagonal envelopes suggest the parallel cells without pretending
    # that this is a scale drawing of the solids.
    cx, cy, r = 4.87, y+.31, .072
    for dx, dy in [(0,0),(.16,0),(-.16,0),(.08,.135),(-.08,.135),(.08,-.135),(-.08,-.135)]:
        ax.add_patch(RegularPolygon((cx+dx, cy+dy), 6, radius=r, orientation=.523599,
                                   facecolor="#ced9c9", edgecolor="#748c7b", linewidth=.65, zorder=3))
    start, end = (6.53, 3.28) if i % 2 == 0 else (3.28, 6.53)
    arrow((start, y+.10), (end, y+.10), brine, 1.4, scale=9)
    if i < 7:
        next_y = ys[i+1]
        arrow((end, y+.07), (end, next_y+.52), brine, 1.6, scale=9)
    # The dashed line denotes proposed condensation, not a verified barrier.
    ax.plot([6.78, 7.45], [y+.40, y+.40], color=clean, linewidth=1.1, linestyle=(0,(3,3)))

ax.plot([7.45, 7.45], [ys[0]+.4, 2.05], color=clean, linewidth=2.3)
ax.plot([7.61, 7.61], [ys[0]+.4, 2.05], color=clean, linewidth=2.3)
arrow((7.53, 2.05), (6.58, 1.43), clean, 2.1)
box(3.05, .78, 3.7, .68, "#deeff0")
ax.text(4.9, 1.12, "BOTTOM PRODUCT TANK", ha="center", va="center", fontsize=11, weight="bold", color=ink)
ax.plot([6.53, 7.28], [ys[-1]+.1, ys[-1]+.1], color=brine, linewidth=2.0)
arrow((7.76, ys[-1]+.1), (8.2, ys[-1]+.1), brine, 2.0)
ax.text(8.27, ys[-1]+.1, "Brine outlet", va="center", fontsize=10.5, color=brine)

ax.text(.55, 8.4, "STEPPED LAYERS", fontsize=10, weight="bold", color=ink, va="top")
ax.text(.55, 8.07, "Seven cells in parallel\nin each layer", fontsize=10, color=muted, linespacing=1.45, va="top")
ax.text(.55, 5.95, "MICROCHANNELS", fontsize=10, weight="bold", color=ink, va="top")
ax.text(.55, 5.62, "Distribute saline water;\nthey do not remove\ndissolved sodium alone.", fontsize=10, color=muted, linespacing=1.4, va="top")
ax.text(7.78, 7.95, "PROPOSED\nCONDENSATE", fontsize=10, weight="bold", color=ink, linespacing=1.4, va="top")
ax.text(7.78, 7.23, "Vapor barrier and\ncondensers require\nvalidation.", fontsize=10, color=muted, linespacing=1.4, va="top")
ax.text(.55, 2.60, "HEAT + COOLING", fontsize=10, weight="bold", color=ink, va="top")
ax.text(.55, 2.27, "Required; not yet\nengineered in the model.", fontsize=10, color=muted, linespacing=1.4, va="top")
ax.text(.45, .18, "CONCEPT ONLY  ·  Joints are unsealed  ·  Not suitable for drinking water", fontsize=9.5,
        weight="bold", color="#87563b")
fig.subplots_adjust(left=.03, right=.97, top=.98, bottom=.02)
for extension in ("png", "svg"):
    fig.savefig(root / "views" / f"p3_process_schematic.{extension}", facecolor=fig.get_facecolor())
