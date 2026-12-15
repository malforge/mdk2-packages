using System;
using System.Collections.Generic;
using Lumel.Drawing;
using Lumel.Viewing;
using VRageMath;

namespace Lumel.Layout
{
    /// <summary>
    ///     A column of rows, one per key, that holds rows only for the keys in view of the scroll views above it, and
    ///     shows each key in a row reused from keys that have left the view.
    /// </summary>
    /// <remarks>
    ///     Rows may differ in height. A row's height is measured when it first comes into view and kept by its key; keys
    ///     never seen count at the average of those measured. Drawing, hit testing and layout cost what the rows in view
    ///     cost, however many keys there are.
    /// </remarks>
    public class VirtualList<TKey, TRow> : VirtualList where TRow : Element
    {
        // Rows past the view on either side, so the arrows can move focus to the next row before it comes into view.
        const int Overscan = 1;

        // How many times one arrange measures newly shown rows and looks again at what is in view.
        const int Settles = 8;

        readonly Collection _parts;
        readonly List<Slot> _slots = new List<Slot>();
        readonly List<TKey> _keys = new List<TKey>();
        readonly Dictionary<TKey, int> _indexOf = new Dictionary<TKey, int>();
        readonly Dictionary<TKey, float> _known = new Dictionary<TKey, float>();

        // Each row's height and the spacing after it, so the sum of those before a row is its top.
        readonly RunningSums _places = new RunningSums();
        readonly Func<int, double> _placeAt;
        bool _placesStale = true;

        float[] _heights = new float[0];

        float _knownTotal;
        float _estimate;
        float _width = -1f;

        IGraphics _graphics;

        /// <summary>Creates an empty virtual list.</summary>
        public VirtualList()
        {
            _parts = CreateChildren(Admit, null, null, null);
            FollowsVisibleArea = true;
            _placeAt = index => HeightAt(index) + Spacing;
        }

        /// <summary>Gets or sets what makes a new, empty row, called when more rows are in view than were ever made.</summary>
        public Func<TRow> FnMakeRow { get; set; }

        /// <summary>
        ///     Gets or sets what fills a row for a key: called when a row comes to show a key, and on every
        ///     <see cref="Show" /> for each row in view.
        /// </summary>
        /// <remarks>Called while the list is laid out.</remarks>
        public Action<TRow, TKey> FnShowRow { get; set; }

        /// <summary>Gets the number of keys shown.</summary>
        public int Count => _keys.Count;

        /// <summary>Gets the key at <paramref name="index" />, counted from the top.</summary>
        public TKey KeyAt(int index)
        {
            return _keys[index];
        }

        /// <summary>Gets the row showing <paramref name="key" />, or null if it has none because it is out of view.</summary>
        public TRow this[TKey key]
        {
            get
            {
                foreach (var slot in _slots)
                {
                    if (slot.IsShowing && EqualityComparer<TKey>.Default.Equals(slot.Key, key))
                        return slot.Row;
                }

                return null;
            }
        }

        /// <summary>Returns true if <paramref name="row" /> is showing a key, and that key as <paramref name="key" />.</summary>
        public bool TryGetKey(TRow row, out TKey key)
        {
            foreach (var slot in _slots)
            {
                if (slot.IsShowing && ReferenceEquals(slot.Row, row))
                {
                    key = slot.Key;
                    return true;
                }
            }

            key = default(TKey);
            return false;
        }

