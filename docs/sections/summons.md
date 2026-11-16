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
2. `SummonsSection` calls `SetSummonInfo` for every slot with the cell's `SummonInfo` component, found by its RTTI
   vtable (`.?AVSummonInfo@component@ui@@`), and the summon id, 0 for an empty slot.
3. The cell's `SummonInfo` lists `loc_item01`, holding the band, name and art, and the trait and equip bonus rows in
   `Sets`, which `SetSummonInfo` hides for an empty slot.

### Another player's summons

Another player's slots hold the summon key, trait and equip bonus keys and levels, and summon id 0. For such a slot,
`SummonsSection` writes the slot's fields except the id and `+0x18` over the first record of the summon inventory,
calls `SetSummonInfo` with that record's id, and writes the record back. With no record in the inventory, the cell is
empty.

The card's cells reference none of the objects `SetSummonInfo` fills from the summon id (`+0x1E8`, `+0x208`, `+0x248`,
`+0x358`), so only the record's fields show.

## SummonInfo

| Offset | Field | Filled slot | Empty slot |
|---|---|---|---|
| `+0x20` | `Sets` | shown | hidden |
| `+0x38` | `Empties` | hidden | shown |
| `+0x188` | `_5D33A08E`, the trait's `SkillInfo` | filled | unchanged |
| `+0x1A8` | `F58112CE`, the equip bonus's `LimitBonusInfo` | filled | unchanged |

The summon menu's `summon_info01` lists its info body in `Sets` and its empty placeholder in `Empties`.

## Runtime data

### Summon

Four summons at `chara+0x5DD8`, 0x1C bytes each.

| Offset | Data |
|---|---|
| `+0x00` | summon key |
| `+0x04` | summon id, passed to `SetSummonInfo` |
| `+0x08` | trait key |
| `+0x0C` | equip bonus key |
| `+0x10` | trait level |
| `+0x14` | equip bonus level |
| `+0x18` | unknown |

### Summon inventory

A global pointer, loaded by the `mov rdi, [rip + disp32]` at `SetSummonInfo+0x11`, holds the summon inventory: an MSVC
`unordered_map` from summon id to a record with the summon's layout above, its list head node at `+0xE6F0`, its buckets
at `+0xE700` and its bucket mask at `+0xE718`. A list node holds the next node at `+0x00`, the summon id at `+0x10` and
the record pointer at `+0x18`. `SetSummonInfo` looks the summon id up in it.

### Game functions

| Function | Effect |
|---|---|
| `SetSummonInfo(SummonInfo, summon id)` | Fills a summon cell, its trait and equip bonus rows included; for an unknown id, 0 included, hides `Sets` and shows `Empties`. |
