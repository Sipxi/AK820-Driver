namespace KeyPulse.Protocol.Commands;

/// <summary>Decodes the <c>GET_LED_EFFECT</c> payload.</summary>
public static class LedEffectCodec
{
    /// <summary>Payload length of GET_LED_EFFECT and SET_LED_EFFECT.</summary>
    public const int PayloadLength = 16;

    /// <summary>Decodes a 16-byte effect.</summary>
    /// <param name="payload">At least <see cref="PayloadLength"/> bytes.</param>
    /// <returns>The decoded effect.</returns>
    /// <exception cref="ArgumentException">The payload is too short.</exception>
    public static LedEffect Decode(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < PayloadLength)
        {
            throw new ArgumentException($"LED effect needs {PayloadLength} bytes, got {payload.Length}.", nameof(payload));
        }

        return new LedEffect(
            Mode: payload[0],
            Red: payload[1],
            Green: payload[2],
            Blue: payload[3],
            DriverSetting: payload[4],
            SecondaryRed: payload[5],
            SecondaryGreen: payload[6],
            SecondaryBlue: payload[7],
            ColorMode: payload[8],
            Brightness: payload[9],
            Speed: payload[10],
            Direction: payload[11],
            EffectModeType: payload[12],
            CheckCodeLow: payload[14],
            CheckCodeHigh: payload[15]);
    }
}
