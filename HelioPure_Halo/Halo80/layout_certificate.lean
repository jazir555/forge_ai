import Std

/- Finite projected gel-face checks for the modeled Halo80 arrangement.
   Coordinates are integer micrometres. The central rectangle is a conservative
   envelope for the seven Ø72 mm gel faces, not the whole central assembly.
   These statements do not prove efficiency, thermodynamics or structural safety. -/

structure Rect where
  xmin : Int
  xmax : Int
  zmin : Int
  zmax : Int

def separated (a b : Rect) : Bool :=
  decide (a.xmax ≤ b.xmin ∨ b.xmax ≤ a.xmin ∨ a.zmax ≤ b.zmin ∨ b.zmax ≤ a.zmin)

def allSeparated : List Rect → Bool
  | [] => true
  | p :: rest => rest.all (fun q => separated p q) && allSeparated rest

def gelEnvelopes : List Rect :=
  [{xmin := -120000, xmax := 120000, zmin := -120000, zmax := 120000},
   {xmin := 284000, xmax := 562000, zmin := -171000, zmax := 171000},
   {xmin := -562000, xmax := -284000, zmin := -171000, zmax := 171000},
   {xmin := -171000, xmax := 171000, zmin := 234000, zmax := 512000},
   {xmin := -171000, xmax := 171000, zmin := -512000, zmax := -234000}]

theorem projected_gel_envelopes_disjoint : allSeparated gelEnvelopes = true := by decide
theorem five_gel_regions : gelEnvelopes.length = 5 := by decide

/- The arithmetic bounds are conditional on supplied conservative core-area
   bounds in mm². They do not independently formalize pi or CAD geometry. -/
theorem gel_area_more_than_fourteenfold (coreArea : Nat) (h : coreArea ≤ 28512) :
    14 * coreArea < coreArea + 4 * (274 * 342) := by omega

theorem aperture_more_than_sixfold (coreAperture : Nat) (h : coreAperture ≤ 80458) :
    6 * coreAperture < coreAperture + 4 * (300 * 350) := by omega

#print axioms projected_gel_envelopes_disjoint
#print axioms five_gel_regions
#print axioms gel_area_more_than_fourteenfold
#print axioms aperture_more_than_sixfold
