# Release Notes - Mal.MdkModMixin.Lumel

````````text
- 1.0.0-beta.26
  A subtree styled before any host held it, such as the card a tab view turns to as it is built, takes the theme of
  the host it is later put in, through elements between that were never styled.
  A dialog's docs say that Escape in a workspace closes it where CancelCommand is null or cannot execute, and that
  PerformCancel executes CancelCommand.
- 1.0.0-beta.25
  A glyph given a new font measures its halo again, so the halo stays centered. A scroll view leaves something longer
  than its view where any of it shows, and brings it in by its start only where none of it shows. A menu's wait on an
  item taken out of it opens and closes nothing.
  A drop-down whose search is turned off while it has narrowed the list brings back every choice.
- 1.0.0-beta.24
  A window layer lays out a window opened while the windows are laid out, as by a card loaded as a deck turns, in the
  same frame; closes cleanly when a popup's Closed closes the window beneath it on a press outside; and closes a window
  in the layer it was open in before opening it in another. A deck unloads a card loaded before it ever turned once
  another card is on top. A popup a window opens as it opens keeps the keyboard. A scroll view brings something longer
  than its view into view by its start, and stays where its start already shows.
- 1.0.0-beta.23
  MaxSize.Width, Height and Size: a placement that lets an element be as large as it asks, up to a limit, so what
  wraps inside it wraps there; a holder that would stretch it gives it no more than the limit (ILimited).
  A number box refuses a format whose numbers it cannot read back (thousands separators, more than 13 fixed decimals),
  and a text box calls OnTextChanged, so a number box raises ValueChanged, once an edit is complete, with the caret
  where the edit leaves it.
- 1.0.0-beta.22
  A virtual list never gives a row to another key while it has the keyboard or a press, even when Show takes its key
  away, so neither Enter nor a release reaches the new key's command; and grown taller, it fills the view to its new
  bottom. An element with FollowsVisibleArea set is arranged again whenever an element above it that clips is arranged
  to other bounds. A workspace ends a press on an element no longer shown without a release.
  Popup.Edge lines a popup below or above its anchor up with the anchor's left edge (the default) or its right edge.
- 1.0.0-beta.21
  VirtualList<TKey, TRow>: a column of rows, one per key, that holds rows only for the keys in view of the scroll views
  above it and reuses them as it scrolls, in a scroll view of its own or in a column with other things. Rows may
  differ in height: each is measured when it first comes into view and kept by its key, keys never seen count at the
  average, and rows above the view that turn out other than estimated move the scroll view by as much, so what is in
  view stays still. Show(keys) sets the keys, FnMakeRow makes a row and FnShowRow fills one for a key; a row holding
  keyboard focus, the pointer resting on it or a press under way keeps its key out of view; a row's placement may fix
  its height, and one fixing its width is refused. Showing, scrolling, drawing and hit testing cost what the rows in view
  cost, measured to a million keys. Element.VisibleArea returns what the clips above an element leave visible, and
  IsArrangeValid whether it is arranged; a host lays out again, up to MostLayoutPasses times a frame, while arranging
  leaves something to lay out. An element with Advances set has Advance called on every frame drawn, whether it is
  drawn or culled, and a reveal opens and closes by it, so one scrolled out of view still moves what is in view.
  A workspace lays out before it looks up what the pointer rests on, so after a scroll the element lit is the one the
  frame draws under the pointer. Element.IsPointerCaptured says whether a press that began on it is under way.
- 1.0.0-beta.20
  Inside a clip, an element whose bounds lie wholly outside it is not drawn, its children included, so a long list in
  a scroll view draws only the rows in view. IGraphics.IsClippedAway answers whether a rectangle, under the transforms
  in force, lies wholly outside the clip; an IGraphics of a mod's own needs it.
- 1.0.0-beta.19
  A coach mark shows a close mark tucked into its top right corner, lit on hover, which dismisses it as a press on the
  bubble does; CoachMarkLook sets CloseStyle, CloseSymbol, CloseSize, CloseSpacing and CloseInset, and
  GameTheme.CoachMarkClose is its default. A codex tip takes the first side with room that covers no open popup, or where every side covers one, the
  side that covers least.
- 1.0.0-beta.18
  A split button lays out its end part again when content is given to the end part or the end part is shown, after
  the split button was laid out with the end part hidden.
