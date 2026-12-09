# Enchantment upgrades and quality rerolls

Status marks as in 00-overview.md; `VL-nnn` points to `docs/verification-log.md`.

## Upgrades

| Fact | Status |
|---|---|
| .0→.1 uses runes, .1→.2 souls, .2→.3 relics, all of the item's tier | V (dump + 4 guides; VL-501) |
| The count per step is the `<upgraderequirements>` of the target enchantment in `items.xml` | V (VL-501) |
| **.3→.4 is impossible.** .4 items can only be crafted | V: no level-4 enchantment in the dump has upgrade requirements (0 of 4,706), and the wiki agrees (VL-502) |
| Quality is kept when upgrading | V (Albion Free Market, all4albion, albiononlinegrind; VL-503) |
| Tools (including fishing rods and Avalonian tools) and mounts have no enchantments, so they cannot be upgraded | V (dump) |
| Silver cost besides the materials | **U.** The dump has no silver field on upgrades and no guide mentions a fee (VL-504, ASK 5e) |
| Where it is done | **Conflicting:** the Artifact Foundry (wiki, albiononlinegrind, all4albion) or the item's crafting station (Albion Free Market). It only matters if that place charges a fee (VL-504, ASK 5e) |

Example from the dump, T6 Broadsword:

```xml
<enchantment enchantmentlevel="1"> … <upgraderequirements><upgraderesource uniquename="T6_RUNE" count="288" /></upgraderequirements>
<enchantment enchantmentlevel="2"> … <upgraderesource uniquename="T6_SOUL" count="288" />
<enchantment enchantmentlevel="3"> … <upgraderesource uniquename="T6_RELIC" count="288" />
<enchantment enchantmentlevel="4"> … (no upgraderequirements)
```

Count per step; the same count applies to runes, souls and relics:

| Item kind | Per step |
|---|---|
| One-handed weapon | 288 |
| Two-handed weapon, Shapeshifter Staffs included | 384 |
| Chest armor, bags (Satchel of Insight included), gatherer armor | 192 |
| Helmet, shoes, off-hand, cape; gatherer helmet, shoes, backpack | 96 |

Always read the count from the dump; this table is a sanity check, not an input. One special item, `T6_CD_DUNGEONWEAPON`, uses 72.

```
upgradeCost(e → e+1) = count × Acquire(material of step e→e+1)   (+ silver fee, if ASK 5e finds one)
```

## Quality rerolls

| Fact | Status |
|---|---|
| Done at the **Repair Station**, "Reroll Quality" tab | V (wiki, all4albion; VL-505) |
| Cost = item value × G × m(current quality), with m = 4.4 (Normal), 5.5 (Good), 6.6 (Outstanding), 27.5 (Excellent) | m: V (`gamedata.xml` `RerollQuality` + Albion Free Market). G: **U, ASK 5d** (VL-506) |
| A Masterpiece cannot be rerolled | V (dump) |
| **Quality never drops.** Every attempt costs silver, even when the quality stays the same | V (dump: no lower outcomes; Albion Free Market; wiki; VL-507) |
| Odds per attempt: the table below | V (dump + Albion Free Market; VL-507) |

Odds per attempt (`gamedata.xml` `RerollQualityChances`; see 09-game-constants.md):

| From | Same | → Good | → Outstanding | → Excellent | → Masterpiece |
|---|---|---|---|---|---|
| Normal | 0% | 80% | 15% | 4.95% | 0.05% |
| Good | 30% | — | 60% | 9.925% | 0.075% |
| Outstanding | 50% | — | — | 49.9% | 0.1% |
| Excellent | 99.5% | — | — | — | 0.5% |

**G is a per-server multiplier that changes over time** (the wiki ties it to "Global Discount" and "Gold Market Stabilization"). It is not in the dumps. Albion Free Market's example uses 1.156 (Americas, 2026-09-19) and warns not to assume 1. Derive it from one in-game quote: `G = quotedCost / (IV × m(q))`. Two quotes at different qualities also confirm the m ratio (ASK 5d). It may be the same multiplier as the Travel Planner's (06), but that is not established.

### Expected reroll cost (derived; test oracles for Phase 3)

Solving the chain above for the expected silver to reach at least a target quality, in units of `IV × G`:

| From \ to at least | Good | Outstanding | Excellent | Masterpiece |
|---|---|---|---|---|
| Normal | 4.400 | 10.686 | 21.717 | ≈ 5,505 |
| Good | — | 7.857 | 19.171 | ≈ 5,504 |
| Outstanding | — | — | 13.200 | ≈ 5,502 |
| Excellent | — | — | — | 5,500 |

```
E[q] = 0                                                   when q ≥ target
E[q] = (m(q) + Σ_{q' > q} P(q → q') × E[q']) / (1 − P(q → q))   otherwise
```

**Rerolling to Masterpiece is never worth it** (about 5,500 × IV × G expected).

## Ordering: reroll first, then upgrade (V, VL-508)

Quality survives upgrades, and IV grows with each enchantment level, because enchanted materials double in value. So a reroll at .0 costs much less than the same reroll at .3. The Albion Free Market upgrade calculator and albionprofitforge both say "reroll first, then upgrade". This is why `Acquire` (HANDOFF §7.1) evaluates rerolls at the lowest enchantment on the path.
