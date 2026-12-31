using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text.RegularExpressions;

namespace RenPyTranslator.Core.Utilities;

public partial class NaturalStringComparer : IComparer<string>
{
    [GeneratedRegex(@"\d+|\D+")]
    private static partial Regex DigitPattern();

    public int Compare(string? x, string? y)
    {
        if (x is null && y is null)
        {
            return 0;
        }
        if (x is null)
        {
            return -1;
        }
        if (y is null)
        {
            return 1;
        }

        var xMatches = DigitPattern().Matches(x);
        var yMatches = DigitPattern().Matches(y);

        for (int groupIndex = 0; groupIndex < Math.Min(xMatches.Count, yMatches.Count); groupIndex++)
        {
            var xText = xMatches[groupIndex].Value;
            var yText = yMatches[groupIndex].Value;

            bool isXNumber = BigInteger.TryParse(xText, out BigInteger xNumber);
            bool isYNumber = BigInteger.TryParse(yText, out BigInteger yNumber);

            if (isXNumber && isYNumber)
            {
                var integerCompare = xNumber.CompareTo(yNumber);

                if (integerCompare != 0)
                {
                    return integerCompare;
                }

                var lengthCompare = yText.Length.CompareTo(xText.Length);

                if (lengthCompare != 0)
                {
                    return lengthCompare;
                }
            }
            else
            {
                var stringCompare = xText.CompareTo(yText, StringComparison.CurrentCultureIgnoreCase);

                if (stringCompare != 0)
                {
                    return stringCompare;
                }
            }
        }

        return xMatches.Count.CompareTo(yMatches.Count);
    }
}
