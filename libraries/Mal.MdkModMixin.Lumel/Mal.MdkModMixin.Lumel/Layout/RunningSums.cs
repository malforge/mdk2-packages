using System;

namespace Lumel.Layout
{
    /// <summary>
    ///     A row of lengths, each of which can change, whose running sums are read and searched in time that grows with
    ///     the logarithm of their number.
    /// </summary>
    /// <remarks>Summed in doubles, so a million lengths add up without losing the fractions of a unit.</remarks>
    public sealed class RunningSums
    {
        double[] _tree = new double[1];
        int _count;
        int _highest;

        /// <summary>Gets the number of lengths.</summary>
        public int Count => _count;

        /// <summary>Sets the lengths to the first <paramref name="count" /> that <paramref name="lengthAt" /> gives.</summary>
        /// <remarks>Takes time in proportion to <paramref name="count" />.</remarks>
        public void Reset(int count, Func<int, double> lengthAt)
        {
            if (_tree.Length < count + 1)
                _tree = new double[Math.Max(count + 1, _tree.Length * 2)];

            _count = count;
            Array.Clear(_tree, 0, count + 1);
            for (var i = 1; i <= count; i++)
            {
                _tree[i] += lengthAt(i - 1);
                var up = i + (i & -i);
                if (up <= count)
                    _tree[up] += _tree[i];
            }

            _highest = 1;
            while (_highest * 2 <= count)
                _highest *= 2;
        }

        /// <summary>Adds <paramref name="change" /> to the length at <paramref name="index" />.</summary>
        public void Add(int index, double change)
        {
            for (var i = index + 1; i <= _count; i += i & -i)
                _tree[i] += change;
        }

        /// <summary>Returns the sum of the first <paramref name="count" /> lengths.</summary>
        public double SumOf(int count)
        {
            var sum = 0.0;
            for (var i = count; i > 0; i -= i & -i)
                sum += _tree[i];

            return sum;
        }

        /// <summary>
        ///     Returns the largest number of lengths, counted from the first, whose sum is at most <paramref name="limit" />,
        ///     or below it if <paramref name="strictly" /> is true; -1 if even none is.
        /// </summary>
        public int CountWithin(double limit, bool strictly)
        {
            if (strictly ? limit <= 0.0 : limit < 0.0)
                return -1;

            var count = 0;
            var sum = 0.0;
            for (var step = _highest; step > 0; step /= 2)
            {
                var next = count + step;
                if (next > _count)
                    continue;

                var reached = sum + _tree[next];
                if (strictly ? reached < limit : reached <= limit)
                {
                    count = next;
                    sum = reached;
                }
            }

            return count;
        }
    }
}
