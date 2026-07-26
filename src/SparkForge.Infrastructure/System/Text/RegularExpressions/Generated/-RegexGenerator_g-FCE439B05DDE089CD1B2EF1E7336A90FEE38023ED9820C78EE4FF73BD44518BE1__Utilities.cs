using System.Buffers;
using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
internal static class _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities
{
    internal static readonly TimeSpan s_defaultTimeout = ((AppContext.GetData("REGEX_DEFAULT_MATCH_TIMEOUT") is TimeSpan timeSpan) ? timeSpan : Regex.InfiniteMatchTimeout);

    internal static readonly bool s_hasTimeout = s_defaultTimeout != Regex.InfiniteMatchTimeout;

    internal static readonly SearchValues<char> s_asciiLettersAndDigits = SearchValues.Create("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz".AsSpan());

    internal static readonly SearchValues<char> s_asciiLettersLowerAndDigits = SearchValues.Create("0123456789abcdefghijklmnopqrstuvwxyz".AsSpan());

    internal static readonly SearchValues<char> s_asciiWordChars = SearchValues.Create("0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ_abcdefghijklmnopqrstuvwxyz".AsSpan());

    internal static readonly SearchValues<char> s_ascii_48400D40000001000000010 = SearchValues.Create("\"*/:<>?\\|".AsSpan());

    internal static readonly SearchValues<char> s_ascii_FFC1FFFFFE9FFFFFFFFFFF7FFFFFFFFF = SearchValues.Create("\0\u0001\u0002\u0003\u0004\u0005\u0006\a\b\u000e\u000f\u0010\u0011\u0012\u0013\u0014\u0015\u0016\u0017\u0018\u0019\u001a\u001b\u001c\u001d\u001e\u001f!\"#$%&'()*+,/0123456789:;<=>?@ABCDEFGHIJKLMNOPQRSTUVWXYZ[\\]^`abcdefghijklmnopqrstuvwxyz{|}~\u007f".AsSpan());

    internal static readonly SearchValues<string> s_indexOfAnyStrings_OrdinalIgnoreCase_1ABA4DDD6D2FBFC114DC0E7FC971EF6C19A4DFACE2920488F33C31CB47831650;

    internal static readonly SearchValues<string> s_indexOfString_8D3265CC2416FF4463683001AA90745E074CD51B385BA87826A98EC9C509F4BF;

    internal static readonly SearchValues<string> s_indexOfString_91C786DD54DD216AAB3DA35528BD0E858206BF3FAF6D98BA1C44BBFC36A51F5D;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal static int IndexOfNonAsciiOrAny_97802F5677735B5C766DCBAFABBA437045B6F3401595C9762A396D8616F97F1E(this ReadOnlySpan<char> span)
    {
        int num = span.IndexOfAnyExcept(s_ascii_FFC1FFFFFE9FFFFFFFFFFF7FFFFFFFFF);
        if ((uint)num < (uint)span.Length)
        {
            if (char.IsAscii(span[num]))
            {
                return num;
            }
            do
            {
                char c;
                if (((c = span[num]) < '\u0080') ? ((byte)("㸀\0态\0\0耀\0\0"[(int)c >> 4] & (1 << (c & 0xF))) != 0) : RegexRunner.CharInClass(c, "\0\u0004\u0001-/_`d"))
                {
                    return num;
                }
                num++;
            }
            while ((uint)num < (uint)span.Length);
        }
        return -1;
    }

    static _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities()
    {
        InlineArray3<string> buffer = default(InlineArray3<string>);
        buffer[0] = "api";
        buffer[1] = "to";
        buffer[2] = "password";
        s_indexOfAnyStrings_OrdinalIgnoreCase_1ABA4DDD6D2FBFC114DC0E7FC971EF6C19A4DFACE2920488F33C31CB47831650 = SearchValues.Create(buffer, StringComparison.OrdinalIgnoreCase);
        s_indexOfString_8D3265CC2416FF4463683001AA90745E074CD51B385BA87826A98EC9C509F4BF = SearchValues.Create(new ReadOnlySpan<string>("\"path\""), StringComparison.OrdinalIgnoreCase);
        s_indexOfString_91C786DD54DD216AAB3DA35528BD0E858206BF3FAF6D98BA1C44BBFC36A51F5D = SearchValues.Create(new ReadOnlySpan<string>("c:\\users\\"), StringComparison.OrdinalIgnoreCase);
    }
}