        /// <summary>Sets the keys shown to <paramref name="keys" />, in that order, and fills the rows in view again.</summary>
        /// <remarks>
        ///     Takes time in proportion to the number of keys, least where they are the keys already shown. A key given
        ///     twice is shown once, where it first stands. A key still shown keeps its row, with the pointer resting on it
        ///     and any press under way.
        /// </remarks>
        public void Show(IList<TKey> keys)
        {
            if (AreShown(keys))
            {
                foreach (var slot in _slots)
                {
                    if (slot.IsShowing)
                        Fill(slot.Row, slot.Key);
                }

                return;
            }

            _keys.Clear();
            _indexOf.Clear();
            for (var i = 0; i < keys.Count; i++)
            {
                if (_indexOf.ContainsKey(keys[i]))
                    continue;

                _indexOf.Add(keys[i], _keys.Count);
                _keys.Add(keys[i]);
            }

            if (_heights.Length < _keys.Count)
                _heights = new float[Math.Max(_keys.Count, _heights.Length * 2)];

            for (var i = 0; i < _keys.Count; i++)
            {
                float height;
                _heights[i] = _known.TryGetValue(_keys[i], out height) ? height : float.NaN;
            }

            // The estimate holds still between showings, so keys never seen keep their places while the list scrolls.
            if (_known.Count > 0)
                _estimate = Math.Max(1f, _knownTotal / _known.Count);

            _placesStale = true;

            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (!slot.IsShowing)
                    continue;

                if (_indexOf.ContainsKey(slot.Key))
                    Fill(slot.Row, slot.Key);
                else
                    Release(i);
            }

            InvalidateMeasure();
        }

        /// <summary>Returns true if <paramref name="keys" /> are the keys shown, in the same order.</summary>
        bool AreShown(IList<TKey> keys)
        {
            if (keys.Count != _keys.Count)
                return false;

            var comparer = EqualityComparer<TKey>.Default;
            for (var i = 0; i < keys.Count; i++)
            {
                if (!comparer.Equals(keys[i], _keys[i]))
                    return false;
            }

            return true;
        }

        /// <summary>
        ///     Returns the top of the row for <paramref name="key" /> and its height in this list's layout, measured or
        ///     estimated, or false if the key is not shown.
        /// </summary>
        public bool TryGetPlace(TKey key, out float top, out float height)
        {
            int index;
            if (!_indexOf.TryGetValue(key, out index))
            {
                top = 0f;
                height = 0f;
                return false;
            }

            top = ContentBounds.Y + TopOf(index);
            height = HeightAt(index);
            return true;
        }

        /// <inheritdoc />
        protected override void OnSpacingChanged()
        {
            _placesStale = true;
            InvalidateMeasure();
        }

        /// <inheritdoc />
        protected override Vector2 MeasureContent(IGraphics g, Vector2 available)
        {
            _graphics = g;
            if (available.X < Unbounded && available.X != _width)
                Rewidth(available.X);

            foreach (var slot in _slots)
                Measure(g, slot.Row);

            foreach (var slot in _slots)
            {
                if (slot.IsShowing)
                    Learn(_indexOf[slot.Key], HeightOf(slot.Row));
            }

            Estimate();
            return new Vector2(available.X < Unbounded ? available.X : Widest(), Total());
        }

        /// <inheritdoc />
        protected override void ArrangeContent(RectangleF bounds)
        {
            var total = Total();
            if (bounds.Width != _width)
                Rewidth(bounds.Width);

            // Rows wholly above the view that turned out taller or shorter than estimated: the scroll view is moved by as
            // much, so the rows in view stay where they are.
            var shift = 0f;
            var visible = VisibleArea();

            // Rows are given keys here and never while measuring, where a row's change would reach the elements above
            // while they measure, and leave them never arranged again.
            if (_keys.Count > 0 && _estimate <= 0f)
                Seed();

            for (var round = 0; round < Settles; round++)
            {
                var top = visible.Y - bounds.Y + shift;
                var bottom = visible.Y + visible.Height - bounds.Y + shift;
                var from = Math.Max(0, FirstEndingBelow(top) - Overscan);
                var to = Math.Min(_keys.Count - 1, LastStartingAbove(bottom) + Overscan);

                Realize(from, to);

                var changed = false;
                foreach (var slot in _slots)
                {
                    if (!slot.IsShowing)
                        continue;

                    var index = _indexOf[slot.Key];
                    Measure(_graphics, slot.Row);
                    var height = HeightOf(slot.Row);
                    if (height == _heights[index])
                        continue;

                    var was = HeightAt(index);
                    if (TopOf(index) + was <= top)
                        shift += height - was;

                    Learn(index, height);
                    changed = true;
                }

                if (!changed)
                    break;
            }

            foreach (var slot in _slots)
            {
                if (!slot.IsShowing)
                    continue;

                var index = _indexOf[slot.Key];
                slot.Row.Arrange(new RectangleF(bounds.X, bounds.Y + TopOf(index) - shift, bounds.Width, HeightAt(index)));
            }

            if (shift != 0f)
                ScrollOwner()?.ScrollBy(shift);

            if (Total() != total)
                InvalidateMeasure();
        }

