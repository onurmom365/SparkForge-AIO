using System.CodeDom.Compiler;

namespace System.Text.RegularExpressions.Generated;

[GeneratedCode("System.Text.RegularExpressions.Generator", "10.0.14.32716")]
internal sealed class _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__CharacterIdPattern_5 : Regex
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
                if (num <= inputSpan.Length - 3)
                {
                    int num2 = inputSpan.Slice(num).IndexOfAny(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_asciiLettersAndDigits);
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
                ReadOnlySpan<char> span = inputSpan.Slice(num);
                int num2 = span.IndexOfAnyExcept(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_asciiLettersAndDigits);
                if (num2 < 0)
                {
                    num2 = span.Length;
                }
                if (num2 == 0)
                {
                    return false;
                }
                span = span.Slice(num2);
                num += num2;
                if (runtextpos < num)
                {
                    runtextpos = num;
                }
                if (span.IsEmpty || span[0] != '_')
                {
                    return false;
                }
                int num3 = span.Slice(1).IndexOfAnyExcept(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_asciiWordChars);
                if (num3 < 0)
                {
                    num3 = span.Length - 1;
                }
                if (num3 == 0)
                {
                    return false;
                }
                span = span.Slice(num3);
                num += num3;
                Capture(0, start, runtextpos = num + 1);
                return true;
            }
        }

        protected override RegexRunner CreateInstance()
        {
            return new Runner();
        }
    }

    internal static readonly _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__CharacterIdPattern_5 Instance = new _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__CharacterIdPattern_5();

    private _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__CharacterIdPattern_5()
    {
        pattern = "[A-Za-z0-9]+_[A-Za-z0-9_]+";
        roptions = RegexOptions.CultureInvariant;
        Regex.ValidateMatchTimeout(_003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout);
        internalMatchTimeout = _003CRegexGenerator_g_003EFCE439B05DDE089CD1B2EF1E7336A90FEE38023ED9820C78EE4FF73BD44518BE1__Utilities.s_defaultTimeout;
        factory = new RunnerFactory();
        capsize = 1;
    }
}
