namespace Ak820Driver.Protocol.Commands;

/// <summary>Encodes and decodes the 16-byte payload of <c>GET_LED_EFFECT</c> and <c>SET_LED_EFFECT</c>.</summary>
public static class LedEffectCodec
{
    /// <summary>Payload length of GET_LED_EFFECT and SET_LED_EFFECT.</summary>
    public const int PayloadLength = 16;

    private const byte DriverSettingMarker = 0xFF;
    private const byte CheckCodeLow = 0xAA;
    private const byte CheckCodeHigh = 0x55;

    /// <summary>
    /// Encodes an effect for <c>SET_LED_EFFECT</c> exactly as the official driver does: byte 4 is always
    /// 0xFF, byte 13 is 0 and bytes 14-15 are the check code AA 55, whatever the record holds.
    /// </summary>
    /// <param name="effect">The effect to write.</param>
    /// <returns>A new 16-byte payload.</returns>
    public static byte[] Encode(LedEffect effect)
    {
        ArgumentNullException.ThrowIfNull(effect);
        var payload = new byte[PayloadLength];
        payload[0] = effect.Mode;
        payload[1] = effect.Red;
        payload[2] = effect.Green;
        payload[3] = effect.Blue;
        payload[4] = DriverSettingMarker;
        payload[5] = effect.SecondaryRed;
        payload[6] = effect.SecondaryGreen;
        payload[7] = effect.SecondaryBlue;
        payload[8] = effect.ColorMode;
        payload[9] = effect.Brightness;
        payload[10] = effect.Speed;
        payload[11] = effect.Direction;
        payload[12] = effect.EffectModeType;
        payload[14] = CheckCodeLow;
        payload[15] = CheckCodeHigh;
        return payload;
    }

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
