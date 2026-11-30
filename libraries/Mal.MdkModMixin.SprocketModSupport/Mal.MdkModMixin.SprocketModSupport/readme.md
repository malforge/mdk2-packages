# Sprocket support for Space Engineers mods

Gives your mod's blocks values, actions and signals in [Sprocket Automation](https://steamcommunity.com/sharedfiles/filedetails/?id=3841033860)'s
editor, where players' programs use them in Sprocket's own words. Your mod talks to Sprocket through mod messages, so
it needs no dependency on Sprocket: when Sprocket isn't loaded, nothing happens.

## Quickstart

1. **Install the NuGet package** `Mal.MdkModMixin.SprocketModSupport` in your mod project.
2. **Register once**, from `LoadData` or later, and dispose of what it returns when your mod unloads.
3. **Pick your blocks** by type, and by subtype where you want fewer.
4. **Add their members**: values, actions, awaitable actions and signals.

```csharp
IDisposable sprocket = SprocketModSupport.Register(
    new SprocketMod { Namespace = "malware.connector_exchange", Name = "Malware's Connector Exchange", Author = "Malware" },
    api =>
    {
        var connector = api.Block("MyObjectBuilder_ShipConnector");
        connector.Whitelist("DockedConstruct").Named("docked construct", "The name of the construct docked here.");
    });
```

A block type with no subtypes named takes every subtype of it, modded ones included. Sprocket runs your values,
actions and signals on the server, since the game is server-authoritative.
