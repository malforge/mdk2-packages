// Sprocket mod support: everything a Space Engineers mod needs to give its blocks members in Sprocket's editor, in one
// file. Take it as the Mal.MdkModMixin.SprocketModSupport package, or copy this file into the mod as it is. A copy is
// replaced whole by a newer one and never edited: Sprocket reads what this file sends it.
// MIT license. Source: https://github.com/malforge/mdk2-packages

using System;
using System.Collections.Generic;
using Sandbox.ModAPI;
using VRage;
using VRage.Utils;
using VRageMath;

namespace Sprocket.ModSupport
{
    /// <summary>Registers a mod with Sprocket, so that its blocks get values, actions and signals in Sprocket's editor.</summary>
    /// <remarks>
    /// <para>
    /// A mod makes one registration, with <see cref="Register" />, as it loads. Everything in it lives in the namespace the
    /// mod gives in <see cref="SprocketMod.Namespace" />.
    /// </para>
    /// <para>
    /// Every id the mod gives Sprocket, for a member, a signal, a type, a word or a failure, is lowercase words joined by
    /// single underscores and starting with a letter, such as <c>power_level</c>. Ids are stored in players' programs: never
    /// change one once the mod is released.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// _sprocket = SprocketModSupport.Register(new SprocketMod
    ///     {
    ///         Namespace = "malforge.hover_repulsors",
    ///         Name = "Hover Repulsors",
    ///         Author = "Malware",
    ///     },
    ///     api =>
    ///     {
    ///         var controller = api.Block("FunctionalBlock", "HoverControllerLarge").InGroup("Hover");
    ///         controller.Real("ride_height", b => Height(b), (b, v) => SetHeight(b, v))
    ///                   .Named("ride height", "How high the vehicle rides above the ground.").Unit("m");
    ///     });
    /// </code>
    /// </example>
    public static class SprocketModSupport
    {
        static readonly ISprocketWiring Wiring = new Key();

        /// <summary>
        /// Registers <paramref name="mod" /> with Sprocket, and runs <paramref name="build" /> to describe the mod's blocks once
        /// Sprocket answers, whichever of the two loads first.
        /// </summary>
        /// <param name="mod">The mod's namespace, name and author.</param>
        /// <param name="build">Describes the mod's blocks, types and members on the <see cref="SprocketModBuilder" /> it is given.</param>
        /// <returns>The registration. Disposing it withdraws the registration from Sprocket.</returns>
        /// <remarks>
        /// <para>
        /// Call it from a session component's <c>LoadData</c> or later, never from a constructor or a static field, on every
        /// machine. Dispose the result in <c>UnloadData</c>. In a world without Sprocket, <paramref name="build" /> never runs.
        /// </para>
        /// <para>
        /// A namespace that breaks the naming convention, a missing <see cref="SprocketMod.Name" /> or
        /// <see cref="SprocketMod.Author" />, or a null <paramref name="build" /> throws from this call.
        /// </para>
        /// <para>
        /// A mistake inside <paramref name="build" />, or one Sprocket finds in what it describes, such as a member with no
        /// name or a namespace another mod has already registered, refuses the registration instead: the mod gets no members
        /// in Sprocket, and the game log has a line saying why. Other mods are not affected.
        /// </para>
        /// </remarks>
        public static IDisposable Register(SprocketMod mod, Action<SprocketModBuilder> build)
        {
            return new SprocketRegistration(Wiring, mod, build);
        }

        /// <summary>The key to the registration constructor, held by <see cref="SprocketModSupport" /> alone.</summary>
        sealed class Key : ISprocketWiring
        {
        }
    }

    /// <summary>Describes a mod to Sprocket as it registers: its namespace, and its name and author as players read them.</summary>
    /// <remarks>Given to <see cref="SprocketModSupport.Register" />. All three fields are required.</remarks>
    public struct SprocketMod
    {
        /// <summary>Holds the namespace unique to the mod, in which every id the mod gives Sprocket lives, such as <c>malforge.hover_repulsors</c>.</summary>
        /// <remarks>
        /// Make it the author's name and the mod's, joined by a dot, each lowercase words joined by underscores:
        /// <c>your_name.your_mod</c>. A namespace another mod has already registered is refused. The namespace is stored in
        /// players' programs: never change it once the mod is released.
        /// </remarks>
        public string Namespace;

        /// <summary>Holds the mod's name as players read it, such as "Hover Repulsors".</summary>
        /// <remarks>Required: <see cref="SprocketModSupport.Register" /> throws without it.</remarks>
        public string Name;

        /// <summary>Holds the mod's author as players read it.</summary>
        /// <remarks>Required: <see cref="SprocketModSupport.Register" /> throws without it.</remarks>
        public string Author;
    }

    /// <summary>Describes a mod's blocks and types to Sprocket, given to the mod's build callback once Sprocket has answered.</summary>
    /// <remarks>The mod gets it as the argument of the callback it passes to <see cref="SprocketModSupport.Register" />, and uses it only inside that callback.</remarks>
    public sealed class SprocketModBuilder
    {
        readonly ISprocketRegistry _registration;

        /// <summary>Makes the builder that fills <paramref name="registration" />.</summary>
        /// <param name="registration">The registration being described.</param>
        /// <remarks>For the wrapper's own use: a mod is given its builder by <see cref="SprocketModSupport.Register" />.</remarks>
        public SprocketModBuilder(ISprocketRegistry registration)
        {
            _registration = registration;
        }

        /// <summary>Returns the set of blocks of the type <paramref name="blockType" />, of <paramref name="subtypes" /> where any are given, to give members to.</summary>
        /// <param name="blockType">The block definition's <c>TypeId</c>, with or without <c>MyObjectBuilder_</c>: <c>Door</c> or <c>MyObjectBuilder_Door</c>.</param>
        /// <param name="subtypes">The definitions' <c>SubtypeId</c>s.</param>
        /// <remarks>
        /// With no <paramref name="subtypes" />, the set is every block of <paramref name="blockType" /> and of every type built
        /// on it. With some, it is exactly the blocks of <paramref name="blockType" /> with those subtypes. An empty
        /// <paramref name="blockType" /> throws.
        /// </remarks>
        public SprocketBlock Block(string blockType, params string[] subtypes)
        {
            if (string.IsNullOrEmpty(blockType))
                throw new ArgumentException("Block(...) needs the blocks' type, such as UpgradeModule.");

            const string builder = "MyObjectBuilder_";
            var full = blockType.StartsWith(builder, StringComparison.Ordinal) ? blockType : builder + blockType;
            return _registration.Scope(-1, full, subtypes ?? new string[0]);
        }

        /// <summary>Defines the type <paramref name="id" />, whose values are the fixed list of <paramref name="words" />, for choice members and options.</summary>
        /// <param name="id">The type's id in the mod's namespace.</param>
        /// <param name="words">The words as programs write them, in order. At least one.</param>
        /// <remarks>
        /// <para>
        /// Give every word a name for players with <see cref="SprocketType.Naming" />, or the registration is refused. An id or
        /// word that breaks the naming convention, no words, or an id the mod has already defined throws.
        /// </para>
        /// <para>
        /// Words are stored in players' programs. A word may be added after the mod is released, never removed or renamed.
        /// </para>
        /// </remarks>
        public SprocketType DefineType(string id, params string[] words)
        {
            return _registration.Define(new SprocketType(_registration, _registration.Namespace, Checked(id), CheckedWords(words)));
        }

        /// <summary>Defines a type from the enum <typeparamref name="T" />, with its id made from the enum's name and its words from the enum members' names.</summary>
        /// <typeparam name="T">The enum whose members the type's words stand for.</typeparam>
        /// <remarks>
        /// <para>
        /// A name is made an id by splitting it at each capital and joining the lowercase parts with underscores:
        /// <c>PowerMode</c> is <c>power_mode</c>, and <c>KilometersPerHour</c> is <c>kilometers_per_hour</c>.
        /// </para>
        /// <para>
        /// Give every word a name for players with <see cref="SprocketEnumType{T}.Naming(T, SprocketText)" />, or the
        /// registration is refused. Words are stored in players' programs, so renaming an enum member renames its word and
        /// breaks the programs using it: write the words out with <see cref="DefineType{T}(string, string[])" /> to rename
        /// members freely.
        /// </para>
        /// </remarks>
        public SprocketEnumType<T> DefineType<T>() where T : struct
        {
            return DefineType<T>(SprocketIds.FromName(typeof(T).Name));
        }

        /// <summary>Defines the type <paramref name="id" /> from the enum <typeparamref name="T" />, with its words made from the enum members' names.</summary>
        /// <typeparam name="T">The enum whose members the type's words stand for.</typeparam>
        /// <param name="id">The type's id in the mod's namespace.</param>
        /// <remarks>
        /// Each member's name is made a word as <see cref="DefineType{T}()" /> describes: <c>KilometersPerHour</c> is
        /// <c>kilometers_per_hour</c>. Give every word a name for players, or the registration is refused. Renaming an enum
        /// member renames its stored word.
        /// </remarks>
        public SprocketEnumType<T> DefineType<T>(string id) where T : struct
        {
            var values = (T[])Enum.GetValues(typeof(T));
            var words = new string[values.Length];
            for (var i = 0; i < values.Length; i++)
                words[i] = SprocketIds.FromName(values[i].ToString());

            return DefineType(id, words, values);
        }

        /// <summary>Defines the type <paramref name="id" /> from the enum <typeparamref name="T" />, with its words written out, one for each enum member in order.</summary>
        /// <typeparam name="T">The enum whose members the type's words stand for.</typeparam>
        /// <param name="id">The type's id in the mod's namespace.</param>
        /// <param name="words">The words as programs write them, one per enum member, in the order the members are declared.</param>
        /// <remarks>
        /// A count of <paramref name="words" /> that differs from the enum's member count throws. Give every word a name for
        /// players, or the registration is refused. With the words written out, an enum member can be renamed without
        /// changing what programs store.
        /// </remarks>
        public SprocketEnumType<T> DefineType<T>(string id, params string[] words) where T : struct
        {
            var values = (T[])Enum.GetValues(typeof(T));
            var given = words == null ? 0 : words.Length;
            if (given != values.Length)
                throw new ArgumentException($"Type {id} gives {given} words for the {values.Length} members of {typeof(T).Name}. Give one word per member, in order.");

            return DefineType(id, words, values);
        }

        /// <summary>Returns the type named <paramref name="fullName" />, defined by Sprocket or another mod, for the mod's choice members and options.</summary>
        /// <param name="fullName">The type's namespace and id joined by a dot, such as <c>sprocket.door_status</c>.</param>
        /// <remarks>
        /// Does not check that the type exists: a member or option using a type that is never registered is not offered to
        /// players. A name without a namespace, or one that breaks the naming convention, throws.
        /// </remarks>
        public SprocketType Type(string fullName)
        {
            var dot = string.IsNullOrEmpty(fullName) ? -1 : fullName.LastIndexOf('.');
            if (dot <= 0)
                throw new ArgumentException($"Type(\"{fullName}\") needs a full name, its namespace and its id, such as sprocket.door_status.");

            var space = fullName.Substring(0, dot);
            var id = fullName.Substring(dot + 1);
            SprocketIds.CheckNamespace(space);
            SprocketIds.Check(id, "Type id");
            return new SprocketType(_registration, space, id, new string[0]);
        }

        SprocketEnumType<T> DefineType<T>(string id, string[] words, T[] values) where T : struct
        {
            var type = new SprocketEnumType<T>(_registration, _registration.Namespace, Checked(id), CheckedWords(words), values);
            _registration.Define(type);
            return type;
        }

        static string Checked(string id)
        {
            SprocketIds.Check(id, "Type id");
            return id;
        }

        static string[] CheckedWords(string[] words)
        {
            if (words == null || words.Length == 0)
                throw new ArgumentException("A type needs at least one word.");

            foreach (var word in words)
                SprocketIds.Check(word, "Type word");
            return words;
        }
    }

    /// <summary>
    /// Represents a set of blocks a mod tells Sprocket about, and gives those blocks their members: values, functions,
    /// actions, awaitable actions and signals of the mod's own, and the game's own terminal members it whitelists.
    /// </summary>
    /// <remarks>
    /// <para>
    /// Made by <see cref="SprocketModBuilder.Block" />. A narrower set made from it with <see cref="Subtypes" /> has every
    /// member this set has, and may add its own or change the details of those it inherits with <see cref="Override" />.
    /// </para>
    /// <para>
    /// Every member made here needs a name and description given with <see cref="SprocketMember.Named" />, and every flag
    /// its readings given with <see cref="SprocketMember.Reading" />, or the registration is refused. A member id that
    /// breaks the naming convention, or one the mod has already used, throws.
    /// </para>
    /// </remarks>
    public sealed class SprocketBlock : ISprocketWired
    {
        readonly ISprocketRegistry _registration;
        readonly Dictionary<string, object> _said = new Dictionary<string, object>();

        /// <summary>
        /// Makes the set numbered <paramref name="index" />, which narrows the set numbered <paramref name="narrows" />, or is
        /// all blocks of the object builder type <paramref name="blockType" /> where <paramref name="narrows" /> is -1, of
        /// <paramref name="subtypes" /> where any are given.
        /// </summary>
        /// <param name="registration">The registration the set belongs to.</param>
        /// <param name="index">The set's place among the mod's sets.</param>
        /// <param name="narrows">The place of the set this one narrows, or -1.</param>
        /// <param name="blockType">The object builder type of the blocks, such as <c>MyObjectBuilder_Door</c>; null for a narrower set.</param>
        /// <param name="subtypes">The subtypes the set takes; empty for every subtype.</param>
        /// <remarks>For the wrapper's own use: a mod gets its sets from <see cref="SprocketModBuilder.Block" /> and <see cref="Subtypes" />.</remarks>
        public SprocketBlock(ISprocketRegistry registration, int index, int narrows, string blockType, string[] subtypes)
        {
            _registration = registration;
            Index = index;
            _said[SprocketWire.Index] = index;
            _said[SprocketWire.Narrows] = narrows;
            if (blockType != null)
                _said[SprocketWire.BlockType] = blockType;
            _said[SprocketWire.Subtypes] = subtypes;
        }

        /// <summary>Gets the set's place among the mod's sets of blocks.</summary>
        public int Index { get; }

        /// <summary>Lists the values, actions and signals of these blocks under a heading of the mod's own, <paramref name="heading" />.</summary>
        /// <param name="heading">The heading players read.</param>
        /// <returns>This set, so calls chain.</returns>
        /// <remarks>A member's own <see cref="SprocketMember.InGroup(SprocketText)" /> wins over the set's.</remarks>
        public SprocketBlock InGroup(SprocketText heading)
        {
            _said[SprocketWire.Group] = heading.Says;
            return this;
        }

