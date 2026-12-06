import Std

/- Eight-stage LP dual certificate, in microliters/day. This checks only
   the logical consequence of the supplied upper bounds. It does not establish
   that any area, flux limit, geometry or physical device satisfies them. -/
theorem sum_of_eight_caps
    (y₀ y₁ y₂ y₃ y₄ y₅ y₆ y₇ u₀ u₁ u₂ u₃ u₄ u₅ u₆ u₇ : Nat)
    (h₀ : y₀ ≤ u₀) (h₁ : y₁ ≤ u₁) (h₂ : y₂ ≤ u₂) (h₃ : y₃ ≤ u₃)
    (h₄ : y₄ ≤ u₄) (h₅ : y₅ ≤ u₅) (h₆ : y₆ ≤ u₆) (h₇ : y₇ ≤ u₇) :
    y₀ + y₁ + y₂ + y₃ + y₄ + y₅ + y₆ + y₇ ≤
      u₀ + u₁ + u₂ + u₃ + u₄ + u₅ + u₆ + u₇ := by omega

/- Hypothetical example: each stage is bounded by 745,080 microliters/day,
   from seven cells with <=2661 mm² each, a <=5 L/m²/hour flux and 8 hours.
   If those caps hold, a 10 L/day target is impossible under the model. -/
theorem illustrative_10_liter_target_excluded
    (y₀ y₁ y₂ y₃ y₄ y₅ y₆ y₇ : Nat)
    (h₀ : y₀ ≤ 745080) (h₁ : y₁ ≤ 745080)
    (h₂ : y₂ ≤ 745080) (h₃ : y₃ ≤ 745080)
    (h₄ : y₄ ≤ 745080) (h₅ : y₅ ≤ 745080)
    (h₆ : y₆ ≤ 745080) (h₇ : y₇ ≤ 745080) :
    y₀ + y₁ + y₂ + y₃ + y₄ + y₅ + y₆ + y₇ < 10000000 := by omega

#print axioms sum_of_eight_caps
#print axioms illustrative_10_liter_target_excluded
