using System;
using System.Collections.Generic;
using Lumel.Drawing;
using Lumel.Input;
using Lumel.Layout;
using Lumel.Styling;
using VRageMath;

namespace Lumel.Windows
{
    /// <summary>
    ///     The windows open over a screen, in the order they were opened: drawn after it with the last on top, and hit
    ///     tested before it from the top down.
    /// </summary>
    public sealed partial class WindowLayer
    {
        readonly List<Window> _open = new List<Window>();
        readonly List<Window> _walking = new List<Window>();
        int _changes;
        readonly List<Countdown> _countdowns = new List<Countdown>();
        readonly List<Countdown> _due = new List<Countdown>();
        int _now;
        ITheme _theme;
        float _userBackgroundOpacity = 1f;

        /// <summary>Creates a layer with no windows open.</summary>
        public WindowLayer()
        {
            DragDrop = new DragDrop(this);
        }

        /// <summary>Gets the drag and drop of the windows in this layer.</summary>
        public DragDrop DragDrop { get; }

        /// <summary>
        ///     Gets or sets the resources the windows open here, and the screen this layer covers, find above everything in
        ///     them: their workspace's.
        /// </summary>
        public ResourceDictionary Resources { get; set; }

        /// <summary>
        ///     Gets or sets the opacity, from 0 to 1, of the background of each element in the windows here whose
        ///     <see cref="Element.FollowsUserBackgroundOpacity" /> is set.
        /// </summary>
        /// <remarks>1 unless set; the game's screen sets it from the game's interface background opacity on every frame it draws.</remarks>
        public float UserBackgroundOpacity
        {
            get { return _userBackgroundOpacity; }
            set { _userBackgroundOpacity = MathHelper.Clamp(value, 0f, 1f); }
        }

        /// <summary>Gets the number of open windows.</summary>
        public int Count => _open.Count;

        /// <summary>
        ///     Gets the open window at <paramref name="index" /> counted from the bottom, with the first opened at 0.
        /// </summary>
        public Window this[int index] => _open[index];

        /// <summary>
        ///     Whether every open window is a floating one, which leaves the screen beneath free to use around them.
        /// </summary>
        public bool Floats
        {
            get
            {
                foreach (var window in _open)
                {
                    if (!(window is FloatingWindow))
                        return false;
                }

                return true;
            }
        }

        /// <summary>Gets the window opened last, which is drawn over the rest, or null if none is open.</summary>
        public Window Top => _open.Count > 0 ? _open[_open.Count - 1] : null;

        /// <summary>Gets the topmost modal window, which receives all input, or null if none is open.</summary>
        public Window Modal
        {
            get
            {
                for (var i = _open.Count - 1; i >= 0; i--)
                {
                    if (_open[i].IsModal)
                        return _open[i];
                }

                return null;
            }
        }

        /// <summary>
        ///     Makes this the layer over <paramref name="screen" />, so that everything on it opens its windows here.
        /// </summary>
        public void Covers(Element screen)
        {
            ((ILayered)screen).Layer = this;
        }

        /// <summary>Raised when a window is put on top of the layer, with that window.</summary>
        public event Action<Window> Opened;

        /// <summary>Raised when a window has been removed from the layer, however it closed, with that window.</summary>
        public event Action<Window> Closed;

        /// <summary>Puts <paramref name="window" /> on top; a window that is already open stays where it is.</summary>
        /// <remarks>A window open in another layer is closed there first.</remarks>
        public void Open(Window window)
        {
            if (_open.Contains(window))
                return;

            var other = window.Windows;
            if (other != null && other != this)
                other.Close(window);

            _open.Add(window);
            _changes++;
            ((ILayered)window).Layer = this;
            ((IThemed)window).UseTheme(_theme);
            ((IShown)window).IsShown = true;
            ((IWindowLifetime)window).PutUp();
            Opened?.Invoke(window);
        }

        /// <summary>
        ///     Gets or sets the theme that supplies the style for each control in a window here that has none, or null
        ///     to use Lumel's game look.
        /// </summary>
        public ITheme Theme
        {
            get { return _theme; }
            set
            {
                _theme = value;
                foreach (var window in _open)
                    ((IThemed)window).UseTheme(value);
            }
        }

