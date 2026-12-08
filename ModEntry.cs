using HarmonyLib;
using StardewModdingAPI;
using StardewModdingAPI.Events;

namespace CookableStardropTea;

public class ModEntry : Mod
{
    #nullable disable
    public static ModEntry Instance { get; private set; }
    
    public ModConfig Config { get; private set; }
    
    public ModLog Log { get; private set; }
    #nullable restore
    
    public override void Entry(IModHelper helper)
    {
        Instance = this;
        Log = new ModLog(Monitor);
        Config = helper.ReadConfig<ModConfig>();
        Harmony harmony = new(ModManifest.UniqueID);
        harmony.PatchAll();
        helper.Events.GameLoop.GameLaunched += OnGameLaunched_AddGmcmIntegration;
    }
    
    private void OnGameLaunched_AddGmcmIntegration(object? sender, GameLaunchedEventArgs e)
    {
        var configMenu = Helper.ModRegistry.GetApi<IGenericModConfigMenu>("spacechase0.GenericModConfigMenu");
        if (configMenu is null)
            return;

        configMenu.Register(
            mod: ModManifest,
            reset: () => Config = new ModConfig(),
            save: () => Helper.WriteConfig(Config)
        );

        configMenu.AddTextOption(
            mod: ModManifest,
            name: () => Helper.Translation.Get("config.option.stardroptea.max-friendship"),
            tooltip: () => Helper.Translation.Get("config.option.stardroptea.max-friendship.tooltip"),
            getValue: () => Config.MaxStardropTeaFriendship.ToString(),
            setValue: value =>
            {
                if (!float.TryParse(value, out var valueFloat))
                {
                    Log.Error($"Set MaxStardropTeaFriendship to non-numeric value {value}, which will be ignored.");
                    return;
                }
                Config.MaxStardropTeaFriendship = (int)valueFloat;
            });
    }
}
