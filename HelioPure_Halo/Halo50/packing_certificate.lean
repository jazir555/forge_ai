import Std

/-
  Halo50 cartridge layout certificate. Coordinates, radii and distances are
  integer micrometres. This verifies the actual finite CAD placement, independent
  of the 2026 infinite-lattice research result cited in the design report.
-/

def sq (v : Int) : Int := v * v

def centers : List (Int × Int) :=
  [(0, 0), (80000, 0), (40000, 69283), (-40000, 69283),
   (-80000, 0), (-40000, -69283), (40000, -69283)]

def farEnough (a b : Int × Int) : Bool :=
  decide (sq (a.1 - b.1) + sq (a.2 - b.2) ≥ (80000 : Int) * 80000)

def allPairsFarEnough : List (Int × Int) → Bool
  | [] => true
  | p :: rest => rest.all (fun q => farEnough p q) && allPairsFarEnough rest

def insidePlate (p : Int × Int) : Bool :=
  decide (sq p.1 + sq p.2 ≤ (86000 : Int) * 86000)

-- Ø78 mm cups are at least 80 mm center-to-center, leaving ≥2 mm nominal gap.
theorem nominal_clearance : allPairsFarEnough centers = true := by decide

-- Each center is ≤86 mm from the plate center; a 39 mm cup fits within R125 mm.
theorem cups_fit_support_plate : centers.all insidePlate = true := by decide

theorem seven_centers : centers.length = 7 := by decide

#print axioms nominal_clearance
#print axioms cups_fit_support_plate
#print axioms seven_centers

/- Conditional sizing certificate. If a and b are areas in units of 1/15000 m²,
   the example capture and condensation constraints give a ≥ 400 and b ≥ 500.
   The costs are 40 and 80 dollars per m². This proves an optimum of 56/15
   dollars for these assumed area costs, not for the whole product. -/
theorem conditional_cost_lower_bound (a b : Int) (ha : 400 ≤ a) (hb : 500 ≤ b) :
    56000 ≤ 40 * a + 80 * b := by omega

theorem conditional_cost_attained : 40 * (400 : Int) + 80 * 500 = 56000 := by decide
#print axioms conditional_cost_lower_bound
#print axioms conditional_cost_attained

def insideNearCenter (p : Int × Int) : Bool :=
  decide (sq p.1 + sq p.2 ≤ (81000 : Int) * 81000)

-- The locating collars have outside radius 39.8 mm; center spacing ≥80 mm
-- leaves at least 0.4 mm nominal clearance. Each center is within 81 mm.
theorem collars_have_clearance : allPairsFarEnough centers = true := by decide
theorem all_centers_within_81mm : centers.all insideNearCenter = true := by decide
#print axioms collars_have_clearance
#print axioms all_centers_within_81mm
