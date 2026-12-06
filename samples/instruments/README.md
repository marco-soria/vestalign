# Instrument universe sample (Vanguard, snapshot 2026-12-05)

`vanguard-sample-2026-12-05.json` holds 37 Vanguard mutual funds and ETFs used to seed the catalog (ADR-0007).
Educational demo only: VestAlign is not affiliated with or endorsed by The Vanguard Group. Data is a dated snapshot
of public information and is refreshed manually; the app never calls Vanguard's internal endpoints.

## Coverage
| Vanguard risk level | Count | Instruments |
| --- | --- | --- |
| 1 | 5 | VMFXX, VUSXX (money market); VGSH, BSV, VTIP (short-term bonds) |
| 2 | 6 | BND, BNDX, VGIT, VCIT (core bonds); VASIX (LifeStrategy 20/80); VTINX (Target Retirement Income) |
| 3 | 7 | VGLT (long Treasuries); VSCGX, VSMGX (LifeStrategy 40/60, 60/40); VWINX, VWELX (Wellesley, Wellington); VBIAX (Balanced Index); VTHRX (Target 2030) |
| 4 | 13 | VASGX (LifeStrategy 80/20); VFORX, VFIFX, VTTSX (Target 2040/2050/2060); VTI, VOO, VUG, VTV, VIG, VYM, ESGV, VT; VNQ (real estate) |
| 5 | 6 | VXUS, VEA, VWO (international); VB (small cap); VGT, VHT (sectors) |

Excluded on purpose: tax-exempt funds (no tax question in v1), duplicate share classes of the same portfolio
(VWIAX, VTSAX, VFIAX), closed funds.

## Fields
| Field | Origin | Meaning |
| --- | --- | --- |
| `ticker`, `vanguardFundId`, `name`, `vehicle` | Vanguard | Identity; `vehicle` is `ETF` or `MutualFund` |
| `assetClass` | Derived from Vanguard style | `Cash`, `FixedIncome`, `MultiAsset`, `Equity` |
| `vanguardStyle`, `vanguardType`, `vanguardCategory`, `managementStyle` | Vanguard | Classification (category drives the one-per-category shortlist rule) |
| `expenseRatioPercent`, `expenseRatioAsOf` | Vanguard | Percent, e.g. `0.03` = 0.03 % |
| `vanguardRiskLevel` | Vanguard | Risk/reward scale 1 (less) to 5 (more) |
| `minimumInitialInvestmentUsd` | Vanguard | 0 for ETFs; informational only in v1 |
| `inceptionDate` | Vanguard | ISO date |
| `horizonClass` | VestAlign | Mapped to a minimum horizon by the catalog policy (baseline section 4) |
| `equitySharePercent` | VestAlign (from the fund name or stated policy) | Fixed allocation funds only; drives the primary pick |
| `targetYear` | VestAlign (from the fund name) | Target-date funds only |
| `profileUrl`, `literatureUrl`, `summaryProspectusUrl` | Vanguard | Public pages; the summary prospectus URL is the only one the app may fetch |

## Refreshing
1. Planner session: re-read the fund list and literature pages, write a new dated file, never edit an old one.
2. Brief: add the new file. It is embedded in `VestAlign.Infrastructure`, and the API imports the newest file (by the
   date in its name, which must equal its `snapshotDate`) at startup, after migrations and under the same advisory
   lock, when it is newer than the last import. Tickers are upserted; an instrument missing from the new file is
   deactivated, never deleted; an instrument an admin deactivated stays inactive; each import writes a
   `catalog_snapshots` row. Recommendation snapshots keep the old values. An invalid file fails the API start.
