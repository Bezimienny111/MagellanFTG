# Kettler 1.3 Preview

**Replace a province name on the map** · [English tutorial](Lettering.en.md) · [Polski](Lettering.pl.md)

**[Try eight illustrated tutorials](Tutorials.en.md)** · [Change control and diplomacy](Tutorials.en.md#scenario-exercises) · [Draw a border and split a province](Tutorials.en.md#map-exercises)

Kettler edits maps and scenarios in For the Glory mods. Extract the entire ZIP on 64-bit Windows with .NET Framework 4.8. Keep the three DLLs alongside Kettler.exe. The editor uses Magellan FTG and SharpZipLib.

## Getting started

Run **Kettler.exe** from a writable folder. The portable release opens a file picker in English. Choose **PL** at the top right for Polish or **EN** to return to English. Kettler remembers your preference in `Kettler.lang` beside the application. Game keys, tag names, mod data and FTG syntax stay in their original language.

Open a mod's .eeg or .eug file under Scenarios. You can also open Map\id.tbl for independent map editing. Pass either path as the first command-line argument to skip the file dialog. Click a province, search by name or ID, or use a country tag to locate a capital. Right or middle drag pans the view. Scroll to zoom. Click the minimap to jump to a region.

## First scenario edit

1. Open a file such as `Mods\MyMod\Scenarios\Campaign.eeg`. Select **Scenario** and click a province with a city.

   ![Byzantion selected in the Scenario editor. The Province tab shows owner, control and scenario overrides.](screenshots/01-Scenario.png)

2. Select **City**, note the population and increase it by 100. Press **Ctrl + Enter** to apply.

   ![City tab for Konstantinoupolis. The Population field shows 100000 before the edit.](screenshots/02-City.png)

3. Open **Changes** and check the province, the old and new values, and any warnings. Try **Ctrl + Z** and **Ctrl + Y** to undo and redo the change.
4. Press **Ctrl + S**. In the game's `Mods` folder, type a new folder name such as `MyMod_Test01` and confirm. Kettler creates `MyMod_Test01\` and `mod_MyMod_Test01.txt` alongside the original.
5. Use **Open** to load the scenario from the new folder. Verify the population, then select the exported mod in the game launcher and load the scenario.

## Edit province appearance

Double-click a province in selection mode or choose **Edit province appearance** below its name. The **Map** module opens the same menu.

![Province appearance tools including Map lettering.](screenshots/Appearance-EN.png)

- [**Edit shape and borders**](#move-a-border) zooms to the province and shows handles along its edges.
- [**Change terrain**](#change-terrain) sets the land type used in gameplay.
- [**Map lettering**](#map-lettering) repairs the background under old lettering and places a new name along a curve.
- [**Paint shading**](#paint-shading) adjusts the brightness of the map artwork.
- **Place objects** lets you set their locations on the map.
- **Other province details** opens geographical and economic fields.

Use **‹ Appearance** to return to the menu. Esc cancels an active preview first, then returns to the menu. Ctrl + Z undoes a change. Save copy creates a new mod. Map changes affect every scenario in that copy.

### Map lettering

Double-click a province and choose **Map lettering**. Kettler suggests the localised name. This editor changes the artwork only. Edit localisation separately for in-game menus.

1. For existing artwork, enable **Brush for original lettering**. Cover the letters and their antialiased edges. Release to estimate the background from nearby pixels within this province. A narrow strip near the border is protected. Inspect each level. **Undo stroke** removes the last stroke and **Clear mask** undoes all strokes in this dialog.
2. Turn off the brush. Enter the new name and choose **Auto fit**. Drag the endpoints to rotate or extend the line. Drag the gold handle to bend it. Drag the background to move the text. Right-drag to pan and use the wheel to zoom.
3. Adjust the font, cap height, spacing and ink tone. Object boxes are approximate. Hide the handles and check **Actual size** on each lightmap. Reposition or shrink lettering that crosses a border.
4. **Apply** commits the repair and lettering together. **Apply repair only** skips the new text. Use **Ctrl + Z** in the main window to undo the operation. **Ctrl + S** exports a new mod copy.

![Example of BASHAN placed after removing the original SURIYE lettering.](screenshots/Lettering-EN.png)

Each province supports one editable label. Keep the companion file, for example `MyMod.kettler`, alongside the exported folder `MyMod`. It stores settings, masks and the background underneath the lettering at every scale. Reopen that copy to move the label or use **Delete Kettler label**. The repaired background stays in place. FTG reads the native map tables directly. If you lose the companion file or edit the tables externally, the lettering remains visible but may need manual removal. After changing borders, adjust any affected labels before export.

### Change terrain

Choose **Change terrain** and click a land type to apply it immediately. The check mark shows the current choice. In the example, Krakow is **Forest**. Press **Ctrl + Z** to undo a change.

![Terrain panel with Forest checked and the surrounding provinces coloured by terrain.](screenshots/04-Terrain.png)

### Paint shading

Choose **Paint shading**, then **Lighten** or **Darken**. Set **Radius** for the brush size and **Strength** for the change per stroke. Leave **Selected province only** checked to protect neighbouring provinces. Drag on the map to paint.

![Krakow isolated for shading with Lighten selected and the brush restricted to the province.](screenshots/05-Shading.png)

## Move a border

1. Choose **Map → Edit shape and borders**. Zoom in on the shared edge. Set the reach in native pixels before selecting the segment.
2. Drag the boundary. The editor detects the two provinces automatically. Drag the white handles to refine the curve. Grey endpoints remain fixed.
3. The dashed line marks the original edge. Stripes identify the pixels that will switch sides. Check the two IDs and pixel count in the preview.

   ![Preview of a 382-pixel change between Sandomierz and Krakow. White handles shape the striped area.](screenshots/06-Border-preview.png)

4. Press **Enter** to apply or **Esc** to cancel. **Ctrl + Z** undoes an entire move. This tool works between two defined provinces, including land and sea. It leaves third-party IDs untouched.

## Draw and split provinces

In **Map**, choose a destination province or use **+ Province** to create a new ID from a template. Supply a unique name key such as PROV_New_Island. Choose a tool under **Shape and borders**.

| Key | Tool | Use |
| --- | --- | --- |
| G | Move border | Adjust a shared edge with handles. |
| B | Extend with brush | Paint directly with the destination ID. One stroke is one history step. |
| L | Line | Place two or more points to paint a strip of the selected width. |
| P | Polygon | Place three or more points to assign the enclosed area to the destination ID. |

Drawing shortcuts work with the map focused. Ctrl + click samples an ID before starting a draft. To split a province, select the new ID as the destination, enable **Only the ID under the first point** and place the first vertex inside the original province.

Drag vertices to adjust a line or polygon. Shift + click inserts a point along the nearest segment. Alt + click removes a vertex. Backspace removes the last point. Enter applies the preview and Esc cancels it. Work in sections for large areas. The bracket keys change the size. Radius zero paints one pixel. Choose a round or square brush.

**Set tone** paints the original artwork with brightness values from 0 to 63. Labels and decorative outlines baked into shading need manual touch-ups. Under **Place objects**, click to place the city, army, port, manufactory and centre. After a split, check objects in both provinces, coastal settings and the adjacent sea ID. Assign ownership, control and city data in the scenario.

## Scenario

- **Province** edits ownership, control, cores, claims and overrides. Separate country tags with spaces. Clearing an override restores the database value. Ownership transfers the city. Control is independent. Units stay with their countries.
- **City** edits population, buildings, forts from 0 to 6, and the capital. Assign a replacement capital before transferring the current one. Assigning an unowned province creates a default city of 1,000 inhabitants.
- **Sources** shows the relevant files and units. **Countries** edits national settings. **Structure** provides a tree of units, diplomacy, dates, wars and other blocks. Advanced source editing requires knowledge of FTG syntax. Keep includes and province IDs intact.

## Save and verify

If the last province you added appears as **Terra Incognita** in the game, open **Map\id.tbl** from the older export in Kettler. Choose **Save copy** (Ctrl + S), give the mod a new name and start a fresh scenario using that copy. If you have a version from before you painted a workaround province, use it. Export preserves every painted province.

When the highest ID has pixels, map export reserves the next ID in the database without painting it. The next split reuses that slot and moves the reservation forward. The highest ID for a new playable province is 9998. Scenario-only exports leave older maps unchanged.

Ctrl + Enter applies fields. Changing tabs or selection also applies them. Ctrl + Z and Ctrl + Y undo and redo. **Changes** shows warnings, history and text differences. **Ctrl + S** creates a new mod directory and descriptor in Mods. Use a new folder name with ASCII letters, digits, hyphens or underscores. The original remains open. Reopen the exported copy to continue later. History lasts for the current session.

Export excludes version control, work files, logs, screenshots and saved games. Interrupted exports may leave a temporary .kettler-… folder. Scenario-only changes preserve map tables. Geometry edits update direct contacts, bounds and local ID and discovery data. Check straits, river crossings, special connections, object positions and game loading manually.

The tested mods are Gloriana_WatK4 and Gloriana_1337. Kettler expects a native FTG 18944 × 7296 map, Db\Map\provinces.txt, standard tables and at least three lightmaps. Levels four and five are updated when present in the mod. Limits are 10,000 ID slots and 255 local IDs per region. Test your copy in the game before starting a campaign.

## Troubleshooting

| What you see | What to try |
| --- | --- |
| The program cannot find a DLL | Extract all files from the release ZIP into one folder. Run the EXE from that folder. |
| Scenario controls are disabled | Open an .eeg or .eug scenario instead of id.tbl. |
| Drawing shortcuts type in a field | Apply your changes, then click the map to return keyboard focus to it. |
| An old label or border is still visible | Use **Map lettering** to brush out old letters. Use **Paint shading** to retouch outlines. Check the result at different zoom levels. |
| The export reports more than 255 local IDs | Undo the last border move or split, make a smaller change and retry with a fresh folder name. A nearby region can already be full. |
| The original appears unchanged after export | Select **Open** and browse to the newly created mod. Check its descriptor alongside the folder. |

For bug reports, include the Kettler version, Windows version, mod format, steps to reproduce and the error message in a [GitHub issue](https://github.com/Bezimienny111/MagellanFTG/issues).
