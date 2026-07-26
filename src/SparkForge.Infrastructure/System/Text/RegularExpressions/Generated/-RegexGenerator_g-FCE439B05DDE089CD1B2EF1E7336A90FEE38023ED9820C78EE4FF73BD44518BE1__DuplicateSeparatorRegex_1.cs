using System.CodeDom.Compiler;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
internal sealed class _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__DuplicateSeparatorRegex_1 : Regex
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
                if (num <= inputSpan.Length - 2)
                {
                    ReadOnlySpan<char> readOnlySpan = inputSpan.Slice(num);
                    int num2;
                    for (num2 = 0; num2 < readOnlySpan.Length - 1; num2++)
                    {
                        int num3 = readOnlySpan.Slice(num2).IndexOfNonAsciiOrAny_97802F5677735B5C766DCBAFABBA437045B6F3401595C9762A396D8616F97F1E();
                        if (num3 < 0)
                        {
                            break;
                        }
                        num2 += num3;
                        if ((uint)(num2 + 1) >= (uint)readOnlySpan.Length)
                        {
                            break;
                        }
                        char c;
                        if (((c = readOnlySpan[num2 + 1]) < '\u0080') ? ((byte)("㸀\0态\0\0耀\0\0"[(int)c >> 4] & (1 << (c & 0xF))) != 0) : RegexRunner.CharInClass(c, "\0\u0004\u0001-/_`d"))
                        {
                            runtextpos = num + num2;
                            return true;
                        }
                    }
                }
                runtextpos = inputSpan.Length;
                return false;
            }

            private bool TryMatchAtCurrentPosition(ReadOnlySpan<char> inputSpan)
            {
                int num = runtextpos;
                int start = num;
                ReadOnlySpan<char> readOnlySpan = inputSpan.Slice(num);
                int i;
                for (i = 0; (uint)i < (uint)readOnlySpan.Length; i++)
                {
                    char c;
                    if ((((c = readOnlySpan[i]) < '\u0080') ? ("㸀\0态\0\0耀\0\0"[(int)c >> 4] & (1 << (c & 0xF))) : (RegexRunner.CharInClass(c, "\0\u0004\u0001-/_`d") ? 1 : 0)) == 0)
                    {
                        break;
                    }
                }
                if (i < 2)
                {
                    return false;
                }
                readOnlySpan = readOnlySpan.Slice(i);
                Capture(0, start, runtextpos = num + i);
                return true;
            }
        }

        protected override RegexRunner CreateInstance()
        {
            return new Runner();
        }
    }

    internal static readonly _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__DuplicateSeparatorRegex_1 Instance = new _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__DuplicateSeparatorRegex_1();

    private _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__DuplicateSeparatorRegex_1()
    {
        pattern = "[\\s._-]{2,}";
        roptions = RegexOptions.CultureInvariant;
        Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout);
        internalMatchTimeout = _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout;
        factory = new RunnerFactory();
        capsize = 1;
    }
}