        /// <inheritdoc />
        protected override void DrawContent(IGraphics g)
        {
            foreach (var slot in _slots)
                slot.Row.Draw(g);
        }

        /// <inheritdoc />
        protected override Element HitTestContent(Vector2 point)
        {
            return OnTop(_parts, point);
        }

        /// <summary>Rejects a row whose placement is not <see cref="ISized" />, or fixes its width: a row is as wide as the list.</summary>
        void Admit(Element row, IPlacement placement)
        {
            var sized = placement as ISized;
            if (placement != null && (sized == null || !float.IsNaN(sized.Width)))
                throw new InvalidOperationException(GetType().Name + " places a row by its height alone, never by " + placement.GetType().Name + " fixing its width.");
        }

        /// <summary>Measures <paramref name="row" /> at the list's width, and at the height its placement fixes where it fixes one.</summary>
        void Measure(IGraphics g, TRow row)
        {
            row.Measure(g, new Vector2(Width, FixedHeight(row, Unbounded)));
        }

        /// <summary>Returns the height <paramref name="row" />'s placement fixes, or else the height it asked for, and none where that is less.</summary>
        /// <remarks>The search for the rows in view relies on every row's top being at or below the one before.</remarks>
        static float HeightOf(TRow row)
        {
            return Math.Max(0f, FixedHeight(row, row.DesiredSize.Y));
        }

        /// <summary>Returns the height <paramref name="row" />'s placement fixes, or <paramref name="otherwise" /> where it fixes none.</summary>
        static float FixedHeight(TRow row, float otherwise)
        {
            var sized = row.Placement as ISized;
            return sized != null && !float.IsNaN(sized.Height) ? sized.Height : otherwise;
        }

        float Width => _width > 0f ? _width : 0f;

        float HeightAt(int index)
        {
            var height = _heights[index];
            return float.IsNaN(height) ? _estimate : height;
        }

        float TopOf(int index)
        {
            return (float)Places.SumOf(index);
        }

        float Total()
        {
            var count = _keys.Count;
            return count == 0 ? 0f : (float)(Places.SumOf(count) - Spacing);
        }

        /// <summary>The place of every row, worked out again first if the keys, the estimate or the spacing changed.</summary>
        RunningSums Places
        {
            get
            {
                if (_placesStale)
                {
                    _places.Reset(_keys.Count, _placeAt);
                    _placesStale = false;
                }

                return _places;
            }
        }

        /// <summary>Returns the first row whose bottom is below <paramref name="top" />, or the count if none is.</summary>
        int FirstEndingBelow(float top)
        {
            // A row ends above the top where the sum up to and including it, less the spacing after it, reaches no lower.
            var above = Places.CountWithin(top + (double)Spacing, false);
            return above < 0 ? 0 : above;
        }

        /// <summary>Returns the last row whose top is above <paramref name="bottom" />, or -1 if none is.</summary>
        int LastStartingAbove(float bottom)
        {
            var count = Places.CountWithin(bottom, true);
            return count < 0 ? -1 : Math.Min(count, _keys.Count - 1);
        }

        /// <summary>
        ///     Gives every key from <paramref name="from" /> to <paramref name="to" /> a row, keeping the row of a key that
        ///     has one, and takes the rows of keys outside that range back, except a row in use.
        /// </summary>
        void Realize(int from, int to)
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                var slot = _slots[i];
                if (!slot.IsShowing)
                    continue;

