import Std

/- Coordinate arithmetic for an eight-stage alternating T5 tower.
   Units are micrometres. The results are conditional on the declared CAD
   positions and do not prove watertight joints, flow, heat or water safety. -/
structure P3Point where
  x : Int
  z : Int
  deriving DecidableEq

def feedPort : P3Point := {x := -108000, z := -81000}
def rejectPort : P3Point := {x := 108000, z := 81000}
def productA : P3Point := {x := 0, z := 128000}
def productB : P3Point := {x := 0, z := -128000}

def rotateStage (n : Nat) (p : P3Point) : P3Point :=
  if n % 2 = 0 then p else {x := -p.x, z := -p.z}

def stageBedElevation (n : Nat) : Int := 308000 + 73000 * (Int.ofNat n)

def adjacentStagesAlign (n : Nat) : Bool :=
  decide (rotateStage n feedPort = rotateStage (n + 1) rejectPort) &&
  decide (stageBedElevation n + 65000 = stageBedElevation (n + 1) - 8000)

theorem seven_interstage_brine_joints_align :
    (List.range 7).all adjacentStagesAlign = true := by decide

theorem top_feed_location_matches :
    rotateStage 7 feedPort = {x := 108000, z := 81000} ∧
    stageBedElevation 7 + 65000 = 884000 := by decide

theorem bottom_reject_location_matches :
    rotateStage 0 rejectPort = {x := 108000, z := 81000} ∧
    stageBedElevation 0 - 8000 = 300000 := by decide

theorem product_columns_exchange_on_odd_stages :
    rotateStage 1 productA = productB ∧ rotateStage 1 productB = productA := by decide

theorem riser_reaches_top_of_upper_back_cover :
    (List.range 7).all (fun n =>
      decide (stageBedElevation n + 67000 = stageBedElevation (n+1) - 6000)) = true := by decide

theorem product_coupling_straddles_butt_joint :
    (List.range 7).all (fun n =>
      decide (stageBedElevation n + 65000 = stageBedElevation (n+1) - 8000) &&
      decide (stageBedElevation n + 64000 < stageBedElevation n + 65000) &&
      decide (stageBedElevation n + 65000 < stageBedElevation n + 66000)) = true := by decide

theorem nominal_gland_diameters_match :
    2 * (1600 : Int) = 3200 ∧ 2 * (2200 : Int) = 4400 := by decide

#print axioms seven_interstage_brine_joints_align
#print axioms top_feed_location_matches
#print axioms bottom_reject_location_matches
#print axioms product_columns_exchange_on_odd_stages
#print axioms riser_reaches_top_of_upper_back_cover
#print axioms product_coupling_straddles_butt_joint
#print axioms nominal_gland_diameters_match
