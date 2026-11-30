using System.Collections.Generic;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using Fahrenheit.FFX.Ids;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// Changes to the auto-abilities of weapons and armor.
//  - Evade & Counter and Triple Overdrive are out of the game: gear that already has one (found, dropped, celestial)
//    reads and works as Counterattack and Double Overdrive.
//  - Strength and Magic +3%, +5%, +10% give +5%, +10%, +15%; +20% stays.
//  - One MP Cost takes 75% off the MP cost instead of making it 1.
//  - Sensor works for everyone while anyone in the party has it, reserves included.
// Which abilities can be customized is data: the recipes in efl/.../jppc/battle/kernel/kaizou.bin.
// No gear has Capture: that is data too, weapon.bin and shop_arms.bin in the same folder.
// The new names and descriptions are in efl/.../new_*/battle/kernel/a_ability.bin, one file per language.
public unsafe partial class MyModule
{
    private const nint AbilityTable  = 0xD2A944; // a_ability.bin: AutoAbility (same kind of pointer as ItemTable, gridreset.cs)
    private const int  AbilityIdBase = 0x8000;

    // A removed ability -> the ability it becomes on any gear that has it.
    private static readonly Dictionary<ushort, ushort> AbilityFallbacks = new()
    {
        [AutoAbilityIds.EVADE_N_COUNTER]  = AutoAbilityIds.COUNTERATTACK,
        [AutoAbilityIds.TRIPLE_OVERDRIVE] = AutoAbilityIds.DOUBLE_OVERDRIVE,
    };

    // Strength +x% and Magic +x%: the percent each one adds to the damage dealt. The ids keep the game's numbers.
    private static readonly Dictionary<ushort, byte> AbilityDamageBonus = new()
    {
        [AutoAbilityIds.STRENGTH_3]  = 5,  [AutoAbilityIds.MAGIC_3]  = 5,
        [AutoAbilityIds.STRENGTH_5]  = 10, [AutoAbilityIds.MAGIC_5]  = 10,
        [AutoAbilityIds.STRENGTH_10] = 15, [AutoAbilityIds.MAGIC_10] = 15,
    };

    // One MP Cost: the MP cost is divided by this.
    private const int OneMpCostDivisor = 4;

    private static AutoAbility* autoAbility(ushort ability) => excelEntry<AutoAbility>(AbilityTable, ability - AbilityIdBase);

    // Written in the table the game has loaded, so it holds for every language and for gear from any source.
    // A removed ability gets the whole entry of its fallback: name, description, effect and customization group.
    // Called every frame because the game can load its tables again, and before the game works out a character's
    // stats (h_MsSetSaveParam), which is where it adds up the +x% of the equipped gear.
    private static void changeAutoAbilities()
    {
        byte* abilities = excelTable(AbilityTable);
        if (abilities == null || sizeof(AutoAbility) != *(ushort*)(abilities + ExcelEntrySize)) return;

        foreach ((ushort removed, ushort fallback) in AbilityFallbacks) *autoAbility(removed) = *autoAbility(fallback);
        foreach ((ushort ability, byte percent) in AbilityDamageBonus)  autoAbility(ability)->stat_inc_amount = percent;
    }

    // What a command costs a character in battle: the game shows this number and takes it from the MP.
    // With One MP Cost the game returns 1. Here the full cost (already doubled by Magic Booster) is asked without
    // the two discounts and then divided, rounded up like the game rounds Half MP Cost.
    public int h_MsGetCommandMP(int chr_id, Command* command)
    {
        Chr* chr = FhCall.MsGetChr.fnptr!(chr_id);
        if (command == null || chr == null || !chr->ram.auto_ability_effects.has_one_mp_cost)
            return FhCall.MsGetCommandMP.chain_from(hook_MsGetCommandMP).fnptr!(chr_id, command);

        bool has_half_mp_cost = chr->ram.auto_ability_effects.has_half_mp_cost;
        chr->ram.auto_ability_effects.has_one_mp_cost  = false;
        chr->ram.auto_ability_effects.has_half_mp_cost = false;
        int full_cost = FhCall.MsGetCommandMP.chain_from(hook_MsGetCommandMP).fnptr!(chr_id, command);
        chr->ram.auto_ability_effects.has_one_mp_cost  = true;
        chr->ram.auto_ability_effects.has_half_mp_cost = has_half_mp_cost;

        return (full_cost + OneMpCostDivisor - 1) / OneMpCostDivisor;
    }

    // Whether the battle shows the enemy's data (Sensor): 0 no, -1 yes.
    // The game says yes while a character on the field has Sensor and can act. Here also while anyone who is in
    // the party has it on their gear: PlySave holds the effects of the equipped gear for the reserves too.
    public int h_SensorActive()
    {
        int active = SensorActive.chain_from(hook_SensorActive).fnptr!();
        if (active != 0) return active;

        for (int chr_id = 0; chr_id < GridCharacters; chr_id++)
        {
            PlySave* ply = &Globals.save_data->ply_saves[chr_id];
            if (ply->join && ply->auto_ability_effects.has_sensor) return -1;
        }
        return 0;
    }
}
