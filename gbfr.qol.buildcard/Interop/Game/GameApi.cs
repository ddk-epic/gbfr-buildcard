using System.Drawing;

using NenTools.Reloaded.ScanManager.Interfaces;
using Reloaded.Mod.Interfaces;

using gbfr.qol.buildcard.Interop.Native;

namespace gbfr.qol.buildcard.Interop.Game;

// The game functions and vtables the mod uses.
public sealed class GameApi
{
    private const string SignatureGroup = "gbfr.qol.buildcard_er";

    // scalar deleting destructor
    private const int DestroyIndex = 7;
    private const string DestroyStart = "56 57 48 83 EC 28 ?? ?? ?? ?? ?? E8";
    private const int DestroyCall = 11;
    private const int ShowInfoIndex = 35;

    private const string ControllerType = ".?AVController@component@ui@@";
    private const string ControllerStatusBgType = ".?AVControllerStatusBg@component@ui@@";
    private const string ControllerStatusGuideType = ".?AVControllerStatusGuide@component@ui@@";
    private const string ControllerInformationSystemType = ".?AVControllerInformationSystem@component@ui@@";
    private const string ControllerInformationToastType = ".?AVControllerInformationToast@component@ui@@";
    private const string LoadWeaponPartyType = ".?AVLoadWeaponParty@icon@ui@@";
    private const string EnableSkinViewType = ".?AVEnableSkinView@action@fsm@ui@@";
    private const string SwapChainImplType = ".?AVSwapChainImpl@gpu@@";

    private readonly IScanManager _scanManager;
    private readonly Vtables _vtables;
    private readonly ILogger _logger;
    private int _pending = 1;  // the scans not found yet and the constructor

    // Signatures/gbfr.qol.buildcard_er.ini
    public readonly Capability FillCharacterStatus;
    public readonly Capability SetObjectActive;
    public readonly Capability TextComponentSetText;
    public readonly Capability TextLookup;
    public readonly Capability TextJoinLines;
    public readonly Capability TextFitLine;
    public readonly Capability TextSplitLine;
    public readonly Capability TextBuildGlyphs;
    public readonly Capability TextInsertGlyphs;
    public readonly Capability SetSkillBoardDescription;
    public readonly Capability MasteryPercent;
    public readonly Capability SetMasteryPercents;
    public readonly Capability SetOverMasteryLine;
    public readonly Capability SetSummonInfo;
    public readonly Capability ClearSummonInfo;
    public readonly Capability WeaponUpgradeStatus;
    public readonly Capability StartFlow;
    public readonly Capability EndFlow;
    public readonly Capability FindView;
    public readonly Capability OpenView;
    public readonly Capability CloseView;
    public readonly Capability SetCharacterDetailsFooter;
    public readonly Capability UpdateShortcutInput;
    public readonly Capability StatusL3Action;
    public readonly Capability PushInfo;

    public readonly Capability TextVtable;
    public readonly Capability SummonInfoVtable;
    public readonly Capability LimitBonusInfoVtable;
    public readonly Capability ControllerStatusBgVtable;

    public readonly Capability ControllerDestroy;

    // virtual functions
    public readonly Capability ControllerStatusBgSetUp;
    public readonly Capability ControllerStatusGuideSetUpPageArrows;
    public readonly Capability ControllerInformationSystemShowInfo;
    public readonly Capability ControllerInformationToastShowInfo;
    public readonly Capability LoadWeaponPartyIsOpen;
    public readonly Capability LoadWeaponPartyCollect;
    public readonly Capability EnableSkinViewApply;
    public readonly Capability SwapChainImplPresent;

    // Raised once every signature is found, on the thread that found the last one.
    public event Action? ScansFound;

    public bool AllScansFound => Volatile.Read(ref _pending) == 0;

