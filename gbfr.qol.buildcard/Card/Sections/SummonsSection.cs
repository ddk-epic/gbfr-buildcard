using gbfr.qol.buildcard.Card;
using gbfr.qol.buildcard.Core;
using gbfr.qol.buildcard.Game;
using gbfr.qol.buildcard.Interop.Game;
using gbfr.qol.buildcard.Model;
using gbfr.qol.buildcard.Sources;

namespace gbfr.qol.buildcard.Card.Sections;

// Fills the summon cells.
public unsafe class SummonsSection : ICardSection, IFeature
{
    // an id no inventory summon has
    private const uint PlaceholderId = uint.MaxValue;

    private readonly UiTree _tree;
    private readonly GameApi _api;

    // SetSummonInfo(SummonInfo, summon record, 1 for the record's summon skin)
    private delegate* unmanaged<nint, SummonSlot*, int, void> _setSummonInfo;
    private delegate* unmanaged<nint, void> _clearSummonInfo;

    public SummonsSection(UiTree tree, GameApi api)
    {
        _tree = tree;
        _api = api;
    }

    public Capability[] Requires => [_api.SetSummonInfo, _api.ClearSummonInfo, _api.SummonInfoVtable];

    public void Start()
    {
        _setSummonInfo = (delegate* unmanaged<nint, SummonSlot*, int, void>)_api.SetSummonInfo.Address;
        _clearSummonInfo = (delegate* unmanaged<nint, void>)_api.ClearSummonInfo.Address;
    }

    public void Write(IReadOnlyDictionary<int, UiObject> objects, BuildCard card)
    {
        for (int i = 0; i < card.Summons.Length; i++)
        {
            if (_setSummonInfo == null
                || _tree.FindComponent(objects[CardLayout.Summons.Slots[i]], _api.SummonInfoVtable) is not { } summonInfo)
                continue;
            if (card.Summons[i] is not { } slot)
            {
                _clearSummonInfo(summonInfo.Address);
                continue;
            }
            if (slot.Id == 0)
                slot = slot with { Id = PlaceholderId };
            _setSummonInfo(summonInfo.Address, &slot, 1);
        }
    }
}
