using System;
using System.Collections.Generic;
using System.IO;

namespace RenPyTranslator.Core.Utilities;

public class PathExplorerComparer : IComparer<string>
{
    private readonly NaturalStringComparer _stringComparer = new();
    private static readonly char[] Separators = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];

    public int Compare(string? x, string? y)
    {
        if (x == null && y == null)
        {
            return 0;
        }
        if (x == null)
        {
            return -1;
        }
        if (y == null)
        {
            return 1;
        }

        // Разбиваем относительные пути на сегменты (папки и файлы)
        var xSegments = x.Split(Separators, StringSplitOptions.RemoveEmptyEntries);
        var ySegments = y.Split(Separators, StringSplitOptions.RemoveEmptyEntries);

        var minLength = Math.Min(xSegments.Length, ySegments.Length);

        for (int i = 0; i < minLength; i++)
        {
            var xIsFolder = i < xSegments.Length - 1;
            var yIsFolder = i < ySegments.Length - 1;

            // На одном уровне вложенности папки всегда идут выше файлов
            if (xIsFolder && !yIsFolder)
            {
                return -1;
            }
            if (!xIsFolder && yIsFolder)
            {
                return 1;
            }

            var nameCompare = _stringComparer.Compare(xSegments[i], ySegments[i]);

            if (nameCompare != 0)
            {
                return nameCompare;
            }
        }

        return xSegments.Length.CompareTo(ySegments.Length);
    }
}