# Movement 0.2 migration

GDD §§4.1–4.4 replaces the legacy fixed duration with swipe-derived distance and speed.

| Legacy case | Disposition |
| --- | --- |
| EachDashCostsOneCharge | Covered by start correlation and charge tests. |
| SecondSwipeAcceptedDuringSlash | Buffered until dash completion; slash/combat integration belongs to PR-018B and combat. |
| SecondSwipeAcceptedMidDash | Covered by buffered release; no immediate direction reversal. |
| HitRefundsChargeCappedAtMax | Hits no longer refund; direct kill refund is capped, with combat wiring deferred. |
| LandingRestoresCharges | Landing no longer refills; fixed-step recharge replaces it. Landing belongs to PR-018B. |
| GravityPullsDownAfterDash | Gravity and post-dash carry belong to the PR-018B motor. |
| UnlimitedModeNeverRunsOut | Covered by staged unlimited mode and repeat dashes. |
| ZeroSwipeIsRejected | Covered by invalid buffered release. |

Swipe calibration 0.04–0.35 uses safe-area width; the 4% drag trigger uses screen width and needs device validation.
Final distance, speed, recharge and charge-mode preference need phone playtest. Input tuning owns drift and hold trials.