        /// <summary>Removes <paramref name="window" />, if it is open.</summary>
        public void Close(Window window)
        {
            Close(window, CloseReason.Closed);
        }

        /// <summary>Removes <paramref name="window" />, if it is open, telling it it closed for <paramref name="reason" />.</summary>
        public void Close(Window window, CloseReason reason)
        {
            if (_open.Remove(window))
            {
                _changes++;
                TakenAway(window, reason);
            }
        }

        /// <summary>
        ///     Tells <paramref name="window" />, just removed, that it is closed for <paramref name="reason" /> and no longer
        ///     shown, then raises <see cref="Closed" />.
        /// </summary>
        void TakenAway(Window window, CloseReason reason)
        {
            ((ILayered)window).Layer = null;
            ((IShown)window).IsShown = false;
            ((IWindowLifetime)window).TakenAway(reason);
            Closed?.Invoke(window);
        }

        /// <summary>Returns true if <paramref name="window" /> is open.</summary>
        public bool IsOpen(Window window)
        {
            return _open.Contains(window);
        }

        /// <summary>
        ///     Lays out and draws every open window over <paramref name="area" />, each modal one over a backdrop
        ///     covering everything beneath it.
        /// </summary>
        /// <remarks>A window is as wide and as tall as its placement says where it says, and otherwise as it asks, up to the area.</remarks>
        public void Draw(IGraphics g, RectangleF area)
        {
            Draw(g, area, area);
        }

        /// <summary>
        ///     Lays out and draws every open window in the area it chose, the whole of <paramref name="screen" /> or the
        ///     terminal's <paramref name="terminal" /> within it, each modal one over a backdrop covering the screen.
        /// </summary>
        /// <remarks>
        ///     A window is as wide and as tall as its placement says where it says, and otherwise as it asks, up to its area.
        ///     A popup whose anchor is no longer shown here closes first.
        /// </remarks>
        public void Draw(IGraphics g, RectangleF screen, RectangleF terminal)
        {
            Layout(g, screen, terminal);
            Walk();
            foreach (var window in _walking)
            {
                if (!_open.Contains(window))
                    continue;

                // Painted once the window is measured, as a window works out its look, backdrop and all, at its first measure.
                if (window.IsModal && window.Backdrop.A > 0)
                    g.Fill(screen, window.Backdrop);

                window.DrawBehind(g);
                window.Draw(g);
            }

            DragDrop.DrawGhost(g);
        }

        /// <summary>
        ///     Closes every popup whose anchor is no longer shown here, as when it is taken out of the tree or something
        ///     holding it is hidden; a popup with <see cref="Popup.FnAnchor" /> moves to the element that finds instead,
        ///     where that is shown.
        /// </summary>
        void CloseStranded()
        {
            // Hiding an element raises nothing its descendants hear, so the open popups are checked once a frame: a walk up
            // from each anchor, of which there are rarely more than one or two.
            for (var i = 0; i < _open.Count;)
            {
                var popup = _open[i] as Popup;
                if (popup == null || !Stranded(popup))
                {
                    i++;
                    continue;
                }

                _open.RemoveAt(i);
                _changes++;
                TakenAway(popup, CloseReason.Closed);
            }
        }

        /// <summary>
        ///     Lays out every open window in the area it chose, the whole of <paramref name="screen" /> or the terminal's
        ///     <paramref name="terminal" /> within it, as <see cref="Draw(IGraphics, RectangleF, RectangleF)" /> does
        ///     before drawing.
        /// </summary>
        /// <remarks>For a host that hit tests what is laid out this frame before drawing it; costs little where nothing changed.</remarks>
        public void Layout(IGraphics g, RectangleF screen, RectangleF terminal)
        {
            CloseStranded();

            // A window opened or closed while the windows are measured, as by a deck turning inside one, is laid out by
            // another walk; each walk lays out again only what changed.
            for (var walk = 0; walk < Element.MostLayoutPasses; walk++)
            {
                var changes = _changes;
                Walk();
                foreach (var window in _walking)
                {
                    if (_open.Contains(window))
                        LayOut(g, window, screen, terminal);
                }

                if (changes == _changes)
                    break;
            }
        }