        /// <summary>Lists the values, actions and signals of these blocks under <paramref name="group" />, one of Sprocket's own headings.</summary>
        /// <param name="group">The heading, such as <see cref="SprocketGroup.Power" />.</param>
        /// <returns>This set, so calls chain.</returns>
        /// <remarks>A member's own <see cref="SprocketMember.InGroup(SprocketGroup)" /> wins over the set's.</remarks>
        public SprocketBlock InGroup(SprocketGroup group)
        {
            _said[SprocketWire.SprocketsGroup] = group.Id;
            return this;
        }

        /// <summary>Returns the narrower set of the blocks in this set that have one of <paramref name="subtypes" />.</summary>
        /// <param name="subtypes">The definitions' <c>SubtypeId</c>s.</param>
        /// <remarks>
        /// The narrower set takes only blocks of exactly this set's type. They have every member this set has, and the set
        /// may add members of its own or change the details of inherited ones with <see cref="Override" />.
        /// </remarks>
        public SprocketBlock Subtypes(params string[] subtypes)
        {
            return _registration.Scope(Index, null, subtypes);
        }

        /// <summary>Puts the game's own terminal action or property <paramref name="gameId" /> of these blocks in Sprocket's organized list.</summary>
        /// <param name="gameId">The game's id for the action or property, as the block's terminal declares it.</param>
        /// <returns>The member, to give a name, description or options to.</returns>
        /// <remarks>
        /// <para>
        /// The member keeps the game's id, and needs no name: <see cref="SprocketMember.Named" /> is optional. Describe the
        /// values a whitelisted action takes with <see cref="SprocketMember.Taking" />.
        /// </para>
        /// <para>An id the block does not have is logged and left out. An empty <paramref name="gameId" /> throws.</para>
        /// </remarks>
        public SprocketMember Whitelist(string gameId) => _registration.Member(Index, SprocketWire.KindWhitelisted, gameId, false);

        /// <summary>Changes the details of the member <paramref name="id" /> that these blocks inherit from a wider set, for these blocks only.</summary>
        /// <param name="id">The id of the inherited member.</param>
        /// <returns>The override, to give the changed details to.</returns>
        /// <remarks>
        /// A member keeps its name on every block: change its description with <see cref="SprocketMember.Described" />, and
        /// its unit, range, readings or heading with their own methods. <see cref="SprocketMember.Named" /> on an override
        /// throws. An empty <paramref name="id" /> throws.
        /// </remarks>
        public SprocketMember Override(string id) => _registration.Member(Index, SprocketWire.KindOverride, id, false);

        /// <summary>Defines the signal <paramref name="id" />, a moment the mod raises on a block, which starts the automation waiting on it there.</summary>
        /// <param name="id">The signal's id in the mod's namespace.</param>
        /// <returns>The signal, to name and to raise.</returns>
        /// <remarks>Name it with <see cref="SprocketSignal.Named" />, or the registration is refused. Raise it with <see cref="SprocketSignal.Raise" />.</remarks>
        public SprocketSignal DefineSignal(string id) => new SprocketSignal(_registration, _registration.Member(Index, SprocketWire.KindSignal, id, true));