- 1.0.0-beta.17
  SplitButton: a button in two parts in one frame, its main part the button itself and End a button of its own
  at the right end past a divider, each with its own command, tip and focus, lit on its own. With End hidden it is a
  plain button. SplitButtonLook sets EndStyle, DividerColor and DividerThickness; GameTheme.SplitButton and
  GameTheme.SplitButtonEnd are its defaults.
- 1.0.0-beta.16
  A search box makes room for its cross only while the cross shows: at its own width it is as wide as its hint while
  empty, and given its width its field runs across the box until the cross comes.
- 1.0.0-beta.15
  A search box draws its own plate and edge, with its cross inside them at the right end, in room kept while the box
  is empty, so it never changes width as the cross comes and goes; at its own width it is as wide as what it
  shows, its words or its hint. SearchBoxLook takes Background, Border and Padding as any element, and ClearSpacing in place of Spacing;
  GameTheme.SearchBoxField is its field. TextBox.HintWidth is the width of its hint.
- 1.0.0-beta.14
  A tip or codex tip made with spanClasses true reads span classes, as Tip(markdown, true),
  Tip(template, arguments, true) and Tip.For or CodexTip.For with true; Tip.ReadsSpanClasses says how it was read.
- 1.0.0-beta.13
  A span renderer measures a SpanSize: its width, and how far it reaches above and below its line, which the line
  makes room for. RichTextLook.ReadsSpanClasses has markdown given to rich text read span classes, and
  Template.Parse(template, true) reads them in a template. A list item's bullet or number stands level with its first
  line's words.
- 1.0.0-beta.12
  A span class can have a SpanRenderer (SpanLook.Renderer), which measures and draws its words in place of the text:
  rich text breaks and trims the span as any other, and tells the renderer which pieces start and end it. Code is
  drawn by a CodeSpanRenderer, which a span class can use too.
- 1.0.0-beta.11
  Fenced code blocks (``` or ~~~): lines taken as written on one box across the width (RichTextLook.CodeBlockPadding).
  A code pill the line breaks is square where it breaks. RichText.TextWrapping: Trim shows the first line cut short with
  an ellipsis, NoWrap runs on past the width.
- 1.0.0-beta.10
  Code in rich text is set in Maltek Mono on a dark pill (RichTextLook.CodeShape), and a font the game has not loaded
  may have a stand-in drawn in its place: Maltek Mono's is the game's Monospace, shrunk to fit. Graphics fill a pill
  with FillPill.
- 1.0.0-beta.9
  Drag and drop: an element given a DropTarget takes data dragged from a DragHandle given DragData, or from a drag
  begun through its layer's DragDrop. While dragging, targets are in DragDrop.Accepting or DragDrop.Refusing, the one
  under the pointer in DragDrop.DraggedOver, and a ghost follows the pointer; Escape cancels. While a press holds the
  pointer, only the element holding it is under the pointer.
- 1.0.0-beta.8
  A combo box: a field to type into with a list of choices under it, narrowed as the player types; a choice
  picked or the words typed are the answer, raised as Committed. A text box raises GotFocus and LostFocus.
- 1.0.0-beta.7
  An element whose look sets FollowsUserBackgroundOpacity paints its background at the game's interface background
  opacity setting.
- 1.0.0-beta.6
  Focus taken inside a popup scrolls only the scroll views inside the popup.
- 1.0.0-beta.5
  A token box: editable words with tokens among them, each a pressable pill the caret steps over and Backspace
  removes whole, put in by code, marked where wrong, and wrapping where the box is narrow.
- 1.0.0-beta.4
  Only the top card of a deck is loaded, and turning to a card loads what is on it. A popup hanging from an element
  on a covered card closes.
- 1.0.0-beta.3
  A coach mark: a bubble of text hanging from an element with its tail aimed at it, dismissed by a press on it or,
  where asked, anywhere else. The world stays dimmed under a popup as the window beneath it asked.
- 1.0.0-beta.2
  A scroll view scrolls sideways or both ways, with a bar along its foot, and brings an element into view either way.
  The wheel turns as a Vector2, Shift and the wheel turning it sideways: OnWheel, InputRoot.Wheel, Workspace.Wheel and
  WheelEventArgs.Amount take a Vector2 now. A text area takes a sideways turn too.
- 1.0.0-beta.1
  First release, a beta: the API can still change between versions.

````````

---

*Release notes auto-generated from `_releasenotes` file. Last updated: 2026-12-16*