        /// <summary>Copies the open windows into the list walked, so a window opened or closed meanwhile changes nothing it walks.</summary>
        void Walk()
        {
            _walking.Clear();
            _walking.AddRange(_open);
        }

        /// <summary>
        ///     Lays out <paramref name="window" /> in the area it chose, the whole of <paramref name="screen" /> or the
        ///     terminal's <paramref name="terminal" /> within it.
        /// </summary>
        static void LayOut(IGraphics g, Window window, RectangleF screen, RectangleF terminal)
        {
            var area = window.Area == ScreenArea.Terminal ? terminal : screen;
            var sized = window.Placement as ISized;
            var wide = sized != null && !float.IsNaN(sized.Width);
            var tall = sized != null && !float.IsNaN(sized.Height);

            var floating = window as FloatingWindow;
            if (floating != null)
                ((IFloatingWindow)floating).Screen = g.ScreenBounds;

            for (var pass = 0; pass < Element.MostLayoutPasses; pass++)
            {
                var room = window.Room(area);
                window.Measure(g, new Vector2(wide ? sized.Width : room.X, tall ? sized.Height : room.Y));

                var size = window.DesiredSize;
                if (tall)
                    size.Y = sized.Height;

                if (wide)
                    size.X = sized.Width;

                window.Arrange(window.Place(area, size));
                if (window.IsMeasureValid && window.IsArrangeValid)
                    break;
            }
        }

        /// <summary>
        ///     Returns true if <paramref name="popup" /> hangs from an element no longer shown here, and nothing its
        ///     <see cref="Popup.FnAnchor" /> finds is shown here either; moves it to what that finds where it is.
        /// </summary>
        bool Stranded(Popup popup)
        {
            if (popup.Anchor == null || Shows(popup.Anchor))
                return false;

            var found = popup.FnAnchor?.Invoke();
            if (found == null || !Shows(found))
                return true;

            popup.Anchor = found;
            return false;
        }

        /// <summary>
        ///     Returns true if <paramref name="element" /> and everything holding it are visible and uncovered, on the
        ///     screen this layer covers or in a window open here.
        /// </summary>
        bool Shows(Element element)
        {
            for (var at = element; at != null; at = at.Parent)
            {
                if (!at.IsVisible || at.IsCovered)
                    return false;
            }

            return element.Windows == this;
        }

        /// <summary>
        ///     Runs <paramref name="action" /> once, on the first <see cref="Tick" /> at least <paramref name="ticks" />
        ///     after the last one, unless it is canceled first.
        /// </summary>
        /// <remarks>
        ///     Canceled as <paramref name="owner" /> stops being shown, as when the window it is in closes. Throws where
        ///     <paramref name="owner" /> is not shown.
        /// </remarks>
        public ICountdown After(Element owner, int ticks, Action action)
        {
            if (!owner.IsLoaded)
                throw new InvalidOperationException("Only an element that is shown can wait on a countdown.");

            var countdown = new Countdown(this, owner, _now + ticks, action);
            _countdowns.Add(countdown);
            return countdown;
        }

        /// <summary>Runs every countdown due at <paramref name="now" />, in the drawing's ticks, in the order they were made.</summary>
        /// <remarks>Called by the host once a frame, before the windows are laid out; it returns at once while nothing waits.</remarks>
        public void Tick(int now)
        {
            _now = now;
            if (_countdowns.Count == 0)
                return;

            for (var i = 0; i < _countdowns.Count; i++)
            {
                if (_countdowns[i].Due <= now)
                    _due.Add(_countdowns[i]);
            }

            foreach (var countdown in _due)
                _countdowns.Remove(countdown);

            // An action may cancel a countdown due with it, which then does not run.
            foreach (var countdown in _due)
                countdown.Run();

            _due.Clear();
        }

