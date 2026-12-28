# Changelog

The app shows the entries of new versions once after an update. It understands `## <version>` headings, paragraphs, `- ` items on a single line and `**bold**` text.

## 1.5.0

- **About page:** Shows the installed version, the copyright and links to the release notes and the source code. The licenses have moved there from the settings.

## 1.4.0

- **What's new:** After an update, Plugin Atlas now shows once what has changed.

## 1.3.1

This version makes Plugin Atlas easier to use with a screen reader and the keyboard.

- **Table and scan folders:** Screen readers now read the name, format and other details of a plug-in instead of an internal name.
- **Messages:** The start and result of an analysis, the result of shelving AAX plug-ins and messages in the settings are announced.
- **Keyboard focus:** The focus no longer jumps to an unrelated control after an action. During an analysis it moves to **Cancel**, then back to the button you used.
- **Headings and names:** The library and settings have headings, and the AAX menu has a descriptive name.

## 1.3.0

- **Shelve AAX plug-ins:** Take AAX plug-ins out of Pro Tools without uninstalling them. **AAX → Shelve AAX…** moves them from "Plug-Ins" to the folder "Plug-Ins (Unused)" next to it, and **AAX → Restore shelved AAX…** moves them back. The list shows which plug-ins have a confirmed VST3 match. Nothing is deleted or overwritten. Close Pro Tools first. Windows asks for administrator rights if the folder is protected.
- **Language:** A new language now applies immediately, without restarting the app.

## 1.2.0

- **Effects for Composer Atlas:** Plugin Atlas now passes on your VST3 effects as well as your instruments. Composer Atlas lists them under **Routing → Insert effects…**. This requires a Composer Atlas version newer than 1.0.1. Analyze your folders once so that the effects appear there.

## 1.1.0

- **Saved results:** The table is filled again when you reopen the app. A new analysis only checks plug-ins whose files have changed, and tries failed ones again.
- **Changes at a glance:** After an analysis, **Show changes** lists the plug-ins that are new, changed or removed, with the old and new version.
- **Export to Excel:** Saves the entries shown in the table as an Excel file, including your search, filters and sorting.
- **Plug-ins on other drives:** The standard VST3 and AAX folders of all fixed drives are now found. If you have changed the list of scan folders, select **Settings → Find standard folders** to add missing ones.
- **Show in Explorer** and **Copy path** for every installation.
- **Licenses:** Settings now shows the license of Plugin Atlas and of the components it uses.

## 1.0.0

First release.
