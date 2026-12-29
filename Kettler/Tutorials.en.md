# Kettler 1.3 · Eight hands-on tutorials

**New in 1.3** · [Replace a province name on the map](Lettering.en.md) · [Polski](Lettering.pl.md)

[Polski](Tutorials.pl.md) · [User guide](README.en.md) · [Kettler releases](https://github.com/Bezimienny111/MagellanFTG/releases)

These exercises use **Gloriana_WatK4 → 1337 – Alternate Destinies** as a practice map. The changes are fictional. Open an **.eeg** or **.eug** scenario to enable both editors. With another mod, substitute its province IDs, country tags and coordinates. To follow the screenshots, use **EN** in the top right if the interface is in Polish.

| Start here | What you will do |
| --- | --- |
| [Scenario exercises](#scenario-exercises) | [1. Change control](#1-change-control) · [2. Edit the treasury](#2-edit-the-treasury) · [3. Edit a relation](#3-edit-a-relation) · [4. Audit and export](#4-audit-and-export) |
| [Map exercises](#map-exercises) | [5. Draw a strip](#5-draw-a-strip) · [6. Split a province](#6-split-a-province) · [7. Place objects](#7-place-objects) · [8. Settle the new province](#8-settle-the-new-province) |

## Scenario exercises

### 1. Change control

Give Hungary control of Sandomierz while Poland keeps ownership and the city.

1. Choose **Scenario**. Press **Ctrl + F**, enter `229` and click **Find**. Check that the right panel says **Sandomierz**.
2. On **Province**, leave **Owner** at `POL`. Change **Control** to `HUN` and press **Ctrl + Enter**.
3. Switch the toolbar layer between **Ownership** and **Control**. The selected province stays highlighted. Read both fields to confirm the two tags.

![Province 229 with Poland as owner and Hungary as controller.](screenshots/07-Control.png)

**Check the source.** Open **Sources**. Ownership and the city still come from `1337_pol.inc`. Control now comes from `1337_hun.inc`. No manual file editing is needed.

![Sources panel showing which files supply the owner, controller and city.](screenshots/08-Sources.png)

### 2. Edit the treasury

1. Keep Sandomierz selected and click **Countries**. The selector opens on the **owner**, so check for `POL` even though Hungary controls this province.
2. Change **Treasury** from `500` to `525`. Leave the other values unchanged. Use a decimal point for fractional values.
3. Click **Apply**, then open **Countries** again to verify `525`. Close the dialog before the next exercise.

![Poland selected in Countries with Treasury set to 525.](screenshots/09-Treasury.png)

**Tip.** Apply before switching countries. Selecting another tag reloads the fields.

### 3. Edit a relation

Change the value stored in Poland's diplomacy block for Hungary.

1. Open **Structure**. Under **Countries**, expand **country POL → diplomacy → relation HUN**. Double-click a branch to expand it.
2. Verify that the right pane shows `tag` = `HUN`. In the **Value** column of the `value` row, change `150` to `125`.
3. Click **Apply fields** before selecting a different block. Reopen the same branch to confirm the result.

![The selected HUN relation under Poland with value 125 in the editable grid.](screenshots/10-Diplomacy.png)

This edits one record. If the scenario also stores a reciprocal relation under Hungary, inspect it separately.

### 4. Audit and export

1. Click **Changes**. Enter `525` and click **Find next**. Lines beginning with `-` show the previous data and `+` shows the replacement.
2. After exercises 1–3, expect **0 changed pixels** and **2 text files**. Confirm that province 229 moved between the two `controlledprovinces` lists and that the treasury and relation values changed.
3. Close the report. To correct a mistake, press **Ctrl + Z** once per applied edit, then reopen **Changes**.
4. Press **Ctrl + S**. In the game's **Mods** directory, type a new name such as `ScenarioLab`. Confirm the export. Kettler creates a folder and a matching `mod_ScenarioLab.txt` descriptor.

![Review report with 525 highlighted and the exact changes in the Hungarian and Polish files.](screenshots/11-Review.png)

**Check your copy.** The original stays open. Use **Ctrl + O** to open the scenario under `ScenarioLab\Scenarios`. Verify province 229 and the two values. Load the new mod in FTG before starting a campaign.

## Map exercises

Open the original scenario again for a separate experiment. Map edits affect every scenario in the exported mod. Use a fresh name when saving.

### 5. Draw a strip

Try two tools on the Krakow–Sandomierz border. **The selected province receives the pixels.** With the first-point restriction enabled, the province under your first click supplies them.

1. Find Krakow (`230`), double-click it and choose **Edit shape and borders → Line**. Zoom in on the boundary with Sandomierz (`229`).
2. Set **Radius** to `5` and check **Only the ID under the first point**. Start just inside Sandomierz and click four more points near the edge. The stripes show the proposed transfer.
3. Drag points to adjust the path. **Shift + click** inserts a point, **Alt + click** removes one. Look for pockets or detached strips before applying. For this exercise press **Esc** to discard the preview.

![Five line points and a striped preview of 751 pixels at radius 5.](screenshots/12-Line.png)

4. Choose **Extend with brush**, set **Radius** to `6` and keep the restriction enabled. Start on the Sandomierz side next to the border and drag a short stroke. Releasing the mouse finishes the stroke immediately.
5. Press **Ctrl + Z** to undo that stroke. Check that the border has returned to its original position.

![A single brush stroke extends the highlighted province across the shared edge.](screenshots/13-Brush.png)

**Empty preview?** Check the selected ID and the ID under the first point. If they match, the restricted tool has no pixels to transfer. Cancel and restart on the other side. To reshape an existing edge with handles, see [Move a border](README.en.md#move-a-border).

### 6. Split a province

Create a fictional province called Highland from western Trakiya. This exercise adds an ID. For an ordinary border adjustment use exercise 5.

1. Return to **Appearance**. Find Trakiya (`460`) and choose **Map → + Province**. Check the template name in the dialog.
2. Enter a unique key such as `PROV_Highland` and click **Create and paint**. Note the assigned ID. Our copy assigned `2020`.

![New province dialog with template Trakiya and the proposed name key.](screenshots/14-New-ID.png)

3. Keep **Highland** selected and choose **Polygon**. Enable **Only the ID under the first point**. Start inside western Trakiya and place at least three vertices. The white outline may cross other provinces. Only striped pixels change.
4. Inspect the small island near the bottom of the preview. It belongs to Trakiya too, so the restriction still allows part of it to be transferred.

![First draft with a small striped patch on the island below the mainland.](screenshots/15-Island.png)

5. Drag the lower middle handle up until the island has no stripes. In this example the preview drops from **5,078 to 4,975 pixels**. Press **Enter** to apply.

![Corrected seven-point polygon with the island outside the striped area.](screenshots/15-Polygon.png)

**Check the result.** The mainland piece should be continuous and the island should still belong to Trakiya. If you cancel the polygon, the new definition remains. Draw an area for it or undo the creation before export.

### 7. Place objects

The new province inherits initial coordinates from the template. Reposition its markers before saving.

1. With Highland selected, choose **‹ Appearance → Place objects**.
2. Choose **City** and click inside the new border. Switch to **Army** and choose a different spot. You can also enter **X** and **Y** and press **Ctrl + Enter**.
3. Repeat for **Manufactory** and **Centre**. The sample coordinates below apply only to this exact shape. Leave **Port** unused in this exercise.

| Marker | X | Y |
| --- | ---: | ---: |
| City | 11032 | 2392 |
| Army | 11074 | 2387 |
| Manufactory | 11059 | 2408 |
| Centre | 11052 | 2398 |

![The Army marker inside Highland and its coordinates in the right panel.](screenshots/16-Army.png)

**Check both provinces.** Select each marker again and inspect its position. Check Trakiya as well. **Army** sets the map marker position. To inspect actual troops, use **Scenario → Structure** and look for `landunit` blocks.

### 8. Settle the new province

1. Return to **Scenario** and find the new ID. Under **Province** set both **Owner** and **Control** to `BYZ`. Apply with **Ctrl + Enter**. Review cores and claims separately.
2. Check that **Ownership** shows Highland within the same country as Trakiya. Review **Income** and **Manpower**. Kettler copies the template values, so keeping both at 12 here increases the country's totals. For a balanced split, divide each value between the two provinces.

![Highland assigned to BYZ with independent ownership and control fields.](screenshots/17-Ownership.png)

3. Open **City**. Assigning an owner created a default city. Set **Name** to `Highland` and **Population** to `2500`. Apply the fields.

![The new city named Highland with population 2500.](screenshots/18-City.png)

4. Review **Changes**. Save a copy as `HighlandLab`, reopen its scenario and find Highland. Check population, controller, terrain, marker positions and the island. Review coastal settings, crossings and neighbouring provinces in the game.

**If export reports “Over 255 IDs in a 2048 × 2048 region”**, a local ID table is full. A smaller outline can help if it avoids a full neighbouring region. If the region itself is full, undo the split or choose a different location. We hit this limit in Sandomierz and successfully exported the Trakiya example.

[Back to the user guide](README.en.md) · [Report an issue](https://github.com/Bezimienny111/MagellanFTG/issues)
