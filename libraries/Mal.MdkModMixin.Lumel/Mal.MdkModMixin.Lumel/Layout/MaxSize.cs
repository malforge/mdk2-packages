using System;

namespace Lumel.Layout
{
    /// <summary>A placement that lets an element be as large as it asks, never larger than a size of its own.</summary>
    public sealed class MaxSize : ILimited
    {
        readonly float _maxHeight;
        readonly float _maxWidth;

        MaxSize(float maxWidth, float maxHeight)
        {
            _maxWidth = maxWidth;
            _maxHeight = maxHeight;
        }

        float ISized.Width => float.NaN;

        float ISized.Height => float.NaN;

        float ILimited.MaxWidth => _maxWidth;

        float ILimited.MaxHeight => _maxHeight;

        event Action IPlacement.Changed
        {
            add { }
            remove { }
        }

        /// <summary>
        ///     Creates a placement that lets the element be as wide as it asks up to <paramref name="maxWidth" />, so what
        ///     wraps inside it wraps there, and as tall as it asks.
        /// </summary>
        public static MaxSize Width(float maxWidth)
        {
            return new MaxSize(maxWidth, float.PositiveInfinity);
        }

        /// <summary>
        ///     Creates a placement that lets the element be as tall as it asks up to <paramref name="maxHeight" />, and as
        ///     wide as it asks.
        /// </summary>
        public static MaxSize Height(float maxHeight)
        {
            return new MaxSize(float.PositiveInfinity, maxHeight);
        }

        /// <summary>
        ///     Creates a placement that lets the element be as large as it asks up to <paramref name="maxWidth" /> and
        ///     <paramref name="maxHeight" />.
        /// </summary>
        public static MaxSize Size(float maxWidth, float maxHeight)
        {
            return new MaxSize(maxWidth, maxHeight);
        }
    }
}
