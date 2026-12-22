using Ak820Driver.Protocol;
using Ak820Driver.Protocol.Safety;

namespace Ak820Driver.Protocol.Tests.Safety;

public sealed class OpcodeSafetyPolicyTests
{
    private static readonly OpcodeSafetyPolicy ReadOnlyPolicy = new(OpcodeAllowlists.ReadOnlyQueries);

    public static TheoryData<byte> ForbiddenOpcodeBytes()
    {
        var data = new TheoryData<byte> { 0x0F, 0x4F };
        for (var opcode = 0x64; opcode <= 0x6A; opcode++)
        {
            data.Add((byte)opcode);
        }

        for (var opcode = 0x80; opcode <= 0x88; opcode++)
        {
            data.Add((byte)opcode);
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(ForbiddenOpcodeBytes))]
    public void Forbidden_opcodes_are_always_denied(byte opcode)
    {
        var everythingInTheEnum = new OpcodeSafetyPolicy(Enum.GetValues<Opcode>());

        var verdict = everythingInTheEnum.Evaluate(RequestFrame(opcode));

        Assert.False(verdict.IsAllowed);
        Assert.Contains("forbidden", verdict.Reason, StringComparison.Ordinal);
    }

    [Theory]
    [MemberData(nameof(ForbiddenOpcodeBytes))]
    public void Allowlist_containing_a_forbidden_opcode_is_rejected(byte opcode)
    {
        Assert.Throws<ArgumentException>(() => new OpcodeSafetyPolicy([(Opcode)opcode]));
    }

    [Fact]
    public void No_enum_member_is_a_forbidden_opcode()
    {
        Assert.DoesNotContain(Enum.GetValues<Opcode>(), opcode => ForbiddenOpcodes.IsForbidden((byte)opcode));
    }

    [Fact]
    public void Nothing_allowlist_denies_even_device_info()
    {
        var phaseZeroPolicy = new OpcodeSafetyPolicy(OpcodeAllowlists.Nothing);

        Assert.False(phaseZeroPolicy.Evaluate(RequestFrame((byte)Opcode.GetDeviceInfo)).IsAllowed);
    }

    [Fact]
    public void Read_only_policy_allows_device_info()
    {
        Assert.True(ReadOnlyPolicy.Evaluate(RequestFrame((byte)Opcode.GetDeviceInfo)).IsAllowed);
    }

    [Theory]
    [InlineData(Opcode.GetLedData)]
    [InlineData(Opcode.GetAllLightsRgb)]
    [InlineData(Opcode.SetLedEffect)]
    [InlineData(Opcode.SetKey)]
    [InlineData(Opcode.SetMusicData)]
    public void Read_only_policy_denies_commands_with_side_effects(Opcode opcode)
    {
        Assert.False(ReadOnlyPolicy.Evaluate(RequestFrame((byte)opcode)).IsAllowed);
    }

    [Fact]
    public void Unknown_opcode_is_denied()
    {
        const byte notInTheTable = 0x77;

        Assert.False(new OpcodeSafetyPolicy(Enum.GetValues<Opcode>()).Evaluate(RequestFrame(notInTheTable)).IsAllowed);
    }

    [Fact]
    public void Custom_header_frame_is_checked_by_its_opcode_byte()
    {
        byte[] wirelessMusicFrame = [0xAA, (byte)Opcode.SetMusicData, 0x00, 0x05];

        Assert.False(ReadOnlyPolicy.Evaluate(wirelessMusicFrame).IsAllowed);
    }

    [Theory]
    [InlineData(new byte[0])]
    [InlineData(new byte[] { 0xAA })]
    [InlineData(new byte[] { 0x55, 0x10 })]
    [InlineData(new byte[] { 0x00, 0x10 })]
    public void Malformed_or_non_request_reports_are_denied(byte[] report)
    {
        Assert.False(ReadOnlyPolicy.Evaluate(report).IsAllowed);
    }

    [Theory]
    [InlineData(Opcode.SetLedData)]
    [InlineData(Opcode.SetKey)]
    [InlineData(Opcode.SetMacro)]
    [InlineData(Opcode.SetFnKey)]
    [InlineData(Opcode.SetCustomLedData)]
    [InlineData(Opcode.GetLedData)]
    public void Led_effect_write_policy_allows_only_the_effect_write(Opcode opcode)
    {
        var policy = new OpcodeSafetyPolicy(OpcodeAllowlists.LedEffectWrite);

        Assert.True(policy.Evaluate(RequestFrame((byte)Opcode.SetLedEffect)).IsAllowed);
        Assert.False(policy.Evaluate(RequestFrame((byte)opcode)).IsAllowed);
    }

    [Theory]
    [InlineData(Opcode.SetLedEffect)]
    [InlineData(Opcode.SetCustomLedData)]
    [InlineData(Opcode.SetLedData)]
    [InlineData(Opcode.GetLedData)]
    [InlineData(Opcode.SetMusicData)]
    public void Live_frame_policy_allows_only_the_2_4g_stream(Opcode opcode)
    {
        var policy = new OpcodeSafetyPolicy(OpcodeAllowlists.LiveFrameStream);

        Assert.True(policy.Evaluate(RequestFrame((byte)Opcode.SetMusicData24G64Byte)).IsAllowed);
        Assert.False(policy.Evaluate(RequestFrame((byte)opcode)).IsAllowed);
    }

    [Theory]
    [InlineData(Opcode.SetMacro)]
    [InlineData(Opcode.SetLedData)]
    [InlineData(Opcode.SetGameMode)]
    public void Desktop_app_policy_cannot_write_macros_or_other_settings(Opcode opcode)
    {
        var policy = new OpcodeSafetyPolicy(OpcodeAllowlists.DesktopApp);

        Assert.True(policy.Evaluate(RequestFrame((byte)Opcode.SetLedEffect)).IsAllowed);
        Assert.True(policy.Evaluate(RequestFrame((byte)Opcode.SetMusicData24G64Byte)).IsAllowed);
        Assert.True(policy.Evaluate(RequestFrame((byte)Opcode.SetTemporaryCommandData)).IsAllowed);
        Assert.False(policy.Evaluate(RequestFrame((byte)opcode)).IsAllowed);
    }

    [Theory]
    [InlineData(Opcode.SetKey)]
    [InlineData(Opcode.SetFnKey)]
    public void Desktop_app_policy_writes_the_key_table_and_the_fn_layer_on_both_connections(Opcode opcode)
    {
        Assert.True(new OpcodeSafetyPolicy(OpcodeAllowlists.DesktopApp).Evaluate(RequestFrame((byte)opcode)).IsAllowed);
        Assert.True(new OpcodeSafetyPolicy(OpcodeAllowlists.DesktopAppWired).Evaluate(RequestFrame((byte)opcode)).IsAllowed);
    }

    [Fact]
    public void EnsureAllowed_throws_for_denied_report()
    {
        Assert.Throws<UnsafePacketException>(() => ReadOnlyPolicy.EnsureAllowed(RequestFrame(0x80)));
    }

    private static byte[] RequestFrame(byte opcode)
    {
        var frame = new byte[64];
        frame[0] = OpcodeSafetyPolicy.RequestMagic;
        frame[1] = opcode;
        return frame;
    }
}
