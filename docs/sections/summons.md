# Summons

The build card's summons section, `bc_smn` in `status01`. It shows the character's four summon slots as cells in a
2×2 grid. The layout is built by `tools/build/steps/status01/summons.py`; the cells are filled at runtime by
`SummonsSection`.

## Display

Each cell, `bc_smn_0` to `bc_smn_3`, is a copy of the summon list's slot: the summon's name on its band, the summon's
art, and the summon's trait and equip bonus rows, the trait's level after its name. An empty slot is blank.

The art sits under `bc_smn_art`, a mask with `bc_smn_art_mask` over the cell's last third, the summon's icon centred
on it.

`CardLayout.Summons.Slots` holds the four cells' Ids.

## Implementation

1. `CharaSnapshot.Decode` reads each slot as a `SummonSlot`. A slot is empty when its summon id is 0, or for another
   player's character when its summon key is 0 or `0x887AE0B0` (`RemoteChara.Summon`).
2. `SummonsSection` finds each cell's `SummonInfo` component by its RTTI vtable (`.?AVSummonInfo@component@ui@@`). It
   calls `SetSummonInfo` with the component and the slot's record for a filled slot, and `ClearSummonInfo` for an empty
   one.
3. The cell's `SummonInfo` lists `loc_item01`, holding the band, name and art, and the trait and equip bonus rows in
   `Sets`, which `ClearSummonInfo` hides.

### Another player's summons

Another player's slots hold full records with summon id 0. `SetSummonInfo` hides the equip bonus's icon and value when
the record's id is 0, so `SummonsSection` passes a copy of the record with the id `0xFFFFFFFF`, which no summon in the
inventory has.

The card's cells reference none of the objects `SetSummonInfo` fills from the summon id (`+0x218`, `+0x238`, `+0x278`),
so only the record's other fields show.

## SummonInfo

| Offset | Field | Filled slot | Empty slot |
|---|---|---|---|
| `+0x20` | `Sets` | shown | hidden |
| `+0x38` | `Empties` | hidden | shown |
| `+0x1B8` | `_5D33A08E`, the trait's `SkillInfo` | filled | unchanged |
| `+0x1D8` | `F58112CE`, the equip bonus's `LimitBonusInfo` | filled | unchanged |

The summon menu's `summon_info01` lists its info body in `Sets` and its empty placeholder in `Empties`.

## Runtime data

### Summon

Four summon records at `chara+0x5DE8`, 0x28 bytes each.

| Offset | Data |
|---|---|
| `+0x00` | summon key |
| `+0x04` | summon id in the summon inventory; 0 for another player's summon |
| `+0x08` | trait key |
| `+0x0C` | equip bonus key |
| `+0x10` | trait level |
| `+0x14` | equip bonus level |
| `+0x18` | unknown |
| `+0x1C` | passed to the summon's art |
| `+0x20`, `+0x24` | unknown |

### Game functions

| Function | Effect |
|---|---|
| `SetSummonInfo(SummonInfo, record, flag)` | Fills a summon cell from a summon record, its trait and equip bonus rows included. `flag` is 1 to pass the record's `+0x1C` to the art and 0 to pass the summon table's default. |
| `ClearSummonInfo(SummonInfo)` | Empties a summon cell: hides `Sets` and shows `Empties`. |
