namespace Ak820Driver.Device.Tests.Fakes;

internal static class Reports
{
    public static byte[] Response(byte opcode, params byte[] payload)
    {
        var report = new byte[64];
        report[0] = 0x55;
        report[1] = opcode;
        report[2] = (byte)payload.Length;
        payload.CopyTo(report, 8);
        return report;
    }
}
