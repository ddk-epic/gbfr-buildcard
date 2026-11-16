using Reloaded.Hooks.Definitions;

using gbfr.qol.buildcard.Core;
using gbfr.qol.buildcard.Interop.Game;

using IReloadedHooks = Reloaded.Hooks.ReloadedII.Interfaces.IReloadedHooks;

namespace gbfr.qol.buildcard.Sources;

// Another player's character: its origin test and what the game needs to fill its weapon.
public unsafe class RemoteChara : IFeature
{
    // chara's weapon inventory id
    private const int WeaponId = 0x50;

    // in the chara's weapon
    private const int WeaponKey = 0x04;

    // an id no inventory weapon has
    private const uint PlaceholderWeaponId = uint.MaxValue;

    // in the chara's weapon
    private const int Transcendence = 0x40;

    // WeaponUpgradeStatus results
    private const int NotOwnedStatus = 2;
    private const int TranscendenceStatus = 6;
    private const int TranscendenceCompleteStatus = 7;

    private const int MaxTranscendence = 7;

    // in the chara's weapon
    private const int TraitSlots = 0xA4;
    private const int TraitSlotCount = 5;
    private const int TraitSlotSize = 8;

    private const uint UnboundMasterKey = 0x79027FC8;

    // in the chara
    private const int MasterLevel = 0x5B60;

    // in the chara
    private const int Origin = 0x5EAC;

    private delegate int WeaponUpgradeStatus(nint manager, uint weaponKey);
    private IHook<WeaponUpgradeStatus>? _statusHook;

    // another player's weapon while the game fills it
    [ThreadStatic]
    private static byte* _remoteWeapon;

    private readonly IReloadedHooks _hooks;
    private readonly GameApi _api;

    public RemoteChara(IReloadedHooks hooks, GameApi api)
    {
        _hooks = hooks;
        _api = api;
    }

    public Capability[] Requires => [];

    public Capability[] Optional => [_api.WeaponUpgradeStatus];

    public void Start()
    {
        if (_api.WeaponUpgradeStatus.Found)
            _statusHook = _hooks.CreateHook<WeaponUpgradeStatus>(WeaponUpgradeStatusImpl, _api.WeaponUpgradeStatus.Address).Activate();
    }

    public static bool Is(nint chara) => *(byte*)(chara + Origin) is 4 or 5;

    // Prepares another player's weapon as a local one
    public static WeaponPatch PrepareWeapon(nint chara)
    {
        if (chara == 0 || !Is(chara))
            return default;
        uint* weaponId = (uint*)(chara + WeaponId);
        if (*weaponId != 0)
            return default;
        int emptySlots = MarkEmptyTraitSlots((byte*)weaponId);
        int* unboundMaster = UnboundMasterLevel((byte*)weaponId);
        int previousLevel = unboundMaster == null ? 0 : *unboundMaster;
        if (unboundMaster != null)
            *unboundMaster = *(int*)(chara + MasterLevel);
        *weaponId = PlaceholderWeaponId;
        _remoteWeapon = (byte*)weaponId;
        return new WeaponPatch(weaponId, emptySlots, unboundMaster, previousLevel);
    }

    // Gives another player's weapon an upgrade status from its own transcendence
    public static int? UpgradeStatus(uint weaponKey)
    {
        byte* weapon = _remoteWeapon;
        if (weapon == null || weaponKey != *(uint*)(weapon + WeaponKey))
            return null;
        int transcendence = *(int*)(weapon + Transcendence);
        if (transcendence >= MaxTranscendence)
            return TranscendenceCompleteStatus;
        return transcendence > 0 ? TranscendenceStatus : NotOwnedStatus;
    }

    // The slot when it has a key
    public static SummonSlot? Summon(SummonSlot slot) => slot.Key is not (0 or TextTable.EmptyIdHash) ? slot : null;

    private int WeaponUpgradeStatusImpl(nint manager, uint weaponKey) =>
        UpgradeStatus(weaponKey) ?? _statusHook!.OriginalFunction(manager, weaponKey);

    // Sets no trait in slots with key 0, returning them as bits
    private static int MarkEmptyTraitSlots(byte* weapon)
    {
        int slots = 0;
        for (int i = 0; i < TraitSlotCount; i++)
        {
            uint* key = (uint*)(weapon + TraitSlots + i * TraitSlotSize);
            if (*key != 0)
                continue;
            *key = TextTable.EmptyIdHash;
            slots |= 1 << i;
        }
        return slots;
    }

    // Sets key 0 back in the given trait slots
    private static void ClearEmptyTraitSlots(byte* weapon, int slots)
    {
        for (int i = 0; i < TraitSlotCount; i++)
            if ((slots & 1 << i) != 0)
                *(uint*)(weapon + TraitSlots + i * TraitSlotSize) = 0;
    }

    private static int* UnboundMasterLevel(byte* weapon)
    {
        for (int i = 0; i < TraitSlotCount; i++)
        {
            byte* slot = weapon + TraitSlots + i * TraitSlotSize;
            if (*(uint*)slot == UnboundMasterKey)
                return (int*)(slot + sizeof(uint));
        }
        return null;
    }

    // Undoes PrepareWeapon on dispose
    public ref struct WeaponPatch
    {
        private readonly uint* _weaponId;
        private readonly int _emptySlots;
        private readonly int* _unboundMaster;
        private readonly int _previousLevel;

        internal WeaponPatch(uint* weaponId, int emptySlots, int* unboundMaster, int previousLevel)
        {
            _weaponId = weaponId;
            _emptySlots = emptySlots;
            _unboundMaster = unboundMaster;
            _previousLevel = previousLevel;
        }

        public void Dispose()
        {
            if (_weaponId == null)
                return;
            _remoteWeapon = null;
            *_weaponId = 0;
            if (_unboundMaster != null)
                *_unboundMaster = _previousLevel;
            ClearEmptyTraitSlots((byte*)_weaponId, _emptySlots);
        }
    }
}
