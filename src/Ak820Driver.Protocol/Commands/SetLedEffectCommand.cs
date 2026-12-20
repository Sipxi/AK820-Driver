using Ak820Driver.Protocol.Framing;

namespace Ak820Driver.Protocol.Commands;

/// <summary>Builds <c>SET_LED_EFFECT</c> (0x23): one 16-byte write at address 0, answered with 55 23.</summary>
public static class SetLedEffectCommand
{
    /// <summary>The write request for an effect.</summary>
    /// <param name="effect">The effect to write.</param>
    /// <returns>The transfer request.</returns>
    public static TransferRequest Request(LedEffect effect) =>
        new(Opcode.SetLedEffect, LedEffectCodec.PayloadLength) { Payload = LedEffectCodec.Encode(effect) };
}
