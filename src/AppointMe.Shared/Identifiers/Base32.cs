using System.Buffers.Binary;

namespace AppointMe.Shared.Identifiers;

/// <summary>
/// Writes a GUID as 26 characters of 5 bits each. That is room for 130 bits, so the first character of a 128-bit GUID is
/// at most a 7.
/// </summary>
internal static class Base32
{
    private const string Alphabet = "0123456789abcdefghjkmnpqrstvwxyz";
    private const int Length = 26;
    private const int BitsPerCharacter = 5;

    public static string Encode(Guid value)
    {
        Span<byte> bytes = stackalloc byte[16];
        value.TryWriteBytes(bytes, bigEndian: true, out _);
        var number = BinaryPrimitives.ReadUInt128BigEndian(bytes);

        Span<char> text = stackalloc char[Length];
        for (var index = Length - 1; index >= 0; index--)
        {
            text[index] = Alphabet[(int)(number & 31)];
            number >>= BitsPerCharacter;
        }

        return new string(text);
    }

    public static bool TryDecode(ReadOnlySpan<char> text, out Guid value)
    {
        value = Guid.Empty;

        if (text.Length != Length || text[0] > '7')
        {
            return false;
        }

        var number = UInt128.Zero;
        foreach (var character in text)
        {
            var digit = Alphabet.IndexOf(character, StringComparison.Ordinal);
            if (digit < 0)
            {
                return false;
            }

            number = (number << BitsPerCharacter) | (uint)digit;
        }

        Span<byte> bytes = stackalloc byte[16];
        BinaryPrimitives.WriteUInt128BigEndian(bytes, number);
        value = new Guid(bytes, bigEndian: true);
        return true;
    }
}
