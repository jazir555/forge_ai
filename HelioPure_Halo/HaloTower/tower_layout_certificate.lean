import Std

/- Finite coordinate checks for the tower's seven cell centres. All values are
   integer micrometres. These statements do not formalize CAD geometry,
   fluid paths, heat transfer, water quality or structural safety. -/

structure Point where
  x : Int
  z : Int

def centres : List Point :=
  [{x := 0, z := 0}, {x := 80000, z := 0},
   {x := 40000, z := 69282}, {x := -40000, z := 69282},
   {x := -80000, z := 0}, {x := -40000, z := -69282},
   {x := 40000, z := -69282}]

def squaredDistance (a b : Point) : Int :=
  (a.x - b.x) ^ 2 + (a.z - b.z) ^ 2

def pairwiseSeparated (minimum : Int) : List Point → Bool
  | [] => true
  | p :: rest =>
      rest.all (fun q => decide (minimum ^ 2 ≤ squaredDistance p q)) &&
        pairwiseSeparated minimum rest

def insideCentreRadius (maximum : Int) : List Point → Bool
  | [] => true
  | p :: rest =>
      decide (squaredDistance p {x := 0, z := 0} ≤ maximum ^ 2) &&
        insideCentreRadius maximum rest

theorem seven_centres : centres.length = 7 := by decide
theorem centres_separated_at_least_79999_um :
    pairwiseSeparated 79999 centres = true := by decide
theorem centres_within_80000_um :
    insideCentreRadius 80000 centres = true := by decide

#print axioms seven_centres
#print axioms centres_separated_at_least_79999_um
#print axioms centres_within_80000_um
