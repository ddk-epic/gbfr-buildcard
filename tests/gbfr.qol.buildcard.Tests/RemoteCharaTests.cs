using System.Runtime.InteropServices;

using gbfr.qol.buildcard.Sources;

namespace gbfr.qol.buildcard.Tests;

public unsafe class RemoteCharaTests
{
    private const int CharaSize = 0x5EF0;
    private const int Origin = 0x5EEC;
    private const int MasterLevel = 0x5B74;
    private const int Weapon = 0x50;
    private const int WeaponKey = 0x04;
    private const int Transcendence = 0x40;
    private const int TraitSlots = 0xA4;
    private const int TraitSlotSize = 8;

    private const uint UnboundMasterKey = 0x79027FC8;
    private const uint EmptyKey = 0x887AE0B0;
    private const uint PlaceholderWeaponId = 0xFFFFFFFF;
    private const uint OtherTraitKey = 0x12345678;
    private const uint TestWeaponKey = 0xAABBCCDD;

    private static byte* Alloc() => (byte*)NativeMemory.AllocZeroed(CharaSize);

    private static uint* Slot(byte* chara, int i) => (uint*)(chara + Weapon + TraitSlots + i * TraitSlotSize);

    // slot 0 empty, 1 another trait, 2 Unbound Master at level 3, 3 and 4 empty
    private static byte* NewChara(byte origin = 4)
    {
        byte* chara = Alloc();
        chara[Origin] = origin;
        *(int*)(chara + MasterLevel) = 9;
        *Slot(chara, 1) = OtherTraitKey;
        *(Slot(chara, 1) + 1) = 5;
        *Slot(chara, 2) = UnboundMasterKey;
        *(Slot(chara, 2) + 1) = 3;
        return chara;
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(1, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    public void RecognizesRemoteOrigins(byte origin, bool expected)
    {
        byte* chara = Alloc();
        try
        {
            chara[Origin] = origin;
            Assert.Equal(expected, RemoteChara.Is((nint)chara));
        }
        finally
        {
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void FillsTheWeaponForTheGame()
    {
        byte* chara = NewChara();
        var patch = RemoteChara.PrepareWeapon((nint)chara);
        try
        {
            Assert.Equal(EmptyKey, *Slot(chara, 0));
            Assert.Equal(OtherTraitKey, *Slot(chara, 1));
            Assert.Equal(5u, *(Slot(chara, 1) + 1));
            Assert.Equal(9u, *(Slot(chara, 2) + 1));
            Assert.Equal(EmptyKey, *Slot(chara, 3));
            Assert.Equal(EmptyKey, *Slot(chara, 4));
            Assert.Equal(PlaceholderWeaponId, *(uint*)(chara + Weapon));
        }
        finally
        {
            patch.Dispose();
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void RestoresTheCharaOnDispose()
    {
        byte* chara = NewChara();
        try
        {
            byte[] before = new ReadOnlySpan<byte>(chara, CharaSize).ToArray();
            var patch = RemoteChara.PrepareWeapon((nint)chara);
            patch.Dispose();
            Assert.True(before.AsSpan().SequenceEqual(new ReadOnlySpan<byte>(chara, CharaSize)));
        }
        finally
        {
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void LeavesALocalCharaAlone()
    {
        byte* chara = NewChara(0);
        var patch = default(RemoteChara.WeaponPatch);
        try
        {
            byte[] before = new ReadOnlySpan<byte>(chara, CharaSize).ToArray();
            patch = RemoteChara.PrepareWeapon((nint)chara);
            Assert.True(before.AsSpan().SequenceEqual(new ReadOnlySpan<byte>(chara, CharaSize)));
        }
        finally
        {
            patch.Dispose();
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void LeavesAFilledWeaponAlone()
    {
        byte* chara = NewChara();
        var patch = default(RemoteChara.WeaponPatch);
        try
        {
            *(uint*)(chara + Weapon) = 7;
            byte[] before = new ReadOnlySpan<byte>(chara, CharaSize).ToArray();
            patch = RemoteChara.PrepareWeapon((nint)chara);
            Assert.True(before.AsSpan().SequenceEqual(new ReadOnlySpan<byte>(chara, CharaSize)));
        }
        finally
        {
            patch.Dispose();
            NativeMemory.Free(chara);
        }
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(3, 6)]
    [InlineData(7, 7)]
    public void ReadsTheUpgradeStatusFromTranscendence(int transcendence, int expected)
    {
        byte* chara = NewChara();
        var patch = default(RemoteChara.WeaponPatch);
        try
        {
            *(uint*)(chara + Weapon + WeaponKey) = TestWeaponKey;
            *(int*)(chara + Weapon + Transcendence) = transcendence;
            patch = RemoteChara.PrepareWeapon((nint)chara);
            Assert.Equal(expected, RemoteChara.UpgradeStatus(TestWeaponKey));
        }
        finally
        {
            patch.Dispose();
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void IgnoresAnotherWeaponKey()
    {
        byte* chara = NewChara();
        var patch = default(RemoteChara.WeaponPatch);
        try
        {
            *(uint*)(chara + Weapon + WeaponKey) = TestWeaponKey;
            patch = RemoteChara.PrepareWeapon((nint)chara);
            Assert.Null(RemoteChara.UpgradeStatus(TestWeaponKey + 1));
        }
        finally
        {
            patch.Dispose();
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void StopsTheUpgradeStatusOnDispose()
    {
        byte* chara = NewChara();
        try
        {
            *(uint*)(chara + Weapon + WeaponKey) = TestWeaponKey;
            var patch = RemoteChara.PrepareWeapon((nint)chara);
            patch.Dispose();
            Assert.Null(RemoteChara.UpgradeStatus(TestWeaponKey));
        }
        finally
        {
            NativeMemory.Free(chara);
        }
    }

    [Fact]
    public void HasNoUpgradeStatusWithoutAPatch() =>
        Assert.Null(RemoteChara.UpgradeStatus(TestWeaponKey));

    [Fact]
    public void KeepsASummonWithAKey() =>
        Assert.Equal(new SummonSlot(5, 0, 0, 0, 0, 0, 0, 0), RemoteChara.Summon(new SummonSlot(5, 0, 0, 0, 0, 0, 0, 0)));

    [Theory]
    [InlineData(0u)]
    [InlineData(EmptyKey)]
    public void DropsAnEmptySummon(uint key) =>
        Assert.Null(RemoteChara.Summon(new SummonSlot(key, 0, 0, 0, 0, 0, 0, 0)));
}