                var index = _indexOf[slot.Key];
                if ((index < from || index > to) && !IsInUse(slot.Row))
                    Release(i);
            }

            for (var index = from; index <= to; index++)
            {
                if (this[_keys[index]] == null)
                    Bind(index);
            }
        }

        /// <summary>Gives the key at <paramref name="index" /> a row, filled for it.</summary>
        void Bind(int index)
        {
            var key = _keys[index];
            var free = FreeSlot();
            var slot = _slots[free];
            slot.Key = key;
            slot.IsShowing = true;
            _slots[free] = slot;
            slot.Row.IsVisible = true;
            Fill(slot.Row, key);
        }

        /// <summary>Returns the index of a slot showing nothing, making a row for one where every row is in use.</summary>
        int FreeSlot()
        {
            for (var i = 0; i < _slots.Count; i++)
            {
                // A row taken from its key while in use keeps its focus or press until that ends, and is never given
                // another key meanwhile, where a press or Enter would reach that key's command.
                if (!_slots[i].IsShowing && !IsInUse(_slots[i].Row))
                    return i;
            }

            if (FnMakeRow == null)
                throw new InvalidOperationException("A virtual list needs FnMakeRow to make its rows.");

            var row = FnMakeRow();
            _parts.Add(row);
            _slots.Add(new Slot { Row = row });
            return _slots.Count - 1;
        }

        void Release(int slotIndex)
        {
            var slot = _slots[slotIndex];
            slot.IsShowing = false;
            slot.Key = default(TKey);
            _slots[slotIndex] = slot;
            slot.Row.IsVisible = false;
        }

        void Fill(TRow row, TKey key)
        {
            FnShowRow?.Invoke(row, key);
        }

        /// <summary>Records <paramref name="height" /> as the measured height of the row at <paramref name="index" />.</summary>
        void Learn(int index, float height)
        {
            var key = _keys[index];
            float was;
            if (_known.TryGetValue(key, out was))
                _knownTotal -= was;

            _known[key] = height;
            _knownTotal += height;

            var before = HeightAt(index);
            _heights[index] = height;
            if (!_placesStale && height != before)
                _places.Add(index, height - before);
        }

        /// <summary>Forgets every measured height, since a row's height depends on its width.</summary>
        void Rewidth(float width)
        {
            _width = width;
            _known.Clear();
            _knownTotal = 0f;
            _estimate = 0f;
            for (var i = 0; i < _keys.Count; i++)
                _heights[i] = float.NaN;

            _placesStale = true;
        }

        /// <summary>
        ///     Measures the rows that show keys, or the first key's row where none does, so keys never seen have a height to
        ///     count at.
        /// </summary>
        void Seed()
        {
            if (this[_keys[0]] == null && !ShowsAny())
                Bind(0);

            foreach (var slot in _slots)
            {
                if (!slot.IsShowing)
                    continue;

                Measure(_graphics, slot.Row);
                Learn(_indexOf[slot.Key], HeightOf(slot.Row));
            }

            Estimate();
        }

        /// <summary>Takes the average of the heights measured as the height of keys never seen, where it has none yet.</summary>
        void Estimate()
        {
            if (_estimate > 0f || _known.Count == 0)
                return;

            // Rows with no height at all would bring every key into view at once.
            _estimate = Math.Max(1f, _knownTotal / _known.Count);
            _placesStale = true;
        }

        bool ShowsAny()
        {
            foreach (var slot in _slots)
            {
                if (slot.IsShowing)
                    return true;
            }

            return false;
        }

        float Widest()
        {
            var widest = 0f;
            foreach (var slot in _slots)
            {
                if (slot.IsShowing && slot.Row.DesiredSize.X > widest)
                    widest = slot.Row.DesiredSize.X;
            }

            return widest;
        }

        /// <summary>Returns the nearest scroll view above this that scrolls down, or null if there is none.</summary>
        ScrollView ScrollOwner()
        {
            for (var above = Parent; above != null; above = above.Parent)
            {
                var view = above as ScrollView;
                if (view != null && view.ScrollsVertically)
                    return view;
            }

            return null;
        }

        /// <summary>Returns true if <paramref name="element" /> or anything in it has the keyboard, the pointer resting on it, or a press under way.</summary>
        static bool IsInUse(Element element)
        {
            if (element.IsFocused || element.IsPointerOver || element.IsPointerCaptured)
                return true;

            for (var i = 0; i < element.VisualChildCount; i++)
            {
                if (IsInUse(element.GetVisualChild(i)))
                    return true;
            }

            return false;
        }

        /// <summary>One row and the key it shows, if it shows one.</summary>
        struct Slot
        {
            public TRow Row;
            public TKey Key;
            public bool IsShowing;
        }
    }
}