    public GameApi(IScanManager scanManager, Vtables vtables, ILogger logger)
    {
        _scanManager = scanManager;
        _vtables = vtables;
        _logger = logger;

        FillCharacterStatus = Scan(nameof(FillCharacterStatus));
        SetObjectActive = Scan(nameof(SetObjectActive));
        TextComponentSetText = Scan(nameof(TextComponentSetText));
        TextLookup = Scan(nameof(TextLookup));
        TextJoinLines = Scan(nameof(TextJoinLines));
        TextFitLine = Scan(nameof(TextFitLine));
        TextSplitLine = Scan(nameof(TextSplitLine));
        TextBuildGlyphs = Scan(nameof(TextBuildGlyphs));
        TextInsertGlyphs = Scan(nameof(TextInsertGlyphs));
        SetSkillBoardDescription = Scan(nameof(SetSkillBoardDescription));
        MasteryPercent = Scan(nameof(MasteryPercent));
        SetMasteryPercents = Scan(nameof(SetMasteryPercents));
        SetOverMasteryLine = Scan(nameof(SetOverMasteryLine));
        SetSummonInfo = Scan(nameof(SetSummonInfo));
        ClearSummonInfo = Scan(nameof(ClearSummonInfo));
        WeaponUpgradeStatus = Scan(nameof(WeaponUpgradeStatus));
        StartFlow = Scan(nameof(StartFlow));
        EndFlow = Scan(nameof(EndFlow));
        FindView = Scan(nameof(FindView));
        OpenView = Scan(nameof(OpenView));
        CloseView = Scan(nameof(CloseView));
        SetCharacterDetailsFooter = Scan(nameof(SetCharacterDetailsFooter));
        UpdateShortcutInput = Scan(nameof(UpdateShortcutInput));
        StatusL3Action = Scan(nameof(StatusL3Action));
        PushInfo = Scan(nameof(PushInfo));

        TextVtable = Vtable(".?AVText@component@ui@@");
        SummonInfoVtable = Vtable(".?AVSummonInfo@component@ui@@");
        LimitBonusInfoVtable = Vtable(".?AVLimitBonusInfo@component@ui@@");
        ControllerStatusBgVtable = Vtable(ControllerStatusBgType);

        nint deletingDestroy = _vtables.Function(ControllerType, DestroyIndex, DestroyStart);
        ControllerDestroy = new($"{Vtables.ClassName(ControllerType)} destructor")
        {
            Address = deletingDestroy == 0 ? 0 : PeImage.CallTarget(deletingDestroy + DestroyCall)
        };
        // the controllers' shared setup
        ControllerStatusBgSetUp = Function(ControllerStatusBgType, 8, "41 57 41 56 56 57 53 48 83 EC 30");
        ControllerStatusGuideSetUpPageArrows = Function(ControllerStatusGuideType, 21,
            "56 57 48 83 EC 78 48 89 CE 48 81 C1 A0 01 00 00");
        ControllerInformationSystemShowInfo = Function(ControllerInformationSystemType, ShowInfoIndex,
            "55 41 57 41 56 41 55 41 54 56 57 53 48 81 EC 18 03 00 00");
        ControllerInformationToastShowInfo = Function(ControllerInformationToastType, ShowInfoIndex,
            "41 57 41 56 41 55 41 54 56 57 55 53 48 81 EC 78 01 00 00 48 89 D7");
        LoadWeaponPartyIsOpen = Function(LoadWeaponPartyType, 4, "48 8B 05 ?? ?? ?? ?? 48 8B 48 40 48 8B 50 48 48 39 D1");
        LoadWeaponPartyCollect = Function(LoadWeaponPartyType, 5, null);
        EnableSkinViewApply = Function(EnableSkinViewType, 9, "48 8B 05 ?? ?? ?? ?? 0F B6 51 30 88 90 0B 11 00 00");
        SwapChainImplPresent = Function(SwapChainImplType, 0,
            "55 41 57 41 56 41 55 41 54 56 57 53 48 81 EC ?? ?? ?? ?? 48 8D AC 24 ?? ?? ?? ?? 48 C7 45 ?? FE FF FF FF " +
            "48 89 CE 48 8B 49 08 8B 56 3C 48 8B 01 45 31 C0 FF 50 40");
        Resolve();
    }

    private Capability Scan(string name)
    {
        var capability = new Capability(name);
        Interlocked.Increment(ref _pending);
        _scanManager.AddScan(name, SignatureGroup, address =>
        {
            capability.Address = (nint)address;
            Resolve();
        }, () => _logger.WriteLine($"[gbfr.qol.buildcard] {name} not found", Color.Red));
        return capability;
    }

    private void Resolve()
    {
        if (Interlocked.Decrement(ref _pending) == 0)
            ScansFound?.Invoke();
    }

    private Capability Vtable(string typeName) =>
        new($"{Vtables.ClassName(typeName)} vtable") { Address = _vtables.Find(typeName) };

    private Capability Function(string typeName, int index, string? start) =>
        new($"{Vtables.ClassName(typeName)} function {index}") { Address = _vtables.Function(typeName, index, start) };
}

// A game function or vtable, 0 until found.
public sealed class Capability
{
    public Capability(string name)
    {
        Name = name;
    }

    public string Name { get; }
    public nint Address { get; internal set; }
    public bool Found => Address != 0;
}