        /// <summary>
        ///     Closes every popup that a press at <paramref name="point" /> misses, from the top down to the first
        ///     window the press lands in, and returns true if any closed and the press goes no further.
        /// </summary>
        /// <remarks>
        ///     For whoever takes presses to ask before anything else, since a press that closes a popup goes no further,
        ///     unless it lands in the popup the last one closed hung from, as a press on a menu goes on to it once the
        ///     submenu it opened closes. A coach mark stays open through the press unless
        ///     <see cref="CoachMark.DismissesOnPressOutside" /> is set, and is dismissed by it otherwise, keeping the press
        ///     only where <see cref="CoachMark.PassesPressOutside" /> is cleared.
        /// </remarks>
        public bool Dismiss(Vector2 point)
        {
            Popup closed = null;
            var kept = false;
            var i = _open.Count - 1;
            for (; i >= 0; i--)
            {
                // A window closing may close others with it, as a popup's Closed may close a window beneath it.
                if (i >= _open.Count)
                {
                    i = _open.Count;
                    continue;
                }

                var window = _open[i];
                if (On(window, point) || !(window is Popup))
                    break;

                var mark = window as CoachMark;
                if (mark != null)
                {
                    if (!mark.DismissesOnPressOutside)
                        continue;

                    kept |= !mark.PassesPressOutside;
                    mark.Dismiss();
                    continue;
                }

                _open.RemoveAt(i);
                _changes++;
                TakenAway(window, CloseReason.Closed);
                closed = (Popup)window;
            }

            if (kept)
                return true;

            if (closed == null)
                return false;

            var under = i >= 0 ? _open[i] : null;
            return !(under is Popup && On(under, point) && WindowOf(closed.Anchor) == under);
        }

        /// <summary>Returns the window <paramref name="element" /> is in, or null if it is in none.</summary>
        static Window WindowOf(Element element)
        {
            var top = element;
            while (top?.Parent != null)
                top = top.Parent;

            return top as Window;
        }

        /// <summary>
        ///     Returns the element in the windows that a press at <paramref name="point" /> reaches, or null;
        ///     <paramref name="stopped" /> is true if a window there, or a modal one, keeps the press from the screen
        ///     beneath.
        /// </summary>
        /// <remarks>A window keeps every press on it to itself, where something in it takes the press or not.</remarks>
        public Element HitTest(Vector2 point, out bool stopped)
        {
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                var hit = _open[i].HitTest(point);
                if (hit != null || On(_open[i], point))
                {
                    stopped = true;
                    return hit;
                }

                if (_open[i].IsModal)
                {
                    stopped = true;
                    return null;
                }
            }

            stopped = false;
            return null;
        }

        /// <summary>
        ///     Returns the element in the windows that a wheel turned at <paramref name="point" /> is offered to first,
        ///     or null; <paramref name="stopped" /> is true if a window there, or a modal one, keeps it from the screen
        ///     beneath.
        /// </summary>
        public Element WheelAt(Vector2 point, out bool stopped)
        {
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                var window = _open[i];
                if (On(window, point) || window.IsModal)
                {
                    stopped = true;
                    return window.WheelAt(point);
                }
            }

            stopped = false;
            return null;
        }

        /// <summary>
        ///     Returns the element in the windows under the pointer at <paramref name="point" /> that has a tip to
        ///     show, or null; <paramref name="stopped" /> is set as for <see cref="HitTest" />.
        /// </summary>
        public Element TipOwnerAt(Vector2 point, out bool stopped)
        {
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                var found = _open[i].TipOwnerAt(point);
                if (found != null || On(_open[i], point) || _open[i].IsModal)
                {
                    stopped = true;
                    return found;
                }
            }

            stopped = false;
            return null;
        }

        /// <summary>
        ///     Returns the deepest accepting drop target at <paramref name="point" /> in the window there, or in a window
        ///     beneath where none is there and none above is modal, or null.
        /// </summary>
        public Element DropTargetAt(Vector2 point)
        {
            for (var i = _open.Count - 1; i >= 0; i--)
            {
                var found = _open[i].DropTargetAt(point);
                if (found != null || On(_open[i], point) || _open[i].IsModal)
                    return found;
            }

            return null;
        }

        /// <summary>
        ///     Returns true if <paramref name="point" /> is on <paramref name="window" />, anywhere in it whether or
        ///     not what is there takes input.
        /// </summary>
        static bool On(Window window, Vector2 point)
        {
            return window.IsVisible && window.Bounds.Contains(point);
        }
    }
}
