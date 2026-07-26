using System.CodeDom.Compiler;
using System.Runtime.CompilerServices;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
internal sealed class _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__SecretAssignment_4 : Regex
{
    private sealed class RunnerFactory : RegexRunnerFactory
    {
        private sealed class Runner : RegexRunner
        {
            protected override void Scan(ReadOnlySpan<char> inputSpan)
            {
                while (TryFindNextPossibleStartingPosition(inputSpan) && !TryMatchAtCurrentPosition(inputSpan) && runtextpos != inputSpan.Length)
                {
                    runtextpos++;
                    if (_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_hasTimeout)
                    {
                        CheckTimeout();
                    }
                }
            }

            private bool TryFindNextPossibleStartingPosition(ReadOnlySpan<char> inputSpan)
            {
                int num = runtextpos;
                if (num <= inputSpan.Length - 7)
                {
                    int num2 = inputSpan.Slice(num).IndexOfAny(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_indexOfAnyStrings_OrdinalIgnoreCase_1ABA4DDD6D2FBFC114DC0E7FC971EF6C19A4DFACE2920488F33C31CB47831650);
                    if (num2 >= 0)
                    {
                        runtextpos = num + num2;
                        return true;
                    }
                }
                runtextpos = inputSpan.Length;
                return false;
            }

            private bool TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)
            {
                int num = runtextpos;
                int start = num;
                int num2 = 0;
                int num3 = 0;
                int num4 = 0;
                int num5 = 0;
                ReadOnlySpan<char> readOnlySpan = inputSpan.Slice(num);
                num2 = num;
                if (readOnlySpan.IsEmpty)
                {
                    UncaptureUntil(0);
                    return false;
                }
                char c;
                switch (readOnlySpan[0])
                {
                    case 'A':
                    case 'a':
                        if ((uint)readOnlySpan.Length < 3u || !readOnlySpan.Slice(1).StartsWith("pi".AsSpan(), StringComparison.OrdinalIgnoreCase))
                        {
                            UncaptureUntil(0);
                            return false;
                        }
                        if ((uint)readOnlySpan.Length > 3u && ((c = readOnlySpan[3]) == '-' || c == '_'))
                        {
                            readOnlySpan = readOnlySpan.Slice(1);
                            num++;
                        }
                        if ((uint)readOnlySpan.Length < 6u || (((c = readOnlySpan[3]) | 0x20) != 107 && c != 'K') || !readOnlySpan.Slice(4).StartsWith("ey".AsSpan(), StringComparison.OrdinalIgnoreCase))
                        {
                            UncaptureUntil(0);
                            return false;
                        }
                        num += 6;
                        readOnlySpan = inputSpan.Slice(num);
                        break;
                    case 'T':
                    case 't':
                        if ((uint)readOnlySpan.Length < 5u || (readOnlySpan[1] | 0x20) != 111 || (((c = readOnlySpan[2]) | 0x20) != 107 && c != 'K') || !readOnlySpan.Slice(3).StartsWith("en".AsSpan(), StringComparison.OrdinalIgnoreCase))
                        {
                            UncaptureUntil(0);
                            return false;
                        }
                        num += 5;
                        readOnlySpan = inputSpan.Slice(num);
                        break;
                    case 'P':
                    case 'p':
                        if ((uint)readOnlySpan.Length < 8u || !readOnlySpan.Slice(1).StartsWith("assword".AsSpan(), StringComparison.OrdinalIgnoreCase))
                        {
                            UncaptureUntil(0);
                            return false;
                        }
                        num += 8;
                        readOnlySpan = inputSpan.Slice(num);
                        break;
                    default:
                        UncaptureUntil(0);
                        return false;
                }
                Capture(1, num2, num);
                int i;
                for (i = 0; (uint)i < (uint)readOnlySpan.Length && char.IsWhiteSpace(readOnlySpan[i]); i++)
                {
                }
                readOnlySpan = readOnlySpan.Slice(i);
                num += i;
                if (readOnlySpan.IsEmpty || ((c = readOnlySpan[0]) != ':' && c != '='))
                {
                    UncaptureUntil(0);
                    return false;
                }
                num++;
                readOnlySpan = inputSpan.Slice(num);
                num4 = num;
                int j;
                for (j = 0; (uint)j < (uint)readOnlySpan.Length && char.IsWhiteSpace(readOnlySpan[j]); j++)
                {
                }
                readOnlySpan = readOnlySpan.Slice(j);
                num += j;
                num5 = num;
                int k;
                while (true)
                {
                    num3 = Crawlpos();
                    for (k = 0; (uint)k < (uint)readOnlySpan.Length; k++)
                    {
                        if ((((c = readOnlySpan[k]) < '\u0080') ? ("쇿\uffff\ueffe\uf7ff\uffff\uffff\uffff\uffff"[(int)c >> 4] & (1 << (c & 0xF))) : (RegexRunner.CharInClass(c, "\u0001\u0004\u0001,-;<d") ? 1 : 0)) == 0)
                        {
                            break;
                        }
                    }
                    if (k != 0)
                    {
                        break;
                    }
                    UncaptureUntil(num3);
                    if (_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_hasTimeout)
                    {
                        CheckTimeout();
                    }
                    if (num4 >= num5)
                    {
                        UncaptureUntil(0);
                        return false;
                    }
                    num = --num5;
                    readOnlySpan = inputSpan.Slice(num);
                }
                readOnlySpan = readOnlySpan.Slice(k);
                Capture(0, start, runtextpos = num + k);
                return true;
                [MethodImpl(MethodImplOptions.AggressiveInlining)]
                void UncaptureUntil(int capturePosition)
                {
                    while (Crawlpos() > capturePosition)
                    {
                        Uncapture();
                    }
                }
            }
        }

        protected override RegexRunner CreateInstance()
        {
            return new Runner();
        }
    }

    internal static readonly _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__SecretAssignment_4 Instance = new _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__SecretAssignment_4();

    private _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__SecretAssignment_4()
    {
        pattern = "(?i)(api[_-]?key|token|password)\\s*[:=]\\s*[^\\s,;]+";
        roptions = RegexOptions.CultureInvariant;
        Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout);
        internalMatchTimeout = _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout;
        factory = new RunnerFactory();
        capsize = 2;
    }
}
