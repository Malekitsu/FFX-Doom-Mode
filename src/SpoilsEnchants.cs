using System;
using Fahrenheit;
using Fahrenheit.FFX;
using Fahrenheit.FFX.Battle;
using FhCall = Fahrenheit.FFX.FhCall;

namespace ffx_doom;

// The battle spoils screen shows the enchants of each piece of gear it lists, under the piece's name.
// The game draws its Equipment column in one function (FFX.exe 0x4BBED0, every frame while the screen is open): a
// title, then up to 6 pieces (BtlRewardData.gear_inv_idx), one framed row each, 84 apart. The hook draws the same
// title and rows with the game's own functions and puts each piece's enchants below its row in small text, 2 per
// line (3 when 2 do not fit), so the next piece moves down. With many pieces the text gets smaller to stay above the
// Exit bar; at its smallest, the pieces that still do not fit show no enchants.
// Positions are in 1920x1080 units, as in the game's code: graphicUiRemapX2/Y2 turn them into the screen's.
public unsafe partial class MyModule
{
    // The game's layout of the column (the constants 0x4BBED0 reads).
    private const float SpoilsColumnX     = 970, SpoilsFirstRowY = 270;
    private const float SpoilsRowW        = 740, SpoilsRowH      = 60, SpoilsRowStep = 84;
    private const float SpoilsTitleUp     = 86;
    private const float SpoilsTitleTextX  = 155, SpoilsTitleTextUp = 74, SpoilsTitleTextW = 430, SpoilsTitleTextH = 36;
    private const int   SpoilsTitlePlate  = 2,   SpoilsRowPlate    = 5,  SpoilsTitleText  = 6; // "Equipment"
    private const int   SpoilsGearShown   = 6;   // gear_inv_idx entries the screen lists

    // The enchants. To tune after seeing them in game.
    private const float SpoilsBottomY     = 910;  // where the Exit bar starts (measured on a 1440p screenshot)
    private const float EnchantTopGap     = 4;    // between a piece's row and its first line of enchants
    private const float EnchantLeftX      = 120;  // the first column, from the row's left edge
    private const float EnchantLineH      = 34;   // a line at full size
    private const float EnchantMinLineH   = 20;   // the smallest line
    private const float EnchantTextScale  = 0.6f; // the text at full size (the game's own ability rows use 0.78)
    private const int   EnchantColumns    = 2,    EnchantMaxColumns = 3;