        /// <summary>Defines the real number <paramref name="id" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Real(string id, Func<IMyTerminalBlock, double> read, Action<IMyTerminalBlock, double> write = null) =>
            Value(id, SprocketWire.TypeReal, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (double)v)));

        /// <summary>Defines the integer <paramref name="id" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Integer(string id, Func<IMyTerminalBlock, long> read, Action<IMyTerminalBlock, long> write = null) =>
            Value(id, SprocketWire.TypeInteger, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (long)v)));

        /// <summary>Defines the flag <paramref name="id" />, on or off, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, and say how it reads both ways with
        /// <see cref="SprocketMember.Reading" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Flag(string id, Func<IMyTerminalBlock, bool> read, Action<IMyTerminalBlock, bool> write = null) =>
            Value(id, SprocketWire.TypeFlag, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (bool)v)));

        /// <summary>Defines the text <paramref name="id" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Text(string id, Func<IMyTerminalBlock, string> read, Action<IMyTerminalBlock, string> write = null) =>
            Value(id, SprocketWire.TypeText, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (string)v)));

        /// <summary>Defines the color <paramref name="id" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Color(string id, Func<IMyTerminalBlock, Color> read, Action<IMyTerminalBlock, Color> write = null) =>
            Value(id, SprocketWire.TypeColor, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (Color)v)));

        /// <summary>Defines the length of time <paramref name="id" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="read">Returns the value on the block. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Duration(string id, Func<IMyTerminalBlock, TimeSpan> read, Action<IMyTerminalBlock, TimeSpan> write = null) =>
            Value(id, SprocketWire.TypeDuration, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (TimeSpan)v)));

        /// <summary>Defines the choice <paramref name="id" />, whose value is one of the words of <paramref name="type" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="type">The type whose words the value is one of, from <see cref="SprocketModBuilder.DefineType(string, string[])" /> or <see cref="SprocketModBuilder.Type" />.</param>
        /// <param name="read">Returns the block's value as one of the words of <paramref name="type" />. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block, given one of the words of <paramref name="type" />. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Choice(string id, SprocketType type, Func<IMyTerminalBlock, string> read, Action<IMyTerminalBlock, string> write = null) =>
            Value(id, SprocketWire.TypeChoice, b => read(b), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, (string)v)), type.FullName);

        /// <summary>Defines the choice <paramref name="id" />, whose value is one of the words of the enum type <paramref name="type" />, which programs read through <paramref name="read" />, and set through <paramref name="write" /> where it is given.</summary>
        /// <typeparam name="T">The enum the type's words stand for.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="type">The enum type whose words the value is one of, from <see cref="SprocketModBuilder.DefineType{T}()" /> or its overloads.</param>
        /// <param name="read">Returns the block's value as the enum. Called when a program reads it, and on Sprocket's own cadence for a value that is not <see cref="SprocketMember.Announced" />.</param>
        /// <param name="write">Sets the value on the block, given as the enum. Without it, the value is read-only.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// The wrapper turns the enum value into its word and back. An enum value that has no word in <paramref name="type" />
        /// throws as it is read. Name the member with <see cref="SprocketMember.Named" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Choice<T>(string id, SprocketEnumType<T> type, Func<IMyTerminalBlock, T> read, Action<IMyTerminalBlock, T> write = null) where T : struct =>
            Value(id, SprocketWire.TypeChoice, b => type.Word(read(b)), write == null ? null : (Action<IMyTerminalBlock, object>)((b, v) => write(b, type.Value((string)v))), type.FullName);

        /// <summary>Defines the read-only real number <paramref name="id" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Real<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, double> read) =>
            Function(id, SprocketWire.TypeReal, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only real number <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Real<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, double> read) =>
            Function(id, SprocketWire.TypeReal, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the read-only integer <paramref name="id" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Integer<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, long> read) =>
            Function(id, SprocketWire.TypeInteger, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only integer <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, or the registration is refused. Give it a unit with
        /// <see cref="SprocketMember.Unit" />, or show it as a percentage with <see cref="SprocketMember.Percent" />.
        /// </remarks>
        public SprocketMember Integer<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, long> read) =>
            Function(id, SprocketWire.TypeInteger, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the read-only flag <paramref name="id" />, on or off, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, and say how it reads both ways with
        /// <see cref="SprocketMember.Reading" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Flag<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, bool> read) =>
            Function(id, SprocketWire.TypeFlag, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only flag <paramref name="id" />, on or off, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Name it with <see cref="SprocketMember.Named" />, and say how it reads both ways with
        /// <see cref="SprocketMember.Reading" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Flag<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, bool> read) =>
            Function(id, SprocketWire.TypeFlag, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the read-only text <paramref name="id" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Text<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, string> read) =>
            Function(id, SprocketWire.TypeText, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only text <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Text<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, string> read) =>
            Function(id, SprocketWire.TypeText, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the read-only color <paramref name="id" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Color<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, Color> read) =>
            Function(id, SprocketWire.TypeColor, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only color <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Color<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, Color> read) =>
            Function(id, SprocketWire.TypeColor, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the read-only choice <paramref name="id" />, whose value is one of the words of <paramref name="type" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="type">The type whose words the value is one of, from <see cref="SprocketModBuilder.DefineType(string, string[])" /> or <see cref="SprocketModBuilder.Type" />.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the block's value as one of the words of <paramref name="type" />, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Choice<T1>(string id, SprocketType type, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, string> read) =>
            Function(id, SprocketWire.TypeChoice, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])), type.FullName);

        /// <summary>Defines the read-only choice <paramref name="id" />, whose value is one of the words of <paramref name="type" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="type">The type whose words the value is one of, from <see cref="SprocketModBuilder.DefineType(string, string[])" /> or <see cref="SprocketModBuilder.Type" />.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the block's value as one of the words of <paramref name="type" />, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Choice<T1, T2>(string id, SprocketType type, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, string> read) =>
            Function(id, SprocketWire.TypeChoice, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])), type.FullName);

        /// <summary>Defines the read-only length of time <paramref name="id" />, which takes the option <paramref name="o1" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the option's value. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Duration<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, TimeSpan> read) =>
            Function(id, SprocketWire.TypeDuration, new ISprocketOption[] { o1 }, (b, g) => read(b, Read(o1, g[0])));

        /// <summary>Defines the read-only length of time <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> that the player fills in where the program reads it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="read">Returns the value on the block, given the block and the options' values. Called when a program reads it.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Duration<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, TimeSpan> read) =>
            Function(id, SprocketWire.TypeDuration, new ISprocketOption[] { o1, o2 }, (b, g) => read(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the action <paramref name="id" />, which <paramref name="run" /> does on the block at once when a program reaches it.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="run">Does the action on the block.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Runs on the server, where automation runs. Name it with <see cref="SprocketMember.Named" />, or the registration is
        /// refused. For an action that a program waits on until it is done, use
        /// <see cref="Awaitable(string, Func{IMyTerminalBlock, SprocketTask})" /> instead.
        /// </remarks>
        public SprocketMember Action(string id, Action<IMyTerminalBlock> run) =>
            Act(id, new ISprocketOption[0], (b, g) => run(b));

        /// <summary>Defines the action <paramref name="id" />, which takes the option <paramref name="o1" /> and which <paramref name="run" /> does on the block at once when a program reaches it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="run">Does the action on the block, given the block and the option's value.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Runs on the server, where automation runs. Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Action<T1>(string id, SprocketOption<T1> o1, Action<IMyTerminalBlock, T1> run) =>
            Act(id, new ISprocketOption[] { o1 }, (b, g) => run(b, Read(o1, g[0])));

        /// <summary>Defines the action <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> and which <paramref name="run" /> does on the block at once when a program reaches it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="run">Does the action on the block, given the block and the options' values.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Runs on the server, where automation runs. Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Action<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Action<IMyTerminalBlock, T1, T2> run) =>
            Act(id, new ISprocketOption[] { o1, o2 }, (b, g) => run(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the action <paramref name="id" />, which takes the options <paramref name="o1" />, <paramref name="o2" /> and <paramref name="o3" /> and which <paramref name="run" /> does on the block at once when a program reaches it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <typeparam name="T3">The type of value the third option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="o3">The third option, made with <see cref="Option" />.</param>
        /// <param name="run">Does the action on the block, given the block and the options' values.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>Runs on the server, where automation runs. Name it with <see cref="SprocketMember.Named" />, or the registration is refused.</remarks>
        public SprocketMember Action<T1, T2, T3>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, SprocketOption<T3> o3, Action<IMyTerminalBlock, T1, T2, T3> run) =>
            Act(id, new ISprocketOption[] { o1, o2, o3 }, (b, g) => run(b, Read(o1, g[0]), Read(o2, g[1]), Read(o3, g[2])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which <paramref name="start" /> begins on the block, returning the task that the program waits on until the mod ends it.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="start">Begins the action on the block and returns its task: a <c>new SprocketTask()</c> the mod ends later, or one of the tasks <see cref="SprocketTask" /> makes.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// <para>
        /// Runs on the server, where automation runs. The mod ends the task with <see cref="SprocketTask.Complete" />,
        /// <see cref="SprocketTask.Fail" /> or <see cref="SprocketTask.Conflicted" />, and with
        /// <see cref="SprocketTask.Cancel" /> when Sprocket stops it. A null task counts as one already completed.
        /// </para>
        /// <para>
        /// Name the member with <see cref="SprocketMember.Named" />, or the registration is refused. For a block with no event
        /// to end a task from, use <see cref="Awaitable(string, Action{IMyTerminalBlock})" /> instead.
        /// </para>
        /// </remarks>
        public SprocketMember Awaitable(string id, Func<IMyTerminalBlock, SprocketTask> start) =>
            Await(id, new ISprocketOption[0], (b, g) => start(b));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the option <paramref name="o1" /> and which <paramref name="start" /> begins on the block, returning the task that the program waits on until the mod ends it.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="start">Begins the action on the block, given the block and the option's value, and returns its task.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Func{IMyTerminalBlock, SprocketTask})" /> does: runs on the server, the mod
        /// ends the task, and a null task counts as one already completed. Name the member with
        /// <see cref="SprocketMember.Named" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1>(string id, SprocketOption<T1> o1, Func<IMyTerminalBlock, T1, SprocketTask> start) =>
            Await(id, new ISprocketOption[] { o1 }, (b, g) => start(b, Read(o1, g[0])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> and which <paramref name="start" /> begins on the block, returning the task that the program waits on until the mod ends it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="start">Begins the action on the block, given the block and the options' values, and returns its task.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Func{IMyTerminalBlock, SprocketTask})" /> does: runs on the server, the mod
        /// ends the task, and a null task counts as one already completed. Name the member with
        /// <see cref="SprocketMember.Named" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Func<IMyTerminalBlock, T1, T2, SprocketTask> start) =>
            Await(id, new ISprocketOption[] { o1, o2 }, (b, g) => start(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the options <paramref name="o1" />, <paramref name="o2" /> and <paramref name="o3" /> and which <paramref name="start" /> begins on the block, returning the task that the program waits on until the mod ends it.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <typeparam name="T3">The type of value the third option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="o3">The third option, made with <see cref="Option" />.</param>
        /// <param name="start">Begins the action on the block, given the block and the options' values, and returns its task.</param>
        /// <returns>The member, to give its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Func{IMyTerminalBlock, SprocketTask})" /> does: runs on the server, the mod
        /// ends the task, and a null task counts as one already completed. Name the member with
        /// <see cref="SprocketMember.Named" />, or the registration is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1, T2, T3>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, SprocketOption<T3> o3, Func<IMyTerminalBlock, T1, T2, T3, SprocketTask> start) =>
            Await(id, new ISprocketOption[] { o1, o2, o3 }, (b, g) => start(b, Read(o1, g[0]), Read(o2, g[1]), Read(o3, g[2])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which <paramref name="kick" /> begins on the block, for a block with no event to end a task from.</summary>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="kick">Begins the action on the block.</param>
        /// <returns>The member, to give <see cref="SprocketMember.PolledDone" />, its name and other details to.</returns>
        /// <remarks>
        /// <para>
        /// Say when it is done with <see cref="SprocketMember.PolledDone" />, or the registration is refused: Sprocket asks it
        /// on its own cadence while a program waits, and the program moves on once it holds. Fail the action with
        /// <see cref="SprocketMember.PolledFailure" />, and stop it with <see cref="SprocketMember.Cancelling" />, where the
        /// block needs it.
        /// </para>
        /// <para>
        /// Runs on the server, where automation runs. Name the member with <see cref="SprocketMember.Named" />, or the
        /// registration is refused. Where the block has an event for the end, use
        /// <see cref="Awaitable(string, Func{IMyTerminalBlock, SprocketTask})" /> instead: its task costs nothing while it
        /// waits, and the program moves on at once.
        /// </para>
        /// </remarks>
        public SprocketMember Awaitable(string id, Action<IMyTerminalBlock> kick) =>
            Kick(id, new ISprocketOption[0], (b, g) => kick(b));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the option <paramref name="o1" /> and which <paramref name="kick" /> begins on the block, for a block with no event to end a task from.</summary>
        /// <typeparam name="T1">The type of value the option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="kick">Begins the action on the block, given the block and the option's value.</param>
        /// <returns>The member, to give <see cref="SprocketMember.PolledDone" />, its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Action{IMyTerminalBlock})" /> does: say when it is done with
        /// <see cref="SprocketMember.PolledDone" />, and name it with <see cref="SprocketMember.Named" />, or the registration
        /// is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1>(string id, SprocketOption<T1> o1, Action<IMyTerminalBlock, T1> kick) =>
            Kick(id, new ISprocketOption[] { o1 }, (b, g) => kick(b, Read(o1, g[0])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the options <paramref name="o1" /> and <paramref name="o2" /> and which <paramref name="kick" /> begins on the block, for a block with no event to end a task from.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="kick">Begins the action on the block, given the block and the options' values.</param>
        /// <returns>The member, to give <see cref="SprocketMember.PolledDone" />, its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Action{IMyTerminalBlock})" /> does: say when it is done with
        /// <see cref="SprocketMember.PolledDone" />, and name it with <see cref="SprocketMember.Named" />, or the registration
        /// is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1, T2>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, Action<IMyTerminalBlock, T1, T2> kick) =>
            Kick(id, new ISprocketOption[] { o1, o2 }, (b, g) => kick(b, Read(o1, g[0]), Read(o2, g[1])));

        /// <summary>Defines the awaitable action <paramref name="id" />, which takes the options <paramref name="o1" />, <paramref name="o2" /> and <paramref name="o3" /> and which <paramref name="kick" /> begins on the block, for a block with no event to end a task from.</summary>
        /// <typeparam name="T1">The type of value the first option gives the callback.</typeparam>
        /// <typeparam name="T2">The type of value the second option gives the callback.</typeparam>
        /// <typeparam name="T3">The type of value the third option gives the callback.</typeparam>
        /// <param name="id">The member's id in the mod's namespace.</param>
        /// <param name="o1">The first option, made with <see cref="Option" />, which the player fills in on the step.</param>
        /// <param name="o2">The second option, made with <see cref="Option" />.</param>
        /// <param name="o3">The third option, made with <see cref="Option" />.</param>
        /// <param name="kick">Begins the action on the block, given the block and the options' values.</param>
        /// <returns>The member, to give <see cref="SprocketMember.PolledDone" />, its name and other details to.</returns>
        /// <remarks>
        /// Works as <see cref="Awaitable(string, Action{IMyTerminalBlock})" /> does: say when it is done with
        /// <see cref="SprocketMember.PolledDone" />, and name it with <see cref="SprocketMember.Named" />, or the registration
        /// is refused.
        /// </remarks>
        public SprocketMember Awaitable<T1, T2, T3>(string id, SprocketOption<T1> o1, SprocketOption<T2> o2, SprocketOption<T3> o3, Action<IMyTerminalBlock, T1, T2, T3> kick) =>
            Kick(id, new ISprocketOption[] { o1, o2, o3 }, (b, g) => kick(b, Read(o1, g[0]), Read(o2, g[1]), Read(o3, g[2])));

        /// <inheritdoc />
        Dictionary<string, object> ISprocketWired.Wire() => _said;

        static T Read<T>(SprocketOption<T> option, object given) => ((ISprocketOptionReading<T>)option).Read(given);

        SprocketMember Value(string id, string type, Func<IMyTerminalBlock, object> read, Action<IMyTerminalBlock, object> write, string of = null) =>
            ((ISprocketMemberWiring)_registration.Member(Index, SprocketWire.KindValue, id, true)).Valuing(type, of, read, write);

        SprocketMember Function(string id, string type, ISprocketOption[] options, Func<IMyTerminalBlock, object[], object> ask, string of = null) =>
            ((ISprocketMemberWiring)_registration.Member(Index, SprocketWire.KindFunction, id, true)).Asking(type, of, options, ask);

        SprocketMember Act(string id, ISprocketOption[] options, Action<IMyTerminalBlock, object[]> run) =>
            ((ISprocketMemberWiring)_registration.Member(Index, SprocketWire.KindAction, id, true)).Running(options, run);

        SprocketMember Await(string id, ISprocketOption[] options, Func<IMyTerminalBlock, object[], SprocketTask> start) =>
            ((ISprocketMemberWiring)_registration.Member(Index, SprocketWire.KindAwaitable, id, true)).Starting(options, start);

        SprocketMember Kick(string id, ISprocketOption[] options, Action<IMyTerminalBlock, object[]> kick) =>
            ((ISprocketMemberWiring)_registration.Member(Index, SprocketWire.KindAwaitable, id, true)).Kicking(options, kick);
    }

    /// <summary>Represents one member a mod gives its blocks in Sprocket, and sets its details one at a time.</summary>
    /// <remarks>
    /// <para>
    /// Made on a <see cref="SprocketBlock" />: a value, a function, an action, an awaitable action, a whitelisted terminal
    /// member, or an override. Every method returns the member, so calls chain.
    /// </para>
    /// <para>
    /// A detail that does not fit the member's kind throws as it is given, so a mistake shows on the first load. A missing
    /// detail that the member needs, such as its name, refuses the registration.
    /// </para>
    /// <para>
    /// Every method taking a <see cref="SprocketText" /> takes a plain string or a <c>MyStringId</c> naming one of the mod's
    /// own texts, read in the player's language. <see cref="Joined" /> and <see cref="Unit" /> take a plain string only.
    /// </para>
    /// </remarks>
    public sealed class SprocketMember : ISprocketMemberWiring, ISprocketWired
    {
        readonly Dictionary<string, object> _said = new Dictionary<string, object>();
        readonly ISprocketRegistry _registration;
        readonly string _kind;
        readonly List<KeyValuePair<Func<IMyTerminalBlock, bool>, SprocketFailure>> _polledFailures = new List<KeyValuePair<Func<IMyTerminalBlock, bool>, SprocketFailure>>();
        Action<IMyTerminalBlock, object[]> _kick;
        Func<IMyTerminalBlock, bool> _polledDone;
        Action<IMyTerminalBlock, SprocketCancel> _cancelling;

        /// <summary>Makes the member <paramref name="id" />, of the kind <paramref name="kind" />, on the set of blocks numbered <paramref name="scope" />.</summary>
        /// <param name="registration">The registration the member belongs to.</param>
        /// <param name="scope">The place of the member's set of blocks among the mod's sets.</param>
        /// <param name="kind">What the member is: a value, a function, an action, an awaitable action, a signal, a whitelisted terminal member or an override.</param>
        /// <param name="id">The member's id.</param>
        /// <remarks>For the wrapper's own use: a mod gets its members from the methods of <see cref="SprocketBlock" />.</remarks>
        public SprocketMember(ISprocketRegistry registration, int scope, string kind, string id)
        {
            _registration = registration;
            _kind = kind;
            Id = id;
            _said[SprocketWire.Scope] = scope;
            _said[SprocketWire.Kind] = kind;
            _said[SprocketWire.Id] = id;
        }

        /// <summary>Gets the member's id: in the mod's namespace, or the game's own id for a whitelisted member.</summary>
        public string Id { get; }

        /// <summary>Sets the name players read for the member in sentences, <paramref name="name" />, and the description shown in its tooltip, <paramref name="description" />.</summary>
        /// <param name="name">The name, as it reads in a sentence, such as "ride height".</param>
        /// <param name="description">The description, a whole sentence or more.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Required on every member the mod makes, or the registration is refused; optional on a whitelisted one. On an override
        /// it throws: a member keeps its name on every block, so change its description with <see cref="Described" />.
        /// </remarks>
        public SprocketMember Named(SprocketText name, SprocketText description)
        {
            if (_kind == SprocketWire.KindOverride)
                throw new InvalidOperationException($"Override of {Id}: a member keeps its name on every block. Change its description with Described(...).");

            _said[SprocketWire.Named] = name.Says;
            _said[SprocketWire.Described] = description.Says;
            return this;
        }

        /// <summary>Sets the description shown in the member's tooltip, <paramref name="description" />, and keeps its name.</summary>
        /// <param name="description">The description, a whole sentence or more.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>Use it on an override, to say how the inherited member behaves on these blocks.</remarks>
        public SprocketMember Described(SprocketText description)
        {
            _said[SprocketWire.Described] = description.Says;
            return this;
        }

        /// <summary>Lists the member under a heading of the mod's own, <paramref name="heading" />, in place of its set of blocks' heading.</summary>
        /// <param name="heading">The heading players read.</param>
        /// <returns>This member, so calls chain.</returns>
        public SprocketMember InGroup(SprocketText heading)
        {
            _said[SprocketWire.Group] = heading.Says;
            return this;
        }

        /// <summary>Lists the member under <paramref name="group" />, one of Sprocket's own headings, in place of its set of blocks' heading.</summary>
        /// <param name="group">The heading, such as <see cref="SprocketGroup.Power" />.</param>
        /// <returns>This member, so calls chain.</returns>
        public SprocketMember InGroup(SprocketGroup group)
        {
            _said[SprocketWire.SprocketsGroup] = group.Id;
            return this;
        }

        /// <summary>Sets the unit players see after the number, <paramref name="unit" />, such as "m/s".</summary>
        /// <param name="unit">The unit as players read it.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Does not convert anything: the mod's callbacks read and write the number in that unit. Throws on a member that is
        /// not a number, and on one already made a percentage with <see cref="Percent" />.
        /// </remarks>
        public SprocketMember Unit(string unit)
        {
            Numbered("A unit");
            if (_said.ContainsKey(SprocketWire.Percent))
                throw new InvalidOperationException($"Member {Id} is either a percentage or has a unit, not both.");

            _said[SprocketWire.Unit] = unit;
            return this;
        }

        /// <summary>Shows the number to players as 0 to 100 %, while the mod's callbacks read and write it as a share from 0 to 1.</summary>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>Throws on a member that is not a number, and on one already given a unit with <see cref="Unit" />.</remarks>
        public SprocketMember Percent()
        {
            Numbered("Percent");
            if (_said.ContainsKey(SprocketWire.Unit))
                throw new InvalidOperationException($"Member {Id} is either a percentage or has a unit, not both.");

            _said[SprocketWire.Percent] = true;
            return this;
        }

        /// <summary>Sets the lowest and highest value players can give, <paramref name="least" /> and <paramref name="most" />, the same on every block.</summary>
        /// <param name="least">The lowest value. For a percentage, a share from 0 to 1.</param>
        /// <param name="most">The highest value. For a percentage, a share from 0 to 1.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Does not guarantee what the mod's <c>write</c> is given: clamp the value there too. Throws on a member that is not
        /// a number.
        /// </remarks>
        public SprocketMember Range(double least, double most)
        {
            return Range(block => least, block => most);
        }

        /// <summary>Sets the lowest and highest value players can give per block, asked from the block each time through <paramref name="least" /> and <paramref name="most" />.</summary>
        /// <param name="least">Returns the lowest value for the block. For a percentage, a share from 0 to 1.</param>
        /// <param name="most">Returns the highest value for the block. For a percentage, a share from 0 to 1.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Asked as the editor shows a field and as a step is checked, never on a tick. Asked on the machine where the player
        /// edits, so on a client too: answer from what a client knows. Does not guarantee what the mod's <c>write</c> is
        /// given: clamp the value there too. Throws on a member that is not a number.
        /// </remarks>
        public SprocketMember Range(Func<IMyTerminalBlock, double> least, Func<IMyTerminalBlock, double> most)
        {
            Numbered("A range");
            _said[SprocketWire.Least] = least;
            _said[SprocketWire.Most] = most;
            return this;
        }

        /// <summary>Sets how a flag reads in a sentence when it is on, <paramref name="on" />, and when it is off, <paramref name="off" />, such as "has grip" and "has no grip".</summary>
        /// <param name="on">How the flag reads when it is on.</param>
        /// <param name="off">How the flag reads when it is off.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Required on every flag the mod makes, or the registration is refused. Throws on a member of the mod's own that is
        /// not a flag.
        /// </remarks>
        public SprocketMember Reading(SprocketText on, SprocketText off)
        {
            if (_kind != SprocketWire.KindOverride && _kind != SprocketWire.KindWhitelisted && Type != SprocketWire.TypeFlag)
                throw new InvalidOperationException($"Member {Id}: Reading(...) is for a flag.");

            _said[SprocketWire.ReadsOn] = on.Says;
            _said[SprocketWire.ReadsOff] = off.Says;
            return this;
        }

        /// <summary>Sets the word a sentence places between the value and its block, <paramref name="join" />, in place of "of".</summary>
        /// <param name="join">The joining word, such as "on".</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Use it where "of" reads wrong: <c>Joined("on")</c> makes the value read "the load on Lift 1". Throws on an action,
        /// an awaitable action or a signal.
        /// </remarks>
        public SprocketMember Joined(string join)
        {
            Valued("A joining word");
            _said[SprocketWire.Joined] = join;
            return this;
        }

        /// <summary>Tells Sprocket that the mod calls <see cref="Changed" /> every time the value changes, so Sprocket stops checking the value on its own cadence.</summary>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Does not call anything itself: a change the mod does not report with <see cref="Changed" /> is a change programs
        /// miss. Throws on an action, an awaitable action or a signal.
        /// </remarks>
        public SprocketMember Announced()
        {
            Valued("Announced");
            _said[SprocketWire.Announced] = true;
            return this;
        }

        /// <summary>Describes the values a whitelisted terminal action takes, <paramref name="options" />, so players can fill them in.</summary>
        /// <param name="options">Every value the action takes, made with <see cref="Option" />, in the order the game declares them.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// For a member made with <see cref="SprocketBlock.Whitelist" />, or an override of one. Throws on a member of the
        /// mod's own: give such a member its options where it is made.
        /// </remarks>
        public SprocketMember Taking(params ISprocketOption[] options)
        {
            if (_kind != SprocketWire.KindWhitelisted && _kind != SprocketWire.KindOverride)
                throw new InvalidOperationException($"Member {Id}: Taking(...) describes a whitelisted terminal action's options; give a member of your own its options where you make it.");

            _said[SprocketWire.Options] = Wired(options);
            return this;
        }

        /// <summary>Completes the awaitable action's task once <paramref name="done" /> returns true for the block.</summary>
        /// <param name="done">Returns whether the action is done on the block.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// <para>
        /// For an awaitable action made with a callback that begins it and returns nothing, which needs it, or the
        /// registration is refused. Throws on any other member.
        /// </para>
        /// <para>
        /// Sprocket asks <paramref name="done" /> on its own cadence while a program waits, so the program moves on a little
        /// after the block gets there, and every look costs. Where the block has an event for it, make the awaitable action
        /// with a callback that returns a <see cref="SprocketTask" />, and complete that task from the event instead: it costs
        /// nothing while it waits, and the program moves on at once.
        /// </para>
        /// </remarks>
        public SprocketMember PolledDone(Func<IMyTerminalBlock, bool> done)
        {
            Waited("PolledDone");
            _polledDone = done;
            return this;
        }

        /// <summary>Fails the awaitable action's task with <paramref name="failure" /> once <paramref name="fails" /> returns true for the block.</summary>
        /// <param name="fails">Returns whether the action has failed on the block.</param>
        /// <param name="failure">The failure the task ends with.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Asked on the same cadence as <see cref="PolledDone" />, and before it: where both hold at the same look, the task
        /// fails. Call it once for each way the action can fail; the first that holds, in the order given, ends the task. For
        /// an awaitable action made with a callback that begins it and returns nothing; throws on any other member.
        /// </remarks>
        public SprocketMember PolledFailure(Func<IMyTerminalBlock, bool> fails, SprocketFailure failure)
        {
            Waited("PolledFailure");
            _polledFailures.Add(new KeyValuePair<Func<IMyTerminalBlock, bool>, SprocketFailure>(fails, failure));
            return this;
        }

        /// <summary>Calls <paramref name="stopping" /> when Sprocket stops the awaitable action's task on a block, with the reason.</summary>
        /// <param name="stopping">Stops what the action began on the block, given the block and why Sprocket stopped it.</param>
        /// <returns>This member, so calls chain.</returns>
        /// <remarks>
        /// Make <paramref name="stopping" /> as fast as it can possibly be. The task has already ended as cancelled when it is
        /// called, so the stop needs no report, and the order of what it does does not matter. For an awaitable action made
        /// with a callback that begins it and returns nothing; throws on any other member.
        /// </remarks>
        public SprocketMember Cancelling(Action<IMyTerminalBlock, SprocketCancel> stopping)
        {
            Waited("Cancelling");
            _cancelling = stopping;
            return this;
        }

        /// <summary>Notifies Sprocket that the value may have changed on <paramref name="block" />, so everything reading it is checked again now.</summary>
        /// <param name="block">The block whose value may have changed.</param>
        /// <remarks>
        /// Call it on the game's main thread. It costs next to nothing where nothing in Sprocket reads the block, and does
        /// nothing before Sprocket has taken the registration. Calling it for every change, and saying so with
        /// <see cref="Announced" />, saves Sprocket checking the value on its own.
        /// </remarks>
        public void Changed(IMyTerminalBlock block)
        {
            _registration.Changed(block, Id);
        }

        /// <inheritdoc />
        SprocketMember ISprocketMemberWiring.Valuing(string type, string of, Func<IMyTerminalBlock, object> read, Action<IMyTerminalBlock, object> write)
        {
            _said[SprocketWire.Type] = type;
            if (of != null)
                _said[SprocketWire.Of] = of;
            _said[SprocketWire.Read] = read;
            if (write != null)
                _said[SprocketWire.Write] = write;
            return this;
        }

        /// <inheritdoc />
        SprocketMember ISprocketMemberWiring.Asking(string type, string of, ISprocketOption[] options, Func<IMyTerminalBlock, object[], object> ask)
        {
            _said[SprocketWire.Type] = type;
            if (of != null)
                _said[SprocketWire.Of] = of;
            _said[SprocketWire.Options] = Wired(options);
            _said[SprocketWire.Ask] = ask;
            return this;
        }

        /// <inheritdoc />
        SprocketMember ISprocketMemberWiring.Running(ISprocketOption[] options, Action<IMyTerminalBlock, object[]> run)
        {
            _said[SprocketWire.Options] = Wired(options);
            _said[SprocketWire.Run] = run;
            return this;
        }

        /// <inheritdoc />
        SprocketMember ISprocketMemberWiring.Starting(ISprocketOption[] options, Func<IMyTerminalBlock, object[], SprocketTask> start)
        {
            _said[SprocketWire.Options] = Wired(options);
            _said[SprocketWire.Start] = (Func<IMyTerminalBlock, object[], Dictionary<string, object>>)((block, given) => ((ISprocketWired)(start(block, given) ?? SprocketTask.Completed)).Wire());
            return this;
        }

        /// <inheritdoc />
        SprocketMember ISprocketMemberWiring.Kicking(ISprocketOption[] options, Action<IMyTerminalBlock, object[]> kick)
        {
            _kick = kick;
            return ((ISprocketMemberWiring)this).Starting(options, Kicked);
        }

        /// <inheritdoc />
        /// <remarks>Throws where the member lacks what it needs: a name and description, a flag's readings, an awaitable's end.</remarks>
        Dictionary<string, object> ISprocketWired.Wire()
        {
            var made = _kind != SprocketWire.KindWhitelisted && _kind != SprocketWire.KindOverride;
            if (made && !_said.ContainsKey(SprocketWire.Named))
                throw new InvalidOperationException($"Member {Id} has no name. Give it one, and a description, with Named(...).");

            if (made && Type == SprocketWire.TypeFlag && !_said.ContainsKey(SprocketWire.ReadsOn))
                throw new InvalidOperationException($"Flag {Id} has no readings. Say how it reads both ways with Reading(...).");

            if (_kick != null && _polledDone == null)
                throw new InvalidOperationException($"Awaitable action {Id} never ends. Say when it is done with PolledDone(...), or return a SprocketTask.");

            return _said;
        }

        string Type => _said.ContainsKey(SprocketWire.Type) ? _said[SprocketWire.Type] as string : null;

        void Valued(string detail)
        {
            if (_kind == SprocketWire.KindAction || _kind == SprocketWire.KindAwaitable || _kind == SprocketWire.KindSignal)
                throw new InvalidOperationException($"Member {Id}: {detail} is for a value or function, not an action or signal.");
        }

        void Numbered(string detail)
        {
            Valued(detail);
            var type = Type;
            if (type != null && type != SprocketWire.TypeReal && type != SprocketWire.TypeInteger)
                throw new InvalidOperationException($"Member {Id}: {detail} is for a number.");
        }

        void Waited(string detail)
        {
            if (_kick == null)
                throw new InvalidOperationException($"Member {Id}: {detail}(...) is for an awaitable action made without a task of its own.");
        }

        SprocketTask Kicked(IMyTerminalBlock block, object[] given)
        {
            _kick(block, given);
            var task = SprocketTask.Polled(() => _polledDone(block), () => Failing(block));
            if (_cancelling != null)
                task.Cancelling += stop => _cancelling(block, stop);
            return task;
        }

        SprocketFailure? Failing(IMyTerminalBlock block)
        {
            foreach (var fails in _polledFailures)
            {
                if (fails.Key(block))
                    return fails.Value;
            }

            return null;
        }

        static Dictionary<string, object>[] Wired(ISprocketOption[] options)
        {
            var wired = new Dictionary<string, object>[options.Length];
            for (var i = 0; i < options.Length; i++)
                wired[i] = options[i].Wire();
            return wired;
        }
    }

    /// <summary>Makes the options that a mod's functions, actions and awaitable actions take, which players fill in on the step.</summary>
    /// <remarks>
    /// Each option is named as players read it, with a plain string or a <c>MyStringId</c> naming one of the mod's own
    /// texts. Set a number option's unit or range on the <see cref="SprocketOption{T}" /> it returns.
    /// </remarks>
    public static class Option
    {
        static readonly ISprocketWiring Wiring = new Key();

        /// <summary>Makes a real number option called <paramref name="name" />, given to the callback as a <c>double</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to give its unit or range to and to pass to a member.</returns>
        public static SprocketOption<double> Real(SprocketText name) =>
            new SprocketOption<double>(Wiring, SprocketWire.TypeReal, null, name, given => given is double ? (double)given : 0.0);

        /// <summary>Makes an integer option called <paramref name="name" />, given to the callback as a <c>long</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to give its unit or range to and to pass to a member.</returns>
        public static SprocketOption<long> Integer(SprocketText name) =>
            new SprocketOption<long>(Wiring, SprocketWire.TypeInteger, null, name, given => given is long ? (long)given : 0L);

        /// <summary>Makes a flag option, on or off, called <paramref name="name" />, given to the callback as a <c>bool</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<bool> Flag(SprocketText name) =>
            new SprocketOption<bool>(Wiring, SprocketWire.TypeFlag, null, name, given => given is bool && (bool)given);

        /// <summary>Makes a text option called <paramref name="name" />, given to the callback as a <c>string</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<string> Text(SprocketText name) =>
            new SprocketOption<string>(Wiring, SprocketWire.TypeText, null, name, given => given as string ?? "");

        /// <summary>Makes a color option called <paramref name="name" />, given to the callback as a <c>Color</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<Color> Color(SprocketText name) =>
            new SprocketOption<Color>(Wiring, SprocketWire.TypeColor, null, name, given => given is Color ? (Color)given : VRageMath.Color.White);

        /// <summary>Makes a length of time option called <paramref name="name" />, written such as <c>2s</c> in programs and given to the callback as a <c>TimeSpan</c>.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<TimeSpan> Duration(SprocketText name) =>
            new SprocketOption<TimeSpan>(Wiring, SprocketWire.TypeDuration, null, name, given => given is TimeSpan ? (TimeSpan)given : TimeSpan.Zero);

        /// <summary>Makes an option called <paramref name="name" /> whose value is one of the words of <paramref name="type" />, given to the callback as the word.</summary>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <param name="type">The type whose words the value is one of.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<string> Choice(SprocketText name, SprocketType type) =>
            new SprocketOption<string>(Wiring, SprocketWire.TypeChoice, type.FullName, name, given => given as string ?? "");

        /// <summary>Makes an option called <paramref name="name" /> whose value is one of the words of the enum type <paramref name="type" />, given to the callback as the enum value.</summary>
        /// <typeparam name="T">The enum the type's words stand for.</typeparam>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <param name="type">The enum type whose words the value is one of.</param>
        /// <returns>The option, to pass to a member.</returns>
        public static SprocketOption<T> Choice<T>(SprocketText name, SprocketEnumType<T> type) where T : struct =>
            new SprocketOption<T>(Wiring, SprocketWire.TypeChoice, type.FullName, name, given => type.Value(given as string));

        /// <summary>The key to the option constructors, held by <see cref="Option" /> alone.</summary>
        sealed class Key : ISprocketWiring
        {
        }
    }

    /// <summary>Represents one option that a function, action or awaitable action takes, such as a height, which a player fills in on the step.</summary>
    /// <typeparam name="T">The type of value the mod's callback is given for the option.</typeparam>
    /// <remarks>Made by <see cref="Option" />. Every method returns the option, so calls chain.</remarks>
    public sealed class SprocketOption<T> : ISprocketOption, ISprocketOptionReading<T>
    {
        readonly Dictionary<string, object> _said = new Dictionary<string, object>();
        readonly Func<object, T> _read;

        /// <summary>Makes the option called <paramref name="name" />, of the kind of value <paramref name="type" />, whose value <paramref name="read" /> turns into what the mod's callback takes.</summary>
        /// <param name="wiring">The wrapper's key. Null throws.</param>
        /// <param name="type">The kind of value: real, integer, flag, text, color, duration or choice.</param>
        /// <param name="of">For a choice, the full name of the type whose words the value is one of; otherwise null.</param>
        /// <param name="name">What the field is called, as players read it.</param>
        /// <param name="read">Turns the value Sprocket gives into what the mod's callback takes.</param>
        /// <remarks>For the wrapper's own use: a mod gets its options from <see cref="Option" />.</remarks>
        public SprocketOption(ISprocketWiring wiring, string type, string of, SprocketText name, Func<object, T> read)
        {
            // The key is the gate: only the wrapper holds one, and a caller without one is refused.
            if (wiring == null)
                throw new ArgumentNullException(nameof(wiring));

            _said[SprocketWire.Type] = type;
            if (of != null)
                _said[SprocketWire.Of] = of;
            _said[SprocketWire.Named] = name.Says;
            _read = read;
        }

        /// <summary>Sets the unit players see after the option's value, <paramref name="unit" />, such as "m".</summary>
        /// <param name="unit">The unit as players read it.</param>
        /// <returns>This option, so calls chain.</returns>
        /// <remarks>
        /// Does not convert anything: the callback is given the number in that unit. Throws on an option that is not a number,
        /// and on one already made a percentage with <see cref="Percent" />.
        /// </remarks>
        public SprocketOption<T> Unit(string unit)
        {
            Numbered("A unit");
            if (_said.ContainsKey(SprocketWire.Percent))
                throw new InvalidOperationException("An option is either a percentage or has a unit, not both.");

            _said[SprocketWire.Unit] = unit;
            return this;
        }

        /// <summary>Has players give the option as 0 to 100 %, while the callback is given it as a share from 0 to 1.</summary>
        /// <returns>This option, so calls chain.</returns>
        /// <remarks>
        /// Without a range of its own, players can give 0 to 100 %. Throws on an option that is not a number, and on one
        /// already given a unit with <see cref="Unit" />.
        /// </remarks>
        public SprocketOption<T> Percent()
        {
            Numbered("Percent");
            if (_said.ContainsKey(SprocketWire.Unit))
                throw new InvalidOperationException("An option is either a percentage or has a unit, not both.");

            _said[SprocketWire.Percent] = true;
            return this;
        }

        /// <summary>Sets the lowest and highest value players can give for the option, <paramref name="least" /> and <paramref name="most" />, the same on every block.</summary>
        /// <param name="least">The lowest value. For a percentage, a share from 0 to 1.</param>
        /// <param name="most">The highest value. For a percentage, a share from 0 to 1.</param>
        /// <returns>This option, so calls chain.</returns>
        /// <remarks>
        /// Does not guarantee what the callback is given: clamp the value there too. Throws on an option that is not a number.
        /// </remarks>
        public SprocketOption<T> Range(double least, double most)
        {
            return Range(block => least, block => most);
        }

        /// <summary>Sets the lowest and highest value players can give for the option per block, asked from the block each time through <paramref name="least" /> and <paramref name="most" />.</summary>
        /// <param name="least">Returns the lowest value for the block. For a percentage, a share from 0 to 1.</param>
        /// <param name="most">Returns the highest value for the block. For a percentage, a share from 0 to 1.</param>
        /// <returns>This option, so calls chain.</returns>
        /// <remarks>
        /// Asked as the editor shows the field and as a step is checked, never on a tick, on the machine where the player
        /// edits. Does not guarantee what the callback is given: clamp the value there too. Throws on an option that is not a
        /// number.
        /// </remarks>
        public SprocketOption<T> Range(Func<IMyTerminalBlock, double> least, Func<IMyTerminalBlock, double> most)
        {
            Numbered("A range");
            _said[SprocketWire.Least] = least;
            _said[SprocketWire.Most] = most;
            return this;
        }

        /// <inheritdoc />
        Dictionary<string, object> ISprocketWired.Wire()
        {
            return _said;
        }

        /// <summary>The value Sprocket gives for the option, as the mod's callback takes it.</summary>
        T ISprocketOptionReading<T>.Read(object given)
        {
            return _read(given);
        }

        void Numbered(string detail)
        {
            var type = _said[SprocketWire.Type] as string;
            if (type != SprocketWire.TypeReal && type != SprocketWire.TypeInteger)
                throw new InvalidOperationException($"{detail} is for an option that is a number.");
        }
    }

    /// <summary>An option of any type, as a member lists the options it takes.</summary>
    public interface ISprocketOption : ISprocketWired
    {
    }

    /// <summary>Represents a type whose values are a fixed list of words, such as a mode or a unit, for choice members and options.</summary>
    /// <remarks>
    /// <para>
    /// One the mod defines with <see cref="SprocketModBuilder.DefineType(string, string[])" />, or one Sprocket or another
    /// mod defines, named with <see cref="SprocketModBuilder.Type" />.
    /// </para>
    /// <para>
    /// Its words are stored in players' programs: a word may be added after the mod is released, never removed or renamed.
    /// </para>
    /// </remarks>
    public class SprocketType : ISprocketWired
    {
        readonly Dictionary<string, Func<string>> _names = new Dictionary<string, Func<string>>();

        /// <summary>Makes the type <paramref name="id" /> in the namespace <paramref name="space" />, holding <paramref name="words" />.</summary>
        /// <param name="registry">The registration the type is made for. Null throws.</param>
        /// <param name="space">The namespace the type belongs to.</param>
        /// <param name="id">The type's id in its namespace.</param>
        /// <param name="words">The type's words in order; empty for a type defined elsewhere.</param>
        /// <remarks>For the wrapper's own use: a mod gets its types from <see cref="SprocketModBuilder" />.</remarks>
        public SprocketType(ISprocketRegistry registry, string space, string id, string[] words)
        {
            // The registry is the gate: types are made by the builder, which holds the mod's registration.
            if (registry == null)
                throw new ArgumentNullException(nameof(registry));

            Namespace = space;
            Id = id;
            Words = words;
        }

        /// <summary>Gets the namespace the type belongs to.</summary>
        public string Namespace { get; }

        /// <summary>Gets the type's id in its namespace, such as <c>speed_unit</c>.</summary>
        public string Id { get; }

        /// <summary>Gets the type's full name, its namespace and id joined by a dot, such as <c>malforge.hover_repulsors.speed_unit</c>.</summary>
        public string FullName => Namespace + "." + Id;

        /// <summary>Gets the type's words as programs write them, in order.</summary>
        /// <remarks>Empty for a type named with <see cref="SprocketModBuilder.Type" />.</remarks>
        public string[] Words { get; }

        /// <summary>Gets whether the mod defined this type, rather than naming one defined elsewhere.</summary>
        public bool IsDefined => Words.Length > 0;

        /// <summary>Sets the name players read for the word <paramref name="word" />, <paramref name="name" />.</summary>
        /// <param name="word">One of the type's words.</param>
        /// <param name="name">The name players read for it.</param>
        /// <returns>This type, so calls chain.</returns>
        /// <remarks>
        /// Every word of a type the mod defines needs a name, or the registration is refused. A word the type does not have
        /// throws, so any word of a type named with <see cref="SprocketModBuilder.Type" /> does.
        /// </remarks>
        public SprocketType Naming(string word, SprocketText name)
        {
            if (Array.IndexOf(Words, word) < 0)
                throw new ArgumentException($"Type {FullName} has no word \"{word}\" to name.");

            _names[word] = name.Says;
            return this;
        }

        /// <inheritdoc />
        /// <remarks>Throws where a word has no name.</remarks>
        Dictionary<string, object> ISprocketWired.Wire()
        {
            var names = new Func<string>[Words.Length];
            for (var i = 0; i < Words.Length; i++)
            {
                Func<string> name;
                if (!_names.TryGetValue(Words[i], out name))
                    throw new InvalidOperationException($"Word \"{Words[i]}\" of type {FullName} has no name. Give each word one with Naming(...).");
                names[i] = name;
            }

            return new Dictionary<string, object>
            {
                { SprocketWire.Id, Id },
                { SprocketWire.Words, Words },
                { SprocketWire.WordNames, names }
            };
        }
    }

    /// <summary>Represents a type whose words stand for the members of the enum <typeparamref name="T" />, so the mod reads and writes the enum itself.</summary>
    /// <typeparam name="T">The enum the type's words stand for.</typeparam>
    /// <remarks>
    /// Made by <see cref="SprocketModBuilder.DefineType{T}()" /> and its overloads. Each word is an enum member's name made
    /// an id, unless the words were written out: then renaming a member renames a stored word, which breaks the programs
    /// using it.
    /// </remarks>
    public sealed class SprocketEnumType<T> : SprocketType where T : struct
    {
        readonly T[] _values;

        /// <summary>Makes the type <paramref name="id" /> in the namespace <paramref name="space" />, its <paramref name="words" /> standing for <paramref name="values" /> in order.</summary>
        /// <param name="registry">The registration the type is made for. Null throws.</param>
        /// <param name="space">The namespace the type belongs to.</param>
        /// <param name="id">The type's id in its namespace.</param>
        /// <param name="words">The type's words in order.</param>
        /// <param name="values">The enum values the words stand for, in the same order.</param>
        /// <remarks>For the wrapper's own use: a mod gets its types from <see cref="SprocketModBuilder" />.</remarks>
        public SprocketEnumType(ISprocketRegistry registry, string space, string id, string[] words, T[] values)
            : base(registry, space, id, words)
        {
            _values = values;
        }

        /// <summary>Sets the name players read for the word that stands for <paramref name="value" />, <paramref name="name" />.</summary>
        /// <param name="value">The enum value whose word is named.</param>
        /// <param name="name">The name players read for it.</param>
        /// <returns>This type, so calls chain.</returns>
        /// <remarks>Every word needs a name, or the registration is refused. A value with no word in the type throws.</remarks>
        public SprocketEnumType<T> Naming(T value, SprocketText name)
        {
            Naming(Word(value), name);
            return this;
        }

        /// <summary>Returns the word that stands for <paramref name="value" />.</summary>
        /// <param name="value">The enum value.</param>
        /// <returns>The word as programs write it.</returns>
        /// <remarks>A value with no word in the type throws.</remarks>
        public string Word(T value)
        {
            var at = Array.IndexOf(_values, value);
            if (at < 0)
                throw new ArgumentException($"{value} has no word in type {FullName}.");

            return Words[at];
        }

        /// <summary>Returns the enum value that <paramref name="word" /> stands for, or <c>default(T)</c> if it stands for none.</summary>
        /// <param name="word">The word as programs write it.</param>
        /// <returns>The enum value.</returns>
        public T Value(string word)
        {
            var at = Array.IndexOf(Words, word);
            return at < 0 ? default(T) : _values[at];
        }
    }

    /// <summary>Represents a signal: a moment a mod raises on its blocks, such as "gains grip", which starts the automation waiting on it.</summary>
    /// <remarks>Made by <see cref="SprocketBlock.DefineSignal" />. Every method but <see cref="Raise" /> returns the signal, so calls chain.</remarks>
    public sealed class SprocketSignal : ISprocketWired
    {
        readonly ISprocketRegistry _registration;
        readonly SprocketMember _member;

        /// <summary>Makes the signal that <paramref name="member" /> describes, raised through <paramref name="registration" />.</summary>
        /// <param name="registration">The registration the signal belongs to.</param>
        /// <param name="member">The member holding the signal's id, name and heading.</param>
        /// <remarks>For the wrapper's own use: a mod gets its signals from <see cref="SprocketBlock.DefineSignal" />.</remarks>
        public SprocketSignal(ISprocketRegistry registration, SprocketMember member)
        {
            _registration = registration;
            _member = member;
        }

        /// <summary>Gets the signal's id in the mod's namespace.</summary>
        public string Id => _member.Id;

        /// <summary>Sets the name players read for the signal, <paramref name="name" />, and the description shown in its tooltip, <paramref name="description" />.</summary>
        /// <param name="name">The name, as it reads in a sentence, such as "gains grip".</param>
        /// <param name="description">The description, a whole sentence or more.</param>
        /// <returns>This signal, so calls chain.</returns>
        /// <remarks>Required, or the registration is refused.</remarks>
        public SprocketSignal Named(SprocketText name, SprocketText description)
        {
            _member.Named(name, description);
            return this;
        }

        /// <summary>Lists the signal under a heading of the mod's own, <paramref name="heading" />, in place of its set of blocks' heading.</summary>
        /// <param name="heading">The heading players read.</param>
        /// <returns>This signal, so calls chain.</returns>
        public SprocketSignal InGroup(SprocketText heading)
        {
            _member.InGroup(heading);
            return this;
        }

        /// <summary>Lists the signal under <paramref name="group" />, one of Sprocket's own headings, in place of its set of blocks' heading.</summary>
        /// <param name="group">The heading, such as <see cref="SprocketGroup.Signals" />.</param>
        /// <returns>This signal, so calls chain.</returns>
        public SprocketSignal InGroup(SprocketGroup group)
        {
            _member.InGroup(group);
            return this;
        }

        /// <summary>Raises the signal on <paramref name="block" />, which starts every sequence waiting on it there.</summary>
        /// <param name="block">The block the moment happened on.</param>
        /// <remarks>
        /// Call it on the server, on the game's main thread: a raise on a client is ignored. A raise where nothing waits costs
        /// next to nothing. Does nothing before Sprocket has taken the registration.
        /// </remarks>
        public void Raise(IMyTerminalBlock block)
        {
            _registration.Raise(block, Id);
        }

        /// <inheritdoc />
        Dictionary<string, object> ISprocketWired.Wire() => ((ISprocketWired)_member).Wire();
    }

    /// <summary>Represents one run of a mod's awaitable action on one block, which a program waits on until the mod ends it.</summary>
    /// <remarks>
    /// <para>
    /// Make one with <c>new SprocketTask()</c>, which runs until the mod ends it, or with <see cref="Delay" />,
    /// <see cref="Polled(Func{bool})" />, <see cref="Completed" />, <see cref="Failed" />, <see cref="Then" />,
    /// <see cref="WhenAll" /> or <see cref="WhenAny" />. Make and end it on the game's main thread.
    /// </para>
    /// <para>
    /// A task ends exactly once. The first of <see cref="Complete" />, <see cref="Fail" />, <see cref="Conflicted" /> or
    /// <see cref="Cancel" /> decides how it ended, and later calls are ignored. Once Sprocket has stopped the task through
    /// <see cref="Cancelling" />, it ends as cancelled whichever of them ends it.
    /// </para>
    /// </remarks>
    public sealed class SprocketTask : ISprocketWired
    {
        static readonly ISprocketWiring Wiring = new Key();
        readonly List<Action<SprocketTask>> _ending = new List<Action<SprocketTask>>();
        Action<string, string, string, string> _heard;
        Action _poll;
        Action<SprocketCancel> _forward;
        string _stuck;
        string _stuckKey;
        bool _stopped;

        /// <summary>Occurs when Sprocket stops the task, with the reason it stopped it.</summary>
        /// <remarks>
        /// <para>
        /// Stop the work right away, as fast as it can possibly be done, then call <see cref="Cancel" />. A task that has not
        /// ended a second later is logged as breaking the mod support guidelines.
        /// </para>
        /// <para>
        /// A stop is never optional: Sprocket has already let go, and nothing the task reports after it reaches the program.
        /// Once Sprocket has stopped it, the task ends as cancelled however it ends, so what the mod does to stop may raise its
        /// own events in any order.
        /// </para>
        /// </remarks>
        public event Action<SprocketCancel> Cancelling;

        /// <summary>Gets whether the task has ended, whichever way it ended.</summary>
        public bool IsEnded => Outcome != null;

        /// <summary>Gets how the task ended: <c>completed</c>, <c>failed</c>, <c>conflicted</c> or <c>cancelled</c>, or null while it runs.</summary>
        public string Outcome { get; private set; }

        /// <summary>Gets the failure the task ended with, where it failed or conflicted.</summary>
        /// <remarks>Holds an empty <see cref="SprocketFailure" />, with no id, while the task runs and where it completed or was cancelled.</remarks>
        public SprocketFailure Failure { get; private set; }

        /// <summary>Notifies Sprocket that the task is done, so the program waiting on it moves on.</summary>
        public void Complete()
        {
            End(SprocketWire.Completed, default(SprocketFailure));
        }

        /// <summary>Notifies Sprocket that the task failed, for the reason <paramref name="failure" /> gives.</summary>
        /// <param name="failure">Why the task failed.</param>
        /// <remarks>The sequence stops with that failure, unless the program catches it.</remarks>
        public void Fail(SprocketFailure failure)
        {
            End(SprocketWire.Failed, failure);
        }

        /// <summary>Notifies Sprocket that something outside the task took over, such as a player changing the block by hand, for the reason <paramref name="failure" /> gives.</summary>
        /// <param name="failure">What took over.</param>
        /// <remarks>
        /// Does not mean that the action went wrong: the sequence stops, and players see <paramref name="failure" /> as a
        /// warning rather than an error. For an action that went wrong, call <see cref="Fail" />.
        /// </remarks>
        public void Conflicted(SprocketFailure failure)
        {
            End(SprocketWire.Conflicted, failure);
        }

        /// <summary>Notifies Sprocket that the task has stopped, after Sprocket asked for it through <see cref="Cancelling" />.</summary>
        /// <remarks>
        /// Call it as soon as the work has stopped. A task made by <see cref="Polled(Func{bool})" /> or
        /// <see cref="Delay" /> says so by itself.
        /// </remarks>
        public void Cancel()
        {
            End(SprocketWire.Cancelled, default(SprocketFailure));
        }

        /// <summary>Calls <paramref name="ending" /> once the task has ended, whichever way it ended.</summary>
        /// <param name="ending">Called once, when the task ends.</param>
        /// <remarks>
        /// Calls it right away if the task has already ended. Use it to unsubscribe from the events the task is ended from.
        /// </remarks>
        public void Ended(Action ending)
        {
            Ended(task => ending());
        }

        /// <summary>Notifies Sprocket that the task is stuck, with <paramref name="message" /> as the reason players see on the waiting step.</summary>
        /// <param name="message">
        /// A whole sentence that stands on its own, such as "The other side is full.", shown to players as written; null once
        /// the task is moving again.
        /// </param>
        /// <remarks>
        /// Does not mean that the task has failed: it keeps running, and the program keeps waiting. Call <c>Stuck(null)</c>
        /// once it is moving again, which clears the reason. Ignored once the task has ended, and when
        /// <paramref name="message" /> is the one already given.
        /// </remarks>
        public void Stuck(SprocketText message)
        {
            var said = message.Says();
            if (IsEnded || _stuck == said && _stuckKey == message.Key)
                return;

            _stuck = said;
            _stuckKey = message.Key;
            _heard?.Invoke(SprocketWire.Stuck, null, said, message.Key);
        }

        /// <summary>Returns a task that runs this one, then the one <paramref name="next" /> makes once this one has completed.</summary>
        /// <param name="next">Makes the next task. Called only where this one completed.</param>
        /// <returns>The task standing for both.</returns>
        /// <remarks>
        /// The returned task completes as the second does, and ends as either one fails, conflicts or is cancelled. Sprocket
        /// stops it through whichever of the two is running. A null from <paramref name="next" /> counts as a task already
        /// completed.
        /// </remarks>
        public SprocketTask Then(Func<SprocketTask> next)
        {
            var chain = new SprocketTask();
            chain.Follow(this);
            Ended(done =>
            {
                if (done.Outcome != SprocketWire.Completed)
                {
                    chain.EndAs(done);
                    return;
                }

                var following = next() ?? Completed;
                chain.Follow(following);
                following.Ended(chain.EndAs);
            });
            return chain;
        }

        /// <summary>Returns a task that completes once all of <paramref name="tasks" /> have completed.</summary>
        /// <param name="tasks">The tasks to wait on.</param>
        /// <returns>The task standing for all of them.</returns>
        /// <remarks>
        /// Where one of them fails, conflicts or is cancelled first, the returned task ends the same way, and the others are
        /// asked to stop, with the cause <see cref="SprocketCancelCause.OtherEnded" />. With no tasks, it is already completed.
        /// </remarks>
        public static SprocketTask WhenAll(IEnumerable<SprocketTask> tasks)
        {
            var all = new SprocketTask();
            var waiting = new List<SprocketTask>(tasks);
            var left = waiting.Count;
            all.Waiting(waiting);
            if (left == 0)
                all.Complete();

            foreach (var task in waiting)
            {
                task.Ended(done =>
                {
                    if (all.IsEnded)
                        return;

                    if (done.Outcome != SprocketWire.Completed)
                    {
                        all.EndAs(done);
                        StopAll(waiting);
                    }
                    else if (--left == 0)
                        all.Complete();
                });
            }

            return all;
        }

        /// <summary>Returns a task that ends as the first of <paramref name="tasks" /> to end, whichever way that one ended.</summary>
        /// <param name="tasks">The tasks to wait on.</param>
        /// <returns>The task standing for all of them.</returns>
        /// <remarks>
        /// The others are asked to stop, with the cause <see cref="SprocketCancelCause.OtherEnded" />. With no tasks, it never
        /// ends by itself.
        /// </remarks>
        public static SprocketTask WhenAny(IEnumerable<SprocketTask> tasks)
        {
            var any = new SprocketTask();
            var waiting = new List<SprocketTask>(tasks);
            any.Waiting(waiting);
            foreach (var task in waiting)
            {
                task.Ended(done =>
                {
                    if (any.IsEnded)
                        return;

                    any.EndAs(done);
                    StopAll(waiting);
                });
            }

            return any;
        }

        /// <summary>Returns a task that completes once <paramref name="seconds" /> of game time have passed.</summary>
        /// <param name="seconds">How long to wait, in seconds of game time.</param>
        /// <returns>The task.</returns>
        /// <remarks>Looked at on Sprocket's own cadence while a program waits, as <see cref="Polled(Func{bool})" /> is, so it completes at the first look after that time.</remarks>
        public static SprocketTask Delay(double seconds)
        {
            var until = MyAPIGateway.Session.ElapsedPlayTime + TimeSpan.FromSeconds(seconds);
            return Polled(() => MyAPIGateway.Session.ElapsedPlayTime >= until);
        }

        /// <summary>Returns a task that completes once <paramref name="condition" /> returns true, asked on Sprocket's own cadence while a program waits on it.</summary>
        /// <param name="condition">Returns whether the work is done.</param>
        /// <returns>The task.</returns>
        /// <remarks>
        /// <para>
        /// For a block with no event to complete a task from. Where it has one, complete a <c>new SprocketTask()</c> from that
        /// event instead, and unsubscribe in <see cref="Ended(Action)" />: it costs nothing while it waits, and the program
        /// moves on at once rather than at the next look.
        /// </para>
        /// <para>
        /// The task says it has stopped by itself when Sprocket stops it, before any other <see cref="Cancelling" /> handler
        /// runs: a handler added to it only has to stop what the mod itself does.
        /// </para>
        /// </remarks>
        public static SprocketTask Polled(Func<bool> condition)
        {
            return Polled(condition, null);
        }

        /// <summary>Returns a task that completes once <paramref name="condition" /> returns true, or fails with the failure <paramref name="failing" /> returns once it returns one.</summary>
        /// <param name="condition">Returns whether the work is done.</param>
        /// <param name="failing">Returns the failure the work has met, or null while nothing is wrong. Null never fails the task.</param>
        /// <returns>The task.</returns>
        /// <remarks>
        /// Both are asked on Sprocket's own cadence while a program waits, <paramref name="failing" /> first: where both hold
        /// at the same look, the task fails. For a block with no event to end a task from, as
        /// <see cref="Polled(Func{bool})" /> says, and it says it has stopped by itself in the same way.
        /// </remarks>
        public static SprocketTask Polled(Func<bool> condition, Func<SprocketFailure?> failing)
        {
            var task = new SprocketTask();
            task._poll = () =>
            {
                var failure = failing?.Invoke();
                if (failure != null)
                    task.Fail(failure.Value);
                else if (condition())
                    task.Complete();
            };
            task.Cancelling += cancel => task.Cancel();
            return task;
        }

        /// <summary>Gets a new task that has already completed.</summary>
        public static SprocketTask Completed
        {
            get
            {
                var task = new SprocketTask();
                task.Complete();
                return task;
            }
        }

        /// <summary>Returns a task that has already failed with <paramref name="failure" />.</summary>
        /// <param name="failure">Why the task failed.</param>
        /// <returns>The task.</returns>
        public static SprocketTask Failed(SprocketFailure failure)
        {
            var task = new SprocketTask();
            task.Fail(failure);
            return task;
        }

        /// <inheritdoc />
        Dictionary<string, object> ISprocketWired.Wire()
        {
            return new Dictionary<string, object>
            {
                { SprocketWire.Hear, (Action<Action<string, string, string, string>>)Heard },
                { SprocketWire.Cancel, (Action<bool, string>)((final, cause) => Request(new SprocketCancel(Wiring, Cause(cause)))) },
                { SprocketWire.Poll, (Action)(() => _poll?.Invoke()) }
            };
        }

        /// <summary>Has <paramref name="heard" /> told how the task ends, at once where it has already ended.</summary>
        void Heard(Action<string, string, string, string> heard)
        {
            _heard = heard;
            if (IsEnded)
                Tell();
            else if (_stuck != null)
                heard(SprocketWire.Stuck, null, _stuck, _stuckKey);
        }

        /// <summary>Stops the task, through whatever it is waiting on now.</summary>
        void Request(SprocketCancel cancel)
        {
            if (IsEnded)
                return;

            // Sprocket has let go: however the task ends from here, even by what the mod does to stop it, it ended by being stopped.
            _stopped = true;
            _forward?.Invoke(cancel);
            Cancelling?.Invoke(cancel);
        }

        /// <summary>Asks every one of <paramref name="tasks" /> still running to stop.</summary>
        static void StopAll(List<SprocketTask> tasks)
        {
            foreach (var task in tasks)
            {
                if (!task.IsEnded)
                    task.Request(new SprocketCancel(Wiring, SprocketCancelCause.OtherEnded));
            }
        }

        /// <summary>Has this task stand for <paramref name="part" />: polled through it, and stopped through it.</summary>
        void Follow(SprocketTask part)
        {
            _poll = () => part._poll?.Invoke();
            _forward = part.Request;
        }

        /// <summary>Has this task stand for every one of <paramref name="parts" />.</summary>
        void Waiting(List<SprocketTask> parts)
        {
            _poll = () =>
            {
                for (var i = 0; i < parts.Count; i++)
                    parts[i]._poll?.Invoke();
            };
            _forward = cancel =>
            {
                foreach (var part in parts)
                    part.Request(cancel);
            };
        }

        /// <summary>Has <paramref name="ending" /> called once the task ends, at once where it has.</summary>
        void Ended(Action<SprocketTask> ending)
        {
            if (IsEnded)
                ending(this);
            else
                _ending.Add(ending);
        }

        /// <summary>Ends this task the way <paramref name="other" /> ended.</summary>
        void EndAs(SprocketTask other)
        {
            End(other.Outcome, other.Failure);
        }

        /// <summary>Ends the task with <paramref name="outcome" />, unless it already has.</summary>
        void End(string outcome, SprocketFailure failure)
        {
            if (IsEnded)
                return;

            if (_stopped)
            {
                outcome = SprocketWire.Cancelled;
                failure = default(SprocketFailure);
            }

            Outcome = outcome;
            Failure = failure;
            _poll = null;
            _forward = null;
            Tell();
            foreach (var ending in _ending)
                ending(this);
            _ending.Clear();
        }

        /// <summary>Tells Sprocket how the task ended, where it is listening.</summary>
        void Tell()
        {
            _heard?.Invoke(Outcome, Failure.Id, Failure.Message, Failure.Key);
        }

        /// <summary>The cause the word <paramref name="cause" /> names, as Sprocket sends it.</summary>
        static SprocketCancelCause Cause(string cause)
        {
            SprocketCancelCause read;
            // The wrapper's own causes are never Sprocket's words.
            return Enum.TryParse(cause, out read) && read != SprocketCancelCause.OtherEnded && read != SprocketCancelCause.Unknown ? read : SprocketCancelCause.Unknown;
        }

        /// <summary>The key to the cancel constructor, held by <see cref="SprocketTask" /> alone.</summary>
        sealed class Key : ISprocketWiring
        {
        }
    }

    /// <summary>Represents Sprocket stopping a task, and why it stopped it.</summary>
    /// <remarks>
    /// Given to <see cref="SprocketTask.Cancelling" /> and <see cref="SprocketMember.Cancelling" />. A stop is never
    /// optional: Sprocket has let go, and nothing the task reports after it reaches the program.
    /// </remarks>
    public sealed class SprocketCancel
    {
        /// <summary>Makes Sprocket's stop of a task, for the reason <paramref name="cause" />.</summary>
        /// <param name="wiring">The wrapper's key. Null throws.</param>
        /// <param name="cause">Why Sprocket stops the task.</param>
        /// <remarks>For the wrapper's own use: a mod is given its stops by <see cref="SprocketTask.Cancelling" />.</remarks>
        public SprocketCancel(ISprocketWiring wiring, SprocketCancelCause cause)
        {
            // The key is the gate: only the wrapper holds one, and a caller without one is refused.
            if (wiring == null)
                throw new ArgumentNullException(nameof(wiring));

            Cause = cause;
        }

        /// <summary>Gets why Sprocket stopped the task, so the mod can stop in the way that fits, such as holding still rather than dropping.</summary>
        public SprocketCancelCause Cause { get; }
    }

    /// <summary>Names why Sprocket stopped a task.</summary>
    public enum SprocketCancelCause
    {
        /// <summary>A player pressed stop, or the program stopped the sequence with a stop step or a stopping trigger.</summary>
        Stopped,

        /// <summary>A player switched the logic system off.</summary>
        SwitchedOff,

        /// <summary>The block is gone.</summary>
        BlockGone,

        /// <summary>The world is unloading.</summary>
        Unloaded,

        /// <summary>The program ended the sequence with <c>abort</c>.</summary>
        Aborted,

        /// <summary>Something else in the sequence failed.</summary>
        Failed,

        /// <summary>Another task in the same <see cref="SprocketTask.WhenAll" /> or <see cref="SprocketTask.WhenAny" /> ended first.</summary>
        OtherEnded,

        /// <summary>Sprocket named a cause this version of the wrapper does not know, such as one a newer Sprocket added.</summary>
        /// <remarks>Stop as for <see cref="Stopped" />.</remarks>
        Unknown
    }

    /// <summary>Represents one way a mod's awaitable action can end badly: an id that programs catch it by, and the message players read.</summary>
    /// <remarks>
    /// Given to <see cref="SprocketTask.Fail" />, <see cref="SprocketTask.Conflicted" /> and
    /// <see cref="SprocketMember.PolledFailure" />. Define each one once, as a <c>static readonly</c> field, and reuse it, so
    /// every action meeting it fails the same way.
    /// </remarks>
    public struct SprocketFailure
    {
        readonly Func<string> _message;

        /// <summary>Makes the failure <paramref name="id" />, which players read as <paramref name="message" />.</summary>
        /// <param name="id">The id programs catch the failure by, in the mod's namespace.</param>
        /// <param name="message">
        /// What players read, shown as written: a whole sentence that stands on its own, such as "The connector isn't docked.",
        /// not "isn't docked". A plain string or a <c>MyStringId</c> naming one of the mod's own texts.
        /// </param>
        /// <remarks>
        /// An <paramref name="id" /> that breaks the naming convention throws. Never change the id once the mod is released.
        /// </remarks>
        public SprocketFailure(string id, SprocketText message)
        {
            SprocketIds.Check(id, "Failure id");
            Id = id;
            _message = message.Says;
            Key = message.Key;
        }

        /// <summary>Gets the id programs catch the failure by, in the mod's namespace.</summary>
        public string Id { get; }

        /// <summary>Gets the message players read, in their language where the mod gave it as a <c>MyStringId</c>.</summary>
        /// <remarks>Empty for an empty failure, made with <c>default(SprocketFailure)</c>.</remarks>
        public string Message => _message?.Invoke() ?? "";

        /// <summary>Gets the name of the mod's own text the message is, which Sprocket looks up in each player's language; null for plain words.</summary>
        public string Key { get; }
    }

    /// <summary>Names one of Sprocket's own headings, under which a mod's members are listed beside the game's members of the same sort.</summary>
    /// <remarks>
    /// Given to <see cref="SprocketBlock.InGroup(SprocketGroup)" />, <see cref="SprocketMember.InGroup(SprocketGroup)" />
    /// and <see cref="SprocketSignal.InGroup(SprocketGroup)" />. A Sprocket build that does not know a group lists the
    /// member under <see cref="Other" />.
    /// </remarks>
    public struct SprocketGroup
    {
        /// <summary>The group Sprocket knows by <paramref name="id" />.</summary>
        SprocketGroup(string id)
        {
            Id = id;
        }

        /// <summary>Gets the id Sprocket knows the group by.</summary>
        public string Id { get; }

        /// <summary>Lists members about making, storing and using power.</summary>
        public static readonly SprocketGroup Power = new SprocketGroup("power");

        /// <summary>Lists members about moving parts, such as pistons, rotors and hinges.</summary>
        public static readonly SprocketGroup Movement = new SprocketGroup("movement");

        /// <summary>Lists members about opening and closing, such as doors and hatches.</summary>
        public static readonly SprocketGroup Opening = new SprocketGroup("opening");

        /// <summary>Lists members about locking on, such as connectors, landing gear and merge blocks.</summary>
        public static readonly SprocketGroup Locking = new SprocketGroup("locking");

        /// <summary>Lists members about flying, such as thrusters, gyroscopes and dampeners.</summary>
        public static readonly SprocketGroup Flight = new SprocketGroup("flight");

        /// <summary>Lists members about items held and moved.</summary>
        public static readonly SprocketGroup Stock = new SprocketGroup("stock");

        /// <summary>Lists members about air in rooms.</summary>
        public static readonly SprocketGroup Air = new SprocketGroup("air");

        /// <summary>Lists members about keeping people alive.</summary>
        public static readonly SprocketGroup LifeSupport = new SprocketGroup("life_support");

        /// <summary>Lists members about gases held and moved.</summary>
        public static readonly SprocketGroup Gas = new SprocketGroup("gas");

        /// <summary>Lists members about fuel.</summary>
        public static readonly SprocketGroup Fuel = new SprocketGroup("fuel");

        /// <summary>Lists members about making and refining.</summary>
        public static readonly SprocketGroup Production = new SprocketGroup("production");

        /// <summary>Lists members about building and repairing.</summary>
        public static readonly SprocketGroup Repair = new SprocketGroup("repair");

        /// <summary>Lists members about weapons.</summary>
        public static readonly SprocketGroup Weapons = new SprocketGroup("weapons");

        /// <summary>Lists members about sensing and detecting.</summary>
        public static readonly SprocketGroup Detection = new SprocketGroup("detection");

        /// <summary>Lists members about automation and timing.</summary>
        public static readonly SprocketGroup Automation = new SprocketGroup("automation");

        /// <summary>Lists signals.</summary>
        public static readonly SprocketGroup Signals = new SprocketGroup("signals");

        /// <summary>Lists members about how a block looks, such as lights and colors.</summary>
        public static readonly SprocketGroup Appearance = new SprocketGroup("appearance");

        /// <summary>Lists members about screens.</summary>
        public static readonly SprocketGroup Screen = new SprocketGroup("screen");

        /// <summary>Lists members about sound.</summary>
        public static readonly SprocketGroup Sound = new SprocketGroup("sound");

        /// <summary>Lists members about names and identity.</summary>
        public static readonly SprocketGroup Identity = new SprocketGroup("identity");

        /// <summary>Lists members about a block's state.</summary>
        public static readonly SprocketGroup State = new SprocketGroup("state");

        /// <summary>Lists members about how a block behaves.</summary>
        public static readonly SprocketGroup Behavior = new SprocketGroup("behavior");

        /// <summary>Lists members about using a block.</summary>
        public static readonly SprocketGroup Usage = new SprocketGroup("usage");

        /// <summary>Lists members about who may use a block.</summary>
        public static readonly SprocketGroup Access = new SprocketGroup("access");

        /// <summary>Lists members that fit no other heading.</summary>
        public static readonly SprocketGroup Other = new SprocketGroup("other");
    }

    /// <summary>
    /// Represents words a mod gives Sprocket: a plain text, the same in every language, or a <c>MyStringId</c> naming a text
    /// in the mod's own texts, read in the player's language each time Sprocket shows it.
    /// </summary>
    /// <remarks>A string or a <c>MyStringId</c> converts to it, so every method taking a <see cref="SprocketText" /> takes either.</remarks>
    public struct SprocketText
    {
        readonly Func<string> _says;

        SprocketText(Func<string> says, string key)
        {
            _says = says;
            Key = key;
        }

        /// <summary>Gets the function that returns the words, which Sprocket calls each time it shows them.</summary>
        public Func<string> Says => _says ?? (() => "");

        /// <summary>Gets the name of the mod's own text these words are, which Sprocket looks up in each player's language; null for plain words.</summary>
        public string Key { get; }

        /// <summary>Converts the plain text <paramref name="text" /> to words that read the same in every language.</summary>
        /// <param name="text">The text.</param>
        public static implicit operator SprocketText(string text) => new SprocketText(() => text, null);

        /// <summary>Converts the text that <paramref name="key" /> names in the mod's own texts to words read in the player's language.</summary>
        /// <param name="key">The text's key in the mod's own texts.</param>
        public static implicit operator SprocketText(MyStringId key) => new SprocketText(() => MyTexts.GetString(key), key.String);
    }

    /// <summary>The naming convention every id a mod gives Sprocket keeps: lowercase words joined by underscores.</summary>
    public static class SprocketIds
    {
        /// <summary>Throws where <paramref name="id" />, given as <paramref name="what" />, breaks the convention.</summary>
        /// <remarks>Sees only the form: <c>speedunit</c> passes as readily as <c>speed_unit</c>.</remarks>
        public static void Check(string id, string what)
        {
            if (!Follows(id))
                throw new ArgumentException($"{what} \"{id}\" breaks Sprocket's naming convention. Please keep to it: lowercase words joined by single underscores, starting with a letter, such as speed_unit.");
        }

        /// <summary>Throws where <paramref name="space" />, a namespace, breaks the convention in any of its dot-joined parts.</summary>
        public static void CheckNamespace(string space)
        {
            if (string.IsNullOrEmpty(space))
                throw new ArgumentException("SprocketMod.Namespace is missing. Give your mod a namespace unique to it, such as your_name.your_mod.");

            foreach (var part in space.Split('.'))
            {
                if (!Follows(part))
                    throw new ArgumentException($"Namespace \"{space}\" breaks Sprocket's naming convention. Please keep to it: parts joined by dots, each lowercase words joined by single underscores, such as your_name.your_mod.");
            }
        }

        /// <summary>Whether <paramref name="id" /> keeps the convention.</summary>
        public static bool Follows(string id)
        {
            if (string.IsNullOrEmpty(id) || id[0] < 'a' || id[0] > 'z' || id[id.Length - 1] == '_')
                return false;

            for (var i = 0; i < id.Length; i++)
            {
                var c = id[i];
                if (c == '_')
                {
                    if (id[i - 1] == '_')
                        return false;

                    continue;
                }

                if ((c < 'a' || c > 'z') && (c < '0' || c > '9'))
                    return false;
            }

            return true;
        }

        /// <summary>The id an enum member's C# name stands for: <c>KilometersPerHour</c> is <c>kilometers_per_hour</c>.</summary>
        /// <remarks>Splits where the name has a capital; the result is checked like any other id.</remarks>
        public static string FromName(string name)
        {
            var id = new System.Text.StringBuilder(name.Length + 8);
            for (var i = 0; i < name.Length; i++)
            {
                var c = name[i];
                if (char.IsUpper(c))
                {
                    if (i > 0)
                        id.Append('_');
                    id.Append(char.ToLowerInvariant(c));
                }
                else
                    id.Append(c);
            }

            return id.ToString();
        }
    }

    /// <summary>
    /// One mod's registration with Sprocket: it finds Sprocket in the world, whichever loads first, has the mod describe its
    /// blocks once Sprocket answers, and hands that over. Disposing it withdraws the registration.
    /// </summary>
    /// <remarks>Made by <see cref="SprocketModSupport.Register" /> in the mod's <c>LoadData</c> and disposed in its <c>UnloadData</c>.</remarks>
    public sealed class SprocketRegistration : IDisposable, ISprocketRegistry
    {
        readonly SprocketMod _mod;
        readonly Action<SprocketModBuilder> _build;
        readonly string _owner = Guid.NewGuid().ToString();
        readonly List<SprocketBlock> _scopes = new List<SprocketBlock>();
        readonly List<SprocketMember> _members = new List<SprocketMember>();
        readonly List<SprocketType> _types = new List<SprocketType>();
        readonly HashSet<string> _ids = new HashSet<string>();
        Action<IMyTerminalBlock, string> _changed;
        Action<IMyTerminalBlock, string> _raise;
        Action _withdraw;
        bool _listening;

        /// <summary>The registration of <paramref name="mod" />, made with the wrapper's key <paramref name="wiring" />, whose blocks <paramref name="build" /> describes once Sprocket answers.</summary>
        /// <remarks>Starts listening for Sprocket at once, and asks for it in case it loaded first.</remarks>
        public SprocketRegistration(ISprocketWiring wiring, SprocketMod mod, Action<SprocketModBuilder> build)
        {
            // The key is the gate: only the wrapper holds one, and a caller without one is refused.
            if (wiring == null)
                throw new ArgumentNullException(nameof(wiring));

            SprocketIds.CheckNamespace(mod.Namespace);
            if (string.IsNullOrEmpty(mod.Name))
                throw new ArgumentException("SprocketMod.Name is missing. Give your mod's name as players should read it.");
            if (string.IsNullOrEmpty(mod.Author))
                throw new ArgumentException("SprocketMod.Author is missing. Give your name as players should read it.");
            if (build == null)
                throw new ArgumentNullException(nameof(build));

            _mod = mod;
            _build = build;
            _listening = true;
            MyAPIGateway.Utilities.RegisterMessageHandler(SprocketWire.Channel, Heard);
            MyAPIGateway.Utilities.SendModMessage(SprocketWire.Channel, SprocketWire.Asking);
        }

        /// <inheritdoc />
        public string Namespace => _mod.Namespace;

        /// <summary>Whether Sprocket took the registration.</summary>
        public bool IsRegistered => _withdraw != null;

        /// <summary>Why Sprocket refused the registration, or null where it has not.</summary>
        public string Refusal { get; private set; }

        /// <inheritdoc />
        public void Dispose()
        {
            if (_listening)
                MyAPIGateway.Utilities?.UnregisterMessageHandler(SprocketWire.Channel, Heard);
            _listening = false;
            _withdraw?.Invoke();
            _withdraw = null;
            _changed = null;
            _raise = null;
        }

        /// <inheritdoc />
        SprocketBlock ISprocketRegistry.Scope(int narrows, string blockType, string[] subtypes)
        {
            var scope = new SprocketBlock(this, _scopes.Count, narrows, blockType, subtypes);
            _scopes.Add(scope);
            return scope;
        }

        /// <inheritdoc />
        SprocketMember ISprocketRegistry.Member(int scope, string kind, string id, bool made)
        {
            if (made)
            {
                SprocketIds.Check(id, "Member id");
                if (!_ids.Add(id))
                    throw new ArgumentException($"Member id \"{id}\" is used twice in {Namespace}. Each member needs an id of its own.");
            }
            else if (string.IsNullOrEmpty(id))
                throw new ArgumentException("Whitelist(...) and Override(...) need the id of the member they name.");

            var member = new SprocketMember(this, scope, kind, id);
            _members.Add(member);
            return member;
        }

        /// <inheritdoc />
        T ISprocketRegistry.Define<T>(T type)
        {
            foreach (var had in _types)
            {
                if (had.Id == type.Id)
                    throw new ArgumentException($"Type id \"{type.Id}\" is defined twice in {Namespace}.");
            }

            _types.Add(type);
            return type;
        }

        /// <inheritdoc />
        void ISprocketRegistry.Changed(IMyTerminalBlock block, string id)
        {
            _changed?.Invoke(block, id);
        }

        /// <inheritdoc />
        void ISprocketRegistry.Raise(IMyTerminalBlock block, string id)
        {
            _raise?.Invoke(block, id);
        }

        /// <summary>Takes Sprocket's answer on the channel and registers with it, once; anything else heard there is passed over.</summary>
        void Heard(object message)
        {
            var answer = message as Dictionary<string, object>;
            if (IsRegistered || answer == null || !answer.ContainsKey(SprocketWire.Register))
                return;

            var register = answer[SprocketWire.Register] as Func<Dictionary<string, object>, Dictionary<string, object>>;
            if (register == null)
                return;

            _scopes.Clear();
            _members.Clear();
            _types.Clear();
            _ids.Clear();

            // This runs inside the game's mod message to every mod listening, which stops at a handler that throws: a
            // registration that fails is refused here, so the mods after it still hear Sprocket.
            Dictionary<string, object> said;
            try
            {
                _build(new SprocketModBuilder(this));
                said = Said();
            }
            catch (Exception e)
            {
                Refusal = e.Message;
                MyLog.Default?.WriteLineAndConsole($"[Sprocket] {_mod.Name}'s registration with Sprocket failed: {e.Message}");
                return;
            }

            var reply = register(said);
            object refused = null;
            if (reply == null || reply.TryGetValue(SprocketWire.Refused, out refused))
            {
                Refusal = refused as string ?? "Sprocket gave no answer.";
                return;
            }

            Refusal = null;
            _changed = Part<Action<IMyTerminalBlock, string>>(reply, SprocketWire.Changed);
            _raise = Part<Action<IMyTerminalBlock, string>>(reply, SprocketWire.Raise);
            _withdraw = Part<Action>(reply, SprocketWire.Withdraw) ?? delegate { };
        }

        /// <summary>The registration as Sprocket reads it.</summary>
        Dictionary<string, object> Said()
        {
            var scopes = new Dictionary<string, object>[_scopes.Count];
            for (var i = 0; i < scopes.Length; i++)
                scopes[i] = ((ISprocketWired)_scopes[i]).Wire();

            var members = new Dictionary<string, object>[_members.Count];
            for (var i = 0; i < members.Length; i++)
                members[i] = ((ISprocketWired)_members[i]).Wire();

            var types = new List<Dictionary<string, object>>();
            foreach (var type in _types)
            {
                if (type.IsDefined)
                    types.Add(((ISprocketWired)type).Wire());
            }

            return new Dictionary<string, object>
            {
                { SprocketWire.Spoken, SprocketWire.Version },
                { SprocketWire.Namespace, _mod.Namespace },
                { SprocketWire.Name, _mod.Name },
                { SprocketWire.Author, _mod.Author },
                { SprocketWire.Owner, _owner },
                { SprocketWire.Scopes, scopes },
                { SprocketWire.Members, members },
                { SprocketWire.Types, types.ToArray() }
            };
        }

        static T Part<T>(Dictionary<string, object> said, string key) where T : class
        {
            object part;
            return said.TryGetValue(key, out part) ? part as T : null;
        }
    }

    /// <summary>
    /// The words a mod and Sprocket share over the mod message channel: the channel, the question a mod asks, and the keys
    /// of the dictionaries that describe a mod, its blocks and its members.
    /// </summary>
    /// <remarks>
    /// Every mod built with this package and every Sprocket build read these, so a key once released is never renamed or
    /// given another meaning; a new one may be added, and a reader passes over a key it does not know.
    /// </remarks>
    public static class SprocketWire
    {
        /// <summary>The mod message channel Sprocket and every mod supporting it talk on.</summary>
        public const long Channel = 38072347710001;

        /// <summary>The version of these words this package speaks.</summary>
        public const int Version = 2;

        /// <summary>What a mod sends to ask Sprocket for its answer.</summary>
        public const string Asking = "sprocket.mod_support.ask";

        /// <summary>In Sprocket's answer: its register function, a <c>Func&lt;Dictionary&lt;string, object&gt;, Dictionary&lt;string, object&gt;&gt;</c>.</summary>
        public const string Register = "register";

        /// <summary>In Sprocket's answer, and in a mod's registration: the version spoken, an int.</summary>
        public const string Spoken = "version";

        /// <summary>In a registration: the mod's namespace, a string.</summary>
        public const string Namespace = "namespace";

        /// <summary>In a registration: the mod's name as players read it, a string.</summary>
        public const string Name = "name";

        /// <summary>In a registration: the mod's author as players read it, a string.</summary>
        public const string Author = "author";

        /// <summary>In a registration: who registers, a string unique to one registration, so a second mod claiming the namespace is told apart.</summary>
        public const string Owner = "owner";

        /// <summary>In a registration: the block scopes, a <c>Dictionary&lt;string, object&gt;[]</c>, each before any scope narrowing it.</summary>
        public const string Scopes = "scopes";

        /// <summary>In a registration: the members, a <c>Dictionary&lt;string, object&gt;[]</c>.</summary>
        public const string Members = "members";

        /// <summary>In a registration: the mod's types, a <c>Dictionary&lt;string, object&gt;[]</c>.</summary>
        public const string Types = "types";

        /// <summary>In Sprocket's reply to a registration: why it was refused, a string; missing where it was taken.</summary>
        public const string Refused = "refused";

        /// <summary>In Sprocket's reply to a registration: tells Sprocket a value may have changed, an <c>Action&lt;IMyTerminalBlock, string&gt;</c> of the block and the member's id.</summary>
        public const string Changed = "changed";

        /// <summary>In Sprocket's reply to a registration: raises a signal, an <c>Action&lt;IMyTerminalBlock, string&gt;</c> of the block and the signal's id.</summary>
        public const string Raise = "raise";

        /// <summary>In Sprocket's reply to a registration: withdraws it, an <c>Action</c>.</summary>
        public const string Withdraw = "withdraw";

        /// <summary>In a scope: its place among the scopes, an int.</summary>
        public const string Index = "index";

        /// <summary>In a scope: the place of the scope it narrows, an int, or -1 for a base.</summary>
        public const string Narrows = "narrows";

        /// <summary>In a scope: the block type's object builder name, a string.</summary>
        public const string BlockType = "block_type";

        /// <summary>In a scope: the subtypes it takes, a <c>string[]</c>; empty for every subtype.</summary>
        public const string Subtypes = "subtypes";

        /// <summary>In a scope or member: the group it stands in, a <c>Func&lt;string&gt;</c> of a group of the mod's own.</summary>
        public const string Group = "group";

        /// <summary>In a scope or member: the group of Sprocket's it stands in, the id of a <see cref="SprocketGroup" />, a string.</summary>
        public const string SprocketsGroup = "sprockets_group";

        /// <summary>In a member: the place of its scope, an int.</summary>
        public const string Scope = "scope";

        /// <summary>In a member: what it is, one of the kind words below.</summary>
        public const string Kind = "kind";

        /// <summary>A member's kind: a value, read and maybe set.</summary>
        public const string KindValue = "value";

        /// <summary>A member's kind: a function, a value taking options.</summary>
        public const string KindFunction = "function";

        /// <summary>A member's kind: an action, done at once.</summary>
        public const string KindAction = "action";

        /// <summary>A member's kind: an awaitable action, which a step waits for.</summary>
        public const string KindAwaitable = "awaitable";

        /// <summary>A member's kind: a signal the mod raises.</summary>
        public const string KindSignal = "signal";

        /// <summary>A member's kind: one of the game's terminal actions or properties, whitelisted for the organized list.</summary>
        public const string KindWhitelisted = "whitelisted";

        /// <summary>A member's kind: details of a member inherited from a wider scope, changed in a narrower one.</summary>
        public const string KindOverride = "override";

        /// <summary>In a member: its id, a string; for a whitelisted member, the game's id.</summary>
        public const string Id = "id";

        /// <summary>In a member, option or word: the name players read, a <c>Func&lt;string&gt;</c>.</summary>
        public const string Named = "named";

        /// <summary>In a member: its description, a <c>Func&lt;string&gt;</c>.</summary>
        public const string Described = "described";

        /// <summary>In a member or option: the type of value, one of the type words below.</summary>
        public const string Type = "type";

        /// <summary>A type of value: on or off.</summary>
        public const string TypeFlag = "flag";

        /// <summary>A type of value: a real number.</summary>
        public const string TypeReal = "real";

        /// <summary>A type of value: an integer.</summary>
        public const string TypeInteger = "integer";

        /// <summary>A type of value: text.</summary>
        public const string TypeText = "text";

        /// <summary>A type of value: a color.</summary>
        public const string TypeColor = "color";

        /// <summary>A type of value: a length of time.</summary>
        public const string TypeDuration = "duration";

        /// <summary>A type of value: one of a host type's words.</summary>
        public const string TypeChoice = "choice";

        /// <summary>In a member or option of a choice: the host type's full name, a string.</summary>
        public const string Of = "of";

        /// <summary>In a value: reads it, a <c>Func&lt;IMyTerminalBlock, object&gt;</c>.</summary>
        public const string Read = "read";

        /// <summary>In a value: sets it, an <c>Action&lt;IMyTerminalBlock, object&gt;</c>.</summary>
        public const string Write = "write";

        /// <summary>In a function: reads it, a <c>Func&lt;IMyTerminalBlock, object[], object&gt;</c> given the options' values.</summary>
        public const string Ask = "ask";

        /// <summary>In an action: does it, an <c>Action&lt;IMyTerminalBlock, object[]&gt;</c> given the options' values.</summary>
        public const string Run = "run";

        /// <summary>In an awaitable action: starts it, a <c>Func&lt;IMyTerminalBlock, object[], Dictionary&lt;string, object&gt;&gt;</c> returning the task.</summary>
        public const string Start = "start";

        /// <summary>In a function, action or whitelisted action: its options, a <c>Dictionary&lt;string, object&gt;[]</c> in order.</summary>
        public const string Options = "options";

        /// <summary>In a value or option: its unit as players read it, a string.</summary>
        public const string Unit = "unit";

        /// <summary>In a value or option: read and written as a share of a whole, from 0 to 1, a bool.</summary>
        public const string Percent = "percent";

        /// <summary>In a value or option: the least it may be, a <c>Func&lt;IMyTerminalBlock, double&gt;</c>.</summary>
        public const string Least = "least";

        /// <summary>In a value or option: the most it may be, a <c>Func&lt;IMyTerminalBlock, double&gt;</c>.</summary>
        public const string Most = "most";

        /// <summary>In a flag: how it reads when on, a <c>Func&lt;string&gt;</c>.</summary>
        public const string ReadsOn = "reads_on";

        /// <summary>In a flag: how it reads when off, a <c>Func&lt;string&gt;</c>.</summary>
        public const string ReadsOff = "reads_off";

        /// <summary>In a value: the word a sentence puts between it and its block, a string such as "on".</summary>
        public const string Joined = "joined";

        /// <summary>In a value: whether the mod tells Sprocket of every change, a bool.</summary>
        public const string Announced = "announced";

        /// <summary>In a type: its words, a <c>string[]</c>, as programs write them.</summary>
        public const string Words = "words";

        /// <summary>In a type: the names players read for its words, a <c>Func&lt;string&gt;[]</c>, one per word.</summary>
        public const string WordNames = "word_names";

        /// <summary>In a task: has Sprocket hear how it ends, an <c>Action&lt;Action&lt;string, string, string&gt;&gt;</c> of the outcome word, failure id and message.</summary>
        public const string Hear = "hear";

        /// <summary>In a task: tells it Sprocket wants it stopped, an <c>Action&lt;bool, string&gt;</c> of whether that is final and the cause.</summary>
        public const string Cancel = "cancel";

        /// <summary>In a task: lets it look at what it waits for, an <c>Action</c> Sprocket calls on its own cadence while a step waits on the task.</summary>
        public const string Poll = "poll";

        /// <summary>A task's outcome: it got there.</summary>
        public const string Completed = "completed";

        /// <summary>A task's outcome: it went wrong.</summary>
        public const string Failed = "failed";

        /// <summary>A task's outcome: something took it out of the mod's hands.</summary>
        public const string Conflicted = "conflicted";

        /// <summary>A task's outcome: the mod agreed to stop.</summary>
        public const string Cancelled = "cancelled";

        /// <summary>A task's state, not an end: it is not getting there now, with a message, or no longer, with none.</summary>
        public const string Stuck = "stuck";
    }

    /// <summary>The key to the constructors of the wrapper's own types: only the wrapper holds one, so only the wrapper makes them.</summary>
    /// <remarks>The wrapper's own plumbing, not for mods: a mod gets its objects from <see cref="SprocketModSupport" />, <see cref="Option" /> and the builder.</remarks>
    public interface ISprocketWiring
    {
    }

    /// <summary>What the wrapper's types do on a mod's registration, so that nothing but the approved path adds to it.</summary>
    /// <remarks>The wrapper's own plumbing, not for mods: a mod reaches it only by casting.</remarks>
    public interface ISprocketRegistry
    {
        /// <summary>The mod's namespace.</summary>
        string Namespace { get; }

        /// <summary>
        /// A new scope narrowing the scope numbered <paramref name="narrows" />, or a base of the object builder type
        /// <paramref name="blockType" /> where it is -1; of <paramref name="subtypes" /> where any are given.
        /// </summary>
        SprocketBlock Scope(int narrows, string blockType, string[] subtypes);

        /// <summary>A new member of the kind word <paramref name="kind" /> on the scope numbered <paramref name="scope" />; an id the mod makes is checked and must be new.</summary>
        SprocketMember Member(int scope, string kind, string id, bool made);

        /// <summary>Adds <paramref name="type" /> to the mod's types.</summary>
        T Define<T>(T type) where T : SprocketType;

        /// <summary>Tells Sprocket the member <paramref name="id" /> of <paramref name="block" /> may have changed.</summary>
        void Changed(IMyTerminalBlock block, string id);

        /// <summary>Raises the signal <paramref name="id" /> on <paramref name="block" />.</summary>
        void Raise(IMyTerminalBlock block, string id);
    }

    /// <summary>What the wrapper gives a member to make it a value, a function, an action or an awaitable action, by the type words of the wire.</summary>
    /// <remarks>The wrapper's own plumbing, not for mods: a mod reaches it only by casting.</remarks>
    public interface ISprocketMemberWiring
    {
        /// <summary>Gives the member its reading <paramref name="read" />, writing <paramref name="write" />, the type word <paramref name="type" />, and the type <paramref name="of" /> names where its value is a word of one.</summary>
        SprocketMember Valuing(string type, string of, Func<IMyTerminalBlock, object> read, Action<IMyTerminalBlock, object> write);

        /// <summary>Gives the function its options and its reading <paramref name="ask" />, of the type word <paramref name="type" />, and the type <paramref name="of" /> names where its value is a word of one.</summary>
        SprocketMember Asking(string type, string of, ISprocketOption[] options, Func<IMyTerminalBlock, object[], object> ask);

        /// <summary>Gives the action its options and what it does, <paramref name="run" />.</summary>
        SprocketMember Running(ISprocketOption[] options, Action<IMyTerminalBlock, object[]> run);

        /// <summary>Gives the awaitable action its options and the task <paramref name="start" /> starts.</summary>
        SprocketMember Starting(ISprocketOption[] options, Func<IMyTerminalBlock, object[], SprocketTask> start);

        /// <summary>Gives the awaitable action its options and <paramref name="kick" />, which starts it; <see cref="SprocketMember.PolledDone" /> says when it is done.</summary>
        SprocketMember Kicking(ISprocketOption[] options, Action<IMyTerminalBlock, object[]> kick);
    }

    /// <summary>Something the wrapper tells Sprocket about as a dictionary.</summary>
    /// <remarks>The wrapper's own plumbing, not for mods: a mod reaches it only by casting.</remarks>
    public interface ISprocketWired
    {
        /// <summary>The thing as Sprocket reads it, by the keys of <see cref="SprocketWire" />.</summary>
        Dictionary<string, object> Wire();
    }

    /// <summary>An option that turns what Sprocket gives for it into what the mod's callback takes.</summary>
    /// <typeparam name="T">What the mod's callback is given for the option.</typeparam>
    /// <remarks>The wrapper's own plumbing, not for mods: a mod reaches it only by casting.</remarks>
    public interface ISprocketOptionReading<out T>
    {
        /// <summary>The value Sprocket gives for the option, as the mod's callback takes it.</summary>
        T Read(object given);
    }
}
