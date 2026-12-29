# How to replace a province name on the map

**English** · [Polski](Lettering.pl.md) · [Kettler 1.3 user guide](README.en.md)

In this exercise you will remove **SURIYE** from the map, restore the shading underneath it and draw **BASHAN** along a gentle curve. We use province **745** in Gloriana_WatK4 as a practice area. Its borders, ID and name in game menus stay the same.

| Before | After |
| --- | --- |
| ![Original SURIYE lettering in the Levant](screenshots/Lettering-EN-original.png) | ![Curved BASHAN label with guides hidden](screenshots/Lettering-EN-result.png) |

**Already have an editable Kettler label?** Reopen the exported copy with its matching `.kettler` file next to the mod folder. Go straight to [step 3](#3-place-the-new-name). For a blank province, skip the brush too.

## 1. Find the province

1. Extract the full portable ZIP. Run **Kettler.exe** and select your mod's `Map\id.tbl`. A scenario file also works. If the interface is in Polish, click **EN**.
2. Select **Map**, press **Ctrl + F**, enter `745` and click **Find**. On a different map, use your province's name or ID.
3. Double-click the province in selection mode and choose **Map lettering**. Check the ID in the title bar. The text field starts with the localised province name.

![The Map lettering button in the province appearance menu](screenshots/Appearance-EN.png)

## 2. Remove the old letters

Turn on **Brush for original lettering**. This hides the proposed new label so you can see the original artwork. Uncheck **Handles, icons and border** for a clear view.

For SURIYE, set **Brush radius** to **12 px**. Hold the left mouse button and drag diagonally from the top of the E down to the bottom of the S. Cover the faint edges of the letters as well. The orange stroke shows the area you are repairing.

![The orange stroke covers all six letters](screenshots/Lettering-EN-brush.png)

Release the mouse button. Kettler estimates the missing shading from nearby pixels within this province. A narrow strip along the border is protected. Use smaller strokes around detailed terrain. **Undo stroke** reverses one stroke and **Clear mask** resets all brush work in this window.

![Repaired background after releasing the brush](screenshots/Lettering-EN-repair.png)

To leave the area blank, choose **Apply repair only** and go to step 4. To replace the name in one undoable edit, **turn the brush off** and continue.

## 3. Place the new name

1. Enter `BASHAN`, select **Times New Roman** and click **Auto fit**. Turn **Handles, icons and border** back on.
2. Try **10 px** cap height, **3 px** letter spacing and ink tone **63**. The map uses uppercase letters. If the text does not fit, lengthen the line, reduce spacing or use a smaller cap height.
3. Drag the white endpoints to set the angle and length. Pull the gold handle down slightly to bend the line. **Straighten** removes the curve.
4. Drag the background with the left button to move the label. Right-drag to pan and use the mouse wheel to zoom. Keep letters inside the outline and away from the dashed icon boxes. The boxes are approximate.

![White endpoints and the gold curve handle on BASHAN](screenshots/Lettering-EN.png)

Hide the guides and check each **Lightmap** in the list. Choose **Actual size** for each level. If old letters remain visible, turn the brush back on and cover the remaining marks. Click **Apply**. **Ctrl + Z** in the main window undoes the repair and new label together.

## 4. Export and reopen

Press **Ctrl + S**. Choose a new folder name in `Mods`, for example `Levant_Test`. The original stays open. Use **Open** and select the map or scenario from the **new** folder to continue editing.

```text
Mods/
  Levant_Test/
  mod_Levant_Test.txt
  Levant_Test.kettler
```

Keep these three items together. The game reads the lettering from the map tables. Kettler uses the companion file to retain one editable label per province and its background at every scale. If you move or rename the folder, keep the matching file beside it with the same base name. External changes to lightmaps can invalidate it.

To remove a label later, reopen **Map lettering** and choose **Delete Kettler label**. The repaired background remains. If the button is missing, verify that you opened the exported copy and kept its companion file. Without that file, use the brush on the visible artwork.

Finally, load a fresh scenario in FTG with the exported mod. Check political and economic views at different zoom levels. To change the name in tooltips and menus as well, edit the corresponding entry in the mod's localisation files separately.
