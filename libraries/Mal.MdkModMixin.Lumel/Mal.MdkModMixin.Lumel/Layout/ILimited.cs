namespace Lumel.Layout
{
    /// <summary>A placement that lets an element be as large as it asks, up to a limit on each axis.</summary>
    public interface ILimited : ISized
    {
        /// <summary>Gets the most width the element is measured in and given, or float.PositiveInfinity for no limit.</summary>
        float MaxWidth { get; }

        /// <summary>Gets the most height the element is measured in and given, or float.PositiveInfinity for no limit.</summary>
        float MaxHeight { get; }
    }
}
