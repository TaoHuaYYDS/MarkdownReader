namespace MarkdownReader.Core.Common;

public sealed class NaturalStringComparer : IComparer<string>
{
    public static NaturalStringComparer Instance { get; } = new();

    public int Compare(string? x, string? y)
    {
        if (ReferenceEquals(x, y))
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

        var i = 0;
        var j = 0;

        while (i < x.Length && j < y.Length)
        {
            var cx = x[i];
            var cy = y[j];

            if (char.IsAsciiDigit(cx) && char.IsAsciiDigit(cy))
            {
                var startX = i;
                var startY = j;

                while (i < x.Length && char.IsAsciiDigit(x[i]))
                {
                    i++;
                }

                while (j < y.Length && char.IsAsciiDigit(y[j]))
                {
                    j++;
                }

                var significantX = startX;
                var significantY = startY;

                while (significantX < i - 1 && x[significantX] == '0')
                {
                    significantX++;
                }

                while (significantY < j - 1 && y[significantY] == '0')
                {
                    significantY++;
                }

                var lengthX = i - significantX;
                var lengthY = j - significantY;

                if (lengthX != lengthY)
                {
                    return lengthX.CompareTo(lengthY);
                }

                for (var k = 0; k < lengthX; k++)
                {
                    var dx = x[significantX + k];
                    var dy = y[significantY + k];
                    if (dx != dy)
                    {
                        return dx.CompareTo(dy);
                    }
                }

                continue;
            }

            var upperX = char.ToUpperInvariant(cx);
            var upperY = char.ToUpperInvariant(cy);
            if (upperX != upperY)
            {
                return upperX.CompareTo(upperY);
            }

            i++;
            j++;
        }

        if (i < x.Length)
        {
            return 1;
        }

        if (j < y.Length)
        {
            return -1;
        }

        return string.Compare(x, y, StringComparison.Ordinal);
    }
}