    public void h_SpoilsGearColumn(int x_offset)
    {
        BtlRewardData* rewards = Globals.Battle.reward_data;
        ExcelHeader*   table   = excelHeader(AbilityTable);
        if (!SpoilsAbilitiesOption.On) // Settings.cs: off, the game's column
        {
            SpoilsGearColumn.chain_from(h_SpoilsGearColumn).fnptr!(x_offset);
            return;
        }
        if (rewards == null || table == null || table->element_size != sizeof(AutoAbility))
        {
            SpoilsGearColumn.chain_from(h_SpoilsGearColumn).fnptr!(x_offset); // ability names unknown: the game's column
            return;
        }

        // The pieces the game would list, and the enchants of each.
        ushort*     ids      = &rewards->gear_inv_idx; // 6 in a row; Fahrenheit names only the first
        ushort*     shownIds = stackalloc ushort[SpoilsGearShown];
        int*        counts   = stackalloc int[SpoilsGearShown];
        ushort*     enchants = stackalloc ushort[SpoilsGearShown * GearSlotsWithFifth];
        int         pieces   = 0;
        int         ignored;
        for (int i = 0; i < SpoilsGearShown; i++)
        {
            Equipment* gear = FhCall.MsGetSaveWeapon.fnptr!(ids[i], (nint)(&ignored));
            if (gear == null || !gear->exists) continue;

            int slots = gear->slot_count + (hasFifthSlot(gear) ? 1 : 0), n = 0;
            for (int s = 0; s < slots && s < GearSlotsWithFifth; s++)
            {
                ushort ability = gearAbility(gear, s);
                if (ability != 0 && ability != NoAbility && abilityLoaded(ability))
                    enchants[pieces * GearSlotsWithFifth + n++] = ability;
            }
            shownIds[pieces] = ids[i];
            counts[pieces++] = n;
        }

        // 2 per line at full size, smaller until the smallest line; then 3 per line.
        float space = SpoilsBottomY - SpoilsFirstRowY;
        int   columns, lineBudget = int.MaxValue;
        float lineH, rowsH;
        for (columns = EnchantColumns; ; columns++)
        {
            int lines = 0;
            rowsH = 0;
            for (int p = 0; p < pieces; p++)
            {
                lines += (counts[p] + columns - 1) / columns;
                rowsH += SpoilsRowStep + (counts[p] > 0 ? EnchantTopGap : 0);
            }
            lineH = lines == 0 ? EnchantLineH : Math.Min(EnchantLineH, (space - rowsH) / lines);
            if (lineH >= EnchantMinLineH || columns == EnchantMaxColumns) break;
        }
        if (lineH < EnchantMinLineH)
        {
            lineH      = EnchantMinLineH;
            lineBudget = Math.Max(0, (int)((space - rowsH) / lineH)); // the lines left go to the first pieces
        }
        float scale   = EnchantTextScale * lineH / EnchantLineH;
        float columnW = (SpoilsRowW - EnchantLeftX) / columns;

        // The game's title.
        float x = FhCall.graphicUiRemapX2.fnptr!(SpoilsColumnX) + x_offset;
        float y = FhCall.graphicUiRemapY2.fnptr!(SpoilsFirstRowY);
        float rowW = FhCall.graphicUiRemapX2.fnptr!(SpoilsRowW), rowH = FhCall.graphicUiRemapY2.fnptr!(SpoilsRowH);
        FhCall.TODrawScissorXYWH.fnptr!(0, 0, 0x200, 0x1A0);
        FhCall.TODrawMenuPlateXYWHType.fnptr!(x, y - FhCall.graphicUiRemapY2.fnptr!(SpoilsTitleUp), rowW, rowH, SpoilsTitlePlate);
        FhCall.FUN_004f8bb0.fnptr!(SpoilsTitleText,
                                   x + FhCall.graphicUiRemapX2.fnptr!(SpoilsTitleTextX),
                                   y - FhCall.graphicUiRemapY2.fnptr!(SpoilsTitleTextUp),
                                   FhCall.graphicUiRemapX2.fnptr!(SpoilsTitleTextW),
                                   FhCall.graphicUiRemapY2.fnptr!(SpoilsTitleTextH));

        // Each piece: the game's row, then its enchants.
        for (int p = 0; p < pieces; p++)
        {
            FhCall.TODrawMenuPlateXYWHType.fnptr!(x, y, rowW, rowH, SpoilsRowPlate);
            FhCall.FUN_004e67f0.fnptr!(shownIds[p], x, y, 0);

            int lines = Math.Min((counts[p] + columns - 1) / columns, lineBudget);
            lineBudget -= lines;
            for (int e = 0; e < counts[p] && e / columns < lines; e++)
            {
                byte* name = abilityNameText(enchants[p * GearSlotsWithFifth + e]);
                if (name == null) continue;
                float ex = x + FhCall.graphicUiRemapX2.fnptr!(EnchantLeftX + e % columns * columnW);
                float ey = y + FhCall.graphicUiRemapY2.fnptr!(SpoilsRowH + EnchantTopGap + e / columns * lineH);
                FhCall.ToMakeBtlEasyFont.fnptr!(name, ex, ey, 0, scale);
            }
            y += FhCall.graphicUiRemapY2.fnptr!(SpoilsRowStep + (counts[p] > 0 ? EnchantTopGap + lines * lineH : 0));
        }
    }

    // The ability's name in the loaded a_ability.bin, in the game's text encoding (as its ability rows read it).
    private static byte* abilityNameText(ushort ability)
    {
        int          textBase;
        AutoAbility* row = FhCall.MsGetRomAbility.fnptr!(ability, &textBase);
        return row == null ? null : (byte*)(nint)textBase + row->name.standard.text_offset;
    }
}
