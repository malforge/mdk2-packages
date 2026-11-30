using System;
using Sandbox.ModAPI;
using Sprocket.ModSupport;
using VRage.Game.Components;

namespace SprocketSupportDemo
{
    /// <summary>A mod that gives every interior light a value and an action in Sprocket's editor.</summary>
    [MySessionComponentDescriptor(MyUpdateOrder.NoUpdate)]
    public class DemoSession : MySessionComponentBase
    {
        IDisposable _sprocket;

        /// <inheritdoc />
        public override void LoadData()
        {
            _sprocket = SprocketModSupport.Register(
                new SprocketMod { Namespace = "malware.sprocket_demo", Name = "Sprocket support demo", Author = "Malware" },
                api =>
                {
                    var lights = api.Block("MyObjectBuilder_InteriorLight");
                    lights.Flag("lit", block => ((IMyFunctionalBlock)block).Enabled)
                        .Named("lit", "Whether the light is switched on.")
                        .Reading("is lit", "is not lit");
                    lights.Action("flip", block => ((IMyFunctionalBlock)block).Enabled = !((IMyFunctionalBlock)block).Enabled)
                        .Named("flip", "Switches the light on where it is off, and off where it is on.");
                });
        }

        /// <inheritdoc />
        protected override void UnloadData()
        {
            _sprocket?.Dispose();
            _sprocket = null;
        }
    }
}
