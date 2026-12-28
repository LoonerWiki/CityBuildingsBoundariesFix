# City Buildings Boundaries Fix 1.0.1

If you enjoy what you see here and would like to support me, you can use these links to donate to me: [Ko-fi](https://ko-fi.com/lnrwk), [Buy Me a Coffee](https://buymeacoffee.com/loonerwikif), or [PayPal](https://paypal.me/loonerwikisupport). Thank you for your consideration, and I do hope you enjoy what I did.

<p align="center">
  <img src="Wiki%20tan%20Money.webp" alt="Wiki-tan with money" width="256">
</p>

**Contact LoonerWiki:** [GitHub](https://github.com/LoonerWiki) · [X](https://x.com/loonerwiki) · [Bluesky](https://bsky.app/profile/loonerwiki.bsky.social) · [Telegram channel](https://t.me/loonerwiki) · Discord: `loonerwiki`

Start **Play Modded.sh** and choose **M → City**. The fix works automatically. Use the magic wand and keep pumping to grow a balloon past 100%.

The street is still 34 m wide. As a balloon rises, it can spread over a lower roof while staying pressed against a taller building across the street. Once it clears both sides, the game's normal shape recovery takes over. The widest part may still be touching a building even when the top has cleared the roof.

The balloon on the pump has 2 km of space across, along the street and up from the ground. The plugin uses the game's building meshes to make collision boxes for the main structures and their stepped upper floors. Small rooftop decorations have no separate collision boxes, and very large balloons can show some clipping at sharp corners.

The player, pump, hose and tied balloons keep their original movement limits. Tying a balloon still saves its shape at that moment. Other maps are unchanged. The fix works on its own or with Proportional Inflation.

## Install or remove

Close the game before installing or removing the plugin. For a manual upgrade, remove the previous `BepInEx/plugins/CitySky.dll` first. Extract the ZIP beside the game executable so that `CityBuildingsBoundariesFix.dll` lands in `BepInEx/plugins/`.

Plugin Manager recognizes the same plugin ID and keeps the existing filename when updating. To uninstall, remove the plugin's DLL from `BepInEx/plugins/`.

Tested on the Linux x86-64 Mono build of Balloon Pump Simulator with Unity 6000.5.4f1 and BepInEx 5.4.23.6.
