# Mal.MdkModMixin.SprocketModSupport

> [!NOTE]
> **Version:** 1.0.0-beta.1  
> **Authors:** Malware  
> **Package:** `Mal.MdkModMixin.SprocketModSupport`
> 
> **Description:** Lets a Space Engineers mod give its blocks values, actions and signals in Sprocket Automation's editor, in Sprocket's own words.
>
> **[Installation Instructions →](./Mal.MdkModMixin.SprocketModSupport-Installation.md)** | **[Release Notes →](./Mal.MdkModMixin.SprocketModSupport-ReleaseNotes.md)**

---
# Sprocket support for Space Engineers mods

Gives your mod's blocks values, actions and signals in [Sprocket Automation](https://steamcommunity.com/sharedfiles/filedetails/?id=3841033860)'s
editor, where players' programs use them in Sprocket's own words. Your mod talks to Sprocket through mod messages, so
it needs no dependency on Sprocket: when Sprocket isn't loaded, nothing happens.

**For now, the API is only in [Sprocket Automation (Bleeding Edge)](https://steamcommunity.com/sharedfiles/filedetails/?id=3807234771).** The stable Sprocket Automation gets it in
a later update, so test with Bleeding Edge until then.

The full guide, with a worked example, recipes and a reference: [Sprocket Mod API](https://malforge.github.io/spaceengineers/sprocket/).

## Quickstart

1. **Install the NuGet package** `Mal.MdkModMixin.SprocketModSupport` in your mod project. New to Malforge packages?
   Set up the package feed first, once: [Getting started](https://github.com/malforge/mdk2-packages/blob/main/docs/Setting-Up-GitHub-Packages.md).
   Or skip the feed and copy the file instead ([see below](#rather-not-use-nuget)).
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

## Rather not use NuGet?

You can copy [`SprocketModSupport.cs`](https://github.com/malforge/mdk2-packages/blob/main/libraries/Mal.MdkModMixin.SprocketModSupport/Mal.MdkModMixin.SprocketModSupport/SprocketModSupport.cs)
into your mod instead: everything is in that one file. Don't edit it, and keep
in mind that you're on your own for updates then. NuGet tells you when there's a new version and updates it for you;
a copied file does neither, so you'll have to check for new versions yourself and replace the whole file.

---

*Documentation auto-generated from package metadata. Last updated: 2026-12-01*
